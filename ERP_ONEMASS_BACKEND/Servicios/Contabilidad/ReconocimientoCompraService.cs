using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Servicios.Contabilidad;

public sealed record ReconocimientoCompraRespuestaDto(
    long AsientoContableId,
    string NumeroAsiento,
    long ComprobanteProveedorId,
    long CuentaPorPagarId,
    int ProveedorId,
    long? OrdenCompraId,
    long? RecepcionId,
    int? SucursalId,
    DateOnly FechaContable,
    string TipoOperacionCodigo,
    string MonedaCodigo,
    decimal TipoCambio,
    string Glosa,
    decimal TotalDebe,
    decimal TotalHaber,
    string Estado,
    string TipoResultado,
    string Mensaje,
    string RowVersionAsiento,
    List<AsientoContableDetalleDto> Detalles);

public sealed class ReconocimientoCompraService
{
    private readonly ApplicationDbContext _context;
    private readonly IContabilizacionService _motorContable;
    private readonly ISucursalScopeService _sucursalScope;

    public ReconocimientoCompraService(
        ApplicationDbContext context,
        IContabilizacionService motorContable,
        ISucursalScopeService sucursalScope)
    {
        _context = context;
        _motorContable = motorContable;
        _sucursalScope = sucursalScope;
    }

    public async Task<ReconocimientoCompraRespuestaDto> ReconocerFacturaProveedorAsync(
        long comprobanteProveedorId,
        int usuarioId,
        string? rowVersionCuentaPorPagar = null,
        CancellationToken cancellationToken = default)
    {
        if (comprobanteProveedorId <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El identificador del comprobante de proveedor no es válido.");
        if (usuarioId <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El usuario autenticado no posee un identificador válido.");

        var comprobante = await _context.ComprobanteProveedor
            .Include(c => c.Proveedor)
            .Include(c => c.OrdenCompra)
            .Include(c => c.Recepcion)
            .Include(c => c.Detalles)
            .FirstOrDefaultAsync(c => c.ComprobanteProveedorId == comprobanteProveedorId && c.Habilitado, cancellationToken);

        if (comprobante is null)
            throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, "Comprobante de proveedor no encontrado o inhabilitado.");

        var cuentaPorPagar = await _context.CuentaPorPagar
            .FirstOrDefaultAsync(x => x.ComprobanteProveedorId == comprobanteProveedorId && x.Habilitado, cancellationToken);

        if (cuentaPorPagar is null)
            throw new AsientoContableException(
                TipoErrorAsientoContable.NoProcesable,
                "El comprobante de proveedor debe contar con una Cuenta por Pagar generada tras la validación documentaria antes de emitir su asiento de reconocimiento.");

        if (cuentaPorPagar.Estado == EstadoCuentaPorPagar.Anulada)
            throw new AsientoContableException(
                TipoErrorAsientoContable.Conflicto,
                "No se puede generar asiento de reconocimiento para una Cuenta por Pagar anulada.");

        if (!string.IsNullOrWhiteSpace(rowVersionCuentaPorPagar))
        {
            var rvSolicitado = RowVersionContabilidad.Decodificar(rowVersionCuentaPorPagar);
            if (cuentaPorPagar.RowVersion is { Length: > 0 } && !cuentaPorPagar.RowVersion.SequenceEqual(rvSolicitado))
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.Conflicto,
                    "La Cuenta por Pagar fue modificada concurrentemente. Recargue los datos e intente de nuevo.");
            }
        }

        var sucursalId = comprobante.Recepcion?.SucursalId ?? comprobante.OrdenCompra?.SucursalId;
        if (sucursalId.HasValue)
        {
            await _sucursalScope.ValidarOperacionSucursalAsync(sucursalId.Value, cancellationToken);
        }

        // Derivar tipo de movimiento desde la orden real (MATERIAL / SERVICIO) sin hardcodear cuentas
        var tipoMovimiento = string.IsNullOrWhiteSpace(comprobante.OrdenCompra?.TipoCompra)
            ? null
            : comprobante.OrdenCompra.TipoCompra.Trim().ToUpperInvariant();

        var referencia = $"{comprobante.TipoComprobanteCodigo} {comprobante.Serie}-{comprobante.Numero}";
        var glosa = $"Reconocimiento de compra {referencia} - Proveedor {comprobante.Proveedor?.RazonSocial ?? comprobante.ProveedorId.ToString()} - CxP {cuentaPorPagar.Codigo}";

        var comando = new ComandoContabilizacion
        {
            TipoOperacionCodigo = DAParametrizacionContable.ReconocimientoFacturaProveedor,
            TipoMovimientoCodigo = tipoMovimiento,
            TipoDocumento = comprobante.TipoComprobanteCodigo,
            FechaContable = cuentaPorPagar.FechaRegistro,
            MonedaCodigo = comprobante.MonedaCodigo,
            TipoCambio = cuentaPorPagar.TipoCambio > 0m ? cuentaPorPagar.TipoCambio : 1m,
            SucursalId = sucursalId,
            CentroCostoId = comprobante.OrdenCompra?.CentroCostoId,
            TerceroTipo = "PROVEEDOR",
            TerceroId = comprobante.ProveedorId,
            DocumentoTipo = "COMPROBANTE_PROVEEDOR",
            DocumentoId = comprobante.ComprobanteProveedorId,
            Referencia = referencia,
            Glosa = glosa,
            ImporteBase = comprobante.Subtotal,
            Impuesto = comprobante.Impuesto,
            Descuento = 0m,
            ImporteTotal = comprobante.ImporteTotal,
            ActorUsuarioId = usuarioId,
            EstadoInicial = EstadoAsientoContable.Propuesto
        };

        var resultado = await _motorContable.GenerarAsientoAsync(comando, cancellationToken);

        // Vincular CuentaPorPagar.AsientoReconocimientoId si aún no estaba enlazado
        if (!cuentaPorPagar.AsientoReconocimientoId.HasValue || cuentaPorPagar.AsientoReconocimientoId != resultado.AsientoContableId)
        {
            var cxpTrack = await _context.CuentaPorPagar
                .FirstOrDefaultAsync(x => x.CuentaPorPagarId == cuentaPorPagar.CuentaPorPagarId, cancellationToken);
            if (cxpTrack is not null)
            {
                cxpTrack.AsientoReconocimientoId = resultado.AsientoContableId;
                cxpTrack.FechaModificacion = DateTime.UtcNow;
                cxpTrack.ModificadoPorUsuarioId = usuarioId;
                await _context.SaveChangesAsync(cancellationToken);
            }
        }

        return new ReconocimientoCompraRespuestaDto(
            resultado.AsientoContableId,
            resultado.NumeroAsiento,
            comprobante.ComprobanteProveedorId,
            cuentaPorPagar.CuentaPorPagarId,
            comprobante.ProveedorId,
            comprobante.OrdenCompraId,
            comprobante.RecepcionId,
            sucursalId,
            resultado.FechaContable,
            resultado.TipoOperacionCodigo,
            resultado.MonedaCodigo,
            resultado.TipoCambio,
            resultado.Glosa,
            resultado.TotalDebe,
            resultado.TotalHaber,
            resultado.Estado,
            resultado.TipoResultado,
            resultado.Mensaje,
            resultado.RowVersion,
            resultado.Detalles);
    }
}

using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Servicios.Contabilidad;

/// <summary>
/// Asiento de destino de compra de mercaderías (DESTINO_COMPRA_MERCADERIA):
/// Debe 2011 Mercaderías / Haber 611/6111 Variación de existencias, por la BASE sin IGV.
/// Solo aplica a compras inventariables con recepción Conforme, ingreso valorizado y reconocimiento previo.
/// </summary>
public sealed class DestinoCompraService
{
    private readonly ApplicationDbContext _context;
    private readonly IContabilizacionService _motorContable;
    private readonly ISucursalScopeService _sucursalScope;

    public DestinoCompraService(
        ApplicationDbContext context,
        IContabilizacionService motorContable,
        ISucursalScopeService sucursalScope)
    {
        _context = context;
        _motorContable = motorContable;
        _sucursalScope = sucursalScope;
    }

    public async Task<DestinoCompraRespuestaDto> GenerarDestinoCompraAsync(
        long comprobanteProveedorId,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (comprobanteProveedorId <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El identificador del comprobante de proveedor debe ser mayor que cero.");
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

        var sucursalId = comprobante.Recepcion?.SucursalId ?? comprobante.OrdenCompra?.SucursalId;
        if (sucursalId.HasValue)
        {
            await _sucursalScope.ValidarOperacionSucursalAsync(sucursalId.Value, cancellationToken);
        }

        // No generar para servicios, gastos o activos fijos
        var tipoCompra = (comprobante.OrdenCompra?.TipoCompra ?? string.Empty).Trim().ToUpperInvariant();
        if (tipoCompra is "SERVICIO" or "GASTO" or "ACTIVO")
        {
            throw new AsientoContableException(
                TipoErrorAsientoContable.NoProcesable,
                $"No corresponde asiento de destino de mercaderías para compras de tipo '{tipoCompra}'.");
        }

        // Verificar que los productos (si existen detalles con ProductoId) sean inventariables
        var prodIds = comprobante.Detalles.Where(d => d.ProductoId > 0).Select(d => d.ProductoId).Distinct().ToList();
        if (prodIds.Count > 0)
        {
            var tieneNoInventariable = await _context.Producto.AsNoTracking()
                .AnyAsync(p => prodIds.Contains(p.Id) && p.TipoCatalogo != TipoSolicitudPedido.Material, cancellationToken);
            if (tieneNoInventariable)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.NoProcesable,
                    "El comprobante contiene ítems no inventariables; no corresponde destino a mercaderías.");
            }
        }

        // Debe existir recepción Conforme
        if (comprobante.Recepcion is null || !comprobante.Recepcion.Habilitado || comprobante.Recepcion.Estado != EstadoRecepcion.Conforme)
        {
            throw new AsientoContableException(
                TipoErrorAsientoContable.NoProcesable,
                "El asiento de destino de compra requiere una recepción asociada en estado Conforme.");
        }

        // Debe existir ingreso valorizado (KardexValorizado, Kardex de ingreso, CostoAdquisicion u OrdenIngreso atendida)
        var tieneIngresoValorizado = await ExisteIngresoValorizadoAsync(comprobante.Recepcion.Id, comprobante.Recepcion.Numero, comprobante.OrdenCompra?.Numero, cancellationToken);
        if (!tieneIngresoValorizado)
        {
            throw new AsientoContableException(
                TipoErrorAsientoContable.NoProcesable,
                "No existe un ingreso valorizado en inventario/Kardex asociado a la recepción para generar el asiento de destino de mercaderías.");
        }

        // Verificar asiento de reconocimiento previo (6011/40111/4212)
        var asientoReconocimiento = await _context.AsientoContable.AsNoTracking()
            .FirstOrDefaultAsync(a =>
                a.Habilitado &&
                a.TipoOperacionCodigo == DAParametrizacionContable.ReconocimientoFacturaProveedor &&
                a.TipoDocumentoOrigen == "COMPROBANTE_PROVEEDOR" &&
                a.DocumentoOrigenId == comprobanteProveedorId,
                cancellationToken);

        if (asientoReconocimiento is null)
        {
            throw new AsientoContableException(
                TipoErrorAsientoContable.NoProcesable,
                "Debe existir primero el asiento de reconocimiento de compra (6011/40111/4212) antes de generar el asiento de destino de mercaderías.");
        }

        var importeBase = Math.Round(comprobante.Subtotal, 2);
        if (importeBase <= 0m)
        {
            throw new AsientoContableException(
                TipoErrorAsientoContable.NoProcesable,
                "La base imponible del comprobante debe ser mayor que cero para generar el asiento de destino.");
        }

        var referencia = $"{comprobante.TipoComprobanteCodigo} {comprobante.Serie}-{comprobante.Numero}";
        var glosa = $"Destino de compra mercaderías {referencia} - Recepción {comprobante.Recepcion.Numero} - Reconocimiento {asientoReconocimiento.NumeroAsiento}";

        var comando = new ComandoContabilizacion
        {
            TipoOperacionCodigo = DAParametrizacionContable.DestinoCompraMercaderia,
            TipoMovimientoCodigo = string.IsNullOrWhiteSpace(tipoCompra) ? "MATERIAL" : tipoCompra,
            TipoDocumento = comprobante.TipoComprobanteCodigo,
            FechaContable = asientoReconocimiento.FechaContable,
            MonedaCodigo = comprobante.MonedaCodigo,
            TipoCambio = asientoReconocimiento.TipoCambio > 0m ? asientoReconocimiento.TipoCambio : 1m,
            SucursalId = sucursalId,
            CentroCostoId = comprobante.OrdenCompra?.CentroCostoId,
            TerceroTipo = "PROVEEDOR",
            TerceroId = comprobante.ProveedorId,
            DocumentoTipo = "COMPROBANTE_PROVEEDOR",
            DocumentoId = comprobante.ComprobanteProveedorId,
            Referencia = referencia,
            Glosa = glosa,
            ImporteBase = importeBase,
            Impuesto = 0m,
            Descuento = 0m,
            ImporteTotal = importeBase,
            ActorUsuarioId = usuarioId,
            EstadoInicial = EstadoAsientoContable.Propuesto
        };

        var resultado = await _motorContable.GenerarAsientoAsync(comando, cancellationToken);

        return new DestinoCompraRespuestaDto(
            resultado.AsientoContableId,
            resultado.NumeroAsiento,
            comprobante.ComprobanteProveedorId,
            comprobante.RecepcionId,
            asientoReconocimiento.AsientoContableId,
            sucursalId,
            resultado.FechaContable,
            resultado.TipoOperacionCodigo,
            resultado.MonedaCodigo,
            importeBase,
            resultado.Glosa,
            resultado.TotalDebe,
            resultado.TotalHaber,
            resultado.Estado,
            resultado.TipoResultado,
            resultado.Mensaje,
            resultado.RowVersion,
            resultado.Detalles);
    }

    private async Task<bool> ExisteIngresoValorizadoAsync(long recepcionId, string numeroRecepcion, string? numeroOc, CancellationToken cancellationToken)
    {
        var tieneCostoAdq = await _context.CostoAdquisicion.AsNoTracking()
            .AnyAsync(c => c.RecepcionId == recepcionId && c.Habilitado && c.CostoTotal > 0m, cancellationToken);
        if (tieneCostoAdq) return true;

        var ordenesIngresoNums = await _context.OrdenIngreso.AsNoTracking()
            .Where(o => o.RecepcionId == recepcionId && o.Habilitado && o.Estado == EstadoOrdenIngreso.Atendida)
            .Select(o => o.Numero)
            .ToListAsync(cancellationToken);

        var referencias = new List<string> { numeroRecepcion };
        if (!string.IsNullOrWhiteSpace(numeroOc)) referencias.Add(numeroOc);
        referencias.AddRange(ordenesIngresoNums);

        var movIds = await _context.MovimientoInventario.AsNoTracking()
            .Where(m => m.Habilitado && referencias.Contains(m.DocumentoReferencia))
            .Select(m => m.Id)
            .ToListAsync(cancellationToken);

        if (movIds.Count == 0) return false;

        var movIdsLong = movIds.Select(i => (long)i).ToList();
        var tieneKv = await _context.KardexValorizado.AsNoTracking()
            .AnyAsync(k => k.Habilitado && movIdsLong.Contains(k.MovimientoInventarioId) && k.ValorMovimiento > 0m, cancellationToken);
        if (tieneKv) return true;

        return await _context.Kardex.AsNoTracking()
            .AnyAsync(k => k.Habilitado && movIds.Contains(k.MovimientoInventarioId) && k.CostoTotal > 0m, cancellationToken);
    }
}

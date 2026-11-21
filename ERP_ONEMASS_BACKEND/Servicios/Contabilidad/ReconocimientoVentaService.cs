using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Servicios.Contabilidad;

/// <summary>
/// Reconocimiento contable de venta de mercaderías (VENTA_MERCADERIA):
/// Debe 1212 (TOTAL) / Haber 7011 (BASE) + Haber IGV por pagar (IMPUESTO).
/// </summary>
public sealed class ReconocimientoVentaService
{
    private readonly ApplicationDbContext _context;
    private readonly IContabilizacionService _motorContable;
    private readonly ISucursalScopeService _sucursalScope;

    public ReconocimientoVentaService(
        ApplicationDbContext context,
        IContabilizacionService motorContable,
        ISucursalScopeService sucursalScope)
    {
        _context = context;
        _motorContable = motorContable;
        _sucursalScope = sucursalScope;
    }

    public async Task<ReconocimientoVentaRespuestaDto> ReconocerVentaAsync(
        long comprobanteVentaId,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (comprobanteVentaId <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El identificador del comprobante de venta debe ser mayor que cero.");
        if (usuarioId <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El usuario autenticado no posee un identificador válido.");

        var comprobante = await _context.ComprobanteVenta
            .Include(c => c.Venta)
            .Include(c => c.Cliente)
            .Include(c => c.CondicionPago)
            .FirstOrDefaultAsync(c => c.ComprobanteVentaId == comprobanteVentaId && c.Habilitado, cancellationToken);

        if (comprobante is null)
            throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, "Comprobante de venta no encontrado o inhabilitado.");

        await _sucursalScope.ValidarOperacionSucursalAsync(comprobante.SucursalId, cancellationToken);

        if (comprobante.Estado == EstadoComprobanteVenta.Anulado || comprobante.Venta.Estado == EstadoVenta.Anulada)
            throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, "No se puede reconocer contablemente un comprobante de venta anulado.");

        if (comprobante.Venta.EsAnticipo)
            throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, "Un anticipo de cliente no se reconoce como venta definitiva.");

        var cxc = await _context.CuentaPorCobrar
            .FirstOrDefaultAsync(x => x.ComprobanteVentaId == comprobanteVentaId && x.Habilitado && x.Estado != EstadoCuentaPorCobrar.Anulada, cancellationToken);

        var tipoMovimiento = comprobante.CondicionPago.EsContado ? "CONTADO" : "CREDITO";
        var referencia = $"{comprobante.TipoComprobanteCodigo} {comprobante.Serie}-{comprobante.Numero}";
        var glosa = $"Reconocimiento de venta {referencia} - Cliente {comprobante.Cliente?.RazonSocial ?? comprobante.ClienteId.ToString()}" +
                    (cxc is not null ? $" - CxC {cxc.Codigo}" : string.Empty);

        var comando = new ComandoContabilizacion
        {
            TipoOperacionCodigo = DAParametrizacionContable.VentaMercaderia,
            TipoMovimientoCodigo = tipoMovimiento,
            TipoDocumento = comprobante.TipoComprobanteCodigo,
            FechaContable = comprobante.FechaEmision,
            MonedaCodigo = comprobante.MonedaCodigo,
            TipoCambio = comprobante.TipoCambio > 0m ? comprobante.TipoCambio : 1m,
            SucursalId = comprobante.SucursalId,
            TerceroTipo = "CLIENTE",
            TerceroId = comprobante.ClienteId,
            DocumentoTipo = "COMPROBANTE_VENTA",
            DocumentoId = comprobante.ComprobanteVentaId,
            Referencia = referencia,
            Glosa = glosa,
            ImporteBase = comprobante.Subtotal,
            Impuesto = comprobante.Impuesto,
            Descuento = comprobante.Descuento,
            ImporteTotal = comprobante.ImporteTotal,
            ActorUsuarioId = usuarioId,
            EstadoInicial = EstadoAsientoContable.Propuesto
        };

        var resultado = await _motorContable.GenerarAsientoAsync(comando, cancellationToken);

        // Vincular ComprobanteVenta.AsientoReconocimientoId y CuentaPorCobrar.AsientoReconocimientoId
        var ahoraUtc = DateTime.UtcNow;
        var requiereGuardar = false;

        var compTrack = await _context.ComprobanteVenta.FirstOrDefaultAsync(x => x.ComprobanteVentaId == comprobanteVentaId, cancellationToken);
        if (compTrack is not null && compTrack.AsientoReconocimientoId != resultado.AsientoContableId)
        {
            compTrack.AsientoReconocimientoId = resultado.AsientoContableId;
            compTrack.FechaModificacion = ahoraUtc;
            compTrack.ModificadoPorUsuarioId = usuarioId;
            requiereGuardar = true;
        }

        if (cxc is not null && cxc.AsientoReconocimientoId != resultado.AsientoContableId)
        {
            var cxcTrack = await _context.CuentaPorCobrar.FirstOrDefaultAsync(x => x.CuentaPorCobrarId == cxc.CuentaPorCobrarId, cancellationToken);
            if (cxcTrack is not null)
            {
                cxcTrack.AsientoReconocimientoId = resultado.AsientoContableId;
                cxcTrack.FechaModificacion = ahoraUtc;
                cxcTrack.ModificadoPorUsuarioId = usuarioId;
                requiereGuardar = true;
            }
        }

        if (requiereGuardar)
            await _context.SaveChangesAsync(cancellationToken);

        return new ReconocimientoVentaRespuestaDto(
            resultado.AsientoContableId,
            resultado.NumeroAsiento,
            comprobante.ComprobanteVentaId,
            cxc?.CuentaPorCobrarId,
            comprobante.ClienteId,
            comprobante.SucursalId,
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

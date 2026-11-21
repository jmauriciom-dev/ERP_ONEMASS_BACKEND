using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Servicios.Contabilidad;

/// <summary>
/// Genera el asiento contable de COSTO_VENTA (Debe 6911 / Haber 2011)
/// derivando el importe exclusivamente desde el sistema de inventario valorizado
/// (KardexValorizado o Kardex vinculado a las salidas de la venta; nunca desde precio de venta).
/// </summary>
public sealed class CostoVentaService
{
    private readonly ApplicationDbContext _context;
    private readonly IContabilizacionService _motorContable;
    private readonly ISucursalScopeService _sucursalScope;

    public CostoVentaService(
        ApplicationDbContext context,
        IContabilizacionService motorContable,
        ISucursalScopeService sucursalScope)
    {
        _context = context;
        _motorContable = motorContable;
        _sucursalScope = sucursalScope;
    }

    public async Task<CostoVentaRespuestaDto> GenerarCostoVentaAsync(
        long ventaId,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (ventaId <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El identificador de la venta debe ser mayor que cero.");
        if (usuarioId <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El usuario autenticado no posee un identificador válido.");

        var venta = await _context.Venta
            .Include(v => v.Cliente)
            .Include(v => v.Comprobantes)
            .Include(v => v.Detalles).ThenInclude(d => d.Producto)
            .Include(v => v.Detalles).ThenInclude(d => d.KardexValorizado)
            .Include(v => v.Detalles).ThenInclude(d => d.Kardex)
            .FirstOrDefaultAsync(v => v.VentaId == ventaId && v.Habilitado, cancellationToken);

        if (venta is null)
            throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, "Venta no encontrada o inhabilitada.");

        await _sucursalScope.ValidarOperacionSucursalAsync(venta.SucursalId, cancellationToken);

        if (venta.Estado == EstadoVenta.Anulada)
            throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, "No se puede generar costo de venta para una venta anulada.");

        if (venta.EsAnticipo)
            throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, "Un anticipo de cliente no genera costo de venta.");

        var detallesActivos = venta.Detalles.Where(d => d.Habilitado).OrderBy(d => d.NumeroLinea).ToList();
        if (detallesActivos.Count == 0)
            throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, "La venta no tiene líneas de detalle activas.");

        decimal costoValorizadoTotal = 0m;
        var trazabilidad = new List<string>();

        foreach (var det in detallesActivos)
        {
            decimal costoLinea = 0m;

            if (det.KardexValorizado is not null && det.KardexValorizado.Habilitado && det.KardexValorizado.ValorMovimiento > 0m)
            {
                costoLinea = Math.Round(det.KardexValorizado.ValorMovimiento, 2);
                trazabilidad.Add($"P{det.ProductoId}/KV{det.KardexValorizadoId}:{costoLinea:0.00}");
            }
            else if (det.Kardex is not null && det.Kardex.Habilitado && det.Kardex.CostoTotal > 0m)
            {
                costoLinea = Math.Round(det.Kardex.CostoTotal, 2);
                trazabilidad.Add($"P{det.ProductoId}/K{det.KardexId}:{costoLinea:0.00}");
            }
            else if (det.MovimientoInventarioId.HasValue)
            {
                var kv = await _context.KardexValorizado.AsNoTracking()
                    .FirstOrDefaultAsync(x => x.MovimientoInventarioId == det.MovimientoInventarioId.Value && x.Habilitado && x.ValorMovimiento > 0m, cancellationToken);
                if (kv is not null)
                {
                    costoLinea = Math.Round(kv.ValorMovimiento, 2);
                    trazabilidad.Add($"P{det.ProductoId}/KV{kv.KardexValorizadoId}:{costoLinea:0.00}");
                }
            }

            if (costoLinea <= 0m)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.NoProcesable,
                    $"No existe costo valorizado en Kardex para la línea #{det.NumeroLinea} (ProductoId {det.ProductoId}, AlmacenId {det.AlmacenId}). No se permite calcular costo desde precio de venta.");
            }

            costoValorizadoTotal = Math.Round(costoValorizadoTotal + costoLinea, 2);
        }

        if (costoValorizadoTotal <= 0m)
        {
            throw new AsientoContableException(
                TipoErrorAsientoContable.NoProcesable,
                "El costo valorizado total de la venta debe ser mayor que cero.");
        }

        var comp = venta.Comprobantes.FirstOrDefault(c => c.Habilitado && c.Estado == EstadoComprobanteVenta.Emitido);
        var refBase = comp is not null ? $"{comp.TipoComprobanteCodigo} {comp.Serie}-{comp.Numero}" : venta.Codigo;
        var referencia = $"{refBase} [{string.Join("; ", trazabilidad)}]";
        var glosa = $"Costo de venta {venta.Codigo} ({refBase}) - Almacén {venta.AlmacenId} - Salidas valorizadas: {string.Join(", ", trazabilidad)}";

        // El Kardex valorizado se expresa en moneda base (PEN)
        var monedaBase = await _context.Moneda.AsNoTracking()
            .Where(m => m.EsMonedaBase && m.Habilitada)
            .Select(m => m.MonedaCodigo)
            .FirstOrDefaultAsync(cancellationToken) ?? "PEN";

        var comando = new ComandoContabilizacion
        {
            TipoOperacionCodigo = DAParametrizacionContable.CostoVenta,
            TipoMovimientoCodigo = "SALIDA_VENTA",
            TipoDocumento = comp?.TipoComprobanteCodigo,
            FechaContable = venta.FechaVenta,
            MonedaCodigo = monedaBase,
            TipoCambio = 1m,
            SucursalId = venta.SucursalId,
            TerceroTipo = "CLIENTE",
            TerceroId = venta.ClienteId,
            DocumentoTipo = "VENTA",
            DocumentoId = venta.VentaId,
            Referencia = referencia.Length <= 200 ? referencia : referencia[..200],
            Glosa = glosa.Length <= 500 ? glosa : glosa[..500],
            ImporteBase = costoValorizadoTotal,
            Impuesto = 0m,
            Descuento = 0m,
            ImporteTotal = costoValorizadoTotal,
            ActorUsuarioId = usuarioId,
            EstadoInicial = EstadoAsientoContable.Propuesto
        };

        var resultado = await _motorContable.GenerarAsientoAsync(comando, cancellationToken);

        var ventaTrack = await _context.Venta.FirstOrDefaultAsync(v => v.VentaId == venta.VentaId, cancellationToken);
        if (ventaTrack is not null && ventaTrack.AsientoCostoVentaId != resultado.AsientoContableId)
        {
            ventaTrack.AsientoCostoVentaId = resultado.AsientoContableId;
            ventaTrack.FechaModificacion = DateTime.UtcNow;
            ventaTrack.ModificadoPorUsuarioId = usuarioId;
            await _context.SaveChangesAsync(cancellationToken);
        }

        return new CostoVentaRespuestaDto(
            resultado.AsientoContableId,
            resultado.NumeroAsiento,
            venta.VentaId,
            comp?.ComprobanteVentaId,
            venta.SucursalId,
            venta.AlmacenId,
            resultado.FechaContable,
            resultado.TipoOperacionCodigo,
            resultado.MonedaCodigo,
            costoValorizadoTotal,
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

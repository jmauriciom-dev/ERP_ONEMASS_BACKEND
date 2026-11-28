using ERP_ONEMASS_BACKEND.Models.DTOs.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.CuentasPorPagar
{
    public class DACuentaPorPagar
    {
        private readonly ApplicationDbContext _context;
        private readonly ISucursalScopeService _sucursalScope;

        public DACuentaPorPagar(ApplicationDbContext context, ISucursalScopeService sucursalScope)
        {
            _context = context;
            _sucursalScope = sucursalScope;
        }

        public async Task<List<CuentaPorPagarListaDto>> ListarAsync(
            CancellationToken cancellationToken = default,
            int? sucursalId = null)
        {
            var alcance = await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
            var query = _context.CuentaPorPagar.AsNoTracking();

            if (sucursalId.HasValue)
            {
                await _sucursalScope.ValidarConsultaSucursalAsync(sucursalId.Value, cancellationToken);
                query = query.Where(x =>
                    x.ComprobanteProveedor.SucursalId == sucursalId.Value ||
                    (!x.ComprobanteProveedor.SucursalId.HasValue &&
                        ((x.ComprobanteProveedor.Recepcion != null && x.ComprobanteProveedor.Recepcion.SucursalId == sucursalId.Value) ||
                         (x.ComprobanteProveedor.Recepcion == null && x.ComprobanteProveedor.OrdenCompra != null && x.ComprobanteProveedor.OrdenCompra.SucursalId == sucursalId.Value))));
            }
            else if (!alcance.AlcanceGlobalConsulta)
            {
                var permitidas = alcance.SucursalesConsultaIds;
                query = query.Where(x =>
                    (x.ComprobanteProveedor.SucursalId.HasValue && permitidas.Contains(x.ComprobanteProveedor.SucursalId.Value)) ||
                    (!x.ComprobanteProveedor.SucursalId.HasValue &&
                        ((x.ComprobanteProveedor.Recepcion != null && x.ComprobanteProveedor.Recepcion.SucursalId.HasValue && permitidas.Contains(x.ComprobanteProveedor.Recepcion.SucursalId.Value)) ||
                         (x.ComprobanteProveedor.Recepcion == null && x.ComprobanteProveedor.OrdenCompra != null && x.ComprobanteProveedor.OrdenCompra.SucursalId.HasValue && permitidas.Contains(x.ComprobanteProveedor.OrdenCompra.SucursalId.Value)))));
            }

            return await query
                .OrderBy(x => x.Estado != EstadoCuentaPorPagar.Pendiente)
                .ThenBy(x => x.FechaVencimiento)
                .Select(x => new CuentaPorPagarListaDto(
                    x.CuentaPorPagarId,
                    x.Codigo,
                    x.ProveedorId,
                    x.Proveedor.RazonSocial,
                    x.Proveedor.Ruc,
                    x.ComprobanteProveedorId,
                    x.ComprobanteProveedor.TipoComprobanteCodigo + " " +
                        x.ComprobanteProveedor.Serie + "-" +
                        x.ComprobanteProveedor.Numero,
                    x.FechaRegistro,
                    x.FechaVencimiento,
                    x.MonedaCodigo,
                    x.ImporteOriginal,
                    x.SaldoPendiente,
                    x.Cuotas.Count,
                    x.Estado.ToString(),
                    x.Bloqueada
                ))
                .ToListAsync(cancellationToken);
        }

        public async Task<CuentaPorPagarDetalleDto?> ObtenerPorIdAsync(
            long id,
            CancellationToken cancellationToken = default,
            bool lanzarSiFueraDeAlcance = false)
        {
            var alcance = await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
            var meta = await _context.CuentaPorPagar.AsNoTracking()
                .Where(x => x.CuentaPorPagarId == id)
                .Select(x => new
                {
                    SucursalId = x.ComprobanteProveedor.SucursalId ?? (x.ComprobanteProveedor.Recepcion != null
                        ? x.ComprobanteProveedor.Recepcion.SucursalId
                        : (x.ComprobanteProveedor.OrdenCompra != null ? x.ComprobanteProveedor.OrdenCompra.SucursalId : (int?)null))
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (meta is null) return null;

            if (!alcance.AlcanceGlobalConsulta)
            {
                var tieneAcceso = meta.SucursalId.HasValue && alcance.SucursalesConsultaIds.Contains(meta.SucursalId.Value);
                if (!tieneAcceso)
                {
                    if (lanzarSiFueraDeAlcance)
                    {
                        throw new AlcanceSucursalException(
                            TipoErrorAlcanceSucursal.AccesoDenegado,
                            "No tiene permiso para consultar la cuenta por pagar de esta sucursal.");
                    }
                    return null;
                }
            }

            var query = _context.CuentaPorPagar.AsNoTracking();

            var cuenta = await query
                .Where(x => x.CuentaPorPagarId == id)
                .Select(x => new
                {
                    x.CuentaPorPagarId,
                    x.Codigo,
                    x.FechaRegistro,
                    x.FechaVencimiento,
                    x.MonedaCodigo,
                    x.TipoCambio,
                    x.ImporteOriginal,
                    x.ImporteMonedaBase,
                    x.SaldoPendiente,
                    x.Estado,
                    x.Bloqueada,
                    x.MotivoBloqueo,
                    Proveedor = new ProveedorCuentaPorPagarDto(
                        x.Proveedor.ProveedorId,
                        x.Proveedor.Ruc,
                        x.Proveedor.RazonSocial
                    ),
                    Comprobante = new ComprobanteCuentaPorPagarDto(
                        x.ComprobanteProveedor.ComprobanteProveedorId,
                        x.ComprobanteProveedor.TipoComprobanteCodigo,
                        x.ComprobanteProveedor.Serie,
                        x.ComprobanteProveedor.Numero,
                        x.ComprobanteProveedor.FechaEmision,
                        x.ComprobanteProveedor.ImporteTotal,
                        x.ComprobanteProveedor.OrdenCompraId,
                        x.ComprobanteProveedor.RecepcionId
                    ),
                    CondicionPago = x.ComprobanteProveedor.OrdenCompra == null
                        ? null
                        : new CondicionPagoCuentaPorPagarDto(
                            x.ComprobanteProveedor.OrdenCompra.CondicionPago.Codigo,
                            x.ComprobanteProveedor.OrdenCompra.CondicionPago.Nombre,
                            x.ComprobanteProveedor.OrdenCompra.CondicionPago.DiasCredito,
                            x.ComprobanteProveedor.OrdenCompra.CondicionPago.CantidadCuotas ?? (short)1
                        )
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (cuenta is null)
            {
                return null;
            }

            var cuotas = await _context.CuotaCuentaPorPagar
                .AsNoTracking()
                .Where(x => x.CuentaPorPagarId == id)
                .OrderBy(x => x.NumeroCuota)
                .Select(x => new CuotaCuentaPorPagarDto(
                    x.CuotaCuentaPorPagarId,
                    x.NumeroCuota,
                    x.FechaVencimiento,
                    x.ImporteCuota,
                    x.SaldoCuota
                ))
                .ToListAsync(cancellationToken);

            var movimientos = await _context.MovimientoCuentaPorPagar
                .AsNoTracking()
                .Where(x => x.CuentaPorPagarId == id)
                .OrderByDescending(x => x.FechaMovimiento)
                .Select(x => new
                {
                    x.MovimientoCuentaPorPagarId,
                    x.FechaMovimiento,
                    x.TipoMovimiento,
                    x.DocumentoReferencia,
                    x.Descripcion,
                    x.Importe,
                    x.SaldoAnterior,
                    x.SaldoPosterior
                })
                .ToListAsync(cancellationToken);

            return new CuentaPorPagarDetalleDto(
                cuenta.CuentaPorPagarId,
                cuenta.Codigo,
                cuenta.FechaRegistro,
                cuenta.FechaVencimiento,
                cuenta.MonedaCodigo,
                cuenta.TipoCambio,
                cuenta.ImporteOriginal,
                cuenta.ImporteMonedaBase,
                cuenta.SaldoPendiente,
                cuenta.Estado.ToString(),
                cuenta.Bloqueada,
                cuenta.MotivoBloqueo,
                cuenta.Proveedor,
                cuenta.Comprobante,
                cuenta.CondicionPago,
                cuotas,
                movimientos.Select(x => new MovimientoCuentaPorPagarDto(
                    x.MovimientoCuentaPorPagarId,
                    x.FechaMovimiento,
                    x.TipoMovimiento.ToString(),
                    x.DocumentoReferencia,
                    x.Descripcion,
                    x.Importe,
                    x.SaldoAnterior,
                    x.SaldoPosterior
                )).ToList()
            );
        }
    }
}

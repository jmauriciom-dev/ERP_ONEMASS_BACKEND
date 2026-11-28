using ERP_ONEMASS_BACKEND.Models.DTOs.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.CuentasPorPagar
{
    public class DAComprobanteProveedor
    {
        private readonly ApplicationDbContext _context;
        private readonly ISucursalScopeService _sucursalScope;

        public DAComprobanteProveedor(ApplicationDbContext context, ISucursalScopeService sucursalScope)
        {
            _context = context;
            _sucursalScope = sucursalScope;
        }

        public async Task<List<ComprobanteProveedorListaDto>>
    ListarAsync(int? sucursalId = null)
        {
            var alcance = await _sucursalScope.ObtenerAlcanceActualAsync();
            var query = _context.ComprobanteProveedor.AsNoTracking();

            if (sucursalId.HasValue)
            {
                await _sucursalScope.ValidarConsultaSucursalAsync(sucursalId.Value);
                query = query.Where(x =>
                    x.SucursalId == sucursalId.Value ||
                    (!x.SucursalId.HasValue &&
                        ((x.Recepcion != null && x.Recepcion.SucursalId == sucursalId.Value) ||
                         (x.Recepcion == null && x.OrdenCompra != null && x.OrdenCompra.SucursalId == sucursalId.Value))));
            }
            else if (!alcance.AlcanceGlobalConsulta)
            {
                var permitidas = alcance.SucursalesConsultaIds;
                query = query.Where(x =>
                    (x.SucursalId.HasValue && permitidas.Contains(x.SucursalId.Value)) ||
                    (!x.SucursalId.HasValue &&
                        ((x.Recepcion != null && x.Recepcion.SucursalId.HasValue && permitidas.Contains(x.Recepcion.SucursalId.Value)) ||
                         (x.Recepcion == null && x.OrdenCompra != null && x.OrdenCompra.SucursalId.HasValue && permitidas.Contains(x.OrdenCompra.SucursalId.Value)))));
            }

            return await query
                .OrderByDescending(
                    x => x.FechaRecepcionDocumento
                )
                .ThenByDescending(
                    x => x.ComprobanteProveedorId
                )
                .Select(x =>
                    new ComprobanteProveedorListaDto(
                        x.ComprobanteProveedorId,
                        x.ProveedorId,
                        x.Proveedor.Ruc,
                        x.Proveedor.RazonSocial,
                        x.TipoComprobanteCodigo,
                        x.TipoComprobante.Nombre,
                        x.Serie,
                        x.Numero,
                        x.FechaEmision,
                        x.FechaRecepcionDocumento,
                        x.MonedaCodigo,
                        x.Subtotal,
                        x.Impuesto,
                        x.ImporteTotal,
                        x.OrdenCompraId,
                        x.RecepcionId,
                        x.Habilitado,
                        x.CanalOrigen,
                        x.EsDocumentoSimulado,
                        x.SucursalId ?? (x.Recepcion != null ? x.Recepcion.SucursalId : (x.OrdenCompra != null ? x.OrdenCompra.SucursalId : null)),
                        x.TipoCambio
                    )
                )
                .ToListAsync();
        }

        public async Task<ComprobanteProveedorListaDto?>
     ObtenerPorIdAsync(long id, bool lanzarSiFueraDeAlcance = false)
        {
            var alcance = await _sucursalScope.ObtenerAlcanceActualAsync();
            var compMeta = await _context.ComprobanteProveedor.AsNoTracking()
                .Where(x => x.ComprobanteProveedorId == id)
                .Select(x => new
                {
                    SucursalId = x.SucursalId ?? (x.Recepcion != null
                        ? x.Recepcion.SucursalId
                        : (x.OrdenCompra != null ? x.OrdenCompra.SucursalId : (int?)null))
                })
                .FirstOrDefaultAsync();

            if (compMeta is null) return null;

            if (!alcance.AlcanceGlobalConsulta)
            {
                var tieneAcceso = compMeta.SucursalId.HasValue && alcance.SucursalesConsultaIds.Contains(compMeta.SucursalId.Value);
                if (!tieneAcceso)
                {
                    if (lanzarSiFueraDeAlcance)
                    {
                        throw new AlcanceSucursalException(
                            TipoErrorAlcanceSucursal.AccesoDenegado,
                            "No tiene permiso para consultar el comprobante de proveedor de esta sucursal.");
                    }

                    return null;
                }
            }

            return await _context.ComprobanteProveedor.AsNoTracking()
                .Where(x =>
                    x.ComprobanteProveedorId == id
                )
                .Select(x =>
                    new ComprobanteProveedorListaDto(
                        x.ComprobanteProveedorId,
                        x.ProveedorId,
                        x.Proveedor.Ruc,
                        x.Proveedor.RazonSocial,
                        x.TipoComprobanteCodigo,
                        x.TipoComprobante.Nombre,
                        x.Serie,
                        x.Numero,
                        x.FechaEmision,
                        x.FechaRecepcionDocumento,
                        x.MonedaCodigo,
                        x.Subtotal,
                        x.Impuesto,
                        x.ImporteTotal,
                        x.OrdenCompraId,
                        x.RecepcionId,
                        x.Habilitado,
                        x.CanalOrigen,
                        x.EsDocumentoSimulado,
                        x.SucursalId ?? (x.Recepcion != null ? x.Recepcion.SucursalId : (x.OrdenCompra != null ? x.OrdenCompra.SucursalId : null)),
                        x.TipoCambio
                    )
                )
                .FirstOrDefaultAsync();
        }

    }
}
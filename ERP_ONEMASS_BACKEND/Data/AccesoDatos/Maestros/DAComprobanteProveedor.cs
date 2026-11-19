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
    ListarAsync()
        {
            var alcance = await _sucursalScope.ObtenerAlcanceActualAsync();
            var query = _context.ComprobanteProveedor.AsNoTracking();
            if (!alcance.AlcanceGlobalConsulta)
                query = query.Where(x => x.Recepcion != null && x.Recepcion.SucursalId.HasValue && alcance.SucursalesConsultaIds.Contains(x.Recepcion.SucursalId.Value));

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
                        x.Habilitado
                    )
                )
                .ToListAsync();
        }

        public async Task<ComprobanteProveedorListaDto?>
     ObtenerPorIdAsync(long id)
        {
            var alcance = await _sucursalScope.ObtenerAlcanceActualAsync();
            var query = _context.ComprobanteProveedor.AsNoTracking();
            if (!alcance.AlcanceGlobalConsulta)
                query = query.Where(x => x.Recepcion != null && x.Recepcion.SucursalId.HasValue && alcance.SucursalesConsultaIds.Contains(x.Recepcion.SucursalId.Value));

            return await query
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
                        x.Habilitado
                    )
                )
                .FirstOrDefaultAsync();
        }

    }
}
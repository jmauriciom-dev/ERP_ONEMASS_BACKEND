using ERP_ONEMASS_BACKEND.Models.DTOs.CuentasPorPagar;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.CuentasPorPagar
{
    public class DAComprobanteProveedor
    {
        private readonly ApplicationDbContext _context;

        public DAComprobanteProveedor(
            ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<ComprobanteProveedorListaDto>>
    ListarAsync()
        {
            return await _context.ComprobanteProveedor
                .AsNoTracking()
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
            return await _context.ComprobanteProveedor
                .AsNoTracking()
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
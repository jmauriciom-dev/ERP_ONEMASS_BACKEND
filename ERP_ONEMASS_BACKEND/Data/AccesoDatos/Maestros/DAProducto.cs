using Microsoft.EntityFrameworkCore;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros
{
    public class DAProducto
    {
        private readonly ApplicationDbContext _context;

        public DAProducto(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<Producto>> ListarAsync(bool soloActivos = false)
        {
            var query = _context.Set<Producto>()
                .Include(p => p.CategoriaProducto)
                .Include(p => p.UnidadMedida)
                .AsNoTracking()
                .AsQueryable();

            if (soloActivos)
            {
                query = query.Where(p => p.Activo);
            }

            return await query
                .OrderBy(p => p.SKU)
                .ToListAsync();
        }

        public async Task<Producto?> ObtenerPorIdAsync(int id)
        {
            return await _context.Set<Producto>()
                .Include(p => p.CategoriaProducto)
                .Include(p => p.UnidadMedida)
                .Include(p => p.Lotes)
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id);
        }

        public async Task<Producto?> ObtenerPorSkuAsync(string sku)
        {
            if (string.IsNullOrWhiteSpace(sku)) return null;
            string skuNormalizado = sku.Trim().ToUpper();

            return await _context.Set<Producto>()
                .Include(p => p.CategoriaProducto)
                .Include(p => p.UnidadMedida)
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.SKU.ToUpper() == skuNormalizado);
        }

        public async Task<Producto> CrearAsync(Producto nuevo)
        {
            nuevo.SKU = nuevo.SKU.Trim().ToUpper();
            nuevo.Nombre = nuevo.Nombre.Trim();
            nuevo.CodigoBarras = nuevo.CodigoBarras?.Trim() ?? string.Empty;
            nuevo.Descripcion = nuevo.Descripcion?.Trim() ?? string.Empty;
            nuevo.CategoriaProducto = null;
            nuevo.UnidadMedida = null;

            _context.Set<Producto>().Add(nuevo);
            await _context.SaveChangesAsync();
            return nuevo;
        }

        public async Task<Producto?> EditarAsync(int id, Producto datos)
        {
            var existente = await _context.Set<Producto>().FirstOrDefaultAsync(p => p.Id == id);
            if (existente == null) return null;

            existente.SKU = string.IsNullOrWhiteSpace(datos.SKU) ? existente.SKU : datos.SKU.Trim().ToUpper();
            existente.CodigoBarras = datos.CodigoBarras?.Trim() ?? existente.CodigoBarras;
            existente.Nombre = string.IsNullOrWhiteSpace(datos.Nombre) ? existente.Nombre : datos.Nombre.Trim();
            existente.Descripcion = datos.Descripcion?.Trim() ?? existente.Descripcion;
            existente.CategoriaProductoId = datos.CategoriaProductoId > 0 ? datos.CategoriaProductoId : existente.CategoriaProductoId;
            existente.UnidadMedidaId = datos.UnidadMedidaId > 0 ? datos.UnidadMedidaId : existente.UnidadMedidaId;
            existente.PesoKg = datos.PesoKg;
            existente.VolumenM3 = datos.VolumenM3;
            existente.PrecioVentaBase = datos.PrecioVentaBase;
            existente.StockMinimo = datos.StockMinimo;
            existente.StockMaximo = datos.StockMaximo;
            existente.PuntoReorden = datos.PuntoReorden;
            existente.Activo = datos.Activo;

            await _context.SaveChangesAsync();
            return existente;
        }

        public async Task<bool> EliminarAsync(int id)
        {
            var existente = await _context.Set<Producto>().FirstOrDefaultAsync(p => p.Id == id);
            if (existente == null) return false;

            // Baja lógica para no romper llaves foráneas en Kardex, Lotes u Órdenes de Compra
            existente.Activo = false;
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
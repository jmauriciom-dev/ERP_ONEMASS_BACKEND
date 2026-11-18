using Microsoft.EntityFrameworkCore;
using ERP_ONEMASS_BACKEND.Models.DTOs.Maestros;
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

        // Proyección blindada contra NULLs o registros sin relación en Azure SQL
        private IQueryable<ProductoDto> Proyectar(IQueryable<Producto> q)
            => q.Select(p => new ProductoDto(
                p.Id,
                p.SKU ?? string.Empty,
                p.CodigoBarras ?? string.Empty,
                p.Nombre ?? string.Empty,
                p.TipoCatalogo,
                p.Descripcion ?? string.Empty,
                p.CategoriaProductoId,
                p.CategoriaProducto != null
                    ? new CategoriaProductoResumenDto(
                        p.CategoriaProducto.Id,
                        p.CategoriaProducto.Codigo ?? string.Empty,
                        p.CategoriaProducto.Nombre ?? string.Empty,
                        p.CategoriaProducto.CondicionAlmacenamientoDefault ?? "SECO",
                        p.CategoriaProducto.EsPerecedero)
                    : null,
                p.UnidadMedidaId,
                p.UnidadMedida != null
                    ? new UnidadMedidaResumenDto(
                        p.UnidadMedida.Id,
                        p.UnidadMedida.CodigoSunat ?? "NIU",
                        p.UnidadMedida.Abreviatura ?? "UND",
                        p.UnidadMedida.Nombre ?? "UNIDAD",
                        p.UnidadMedida.PermiteDecimales)
                    : null,
                p.PesoKg,
                p.VolumenM3,
                p.PrecioVentaBase,
                p.StockMinimo,
                p.StockMaximo,
                p.PuntoReorden,
                p.Activo,
                null));

        public async Task<List<ProductoDto>> ListarAsync(bool soloActivos = false)
        {
            var q = _context.Producto.AsNoTracking().AsQueryable();
            if (soloActivos) q = q.Where(p => p.Activo);

            return await Proyectar(q.OrderBy(p => p.SKU)).ToListAsync();
        }

        public async Task<ProductoDto?> ObtenerPorIdAsync(int id)
        {
            var dto = await Proyectar(_context.Producto.AsNoTracking().Where(p => p.Id == id))
                .FirstOrDefaultAsync();
            if (dto is null) return null;

            var lotes = await _context.Lote.AsNoTracking()
                .Where(l => l.ProductoId == id)
                .OrderBy(l => l.FechaVencimiento)
                .Select(l => new LoteResumenDto(
                    l.Id,
                    l.CodigoLote ?? string.Empty,
                    l.FechaVencimiento,
                    l.EstadoCalidad ?? "CONFORME",
                    l.Bloqueado))
                .ToListAsync();

            return dto with { Lotes = lotes };
        }

        public async Task<ProductoDto?> ObtenerPorSkuAsync(string sku)
        {
            if (string.IsNullOrWhiteSpace(sku)) return null;
            var skuNormalizado = sku.Trim().ToUpper();

            return await Proyectar(_context.Producto.AsNoTracking().Where(p => p.SKU.ToUpper() == skuNormalizado))
                .FirstOrDefaultAsync();
        }

        public async Task<ProductoDto> CrearAsync(ProductoGuardarDto dto)
        {
            var tipoCatalogo = (dto.TipoCatalogo ?? "MATERIAL").Trim().ToUpperInvariant();
            await ValidarAsync(dto, null, tipoCatalogo);

            var nuevo = new Producto
            {
                SKU = dto.SKU.Trim().ToUpper(),
                CodigoBarras = dto.CodigoBarras?.Trim() ?? string.Empty,
                Nombre = dto.Nombre.Trim(),
                TipoCatalogo = tipoCatalogo,
                Descripcion = dto.Descripcion?.Trim() ?? string.Empty,
                CategoriaProductoId = dto.CategoriaProductoId,
                UnidadMedidaId = dto.UnidadMedidaId,
                PesoKg = dto.PesoKg,
                VolumenM3 = dto.VolumenM3,
                PrecioVentaBase = dto.PrecioVentaBase,
                StockMinimo = dto.StockMinimo,
                StockMaximo = dto.StockMaximo,
                PuntoReorden = dto.PuntoReorden,
                Activo = dto.Activo
            };

            _context.Producto.Add(nuevo);
            await _context.SaveChangesAsync();
            return (await ObtenerPorIdAsync(nuevo.Id))!;
        }

        public async Task<ProductoDto?> EditarAsync(int id, ProductoGuardarDto dto)
        {
            var existente = await _context.Producto.FirstOrDefaultAsync(p => p.Id == id);
            if (existente is null) return null;

            var tipoCatalogo = (dto.TipoCatalogo ?? existente.TipoCatalogo).Trim().ToUpperInvariant();
            await ValidarAsync(dto, id, tipoCatalogo);

            if (existente.Activo && !dto.Activo && await _context.StockUbicacion.AsNoTracking()
                .AnyAsync(s => s.ProductoId == id && s.CantidadFisica > 0))
                throw new InvalidOperationException("No se puede dar de baja un producto que todavía tiene stock en almacén.");

            existente.SKU = dto.SKU.Trim().ToUpper();
            existente.CodigoBarras = dto.CodigoBarras?.Trim() ?? string.Empty;
            existente.Nombre = dto.Nombre.Trim();
            existente.TipoCatalogo = tipoCatalogo;
            existente.Descripcion = dto.Descripcion?.Trim() ?? string.Empty;
            existente.CategoriaProductoId = dto.CategoriaProductoId;
            existente.UnidadMedidaId = dto.UnidadMedidaId;
            existente.PesoKg = dto.PesoKg;
            existente.VolumenM3 = dto.VolumenM3;
            existente.PrecioVentaBase = dto.PrecioVentaBase;
            existente.StockMinimo = dto.StockMinimo;
            existente.StockMaximo = dto.StockMaximo;
            existente.PuntoReorden = dto.PuntoReorden;
            existente.Activo = dto.Activo;
            existente.FechaModificacion = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return await ObtenerPorIdAsync(id);
        }

        public async Task<bool> EliminarAsync(int id)
        {
            var existente = await _context.Producto.FirstOrDefaultAsync(p => p.Id == id);
            if (existente is null) return false;

            var hayStock = await _context.StockUbicacion.AsNoTracking()
                .AnyAsync(s => s.ProductoId == id && s.CantidadFisica > 0);
            if (hayStock)
                throw new InvalidOperationException("No se puede dar de baja un producto que todavía tiene stock en almacén.");

            existente.Activo = false;
            existente.FechaModificacion = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            return true;
        }

        private async Task ValidarAsync(ProductoGuardarDto dto, int? idActual, string tipoCatalogo)
        {
            if (tipoCatalogo is not ("MATERIAL" or "ACTIVO"))
                throw new InvalidOperationException("El tipo de catálogo debe ser MATERIAL o ACTIVO.");

            var sku = dto.SKU.Trim().ToUpper();
            if (await _context.Producto.AnyAsync(p => p.SKU.ToUpper() == sku && p.Id != idActual))
                throw new InvalidOperationException($"Ya existe un producto registrado con el SKU {sku}.");

            if (!await _context.CategoriaProducto.AnyAsync(c => c.Id == dto.CategoriaProductoId))
                throw new InvalidOperationException("La categoría seleccionada no existe.");
            if (!await _context.UnidadMedida.AnyAsync(u => u.Id == dto.UnidadMedidaId))
                throw new InvalidOperationException("La unidad de medida seleccionada no existe.");

            if (dto.StockMaximo > 0 && dto.StockMaximo < dto.StockMinimo)
                throw new InvalidOperationException("El stock máximo no puede ser menor que el stock mínimo.");
        }
    }
}

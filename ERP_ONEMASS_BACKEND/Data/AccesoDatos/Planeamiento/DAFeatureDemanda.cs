using ERP_ONEMASS_BACKEND.Models.DTOs.Planeamiento;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Planeamiento
{
    // PE.01.01.02 - Solo lectura. Esta tabla la llena el pipeline de ML (Python).
    public class DAFeatureDemanda
    {
        private const int TamanoMaximo = 200;
        private const int TamanoPorDefecto = 50;

        private readonly ApplicationDbContext _context;

        public DAFeatureDemanda(ApplicationDbContext context)
        {
            _context = context;
        }

        // Devuelve null si el dataset no existe (el controller responde 404).
        public async Task<FeatureDemandaResumenDto?> ObtenerResumenAsync(int datasetId)
        {
            if (!await ExisteDatasetAsync(datasetId))
            {
                return null;
            }

            var consulta = _context.FeatureDemanda
                .AsNoTracking()
                .Where(f => f.DatasetLogisticoId == datasetId);

            var total = await consulta.CountAsync();

            if (total == 0)
            {
                return new FeatureDemandaResumenDto(0, 0, 0, null, null, 0, 0, 0);
            }

            var productos = await consulta.Select(f => f.ProductoId).Distinct().CountAsync();
            var almacenes = await consulta.Select(f => f.AlmacenId).Distinct().CountAsync();
            var fechaMinId = await consulta.MinAsync(f => f.FechaId);
            var fechaMaxId = await consulta.MaxAsync(f => f.FechaId);
            var sinRezago28 = await consulta.CountAsync(f => f.Rezago28 == null);
            var enPromocion = await consulta.CountAsync(f => f.EnPromocion);
            var feriados = await consulta.CountAsync(f => f.EsFeriado);

            var fechaDesde = await _context.DimFecha
                .AsNoTracking()
                .Where(d => d.Id == fechaMinId)
                .Select(d => (DateTime?)d.Fecha)
                .FirstOrDefaultAsync();

            var fechaHasta = await _context.DimFecha
                .AsNoTracking()
                .Where(d => d.Id == fechaMaxId)
                .Select(d => (DateTime?)d.Fecha)
                .FirstOrDefaultAsync();

            return new FeatureDemandaResumenDto(
                total,
                productos,
                almacenes,
                fechaDesde,
                fechaHasta,
                sinRezago28,
                enPromocion,
                feriados);
        }

        // Devuelve null si el dataset no existe (el controller responde 404).
        public async Task<PaginaResultadoDto<FeatureDemandaDto>?> ListarAsync(
            int datasetId,
            int pagina,
            int tamano)
        {
            if (!await ExisteDatasetAsync(datasetId))
            {
                return null;
            }

            (pagina, tamano) = Normalizar(pagina, tamano);

            var consulta = _context.FeatureDemanda
                .AsNoTracking()
                .Where(f => f.DatasetLogisticoId == datasetId);

            var total = await consulta.CountAsync();

            var items = await consulta
                .OrderByDescending(f => f.FechaId)
                .ThenBy(f => f.AlmacenId)
                .ThenBy(f => f.ProductoId)
                .Skip((pagina - 1) * tamano)
                .Take(tamano)
                .Select(f => new FeatureDemandaDto(
                    f.Id,
                    f.Fecha!.Fecha,
                    f.Almacen!.Nombre,
                    f.Producto!.SKU,
                    f.Producto.Nombre,
                    f.UnidadesVendidas,
                    f.Rezago1,
                    f.Rezago7,
                    f.Rezago14,
                    f.Rezago28,
                    f.MediaMovil7,
                    f.MediaMovil28,
                    f.DiaSemana,
                    f.Mes,
                    f.EsFeriado,
                    f.EsFinDeSemana,
                    f.EsQuincena,
                    f.EnPromocion,
                    f.DescuentoPct,
                    f.PrecioUnitario,
                    f.StockInicial))
                .ToListAsync();

            return new PaginaResultadoDto<FeatureDemandaDto>(items, total, pagina, tamano);
        }

        private Task<bool> ExisteDatasetAsync(int datasetId)
        {
            return _context.DatasetLogistico
                .AsNoTracking()
                .AnyAsync(d => d.Id == datasetId);
        }

        private static (int Pagina, int Tamano) Normalizar(int pagina, int tamano)
        {
            if (pagina < 1)
            {
                pagina = 1;
            }

            if (tamano < 1)
            {
                tamano = TamanoPorDefecto;
            }

            if (tamano > TamanoMaximo)
            {
                tamano = TamanoMaximo;
            }

            return (pagina, tamano);
        }
    }
}

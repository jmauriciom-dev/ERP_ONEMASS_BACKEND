using ERP_ONEMASS_BACKEND.Models.DTOs.Planeamiento;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Planeamiento
{
    // Solo lectura: ventas diarias, stock diario y calendario analítico.
    // Estas tablas las carga en bloque el pipeline de datos, no los usuarios.
    public class DADatosConsolidados
    {
        private const int TamanoMaximo = 200;
        private const int TamanoPorDefecto = 50;

        private readonly ApplicationDbContext _context;

        public DADatosConsolidados(ApplicationDbContext context)
        {
            _context = context;
        }

        // Devuelve null si el dataset no existe (el controller responde 404).
        public async Task<PaginaResultadoDto<FactVentaDiariaDto>?> ListarVentasAsync(
            int datasetId,
            int pagina,
            int tamano)
        {
            if (!await ExisteDatasetAsync(datasetId))
            {
                return null;
            }

            (pagina, tamano) = Normalizar(pagina, tamano);

            var consulta = _context.FactVentaDiaria
                .AsNoTracking()
                .Where(f => f.DatasetLogisticoId == datasetId);

            var total = await consulta.CountAsync();

            var items = await consulta
                .OrderByDescending(f => f.FechaId)
                .ThenBy(f => f.AlmacenId)
                .ThenBy(f => f.ProductoId)
                .Skip((pagina - 1) * tamano)
                .Take(tamano)
                .Select(f => new FactVentaDiariaDto(
                    f.Id,
                    f.Fecha!.Fecha,
                    f.Almacen!.Nombre,
                    f.Producto!.SKU,
                    f.Producto.Nombre,
                    f.UnidadesVendidas,
                    f.VentaNeta,
                    f.DescuentoPromedioPct,
                    f.TienePromocion))
                .ToListAsync();

            return new PaginaResultadoDto<FactVentaDiariaDto>(items, total, pagina, tamano);
        }

        // Devuelve null si el dataset no existe (el controller responde 404).
        public async Task<PaginaResultadoDto<FactStockDiarioDto>?> ListarStockAsync(
            int datasetId,
            int pagina,
            int tamano)
        {
            if (!await ExisteDatasetAsync(datasetId))
            {
                return null;
            }

            (pagina, tamano) = Normalizar(pagina, tamano);

            var consulta = _context.FactStockDiario
                .AsNoTracking()
                .Where(f => f.DatasetLogisticoId == datasetId);

            var total = await consulta.CountAsync();

            var items = await consulta
                .OrderByDescending(f => f.FechaId)
                .ThenBy(f => f.AlmacenId)
                .ThenBy(f => f.ProductoId)
                .Skip((pagina - 1) * tamano)
                .Take(tamano)
                .Select(f => new FactStockDiarioDto(
                    f.Id,
                    f.Fecha!.Fecha,
                    f.Almacen!.Nombre,
                    f.Producto!.SKU,
                    f.Producto.Nombre,
                    f.StockCierre,
                    f.UnidadesEntrada,
                    f.UnidadesSalida,
                    f.HuboQuiebre))
                .ToListAsync();

            return new PaginaResultadoDto<FactStockDiarioDto>(items, total, pagina, tamano);
        }

        public async Task<List<DimFechaDto>> ListarCalendarioAsync(int anio)
        {
            var anioCorto = (short)anio;

            return await _context.DimFecha
                .AsNoTracking()
                .Where(f => f.Anio == anioCorto)
                .OrderBy(f => f.Fecha)
                .Select(f => new DimFechaDto(
                    f.Id,
                    f.Fecha,
                    f.Anio,
                    f.Trimestre,
                    f.Mes,
                    f.NombreMes,
                    f.SemanaIso,
                    f.DiaSemana,
                    f.EsFinDeSemana,
                    f.EsFeriado,
                    f.NombreFeriado,
                    f.EsQuincena))
                .ToListAsync();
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

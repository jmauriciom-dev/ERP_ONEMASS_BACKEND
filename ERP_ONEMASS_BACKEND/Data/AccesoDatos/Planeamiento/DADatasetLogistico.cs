using ERP_ONEMASS_BACKEND.Models.DTOs.Planeamiento;
using ERP_ONEMASS_BACKEND.Models.Entidades.Planeamiento;
using ERP_ONEMASS_BACKEND.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Planeamiento
{
    public class DADatasetLogistico
    {
        private readonly ApplicationDbContext _context;

        public DADatasetLogistico(ApplicationDbContext context)
        {
            _context = context;
        }

        // ---------------------------------------------------------------
        // CONSULTAS
        // ---------------------------------------------------------------

        public async Task<List<DatasetLogisticoListaDto>> ListarAsync(int? cicloId)
        {
            IQueryable<DatasetLogistico> consulta = _context.DatasetLogistico.AsNoTracking();

            if (cicloId.HasValue)
            {
                consulta = consulta.Where(d => d.CicloPlaneamientoId == cicloId.Value);
            }

            var datos = await ConsultaBase(
                    consulta
                        .OrderByDescending(d => d.FechaCreacion)
                        .ThenByDescending(d => d.Id))
                .ToListAsync();

            return datos.Select(Mapear).ToList();
        }

        public async Task<DatasetLogisticoListaDto?> ObtenerPorIdAsync(int id)
        {
            var dato = await ConsultaBase(
                    _context.DatasetLogistico
                        .AsNoTracking()
                        .Where(d => d.Id == id))
                .FirstOrDefaultAsync();

            return dato is null ? null : Mapear(dato);
        }

        public async Task<List<CategoriaAlcanceDto>> ListarCategoriasAsync()
        {
            return await _context.CategoriaProducto
                .AsNoTracking()
                .Where(c => c.Activo)
                .OrderBy(c => c.Nombre)
                .Select(c => new CategoriaAlcanceDto(c.Id, c.Codigo, c.Nombre))
                .ToListAsync();
        }

        // ---------------------------------------------------------------
        // REGISTRAR
        // Crea un dataset en estado Borrador. La versión se calcula sola:
        // primer dataset del ciclo = 1, y cada nuevo dataset suma 1.
        // Lanza InvalidOperationException si hay un error de validación (400).
        // ---------------------------------------------------------------

        public async Task<DatasetLogisticoListaDto> RegistrarAsync(DatasetLogisticoGuardarDto dto)
        {
            ValidarVentana(dto);
            await ValidarCicloAsync(dto.CicloPlaneamientoId);
            await ValidarCategoriaAsync(dto.AlcanceCategoriaProductoId);

            var ultimaVersion = await _context.DatasetLogistico
                .AsNoTracking()
                .Where(d => d.CicloPlaneamientoId == dto.CicloPlaneamientoId)
                .MaxAsync(d => (int?)d.Version) ?? 0;

            var dataset = new DatasetLogistico
            {
                CicloPlaneamientoId = dto.CicloPlaneamientoId,
                Version = ultimaVersion + 1,
                VentanaDesde = dto.VentanaDesde.Date,
                VentanaHasta = dto.VentanaHasta.Date,
                AlcanceCategoriaProductoId = dto.AlcanceCategoriaProductoId,
                CoberturaPct = 0,
                FilasConsolidadas = 0,
                Estado = EstadoDatasetLogistico.Borrador,
                Habilitado = true,
                FechaCreacion = DateTime.UtcNow
                // CreadoPorUsuarioId: se llenará cuando exista el login (JWT).
            };

            _context.DatasetLogistico.Add(dataset);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // Dos usuarios crearon la misma versión a la vez (índice único ciclo + versión).
                throw new InvalidOperationException(
                    "No se pudo crear el dataset porque otro usuario lo registró al mismo tiempo. Intente nuevamente.");
            }

            return (await ObtenerPorIdAsync(dataset.Id))!;
        }

        // ---------------------------------------------------------------
        // ACTUALIZAR
        // Solo se puede modificar mientras el dataset esté en Borrador.
        // El ciclo no se puede cambiar. Devuelve null si no existe (404).
        // ---------------------------------------------------------------

        public async Task<DatasetLogisticoListaDto?> ActualizarAsync(int id, DatasetLogisticoGuardarDto dto)
        {
            var dataset = await _context.DatasetLogistico.FindAsync(id);

            if (dataset is null)
            {
                return null;
            }

            if (dataset.Estado != EstadoDatasetLogistico.Borrador)
            {
                throw new InvalidOperationException(
                    "Solo se puede modificar un dataset en estado Borrador.");
            }

            ValidarVentana(dto);
            await ValidarCategoriaAsync(dto.AlcanceCategoriaProductoId);

            dataset.VentanaDesde = dto.VentanaDesde.Date;
            dataset.VentanaHasta = dto.VentanaHasta.Date;
            dataset.AlcanceCategoriaProductoId = dto.AlcanceCategoriaProductoId;
            dataset.FechaModificacion = DateTime.UtcNow;
            // ModificadoPorUsuarioId: se llenará cuando exista el login (JWT).

            await _context.SaveChangesAsync();

            return await ObtenerPorIdAsync(id);
        }

        // ---------------------------------------------------------------
        // AUXILIARES PRIVADOS
        // ---------------------------------------------------------------

        // El nombre del estado (enum) se arma en memoria para no depender de
        // cómo EF traduce Enum.ToString() a SQL.
        private static IQueryable<DatasetFila> ConsultaBase(IQueryable<DatasetLogistico> consulta)
        {
            return consulta.Select(d => new DatasetFila
            {
                Id = d.Id,
                CicloPlaneamientoId = d.CicloPlaneamientoId,
                CicloCodigo = d.CicloPlaneamiento != null ? d.CicloPlaneamiento.Codigo : string.Empty,
                Version = d.Version,
                VentanaDesde = d.VentanaDesde,
                VentanaHasta = d.VentanaHasta,
                AlcanceCategoriaProductoId = d.AlcanceCategoriaProductoId,
                AlcanceCategoria = d.AlcanceCategoriaProducto != null
                    ? d.AlcanceCategoriaProducto.Nombre
                    : null,
                CoberturaPct = d.CoberturaPct,
                FilasConsolidadas = d.FilasConsolidadas,
                Estado = d.Estado,
                FechaPublicacion = d.FechaPublicacion,
                Habilitado = d.Habilitado
            });
        }

        private static DatasetLogisticoListaDto Mapear(DatasetFila f)
        {
            return new DatasetLogisticoListaDto(
                f.Id,
                f.CicloPlaneamientoId,
                f.CicloCodigo,
                f.Version,
                f.VentanaDesde,
                f.VentanaHasta,
                f.AlcanceCategoriaProductoId,
                f.AlcanceCategoria ?? "Todos los productos",
                f.CoberturaPct,
                f.FilasConsolidadas,
                (short)f.Estado,
                f.Estado.ToString(),
                f.FechaPublicacion,
                f.Habilitado);
        }

        // Misma regla que el CHECK de la base de datos (CK_DatasetLogistico_Ventana).
        private static void ValidarVentana(DatasetLogisticoGuardarDto dto)
        {
            if (dto.VentanaDesde.Date >= dto.VentanaHasta.Date)
            {
                throw new InvalidOperationException(
                    "La fecha desde de la ventana histórica debe ser anterior a la fecha hasta.");
            }
        }

        private async Task ValidarCicloAsync(int cicloId)
        {
            var existe = await _context.CicloPlaneamiento
                .AsNoTracking()
                .AnyAsync(c => c.Id == cicloId && c.Habilitado);

            if (!existe)
            {
                throw new InvalidOperationException(
                    "El ciclo de planeamiento no existe o está inhabilitado.");
            }
        }

        private async Task ValidarCategoriaAsync(int? categoriaId)
        {
            if (!categoriaId.HasValue)
            {
                return;
            }

            var existe = await _context.CategoriaProducto
                .AsNoTracking()
                .AnyAsync(c => c.Id == categoriaId.Value && c.Activo);

            if (!existe)
            {
                throw new InvalidOperationException(
                    "La categoría de producto seleccionada no existe o está inactiva.");
            }
        }

        private sealed class DatasetFila
        {
            public int Id { get; set; }
            public int CicloPlaneamientoId { get; set; }
            public string CicloCodigo { get; set; } = string.Empty;
            public int Version { get; set; }
            public DateTime VentanaDesde { get; set; }
            public DateTime VentanaHasta { get; set; }
            public int? AlcanceCategoriaProductoId { get; set; }
            public string? AlcanceCategoria { get; set; }
            public decimal CoberturaPct { get; set; }
            public long FilasConsolidadas { get; set; }
            public EstadoDatasetLogistico Estado { get; set; }
            public DateTime? FechaPublicacion { get; set; }
            public bool Habilitado { get; set; }
        }
    }
}

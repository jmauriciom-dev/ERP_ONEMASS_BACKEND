using ERP_ONEMASS_BACKEND.Models.DTOs.Planeamiento;
using ERP_ONEMASS_BACKEND.Models.Entidades.Planeamiento;
using ERP_ONEMASS_BACKEND.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Planeamiento
{
    public class DACicloPlaneamiento
    {
        private readonly ApplicationDbContext _context;

        public DACicloPlaneamiento(ApplicationDbContext context)
        {
            _context = context;
        }

        // ---------------------------------------------------------------
        // CONSULTAS
        // ---------------------------------------------------------------

        public async Task<List<CicloPlaneamientoListaDto>> ListarAsync()
        {
            var datos = await ConsultaBase(
                    _context.CicloPlaneamiento
                        .AsNoTracking()
                        .OrderByDescending(c => c.FechaInicio)
                        .ThenBy(c => c.Codigo))
                .ToListAsync();

            return datos.Select(Mapear).ToList();
        }

        public async Task<CicloPlaneamientoListaDto?> ObtenerPorIdAsync(int id)
        {
            var dato = await ConsultaBase(
                    _context.CicloPlaneamiento
                        .AsNoTracking()
                        .Where(c => c.Id == id))
                .FirstOrDefaultAsync();

            return dato is null ? null : Mapear(dato);
        }

        // ---------------------------------------------------------------
        // REGISTRAR
        // Devuelve null si ya existe un ciclo con ese código (el controller responde 409).
        // Lanza InvalidOperationException para errores de validación (el controller responde 400).
        // ---------------------------------------------------------------

        public async Task<CicloPlaneamientoListaDto?> RegistrarAsync(CicloPlaneamientoGuardarDto dto)
        {
            var codigo = NormalizarCodigo(dto.Codigo);
            ValidarDatos(dto, codigo);
            await ValidarResponsableAsync(dto.ResponsableUsuarioId);

            var codigoDuplicado = await _context.CicloPlaneamiento
                .AsNoTracking()
                .AnyAsync(c => c.Codigo == codigo);

            if (codigoDuplicado)
            {
                return null;
            }

            var ciclo = new CicloPlaneamiento
            {
                Codigo = codigo,
                Descripcion = dto.Descripcion?.Trim() ?? string.Empty,
                FechaInicio = dto.FechaInicio.Date,
                FechaFin = dto.FechaFin?.Date,
                Estado = EstadoCicloPlaneamiento.Iniciado,
                ResponsableUsuarioId = dto.ResponsableUsuarioId,
                Habilitado = true,
                FechaCreacion = DateTime.UtcNow
                // CreadoPorUsuarioId: se llenará cuando exista el login (JWT).
            };

            _context.CicloPlaneamiento.Add(ciclo);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // Otro usuario pudo crear el mismo código justo antes (índice único).
                var existeDespuesDelError = await _context.CicloPlaneamiento
                    .AsNoTracking()
                    .AnyAsync(c => c.Codigo == codigo);

                if (existeDespuesDelError)
                {
                    return null;
                }

                throw;
            }

            return await ObtenerPorIdAsync(ciclo.Id);
        }

        // ---------------------------------------------------------------
        // ACTUALIZAR
        // Devuelve null si el ciclo no existe (el controller responde 404).
        // ---------------------------------------------------------------

        public async Task<CicloPlaneamientoListaDto?> ActualizarAsync(
            int id,
            CicloPlaneamientoGuardarDto dto)
        {
            var ciclo = await _context.CicloPlaneamiento.FindAsync(id);

            if (ciclo is null)
            {
                return null;
            }

            var codigo = NormalizarCodigo(dto.Codigo);
            ValidarDatos(dto, codigo);
            await ValidarResponsableAsync(dto.ResponsableUsuarioId);

            var codigoEnOtroCiclo = await _context.CicloPlaneamiento
                .AsNoTracking()
                .AnyAsync(c => c.Codigo == codigo && c.Id != id);

            if (codigoEnOtroCiclo)
            {
                throw new InvalidOperationException(
                    "Ya existe otro ciclo con ese código.");
            }

            ciclo.Codigo = codigo;
            ciclo.Descripcion = dto.Descripcion?.Trim() ?? string.Empty;
            ciclo.FechaInicio = dto.FechaInicio.Date;
            ciclo.FechaFin = dto.FechaFin?.Date;
            ciclo.ResponsableUsuarioId = dto.ResponsableUsuarioId;
            ciclo.FechaModificacion = DateTime.UtcNow;
            // ModificadoPorUsuarioId: se llenará cuando exista el login (JWT).

            await _context.SaveChangesAsync();

            return await ObtenerPorIdAsync(id);
        }

        // ---------------------------------------------------------------
        // AUXILIARES PRIVADOS
        // ---------------------------------------------------------------

        // Proyección a un objeto intermedio. El nombre del estado (enum) se arma en memoria
        // para no depender de cómo EF traduce Enum.ToString() a SQL.
        private static IQueryable<CicloFila> ConsultaBase(IQueryable<CicloPlaneamiento> consulta)
        {
            return consulta.Select(c => new CicloFila
            {
                Id = c.Id,
                Codigo = c.Codigo,
                Descripcion = c.Descripcion,
                FechaInicio = c.FechaInicio,
                FechaFin = c.FechaFin,
                Estado = c.Estado,
                ResponsableUsuarioId = c.ResponsableUsuarioId,
                ResponsableNombre = c.ResponsableUsuario != null
                    ? c.ResponsableUsuario.Nombre + " " + c.ResponsableUsuario.Apellidos
                    : string.Empty,
                Habilitado = c.Habilitado
            });
        }

        private static CicloPlaneamientoListaDto Mapear(CicloFila f)
        {
            return new CicloPlaneamientoListaDto(
                f.Id,
                f.Codigo,
                f.Descripcion,
                f.FechaInicio,
                f.FechaFin,
                (short)f.Estado,
                f.Estado.ToString(),
                f.ResponsableUsuarioId,
                f.ResponsableNombre,
                f.Habilitado);
        }

        private static string NormalizarCodigo(string codigo)
        {
            return codigo.Trim().ToUpperInvariant();
        }

        private static void ValidarDatos(CicloPlaneamientoGuardarDto dto, string codigo)
        {
            if (string.IsNullOrWhiteSpace(codigo))
            {
                throw new InvalidOperationException("El código del ciclo es obligatorio.");
            }

            // Misma regla que el CHECK de la base de datos (CK_CicloPlaneamiento_Fechas).
            if (dto.FechaFin.HasValue && dto.FechaFin.Value.Date < dto.FechaInicio.Date)
            {
                throw new InvalidOperationException(
                    "La fecha de fin no puede ser anterior a la fecha de inicio.");
            }
        }

        private async Task ValidarResponsableAsync(int usuarioId)
        {
            var existe = await _context.Usuario
                .AsNoTracking()
                .AnyAsync(u => u.UsuarioId == usuarioId && u.Habilitado);

            if (!existe)
            {
                throw new InvalidOperationException(
                    "El usuario responsable no existe o está inhabilitado.");
            }
        }

        private sealed class CicloFila
        {
            public int Id { get; set; }
            public string Codigo { get; set; } = string.Empty;
            public string Descripcion { get; set; } = string.Empty;
            public DateTime FechaInicio { get; set; }
            public DateTime? FechaFin { get; set; }
            public EstadoCicloPlaneamiento Estado { get; set; }
            public int ResponsableUsuarioId { get; set; }
            public string ResponsableNombre { get; set; } = string.Empty;
            public bool Habilitado { get; set; }
        }
    }
}

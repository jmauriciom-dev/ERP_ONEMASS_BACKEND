using ERP_ONEMASS_BACKEND.Models.DTOs.Planeamiento;
using ERP_ONEMASS_BACKEND.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Planeamiento
{
    // PE.01.02.02 - Validación y selección del modelo óptimo.
    // Flujo: el modelo se entrena (PE.01.02.01), se valida por categoría, se SELECCIONA
    // como óptimo y la Jefatura lo APRUEBA o lo RECHAZA. Quien selecciona no puede
    // aprobar (regla de la tabla: CK_ModeloDemanda_Aprobacion).
    //
    // Los métodos de acción devuelven false si el modelo no existe (el controller
    // responde 404) y lanzan InvalidOperationException si una regla no se cumple (400).
    public class DAValidacionModelo
    {
        private readonly ApplicationDbContext _context;

        public DAValidacionModelo(ApplicationDbContext context)
        {
            _context = context;
        }

        // ---------------------------------------------------------------
        // CONSULTAS
        // ---------------------------------------------------------------

        // Devuelve null si el modelo no existe.
        public async Task<List<ValidacionModeloDto>?> ListarValidacionesAsync(int modeloId)
        {
            var existe = await _context.ModeloDemanda
                .AsNoTracking()
                .AnyAsync(m => m.Id == modeloId);

            if (!existe)
            {
                return null;
            }

            return await _context.ValidacionModelo
                .AsNoTracking()
                .Where(v => v.ModeloDemandaId == modeloId)
                .OrderBy(v => v.CategoriaProducto!.Nombre)
                .ThenBy(v => v.PeriodoDesde)
                .Select(v => new ValidacionModeloDto(
                    v.Id,
                    v.CategoriaProductoId,
                    v.CategoriaProducto!.Nombre,
                    v.PeriodoDesde,
                    v.PeriodoHasta,
                    v.Mape,
                    v.Wape,
                    v.Sesgo,
                    v.MetaMape,
                    v.MetaWape,
                    v.CumpleMeta))
                .ToListAsync();
        }

        // Devuelve null si el modelo no existe.
        public async Task<AprobacionModeloDto?> ObtenerAprobacionAsync(int modeloId)
        {
            return await _context.ModeloDemanda
                .AsNoTracking()
                .Where(m => m.Id == modeloId)
                .Select(m => new AprobacionModeloDto(
                    m.SeleccionadoPorUsuarioId,
                    m.SeleccionadoPorUsuario != null
                        ? m.SeleccionadoPorUsuario.Nombre + " " + m.SeleccionadoPorUsuario.Apellidos
                        : null,
                    m.AprobadoPorUsuarioId,
                    m.AprobadoPorUsuario != null
                        ? m.AprobadoPorUsuario.Nombre + " " + m.AprobadoPorUsuario.Apellidos
                        : null,
                    m.FechaAprobacion,
                    m.ComentarioAprobacion))
                .FirstOrDefaultAsync();
        }

        // ---------------------------------------------------------------
        // SELECCIONAR COMO MODELO ÓPTIMO
        // Solo un modelo con entrenamiento Satisfactorio y aún Propuesto.
        // Al seleccionar uno, se desmarca el que estaba seleccionado en el ciclo.
        // ---------------------------------------------------------------

        public async Task<bool> SeleccionarAsync(int modeloId, int usuarioId)
        {
            var modelo = await _context.ModeloDemanda.FirstOrDefaultAsync(m => m.Id == modeloId);

            if (modelo is null)
            {
                return false;
            }

            await ValidarUsuarioAsync(usuarioId);

            if (!modelo.Habilitado)
            {
                throw new InvalidOperationException("El modelo está inhabilitado.");
            }

            if (modelo.EstadoEntrenamiento != EstadoEntrenamientoModelo.Satisfactorio)
            {
                throw new InvalidOperationException(
                    "Solo se puede seleccionar un modelo con entrenamiento Satisfactorio.");
            }

            if (modelo.EstadoAprobacion != EstadoAprobacionModelo.Propuesto)
            {
                throw new InvalidOperationException(
                    "El modelo ya fue aprobado o rechazado y no se puede volver a seleccionar.");
            }

            if (modelo.EsModeloOptimo)
            {
                throw new InvalidOperationException("Este modelo ya está seleccionado como óptimo.");
            }

            await ValidarSinOptimoAprobadoAsync(modelo.CicloPlaneamientoId, modeloId);

            // Desmarca al modelo seleccionado anteriormente en el mismo ciclo
            var anteriores = await _context.ModeloDemanda
                .Where(m => m.CicloPlaneamientoId == modelo.CicloPlaneamientoId
                            && m.Id != modeloId
                            && m.EsModeloOptimo)
                .ToListAsync();

            foreach (var anterior in anteriores)
            {
                anterior.EsModeloOptimo = false;
                anterior.SeleccionadoPorUsuarioId = null;
                anterior.FechaModificacion = DateTime.UtcNow;
            }

            modelo.EsModeloOptimo = true;
            modelo.SeleccionadoPorUsuarioId = usuarioId;
            modelo.FechaModificacion = DateTime.UtcNow;

            await GuardarAsync();
            return true;
        }

        // ---------------------------------------------------------------
        // APROBAR
        // Solo el modelo seleccionado como óptimo y aún Propuesto, y por un
        // usuario distinto al que lo seleccionó.
        // ---------------------------------------------------------------

        public async Task<bool> AprobarAsync(int modeloId, int usuarioId, string? comentario)
        {
            var modelo = await _context.ModeloDemanda.FirstOrDefaultAsync(m => m.Id == modeloId);

            if (modelo is null)
            {
                return false;
            }

            await ValidarUsuarioAsync(usuarioId);
            ValidarPendienteDeDecision(modelo.EsModeloOptimo, modelo.EstadoAprobacion);

            if (modelo.SeleccionadoPorUsuarioId == usuarioId)
            {
                throw new InvalidOperationException(
                    "Quien seleccionó el modelo no puede aprobarlo. La aprobación debe hacerla otro usuario.");
            }

            await ValidarSinOptimoAprobadoAsync(modelo.CicloPlaneamientoId, modeloId);

            modelo.EstadoAprobacion = EstadoAprobacionModelo.Aprobado;
            modelo.AprobadoPorUsuarioId = usuarioId;
            modelo.FechaAprobacion = DateTime.UtcNow;
            modelo.ComentarioAprobacion = LimpiarComentario(comentario);
            modelo.FechaModificacion = DateTime.UtcNow;

            await GuardarAsync();
            return true;
        }

        // ---------------------------------------------------------------
        // RECHAZAR
        // Exige un comentario. El modelo deja de ser el óptimo; en
        // AprobadoPorUsuarioId y FechaAprobacion queda quién tomó la decisión y cuándo.
        // ---------------------------------------------------------------

        public async Task<bool> RechazarAsync(int modeloId, int usuarioId, string? comentario)
        {
            var modelo = await _context.ModeloDemanda.FirstOrDefaultAsync(m => m.Id == modeloId);

            if (modelo is null)
            {
                return false;
            }

            await ValidarUsuarioAsync(usuarioId);
            ValidarPendienteDeDecision(modelo.EsModeloOptimo, modelo.EstadoAprobacion);

            var comentarioLimpio = LimpiarComentario(comentario);

            if (comentarioLimpio is null)
            {
                throw new InvalidOperationException("Para rechazar un modelo debe indicar el motivo.");
            }

            modelo.EstadoAprobacion = EstadoAprobacionModelo.Rechazado;
            modelo.EsModeloOptimo = false;
            modelo.AprobadoPorUsuarioId = usuarioId;
            modelo.FechaAprobacion = DateTime.UtcNow;
            modelo.ComentarioAprobacion = comentarioLimpio;
            modelo.FechaModificacion = DateTime.UtcNow;

            await GuardarAsync();
            return true;
        }

        // ---------------------------------------------------------------
        // AUXILIARES PRIVADOS
        // ---------------------------------------------------------------

        private static void ValidarPendienteDeDecision(bool esOptimo, EstadoAprobacionModelo estado)
        {
            if (!esOptimo)
            {
                throw new InvalidOperationException(
                    "Solo se puede decidir sobre el modelo seleccionado como óptimo.");
            }

            if (estado != EstadoAprobacionModelo.Propuesto)
            {
                throw new InvalidOperationException("El modelo ya fue aprobado o rechazado.");
            }
        }

        private async Task ValidarUsuarioAsync(int usuarioId)
        {
            var existe = await _context.Usuario
                .AsNoTracking()
                .AnyAsync(u => u.UsuarioId == usuarioId && u.Habilitado);

            if (!existe)
            {
                throw new InvalidOperationException("El usuario no existe o está inhabilitado.");
            }
        }

        // Un ciclo solo puede tener un modelo óptimo aprobado (índice único de la tabla).
        private async Task ValidarSinOptimoAprobadoAsync(int cicloId, int modeloActualId)
        {
            var aprobado = await _context.ModeloDemanda
                .AsNoTracking()
                .Where(m => m.CicloPlaneamientoId == cicloId
                            && m.Id != modeloActualId
                            && m.EsModeloOptimo
                            && m.EstadoAprobacion == EstadoAprobacionModelo.Aprobado)
                .Select(m => m.VersionModelo)
                .FirstOrDefaultAsync();

            if (aprobado is not null)
            {
                throw new InvalidOperationException(
                    "El ciclo ya tiene un modelo óptimo aprobado (" + aprobado + ").");
            }
        }

        private static string? LimpiarComentario(string? comentario)
        {
            return string.IsNullOrWhiteSpace(comentario) ? null : comentario.Trim();
        }

        private async Task GuardarAsync()
        {
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                throw new InvalidOperationException(
                    "No se pudo guardar la decisión. Verifique que el ciclo no tenga ya un modelo óptimo aprobado e intente nuevamente.");
            }
        }
    }
}
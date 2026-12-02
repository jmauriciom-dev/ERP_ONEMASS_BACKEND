using System.Security.Cryptography;
using System.Data;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Models.DTOs.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Servicios.Seguridad;

public enum TipoErrorSeguridadTerritorial
{
    DatosInvalidos,
    Prohibido,
    NoEncontrado,
    Conflicto,
    NoProcesable
}

public sealed class SeguridadTerritorialException(TipoErrorSeguridadTerritorial tipo, string mensaje) : Exception(mensaje)
{
    public TipoErrorSeguridadTerritorial Tipo { get; } = tipo;
}

public class SeguridadService(
    ApplicationDbContext db,
    IPasswordHasher<Usuario> hasher,
    IAuditoriaSeguridadService? auditoria = null)
{
    public async Task<SesionDto?> LoginAsync(LoginDto dto)
    {
        var correo = dto.Correo.Trim();
        var usuarios = await db.Usuario.Where(u => u.Correo == correo && u.EstadoCodigo == "ACTIVO" && u.Habilitado)
            .OrderBy(u => u.UsuarioId)
            .Take(2).ToListAsync();
        if (usuarios.Count != 1) return null;
        var usuario = usuarios[0];
        PasswordVerificationResult verificacion;
        try { verificacion = hasher.VerifyHashedPassword(usuario, usuario.PasswordHash, dto.Contrasena); }
        catch (FormatException) { return null; }
        if (verificacion == PasswordVerificationResult.Failed) return null;
        if (verificacion == PasswordVerificationResult.SuccessRehashNeeded)
        {
            usuario.PasswordHash = hasher.HashPassword(usuario, dto.Contrasena);
        }

        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var expira = DateTime.UtcNow.AddHours(8);
        db.SesionUsuario.Add(new SesionUsuario
        {
            UsuarioId = usuario.UsuarioId,
            TokenHash = HashToken(token),
            CreadaUtc = DateTime.UtcNow,
            ExpiraUtc = expira
        });
        await db.SaveChangesAsync();
        var perfil = await PerfilAsync(usuario.UsuarioId) ?? throw new InvalidOperationException("Usuario no encontrado.");
        return new SesionDto(token, expira, perfil, usuario.DebeCambiarPassword);
    }

    public async Task<UsuarioDto?> PerfilAsync(int usuarioId)
    {
        var usuario = await db.Usuario.AsNoTracking().FirstOrDefaultAsync(u => u.UsuarioId == usuarioId);
        if (usuario is null) return null;
        var roles = await db.UsuarioRol.AsNoTracking()
            .Where(x => x.UsuarioId == usuarioId && x.Rol.Activo)
            .Select(x => x.Rol.Codigo).ToArrayAsync();
        return new UsuarioDto(
            usuario.UsuarioId,
            usuario.Correo,
            usuario.Nombre,
            usuario.Apellidos,
            usuario.EstadoCodigo,
            roles,
            usuario.DebeCambiarPassword,
            usuario.PasswordActualizadaEn,
            Convert.ToBase64String(usuario.RowVersion));
    }

    public async Task<UsuarioDto[]> ListarUsuariosAsync()
    {
        var ids = await db.Usuario.AsNoTracking().OrderBy(x => x.Correo).Select(x => x.UsuarioId).ToArrayAsync();
        var perfiles = new List<UsuarioDto>(ids.Length);
        foreach (var id in ids)
        {
            var perfil = await PerfilAsync(id);
            if (perfil is not null) perfiles.Add(perfil);
        }
        return perfiles.ToArray();
    }

    public async Task<UsuarioDto> CrearUsuarioAsync(CrearUsuarioDto dto, int? actorId = null)
    {
        var correo = dto.Correo.Trim().ToLowerInvariant();
        if (await db.Usuario.AnyAsync(x => x.Correo == correo))
            throw new InvalidOperationException("Ya existe un usuario con ese correo.");
        try
        {
            PoliticaPasswordSeguridad.ValidarContrasenaUnica(dto.Contrasena, correo, correo);
        }
        catch (SeguridadTerritorialException ex)
        {
            throw new InvalidOperationException(ex.Message, ex);
        }
        var roles = await ValidarRolesAsync(dto.Roles);
        if (roles.Length == 0) throw new InvalidOperationException("Asigna al menos un rol.");
        await VerificarAccesoGeneralDisponibleAsync(roles);
        var ahora = DateTime.UtcNow;
        var usuario = new Usuario
        {
            Correo = correo,
            UsuarioName = correo,
            Nombre = dto.Nombre.Trim(),
            Apellidos = dto.Apellidos.Trim(),
            TipoDocumento = dto.TipoDocumento.Trim(),
            NumeroDocumento = dto.NumeroDocumento.Trim(),
            EstadoCodigo = "ACTIVO",
            DebeCambiarPassword = false,
            PasswordActualizadaEn = ahora,
            CreadoPorUsuarioId = actorId
        };
        usuario.PasswordHash = hasher.HashPassword(usuario, dto.Contrasena);
        db.Usuario.Add(usuario);
        foreach (var rol in roles) db.UsuarioRol.Add(new UsuarioRol { Usuario = usuario, RolId = rol.RolId });
        await db.SaveChangesAsync();
        return (await PerfilAsync(usuario.UsuarioId))!;
    }

    public async Task<UsuarioDto?> CrearAdministradorInicialAsync(CrearUsuarioDto dto)
    {
        var estrategia = db.Database.CreateExecutionStrategy();
        return await estrategia.ExecuteAsync(async () =>
        {
            await using var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            if (await db.UsuarioRol.AnyAsync(x => x.Rol.Codigo == RolesErp.Administrador)) return null;
            dto.Roles = [RolesErp.Administrador];
            var usuario = await CrearUsuarioAsync(dto);
            await transaccion.CommitAsync();
            return usuario;
        });
    }

    public async Task<UsuarioDto?> AsignarRolesAsync(int usuarioId, string[] codigos, int actorId)
    {
        var usuario = await db.Usuario.FindAsync(usuarioId);
        if (usuario is null) return null;
        var roles = await ValidarRolesAsync(codigos);
        if (roles.Length == 0) throw new InvalidOperationException("Asigna al menos un rol.");
        await VerificarAccesoGeneralDisponibleAsync(roles, usuarioId);
        var actuales = await db.UsuarioRol.Where(x => x.UsuarioId == usuarioId).ToListAsync();
        var nuevosIds = roles.Select(x => x.RolId).ToHashSet();
        var adminId = await db.Rol.Where(x => x.Codigo == RolesErp.Administrador).Select(x => x.RolId).SingleAsync();
        if (usuarioId == actorId && actuales.Any(x => x.RolId == adminId) && !nuevosIds.Contains(adminId))
            throw new InvalidOperationException("No puedes quitarte tu propio rol de Administrador ERP.");
        db.UsuarioRol.RemoveRange(actuales.Where(x => !nuevosIds.Contains(x.RolId)));
        var actualesIds = actuales.Select(x => x.RolId).ToHashSet();
        foreach (var rol in roles.Where(x => !actualesIds.Contains(x.RolId)))
            db.UsuarioRol.Add(new UsuarioRol { UsuarioId = usuarioId, RolId = rol.RolId });
        usuario.FechaModificacion = DateTime.UtcNow;
        usuario.ModificadoPorUsuarioId = actorId;
        await db.SaveChangesAsync();
        return await PerfilAsync(usuarioId);
    }

    public async Task<UsuarioDto?> CambiarEstadoUsuarioAsync(int usuarioId, bool activar, int actorId)
    {
        var usuario = await db.Usuario.FindAsync(usuarioId);
        if (usuario is null) return null;
        if (usuarioId == actorId && !activar)
            throw new InvalidOperationException("No puedes desactivar tu propia cuenta.");
        if (!activar && await db.UsuarioRol.AnyAsync(x => x.UsuarioId == usuarioId && x.Rol.Codigo == RolesErp.Administrador))
        {
            var administradores = await db.UsuarioRol.CountAsync(x => x.Rol.Codigo == RolesErp.Administrador
                && x.Usuario.EstadoCodigo == "ACTIVO" && x.Usuario.Habilitado);
            if (administradores <= 1 && usuario.Habilitado)
                throw new InvalidOperationException("No se puede desactivar al último Administrador ERP activo.");
        }
        usuario.Habilitado = activar;
        usuario.EstadoCodigo = activar ? "ACTIVO" : "INACTIVO";
        usuario.FechaModificacion = DateTime.UtcNow;
        usuario.ModificadoPorUsuarioId = actorId;
        if (!activar)
        {
            var sesiones = await db.SesionUsuario.Where(x => x.UsuarioId == usuarioId && x.RevocadaUtc == null).ToListAsync();
            foreach (var sesion in sesiones) sesion.RevocadaUtc = DateTime.UtcNow;
        }
        await db.SaveChangesAsync();
        return await PerfilAsync(usuarioId);
    }

    public async Task CerrarSesionAsync(string token)
    {
        var hash = HashToken(token);
        var sesion = await db.SesionUsuario.FirstOrDefaultAsync(x => x.TokenHash == hash);
        if (sesion is null) return;
        sesion.RevocadaUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
    }

    public static string HashToken(string token) => Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(token)));

    private async Task<Rol[]> ValidarRolesAsync(string[] codigos)
    {
        var normalizados = codigos.Select(x => x.Trim().ToUpperInvariant()).Distinct().ToArray();
        if (normalizados.Length > 1 && normalizados.Any(x => x == RolesErp.Administrador || x == RolesErp.Auditor || x == RolesErp.Gerencia || x == RolesErp.AccesoGeneralPruebas))
            throw new InvalidOperationException("Los roles de Seguridad y el acceso general de pruebas requieren cuentas exclusivas.");
        var roles = await db.Rol.Where(x => normalizados.Contains(x.Codigo) && x.Activo).ToArrayAsync();
        if (roles.Length != normalizados.Length) throw new InvalidOperationException("Uno o más roles no existen o están inactivos.");
        return roles;
    }

    private async Task VerificarAccesoGeneralDisponibleAsync(Rol[] roles, int? usuarioId = null)
    {
        if (!roles.Any(x => x.Codigo == RolesErp.AccesoGeneralPruebas)) return;
        if (await db.UsuarioRol.AnyAsync(x => x.Rol.Codigo == RolesErp.AccesoGeneralPruebas && x.UsuarioId != usuarioId))
            throw new InvalidOperationException("Ya existe una cuenta con acceso general de pruebas.");
    }

    public async Task<UsuarioSucursalesAdminDto> ObtenerSucursalesUsuarioAsync(
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (usuarioId <= 0)
        {
            throw new SeguridadTerritorialException(
                TipoErrorSeguridadTerritorial.DatosInvalidos,
                "El identificador del usuario no es válido.");
        }

        var usuario = await db.Usuario
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.UsuarioId == usuarioId, cancellationToken)
            ?? throw new SeguridadTerritorialException(
                TipoErrorSeguridadTerritorial.NoEncontrado,
                $"No existe el usuario {usuarioId}.");

        var roles = await db.UsuarioRol
            .AsNoTracking()
            .Where(x => x.UsuarioId == usuarioId && x.Rol.Activo)
            .OrderBy(x => x.RolId)
            .Select(x => x.Rol.Codigo)
            .ToArrayAsync(cancellationToken);

        var filas = await db.UsuarioSucursal
            .AsNoTracking()
            .Where(us => us.UsuarioId == usuarioId)
            .OrderByDescending(us => us.Habilitado)
            .ThenByDescending(us => us.EsPrincipal)
            .ThenBy(us => us.Sucursal.Codigo)
            .Select(us => new
            {
                us.Id,
                us.UsuarioId,
                us.SucursalId,
                SucursalCodigo = us.Sucursal.Codigo,
                SucursalNombre = us.Sucursal.Nombre,
                us.Sucursal.TipoSucursal,
                us.EsPrincipal,
                us.PuedeConsultar,
                us.PuedeOperar,
                us.FechaInicio,
                us.FechaFin,
                us.Habilitado,
                us.RowVersion
            })
            .ToListAsync(cancellationToken);

        return new UsuarioSucursalesAdminDto
        {
            UsuarioId = usuario.UsuarioId,
            Correo = usuario.Correo,
            Nombre = usuario.Nombre,
            Apellidos = usuario.Apellidos,
            Estado = usuario.EstadoCodigo,
            Habilitado = usuario.Habilitado,
            Roles = roles,
            RowVersionUsuario = Convert.ToBase64String(usuario.RowVersion),
            Asignaciones = filas.Select(f => new UsuarioSucursalAsignacionDto
            {
                Id = f.Id,
                UsuarioId = f.UsuarioId,
                SucursalId = f.SucursalId,
                SucursalCodigo = f.SucursalCodigo,
                SucursalNombre = f.SucursalNombre,
                TipoSucursal = f.TipoSucursal,
                EsPrincipal = f.EsPrincipal,
                PuedeConsultar = f.PuedeConsultar,
                PuedeOperar = f.PuedeOperar,
                FechaInicio = f.FechaInicio,
                FechaFin = f.FechaFin,
                Habilitado = f.Habilitado,
                RowVersion = Convert.ToBase64String(f.RowVersion)
            }).ToList()
        };
    }

    public async Task<UsuarioSucursalesAdminDto> ActualizarSucursalesUsuarioAsync(
        int usuarioId,
        ActualizarUsuarioSucursalesDto dto,
        int actorId,
        CancellationToken cancellationToken = default)
    {
        if (usuarioId <= 0)
        {
            throw new SeguridadTerritorialException(
                TipoErrorSeguridadTerritorial.DatosInvalidos,
                "El identificador del usuario no es válido.");
        }

        if (actorId <= 0)
        {
            throw new SeguridadTerritorialException(
                TipoErrorSeguridadTerritorial.Prohibido,
                "La identidad del usuario autenticado no es válida.");
        }

        // Regla anti-autoasignación (Sección 19): ningún usuario administrador puede modificar
        // sus propias asignaciones territoriales para evitar autoescalamiento de alcance.
        if (actorId == usuarioId)
        {
            throw new SeguridadTerritorialException(
                TipoErrorSeguridadTerritorial.Prohibido,
                "No puedes modificar tus propias asignaciones de sucursal.");
        }

        if (dto is null || dto.Asignaciones is null)
        {
            throw new SeguridadTerritorialException(
                TipoErrorSeguridadTerritorial.DatosInvalidos,
                "La solicitud de asignaciones territoriales no es válida.");
        }

        var rowVersionSolicitado = DecodificarRowVersion(dto.RowVersionUsuario, "RowVersionUsuario");

        var sucursalIdsVisitados = new HashSet<int>();
        var itemsNormalizados = new List<(
            int SucursalId,
            bool EsPrincipal,
            bool PuedeConsultar,
            bool PuedeOperar,
            DateTime FechaInicioUtc,
            DateTime? FechaFinUtc,
            bool Habilitado)>(dto.Asignaciones.Count);

        foreach (var item in dto.Asignaciones)
        {
            if (item.SucursalId <= 0)
            {
                throw new SeguridadTerritorialException(
                    TipoErrorSeguridadTerritorial.DatosInvalidos,
                    "El identificador de la sucursal debe ser mayor que cero.");
            }

            if (!sucursalIdsVisitados.Add(item.SucursalId))
            {
                throw new SeguridadTerritorialException(
                    TipoErrorSeguridadTerritorial.DatosInvalidos,
                    $"La sucursal {item.SucursalId} está duplicada en la solicitud.");
            }

            if (!item.FechaInicio.HasValue || item.FechaInicio.Value == default)
            {
                throw new SeguridadTerritorialException(
                    TipoErrorSeguridadTerritorial.DatosInvalidos,
                    "La fecha de inicio es obligatoria en todas las asignaciones.");
            }

            var inicioUtc = NormalizarUtc(item.FechaInicio.Value);
            DateTime? finUtc = item.FechaFin.HasValue ? NormalizarUtc(item.FechaFin.Value) : null;

            if (finUtc.HasValue && finUtc.Value < inicioUtc)
            {
                throw new SeguridadTerritorialException(
                    TipoErrorSeguridadTerritorial.DatosInvalidos,
                    "La fecha de fin no puede ser anterior a la fecha de inicio.");
            }

            if (item.PuedeOperar && !item.PuedeConsultar)
            {
                throw new SeguridadTerritorialException(
                    TipoErrorSeguridadTerritorial.NoProcesable,
                    "El permiso PuedeOperar requiere que PuedeConsultar sea verdadero.");
            }

            if (item.EsPrincipal && !item.PuedeConsultar)
            {
                throw new SeguridadTerritorialException(
                    TipoErrorSeguridadTerritorial.NoProcesable,
                    "Una sucursal marcada como principal requiere que PuedeConsultar sea verdadero.");
            }

            var esPrincipalEfectiva = item.Habilitado && item.EsPrincipal;

            itemsNormalizados.Add((
                item.SucursalId,
                esPrincipalEfectiva,
                item.PuedeConsultar,
                item.PuedeOperar,
                inicioUtc,
                finUtc,
                item.Habilitado));
        }

        if (itemsNormalizados.Count(x => x.Habilitado && x.EsPrincipal) > 1)
        {
            throw new SeguridadTerritorialException(
                TipoErrorSeguridadTerritorial.Conflicto,
                "El usuario solo puede tener una sucursal principal habilitada.");
        }

        var estrategia = db.Database.CreateExecutionStrategy();
        await estrategia.ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            await using var transaccion = await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

            try
            {
                var usuario = await db.Usuario
                    .FirstOrDefaultAsync(u => u.UsuarioId == usuarioId, cancellationToken)
                    ?? throw new SeguridadTerritorialException(
                        TipoErrorSeguridadTerritorial.NoEncontrado,
                        $"No existe el usuario {usuarioId}.");

                if (!usuario.Habilitado || !string.Equals(usuario.EstadoCodigo, "ACTIVO", StringComparison.OrdinalIgnoreCase))
                {
                    throw new SeguridadTerritorialException(
                        TipoErrorSeguridadTerritorial.NoProcesable,
                        "El usuario debe estar activo y habilitado para asignar sucursales.");
                }

                if (usuario.RowVersion.Length != rowVersionSolicitado.Length ||
                    !CryptographicOperations.FixedTimeEquals(usuario.RowVersion, rowVersionSolicitado))
                {
                    throw new SeguridadTerritorialException(
                        TipoErrorSeguridadTerritorial.Conflicto,
                        "El usuario o sus asignaciones territoriales fueron modificados por otro usuario. Recarga e intenta de nuevo.");
                }

                db.Entry(usuario).Property(x => x.RowVersion).OriginalValue = rowVersionSolicitado;

                if (sucursalIdsVisitados.Count > 0)
                {
                    var sucursalesDb = await db.Sucursal
                        .AsNoTracking()
                        .Where(s => sucursalIdsVisitados.Contains(s.Id))
                        .Select(s => new { s.Id, s.Codigo, s.Activo, s.Habilitado })
                        .ToDictionaryAsync(s => s.Id, cancellationToken);

                    foreach (var item in itemsNormalizados)
                    {
                        if (!sucursalesDb.TryGetValue(item.SucursalId, out var suc))
                        {
                            throw new SeguridadTerritorialException(
                                TipoErrorSeguridadTerritorial.NoEncontrado,
                                $"No existe la sucursal {item.SucursalId}.");
                        }

                        if (item.Habilitado && (!suc.Habilitado || !suc.Activo))
                        {
                            throw new SeguridadTerritorialException(
                                TipoErrorSeguridadTerritorial.NoProcesable,
                                $"La sucursal {suc.Codigo} está inactiva o deshabilitada y no puede asignarse como habilitada.");
                        }
                    }
                }

                var actuales = await db.UsuarioSucursal
                    .Where(us => us.UsuarioId == usuarioId)
                    .ToListAsync(cancellationToken);

                var mapaActuales = actuales.ToDictionary(us => us.SucursalId);
                var ahora = DateTime.UtcNow;

                var nuevaPrincipalSucursalId = itemsNormalizados
                    .Where(x => x.Habilitado && x.EsPrincipal)
                    .Select(x => (int?)x.SucursalId)
                    .FirstOrDefault();

                // Si existía una sucursal principal habilitada distinta a la nueva,
                // liberamos primero EsPrincipal = false dentro de la transacción para evitar
                // colisión de orden de sentencias en IX_UsuarioSucursal_UsuarioId_PrincipalUnica.
                var principalAnterior = actuales.FirstOrDefault(
                    x => x.EsPrincipal && x.Habilitado && x.SucursalId != nuevaPrincipalSucursalId);

                if (principalAnterior is not null)
                {
                    principalAnterior.EsPrincipal = false;
                    principalAnterior.FechaModificacion = ahora;
                    principalAnterior.ModificadoPorUsuarioId = actorId;
                    await db.SaveChangesAsync(cancellationToken);
                }

                // Deshabilitar lógicamente asignaciones omitidas en el payload (sin eliminar físicamente).
                foreach (var existente in actuales)
                {
                    if (!sucursalIdsVisitados.Contains(existente.SucursalId))
                    {
                        if (existente.Habilitado || existente.EsPrincipal)
                        {
                            existente.Habilitado = false;
                            existente.EsPrincipal = false;
                            existente.FechaModificacion = ahora;
                            existente.ModificadoPorUsuarioId = actorId;
                        }
                    }
                }

                // Crear, actualizar o reactivar asignaciones enviadas.
                foreach (var item in itemsNormalizados)
                {
                    if (mapaActuales.TryGetValue(item.SucursalId, out var existente))
                    {
                        existente.EsPrincipal = item.EsPrincipal;
                        existente.PuedeConsultar = item.PuedeConsultar;
                        existente.PuedeOperar = item.PuedeOperar;
                        existente.FechaInicio = item.FechaInicioUtc;
                        existente.FechaFin = item.FechaFinUtc;
                        existente.Habilitado = item.Habilitado;
                        existente.FechaModificacion = ahora;
                        existente.ModificadoPorUsuarioId = actorId;
                    }
                    else
                    {
                        db.UsuarioSucursal.Add(new UsuarioSucursal
                        {
                            UsuarioId = usuarioId,
                            SucursalId = item.SucursalId,
                            EsPrincipal = item.EsPrincipal,
                            PuedeConsultar = item.PuedeConsultar,
                            PuedeOperar = item.PuedeOperar,
                            FechaInicio = item.FechaInicioUtc,
                            FechaFin = item.FechaFinUtc,
                            Habilitado = item.Habilitado,
                            FechaCreacion = ahora,
                            CreadoPorUsuarioId = actorId
                        });
                    }
                }

                // Actualiza la marca de auditoría de Usuario para regenerar su RowVersion como versión agregada.
                usuario.FechaModificacion = ahora;
                usuario.ModificadoPorUsuarioId = actorId;

                await db.SaveChangesAsync(cancellationToken);
                await transaccion.CommitAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                await transaccion.RollbackAsync(cancellationToken);
                throw new SeguridadTerritorialException(
                    TipoErrorSeguridadTerritorial.Conflicto,
                    "El usuario o sus asignaciones territoriales fueron modificados simultáneamente por otro proceso.");
            }
            catch (DbUpdateException ex) when (EsErrorIndiceUnicoUsuarioSucursal(ex))
            {
                await transaccion.RollbackAsync(cancellationToken);
                throw new SeguridadTerritorialException(
                    TipoErrorSeguridadTerritorial.Conflicto,
                    "Conflicto de unicidad en las asignaciones territoriales (sucursal duplicada o más de una sucursal principal).");
            }
            catch
            {
                await transaccion.RollbackAsync(cancellationToken);
                throw;
            }
        });

        return await ObtenerSucursalesUsuarioAsync(usuarioId, cancellationToken);
    }

    private static byte[] DecodificarRowVersion(string? rowVersionBase64, string nombreCampo)
    {
        if (string.IsNullOrWhiteSpace(rowVersionBase64))
        {
            throw new SeguridadTerritorialException(
                TipoErrorSeguridadTerritorial.DatosInvalidos,
                $"El campo {nombreCampo} es obligatorio y debe estar en formato Base64.");
        }

        try
        {
            var bytes = Convert.FromBase64String(rowVersionBase64.Trim());
            if (bytes.Length != 8)
            {
                throw new SeguridadTerritorialException(
                    TipoErrorSeguridadTerritorial.DatosInvalidos,
                    $"El campo {nombreCampo} no tiene una longitud de token RowVersion válida.");
            }

            return bytes;
        }
        catch (FormatException)
        {
            throw new SeguridadTerritorialException(
                TipoErrorSeguridadTerritorial.DatosInvalidos,
                $"El campo {nombreCampo} no tiene un formato Base64 válido.");
        }
    }

    private static DateTime NormalizarUtc(DateTime fecha)
        => fecha.Kind switch
        {
            DateTimeKind.Utc => fecha,
            DateTimeKind.Local => fecha.ToUniversalTime(),
            _ => DateTime.SpecifyKind(fecha, DateTimeKind.Utc)
        };

    private static bool EsErrorIndiceUnicoUsuarioSucursal(DbUpdateException ex)
    {
        var mensaje = ex.InnerException?.Message ?? ex.Message;
        return mensaje.Contains("IX_UsuarioSucursal_", StringComparison.OrdinalIgnoreCase)
            || mensaje.Contains("duplicate key", StringComparison.OrdinalIgnoreCase)
            || mensaje.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase);
    }

    public async Task<RestablecerPasswordResultadoDto> RestablecerPasswordRecuperacionLocalAsync(
        string correo,
        string nuevaContrasena,
        string confirmarContrasena,
        string motivo,
        string ambiente,
        bool autorizacionExplicitaProduccion,
        string? actorTecnico = null,
        CancellationToken cancellationToken = default)
    {
        var envNorm = string.IsNullOrWhiteSpace(ambiente) ? "Production" : ambiente.Trim();
        var correoNorm = (correo ?? string.Empty).Trim().ToLowerInvariant();
        var motivoLimpio = string.IsNullOrWhiteSpace(motivo) ? "(sin motivo)" : motivo.Trim();
        var tecnico = string.IsNullOrWhiteSpace(actorTecnico) ? Environment.UserName : actorTecnico.Trim();

        if (!string.Equals(envNorm, "Development", StringComparison.OrdinalIgnoreCase) && !autorizacionExplicitaProduccion)
        {
            await RegistrarAuditoriaSeguridadAsync(
                "RECUPERACION_LOCAL_CLI",
                usuarioIdAfectado: null,
                correoNorm,
                actorUsuarioId: null,
                tecnico,
                envNorm,
                motivoLimpio,
                "RECHAZADO_AMBIENTE",
                sesionesRevocadas: 0,
                "Recuperación local rechazada fuera de Development sin autorización explícita.",
                direccionIp: null,
                cerrarSesiones: true,
                debeCambiarContrasena: false,
                cancellationToken);

            throw new SeguridadTerritorialException(
                TipoErrorSeguridadTerritorial.Prohibido,
                $"La recuperación administrativa local está bloqueada en el ambiente '{envNorm}' sin autorización explícita.");
        }

        try
        {
            motivoLimpio = PoliticaPasswordSeguridad.ValidarMotivo(motivo);
            PoliticaPasswordSeguridad.ValidarNuevaContrasena(nuevaContrasena, confirmarContrasena);
        }
        catch (SeguridadTerritorialException ex)
        {
            await RegistrarAuditoriaSeguridadAsync(
                "RECUPERACION_LOCAL_CLI",
                usuarioIdAfectado: null,
                correoNorm,
                actorUsuarioId: null,
                tecnico,
                envNorm,
                motivoLimpio,
                "RECHAZADO_POLITICA",
                sesionesRevocadas: 0,
                ex.Message,
                direccionIp: null,
                cerrarSesiones: true,
                debeCambiarContrasena: false,
                cancellationToken);
            throw;
        }

        if (string.IsNullOrWhiteSpace(correoNorm))
        {
            throw new SeguridadTerritorialException(
                TipoErrorSeguridadTerritorial.DatosInvalidos,
                "El correo del usuario es obligatorio.");
        }

        var core = await EjecutarRestablecimientoCoreAsync(
            usuarioIdObjetivo: null,
            correoObjetivo: correoNorm,
            nuevaContrasena: nuevaContrasena,
            motivo: motivoLimpio,
            debeCambiarPassword: false,
            cerrarSesiones: true,
            rowVersionSolicitado: null,
            verificarRowVersion: false,
            tipoOperacion: "RECUPERACION_LOCAL_CLI",
            actorUsuarioId: null,
            actorTecnico: tecnico,
            ambiente: envNorm,
            direccionIp: null,
            cancellationToken: cancellationToken);

        return new RestablecerPasswordResultadoDto(
            core.UsuarioId,
            core.Correo,
            core.FechaActualizacionUtc,
            core.SesionesRevocadas,
            core.RowVersionUsuario,
            core.Mensaje);
    }

    public async Task<RestablecerPasswordResultadoDto> RestablecerPasswordPorAdminAsync(
        int usuarioId,
        RestablecerPasswordAdminDto dto,
        int actorUsuarioId,
        IReadOnlyCollection<string> rolesActor,
        string ambiente,
        string? actorTecnico = null,
        CancellationToken cancellationToken = default,
        string? direccionIp = null)
    {
        var envNorm = string.IsNullOrWhiteSpace(ambiente) ? "Production" : ambiente.Trim();
        var tecnico = string.IsNullOrWhiteSpace(actorTecnico) ? $"Usuario:{actorUsuarioId}" : actorTecnico.Trim();
        var motivoSeguro = string.IsNullOrWhiteSpace(dto?.Motivo) ? "(sin motivo)" : dto.Motivo.Trim();

        if (usuarioId <= 0)
        {
            throw new SeguridadTerritorialException(
                TipoErrorSeguridadTerritorial.DatosInvalidos,
                "El identificador del usuario no es válido.");
        }

        if (actorUsuarioId <= 0 || rolesActor is null || !rolesActor.Any(r => string.Equals(r, RolesErp.Administrador, StringComparison.OrdinalIgnoreCase)))
        {
            await RegistrarAuditoriaSeguridadAsync(
                "RESTABLECIMIENTO_ADMIN_API",
                usuarioId,
                $"usuario:{usuarioId}",
                actorUsuarioId > 0 ? actorUsuarioId : null,
                tecnico,
                envNorm,
                motivoSeguro,
                "RECHAZADO_NO_AUTORIZADO",
                sesionesRevocadas: 0,
                "El actor no posee el rol exclusivo ADMIN_ERP.",
                direccionIp,
                cerrarSesiones: true,
                debeCambiarContrasena: false,
                cancellationToken);

            throw new SeguridadTerritorialException(
                TipoErrorSeguridadTerritorial.Prohibido,
                "Solo un Administrador ERP autorizado puede restablecer contraseñas administrativas.");
        }

        if (actorUsuarioId == usuarioId)
        {
            await RegistrarAuditoriaSeguridadAsync(
                "RESTABLECIMIENTO_ADMIN_API",
                usuarioId,
                $"usuario:{usuarioId}",
                actorUsuarioId,
                tecnico,
                envNorm,
                motivoSeguro,
                "RECHAZADO_AUTORESTABLECIMIENTO",
                sesionesRevocadas: 0,
                "Se bloqueó el intento de auto-restablecimiento mediante endpoint administrativo.",
                direccionIp,
                cerrarSesiones: true,
                debeCambiarContrasena: false,
                cancellationToken);

            throw new SeguridadTerritorialException(
                TipoErrorSeguridadTerritorial.Prohibido,
                "No puedes restablecer tu propia contraseña desde este endpoint administrativo.");
        }

        if (dto is null)
        {
            throw new SeguridadTerritorialException(
                TipoErrorSeguridadTerritorial.DatosInvalidos,
                "La solicitud de restablecimiento no es válida.");
        }

        var rowVersionSolicitado = DecodificarRowVersion(dto.RowVersionUsuario, nameof(dto.RowVersionUsuario));

        string motivoLimpio;
        try
        {
            motivoLimpio = PoliticaPasswordSeguridad.ValidarMotivo(dto.Motivo);
            PoliticaPasswordSeguridad.ValidarNuevaContrasena(dto.NuevaContrasena, dto.ConfirmarContrasena);
        }
        catch (SeguridadTerritorialException ex)
        {
            await RegistrarAuditoriaSeguridadAsync(
                "RESTABLECIMIENTO_ADMIN_API",
                usuarioId,
                $"usuario:{usuarioId}",
                actorUsuarioId,
                tecnico,
                envNorm,
                motivoSeguro,
                "RECHAZADO_POLITICA",
                sesionesRevocadas: 0,
                ex.Message,
                direccionIp,
                cerrarSesiones: true,
                debeCambiarContrasena: false,
                cancellationToken);
            throw;
        }

        var core = await EjecutarRestablecimientoCoreAsync(
            usuarioIdObjetivo: usuarioId,
            correoObjetivo: null,
            nuevaContrasena: dto.NuevaContrasena,
            motivo: motivoLimpio,
            debeCambiarPassword: false,
            cerrarSesiones: true,
            rowVersionSolicitado: rowVersionSolicitado,
            verificarRowVersion: true,
            tipoOperacion: "RESTABLECIMIENTO_ADMIN_API",
            actorUsuarioId: actorUsuarioId,
            actorTecnico: tecnico,
            ambiente: envNorm,
            direccionIp: direccionIp,
            cancellationToken: cancellationToken);

        return new RestablecerPasswordResultadoDto(
            core.UsuarioId,
            core.Correo,
            core.FechaActualizacionUtc,
            core.SesionesRevocadas,
            core.RowVersionUsuario,
            core.Mensaje);
    }

    public async Task<RestablecerContrasenaAdminResponseDto> RestablecerContrasenaPorAdminAsync(
        int usuarioId,
        RestablecerContrasenaAdminRequestDto? dto,
        int actorUsuarioId,
        IReadOnlyCollection<string> rolesActor,
        string ambiente,
        string? actorTecnico = null,
        string? direccionIp = null,
        CancellationToken cancellationToken = default)
    {
        const string tipoOperacion = "USER_PASSWORD_RESET";
        var envNorm = string.IsNullOrWhiteSpace(ambiente) ? "Production" : ambiente.Trim();
        var tecnico = string.IsNullOrWhiteSpace(actorTecnico) ? $"Usuario:{actorUsuarioId}" : actorTecnico.Trim();
        var debeCambiar = dto?.DebeCambiarContrasena ?? true;
        var cerrarSesiones = dto?.CerrarSesiones ?? true;
        var motivo = NormalizarMotivoOpcional(dto?.Motivo, "Restablecimiento administrativo de contraseña");

        if (usuarioId <= 0)
        {
            throw new SeguridadTerritorialException(
                TipoErrorSeguridadTerritorial.DatosInvalidos,
                "El identificador del usuario no es válido.");
        }

        if (actorUsuarioId <= 0 || rolesActor is null || !rolesActor.Any(r => string.Equals(r, RolesErp.Administrador, StringComparison.OrdinalIgnoreCase)))
        {
            await RegistrarAuditoriaSeguridadAsync(
                tipoOperacion,
                usuarioId,
                $"usuario:{usuarioId}",
                actorUsuarioId > 0 ? actorUsuarioId : null,
                tecnico,
                envNorm,
                motivo,
                "RECHAZADO_NO_AUTORIZADO",
                sesionesRevocadas: 0,
                "El actor no posee el rol exclusivo ADMIN_ERP.",
                direccionIp,
                cerrarSesiones,
                debeCambiar,
                cancellationToken);

            throw new SeguridadTerritorialException(
                TipoErrorSeguridadTerritorial.Prohibido,
                "Solo un Administrador ERP autorizado puede restablecer contraseñas de usuarios.");
        }

        if (actorUsuarioId == usuarioId)
        {
            await RegistrarAuditoriaSeguridadAsync(
                tipoOperacion,
                usuarioId,
                $"usuario:{usuarioId}",
                actorUsuarioId,
                tecnico,
                envNorm,
                motivo,
                "RECHAZADO_AUTORESTABLECIMIENTO",
                sesionesRevocadas: 0,
                "Se bloqueó el intento de auto-restablecimiento administrativo.",
                direccionIp,
                cerrarSesiones,
                debeCambiar,
                cancellationToken);

            throw new SeguridadTerritorialException(
                TipoErrorSeguridadTerritorial.Prohibido,
                "El administrador no puede restablecer su propia contraseña desde este endpoint.");
        }

        if (dto is null)
        {
            throw new SeguridadTerritorialException(
                TipoErrorSeguridadTerritorial.DatosInvalidos,
                "La solicitud de restablecimiento no es válida.");
        }

        if (motivo.Length > PoliticaPasswordSeguridad.LongitudMaximaMotivo)
        {
            throw new SeguridadTerritorialException(
                TipoErrorSeguridadTerritorial.DatosInvalidos,
                $"El motivo no puede superar los {PoliticaPasswordSeguridad.LongitudMaximaMotivo} caracteres.");
        }

        byte[]? rowVersionSolicitado = null;
        var verificarRowVersion = false;
        if (!string.IsNullOrWhiteSpace(dto.RowVersionUsuario))
        {
            rowVersionSolicitado = DecodificarRowVersion(dto.RowVersionUsuario, nameof(dto.RowVersionUsuario));
            verificarRowVersion = true;
        }

        try
        {
            PoliticaPasswordSeguridad.ValidarNuevaContrasena(dto.NuevaContrasena, dto.ConfirmarContrasena);
        }
        catch (SeguridadTerritorialException ex)
        {
            await RegistrarAuditoriaSeguridadAsync(
                tipoOperacion,
                usuarioId,
                $"usuario:{usuarioId}",
                actorUsuarioId,
                tecnico,
                envNorm,
                motivo,
                "RECHAZADO_POLITICA",
                sesionesRevocadas: 0,
                ex.Message,
                direccionIp,
                cerrarSesiones,
                debeCambiar,
                cancellationToken);
            throw;
        }

        var core = await EjecutarRestablecimientoCoreAsync(
            usuarioIdObjetivo: usuarioId,
            correoObjetivo: null,
            nuevaContrasena: dto.NuevaContrasena,
            motivo: motivo,
            debeCambiarPassword: debeCambiar,
            cerrarSesiones: cerrarSesiones,
            rowVersionSolicitado: rowVersionSolicitado,
            verificarRowVersion: verificarRowVersion,
            tipoOperacion: tipoOperacion,
            actorUsuarioId: actorUsuarioId,
            actorTecnico: tecnico,
            ambiente: envNorm,
            direccionIp: direccionIp,
            cancellationToken: cancellationToken);

        return new RestablecerContrasenaAdminResponseDto(
            core.UsuarioId,
            core.UsuarioName,
            core.Correo,
            core.DebeCambiarPassword,
            core.DebeCambiarPassword,
            core.FechaActualizacionUtc,
            core.FechaActualizacionUtc,
            core.ModificadoPorUsuarioId ?? actorUsuarioId,
            cerrarSesiones,
            core.SesionesRevocadas,
            core.RowVersionUsuario,
            core.Mensaje);
    }

    public async Task<CambiarContrasenaObligatorioResultadoDto> CambiarContrasenaObligatorioAsync(
        int usuarioId,
        CambiarContrasenaObligatorioDto? dto,
        string? tokenActual,
        string ambiente,
        string? actorTecnico = null,
        string? direccionIp = null,
        CancellationToken cancellationToken = default)
    {
        const string tipoOperacion = "USER_MANDATORY_PASSWORD_CHANGE";
        var envNorm = string.IsNullOrWhiteSpace(ambiente) ? "Production" : ambiente.Trim();
        var tecnico = string.IsNullOrWhiteSpace(actorTecnico) ? $"Usuario:{usuarioId}" : actorTecnico.Trim();
        const string motivo = "Cambio obligatorio de contraseña tras restablecimiento";

        if (usuarioId <= 0)
        {
            throw new SeguridadTerritorialException(
                TipoErrorSeguridadTerritorial.Prohibido,
                "La identidad del usuario autenticado no es válida.");
        }

        if (dto is null)
        {
            throw new SeguridadTerritorialException(
                TipoErrorSeguridadTerritorial.DatosInvalidos,
                "La solicitud de cambio obligatorio de contraseña no es válida.");
        }

        try
        {
            PoliticaPasswordSeguridad.ValidarNuevaContrasena(dto.NuevaContrasena, dto.ConfirmarContrasena);
        }
        catch (SeguridadTerritorialException ex)
        {
            await RegistrarAuditoriaSeguridadAsync(
                tipoOperacion,
                usuarioId,
                $"usuario:{usuarioId}",
                usuarioId,
                tecnico,
                envNorm,
                motivo,
                "RECHAZADO_POLITICA",
                sesionesRevocadas: 0,
                ex.Message,
                direccionIp,
                cerrarSesiones: false,
                debeCambiarContrasena: null,
                cancellationToken);
            throw;
        }

        var correoReferencia = $"usuario:{usuarioId}";
        var hashTokenActual = string.IsNullOrWhiteSpace(tokenActual) ? null : HashToken(tokenActual.Trim());
        var estrategia = db.Database.CreateExecutionStrategy();

        try
        {
            var resultado = await estrategia.ExecuteAsync(async () =>
            {
                db.ChangeTracker.Clear();
                var esRelacional = db.Database.IsRelational();
                Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? transaccion = esRelacional
                    ? await db.Database.BeginTransactionAsync(cancellationToken)
                    : null;

                try
                {
                    var usuario = await db.Usuario
                        .FirstOrDefaultAsync(u => u.UsuarioId == usuarioId, cancellationToken)
                        ?? throw new SeguridadTerritorialException(
                            TipoErrorSeguridadTerritorial.NoEncontrado,
                            $"No existe el usuario {usuarioId}.");

                    correoReferencia = usuario.Correo;

                    if (!usuario.Habilitado || !string.Equals(usuario.EstadoCodigo, "ACTIVO", StringComparison.OrdinalIgnoreCase))
                    {
                        throw new SeguridadTerritorialException(
                            TipoErrorSeguridadTerritorial.Conflicto,
                            $"El usuario '{usuario.Correo}' se encuentra deshabilitado o inactivo ({usuario.EstadoCodigo}).");
                    }

                    if (!usuario.DebeCambiarPassword)
                    {
                        throw new SeguridadTerritorialException(
                            TipoErrorSeguridadTerritorial.DatosInvalidos,
                            "El usuario no tiene un cambio obligatorio de contraseña pendiente.");
                    }

                    PoliticaPasswordSeguridad.ValidarContraIdentidad(dto.NuevaContrasena, usuario.UsuarioName, usuario.Correo);

                    PasswordVerificationResult verificacionActual;
                    try
                    {
                        verificacionActual = hasher.VerifyHashedPassword(usuario, usuario.PasswordHash, dto.NuevaContrasena);
                    }
                    catch (FormatException)
                    {
                        verificacionActual = PasswordVerificationResult.Failed;
                    }

                    if (verificacionActual is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded)
                    {
                        throw new SeguridadTerritorialException(
                            TipoErrorSeguridadTerritorial.DatosInvalidos,
                            "La nueva contraseña no puede ser igual a la contraseña temporal o actual.");
                    }

                    var ahora = DateTime.UtcNow;
                    usuario.PasswordHash = hasher.HashPassword(usuario, dto.NuevaContrasena);
                    usuario.DebeCambiarPassword = false;
                    usuario.PasswordActualizadaEn = ahora;
                    usuario.FechaModificacion = ahora;
                    usuario.ModificadoPorUsuarioId = usuario.UsuarioId;

                    if (!esRelacional)
                    {
                        AvanzarRowVersionEnMemoria(usuario);
                    }

                    var otrasSesiones = await db.SesionUsuario
                        .Where(s => s.UsuarioId == usuario.UsuarioId
                            && s.RevocadaUtc == null
                            && (hashTokenActual == null || s.TokenHash != hashTokenActual))
                        .ToListAsync(cancellationToken);

                    foreach (var sesion in otrasSesiones)
                    {
                        sesion.RevocadaUtc = ahora;
                    }

                    await db.SaveChangesAsync(cancellationToken);
                    if (transaccion is not null)
                    {
                        await transaccion.CommitAsync(cancellationToken);
                    }

                    return new CambiarContrasenaObligatorioResultadoDto(
                        usuario.UsuarioId,
                        usuario.Correo,
                        DebeCambiarPassword: false,
                        RequiereCambioContrasena: false,
                        PasswordActualizadaEnUtc: ahora,
                        FechaModificacionUtc: ahora,
                        OtrasSesionesRevocadas: otrasSesiones.Count,
                        Mensaje: "Contraseña actualizada correctamente. Ya puedes operar con normalidad en el ERP.");
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (transaccion is not null)
                    {
                        try { await transaccion.RollbackAsync(cancellationToken); } catch { }
                    }

                    throw new SeguridadTerritorialException(
                        TipoErrorSeguridadTerritorial.Conflicto,
                        "El usuario fue modificado concurrentemente. Intenta nuevamente.");
                }
                catch
                {
                    if (transaccion is not null)
                    {
                        try { await transaccion.RollbackAsync(cancellationToken); } catch { }
                    }
                    throw;
                }
                finally
                {
                    if (transaccion is not null)
                    {
                        await transaccion.DisposeAsync();
                    }
                }
            });

            await RegistrarAuditoriaSeguridadAsync(
                tipoOperacion,
                resultado.UsuarioId,
                resultado.Correo,
                resultado.UsuarioId,
                tecnico,
                envNorm,
                motivo,
                "EXITOSO",
                resultado.OtrasSesionesRevocadas,
                "El usuario completó el cambio obligatorio de contraseña.",
                direccionIp,
                cerrarSesiones: resultado.OtrasSesionesRevocadas > 0,
                debeCambiarContrasena: false,
                cancellationToken);

            return resultado;
        }
        catch (SeguridadTerritorialException ex)
        {
            var codigoResultado = ex.Tipo switch
            {
                TipoErrorSeguridadTerritorial.NoEncontrado => "RECHAZADO_NO_ENCONTRADO",
                TipoErrorSeguridadTerritorial.Conflicto => "RECHAZADO_CONFLICTO",
                TipoErrorSeguridadTerritorial.Prohibido => "RECHAZADO_PROHIBIDO",
                _ => "RECHAZADO_VALIDACION"
            };

            await RegistrarAuditoriaSeguridadAsync(
                tipoOperacion,
                usuarioId,
                correoReferencia,
                usuarioId,
                tecnico,
                envNorm,
                motivo,
                codigoResultado,
                sesionesRevocadas: 0,
                ex.Message,
                direccionIp,
                cerrarSesiones: false,
                debeCambiarContrasena: null,
                cancellationToken);

            throw;
        }
    }

    private sealed record CoreRestablecimientoResultado(
        int UsuarioId,
        string UsuarioName,
        string Correo,
        bool DebeCambiarPassword,
        DateTime FechaActualizacionUtc,
        int? ModificadoPorUsuarioId,
        int SesionesRevocadas,
        string RowVersionUsuario,
        string Mensaje);

    private async Task<CoreRestablecimientoResultado> EjecutarRestablecimientoCoreAsync(
        int? usuarioIdObjetivo,
        string? correoObjetivo,
        string nuevaContrasena,
        string motivo,
        bool debeCambiarPassword,
        bool cerrarSesiones,
        byte[]? rowVersionSolicitado,
        bool verificarRowVersion,
        string tipoOperacion,
        int? actorUsuarioId,
        string actorTecnico,
        string ambiente,
        string? direccionIp,
        CancellationToken cancellationToken)
    {
        var correoReferencia = correoObjetivo ?? $"usuario:{usuarioIdObjetivo}";
        var estrategia = db.Database.CreateExecutionStrategy();

        try
        {
            var resultado = await estrategia.ExecuteAsync(async () =>
            {
                db.ChangeTracker.Clear();
                var esRelacional = db.Database.IsRelational();
                Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? transaccion = esRelacional
                    ? await db.Database.BeginTransactionAsync(cancellationToken)
                    : null;

                try
                {
                    Usuario? usuario = usuarioIdObjetivo.HasValue
                        ? await db.Usuario.FirstOrDefaultAsync(u => u.UsuarioId == usuarioIdObjetivo.Value, cancellationToken)
                        : await db.Usuario
                            .Where(u => u.Correo == correoObjetivo)
                            .OrderBy(u => u.UsuarioId)
                            .FirstOrDefaultAsync(cancellationToken);

                    if (usuario is null)
                    {
                        throw new SeguridadTerritorialException(
                            TipoErrorSeguridadTerritorial.NoEncontrado,
                            usuarioIdObjetivo.HasValue
                                ? $"No existe el usuario {usuarioIdObjetivo.Value}."
                                : $"No existe un usuario con el correo '{correoObjetivo}'.");
                    }

                    correoReferencia = usuario.Correo;
                    usuarioIdObjetivo = usuario.UsuarioId;

                    if (!usuario.Habilitado || !string.Equals(usuario.EstadoCodigo, "ACTIVO", StringComparison.OrdinalIgnoreCase))
                    {
                        throw new SeguridadTerritorialException(
                            TipoErrorSeguridadTerritorial.Conflicto,
                            $"El usuario '{usuario.Correo}' se encuentra deshabilitado o inactivo ({usuario.EstadoCodigo}).");
                    }

                    if (verificarRowVersion && rowVersionSolicitado is not null)
                    {
                        if (usuario.RowVersion.Length != rowVersionSolicitado.Length ||
                            !CryptographicOperations.FixedTimeEquals(usuario.RowVersion, rowVersionSolicitado))
                        {
                            throw new SeguridadTerritorialException(
                                TipoErrorSeguridadTerritorial.Conflicto,
                                "El usuario fue modificado por otro proceso. Recarga los datos e intenta de nuevo.");
                        }

                        if (esRelacional)
                        {
                            db.Entry(usuario).Property(x => x.RowVersion).OriginalValue = rowVersionSolicitado;
                        }
                    }

                    PoliticaPasswordSeguridad.ValidarContraIdentidad(nuevaContrasena, usuario.UsuarioName, usuario.Correo);

                    PasswordVerificationResult verificacionActual;
                    try
                    {
                        verificacionActual = hasher.VerifyHashedPassword(usuario, usuario.PasswordHash, nuevaContrasena);
                    }
                    catch (FormatException)
                    {
                        verificacionActual = PasswordVerificationResult.Failed;
                    }

                    if (verificacionActual is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded)
                    {
                        throw new SeguridadTerritorialException(
                            TipoErrorSeguridadTerritorial.DatosInvalidos,
                            "La nueva contraseña no puede ser igual a la contraseña actual.");
                    }

                    var ahora = DateTime.UtcNow;
                    usuario.PasswordHash = hasher.HashPassword(usuario, nuevaContrasena);
                    usuario.DebeCambiarPassword = debeCambiarPassword;
                    usuario.PasswordActualizadaEn = ahora;
                    usuario.FechaModificacion = ahora;
                    usuario.ModificadoPorUsuarioId = actorUsuarioId;

                    if (!esRelacional)
                    {
                        AvanzarRowVersionEnMemoria(usuario);
                    }

                    var sesionesRevocadas = 0;
                    if (cerrarSesiones)
                    {
                        var sesionesActivas = await db.SesionUsuario
                            .Where(s => s.UsuarioId == usuario.UsuarioId && s.RevocadaUtc == null)
                            .ToListAsync(cancellationToken);

                        foreach (var sesion in sesionesActivas)
                        {
                            sesion.RevocadaUtc = ahora;
                        }
                        sesionesRevocadas = sesionesActivas.Count;
                    }

                    await db.SaveChangesAsync(cancellationToken);
                    if (transaccion is not null)
                    {
                        await transaccion.CommitAsync(cancellationToken);
                    }

                    var mensaje = cerrarSesiones
                        ? "Contraseña restablecida correctamente y sesiones previas revocadas."
                        : "Contraseña restablecida correctamente.";

                    return new CoreRestablecimientoResultado(
                        usuario.UsuarioId,
                        usuario.UsuarioName,
                        usuario.Correo,
                        usuario.DebeCambiarPassword,
                        ahora,
                        usuario.ModificadoPorUsuarioId,
                        sesionesRevocadas,
                        Convert.ToBase64String(usuario.RowVersion),
                        mensaje);
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (transaccion is not null)
                    {
                        try { await transaccion.RollbackAsync(cancellationToken); } catch { }
                    }

                    throw new SeguridadTerritorialException(
                        TipoErrorSeguridadTerritorial.Conflicto,
                        "El usuario fue modificado concurrentemente. Recarga los datos e intenta de nuevo.");
                }
                catch
                {
                    if (transaccion is not null)
                    {
                        try { await transaccion.RollbackAsync(cancellationToken); } catch { }
                    }
                    throw;
                }
                finally
                {
                    if (transaccion is not null)
                    {
                        await transaccion.DisposeAsync();
                    }
                }
            });

            await RegistrarAuditoriaSeguridadAsync(
                tipoOperacion,
                resultado.UsuarioId,
                resultado.Correo,
                actorUsuarioId,
                actorTecnico,
                ambiente,
                motivo,
                "EXITOSO",
                resultado.SesionesRevocadas,
                cerrarSesiones
                    ? "Contraseña restablecida mediante hash oficial y sesiones revocadas."
                    : "Contraseña restablecida mediante hash oficial sin revocar sesiones activas.",
                direccionIp,
                cerrarSesiones,
                debeCambiarPassword,
                cancellationToken);

            return resultado;
        }
        catch (SeguridadTerritorialException ex)
        {
            var codigoResultado = ex.Tipo switch
            {
                TipoErrorSeguridadTerritorial.NoEncontrado => "RECHAZADO_NO_ENCONTRADO",
                TipoErrorSeguridadTerritorial.Conflicto => "RECHAZADO_CONFLICTO",
                TipoErrorSeguridadTerritorial.Prohibido => "RECHAZADO_PROHIBIDO",
                _ => "RECHAZADO_VALIDACION"
            };

            await RegistrarAuditoriaSeguridadAsync(
                tipoOperacion,
                usuarioIdObjetivo,
                correoReferencia,
                actorUsuarioId,
                actorTecnico,
                ambiente,
                motivo,
                codigoResultado,
                sesionesRevocadas: 0,
                ex.Message,
                direccionIp,
                cerrarSesiones,
                debeCambiarPassword,
                cancellationToken);

            throw;
        }
    }

    private static void AvanzarRowVersionEnMemoria(Usuario usuario)
    {
        var rv = usuario.RowVersion is { Length: 8 }
            ? usuario.RowVersion.ToArray()
            : [1, 0, 0, 0, 0, 0, 0, 1];
        unchecked { rv[^1]++; }
        usuario.RowVersion = rv;
    }

    private static string NormalizarMotivoOpcional(string? motivo, string valorPorDefecto)
        => string.IsNullOrWhiteSpace(motivo) ? valorPorDefecto : motivo.Trim();

    private Task RegistrarAuditoriaSeguridadAsync(
        string tipoOperacion,
        int? usuarioIdAfectado,
        string correoAfectado,
        int? actorUsuarioId,
        string? actorTecnico,
        string ambiente,
        string motivo,
        string resultado,
        int sesionesRevocadas,
        string? detalle,
        string? direccionIp,
        bool? cerrarSesiones,
        bool? debeCambiarContrasena,
        CancellationToken cancellationToken)
    {
        if (auditoria is null) return Task.CompletedTask;

        return auditoria.RegistrarAsync(
            new EventoAuditoriaSeguridad(
                Guid.NewGuid(),
                DateTime.UtcNow,
                tipoOperacion,
                usuarioIdAfectado,
                correoAfectado,
                actorUsuarioId,
                actorTecnico,
                ambiente,
                motivo,
                resultado,
                sesionesRevocadas,
                detalle,
                direccionIp,
                cerrarSesiones,
                debeCambiarContrasena),
            cancellationToken);
    }
}

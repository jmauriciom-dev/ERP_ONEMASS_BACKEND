using System.Security.Cryptography;
using System.Data;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Models.DTOs.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Servicios.Seguridad;

public class SeguridadService(ApplicationDbContext db, IPasswordHasher<Usuario> hasher)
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
        return new SesionDto(token, expira, await PerfilAsync(usuario.UsuarioId) ?? throw new InvalidOperationException("Usuario no encontrado."));
    }

    public async Task<UsuarioDto?> PerfilAsync(int usuarioId)
    {
        var usuario = await db.Usuario.AsNoTracking().FirstOrDefaultAsync(u => u.UsuarioId == usuarioId);
        if (usuario is null) return null;
        var roles = await db.UsuarioRol.AsNoTracking()
            .Where(x => x.UsuarioId == usuarioId && x.Rol.Activo)
            .Select(x => x.Rol.Codigo).ToArrayAsync();
        return new UsuarioDto(usuario.UsuarioId, usuario.Correo, usuario.Nombre, usuario.Apellidos, usuario.EstadoCodigo, roles);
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
        var roles = await ValidarRolesAsync(dto.Roles);
        if (roles.Length == 0) throw new InvalidOperationException("Asigna al menos un rol.");
        await VerificarAccesoGeneralDisponibleAsync(roles);
        var usuario = new Usuario
        {
            Correo = correo, UsuarioName = correo, Nombre = dto.Nombre.Trim(), Apellidos = dto.Apellidos.Trim(),
            TipoDocumento = dto.TipoDocumento.Trim(), NumeroDocumento = dto.NumeroDocumento.Trim(),
            EstadoCodigo = "ACTIVO", CreadoPorUsuarioId = actorId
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
}

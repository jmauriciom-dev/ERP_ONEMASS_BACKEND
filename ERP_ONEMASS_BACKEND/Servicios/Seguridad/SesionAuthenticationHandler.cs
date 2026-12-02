using System.Security.Claims;
using System.Text.Encodings.Web;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ERP_ONEMASS_BACKEND.Servicios.Seguridad;

public class SesionAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    ApplicationDbContext db,
    IHostEnvironment? environment = null) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string Esquema = "SesionErp";
    public const string ClaimDebeCambiarPassword = "erp:debe_cambiar_password";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var cabecera = Request.Headers.Authorization.ToString();
        if (!cabecera.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return AuthenticateResult.NoResult();
        var token = cabecera[7..].Trim();
        if (token.Length != 64 || !token.All(Uri.IsHexDigit))
            return AuthenticateResult.Fail("Token inválido.");

        var hash = SeguridadService.HashToken(token);
        var ahora = DateTime.UtcNow;
        var sesion = await db.SesionUsuario.AsNoTracking().Include(x => x.Usuario)
            .FirstOrDefaultAsync(x => x.TokenHash == hash && x.RevocadaUtc == null && x.ExpiraUtc > ahora);
        if (sesion?.Usuario is not { EstadoCodigo: "ACTIVO", Habilitado: true } usuario)
            return AuthenticateResult.Fail("Sesión expirada o usuario inactivo.");

        var roles = await db.UsuarioRol.AsNoTracking()
            .Where(x => x.UsuarioId == usuario.UsuarioId && x.Rol.Activo)
            .Select(x => x.Rol.Codigo).ToArrayAsync();
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, usuario.UsuarioId.ToString()),
            new(ClaimTypes.Name, usuario.Nombre + " " + usuario.Apellidos),
            new(ClaimTypes.Email, usuario.Correo)
        };
        if (usuario.DebeCambiarPassword)
        {
            claims.Add(new Claim(ClaimDebeCambiarPassword, "true"));
        }

        var permitirRolPruebas = environment is null
            || environment.IsDevelopment()
            || environment.IsEnvironment("Testing");

        foreach (var rol in roles)
        {
            if (!permitirRolPruebas &&
                string.Equals(rol, RolesErp.AccesoGeneralPruebas, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            claims.Add(new Claim(ClaimTypes.Role, rol));
        }

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, Esquema));
        return AuthenticateResult.Success(new AuthenticationTicket(principal, Esquema));
    }
}

using System.Security.Claims;

namespace ERP_ONEMASS_BACKEND.Servicios.Seguridad;

/// <summary>
/// Centraliza la restricción de acceso mientras el usuario tenga pendiente
/// un cambio obligatorio de contraseña (<c>DebeCambiarPassword = true</c>).
/// </summary>
public static class PoliticaAccesoCambioPasswordObligatorio
{
    private static readonly string[] RutasLecturaPermitidas =
    [
        "/api/seguridad/me"
    ];

    private static readonly string[] RutasPostPermitidas =
    [
        "/api/seguridad/logout",
        "/api/seguridad/cambiar-contrasena-obligatorio"
    ];

    public static bool DebeBloquearSolicitud(PathString ruta, string metodo, ClaimsPrincipal? usuario)
    {
        if (usuario?.Identity?.IsAuthenticated != true)
        {
            return false;
        }

        if (!usuario.HasClaim(SesionAuthenticationHandler.ClaimDebeCambiarPassword, "true"))
        {
            return false;
        }

        if (!ruta.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (metodo is "GET" or "HEAD" &&
            ruta.StartsWithSegments("/api/salud", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var pathNormalizado = (ruta.Value ?? string.Empty).TrimEnd('/');

        if (metodo is "GET" or "HEAD" &&
            RutasLecturaPermitidas.Any(r => string.Equals(pathNormalizado, r, StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        if (string.Equals(metodo, "POST", StringComparison.OrdinalIgnoreCase) &&
            RutasPostPermitidas.Any(r => string.Equals(pathNormalizado, r, StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        return true;
    }
}

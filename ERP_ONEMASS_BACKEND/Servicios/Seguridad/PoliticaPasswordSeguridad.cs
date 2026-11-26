namespace ERP_ONEMASS_BACKEND.Servicios.Seguridad;

public static class PoliticaPasswordSeguridad
{
    public const int LongitudMinima = 12;
    public const int LongitudMaxima = 64;
    public const int LongitudMinimaMotivo = 5;
    public const int LongitudMaximaMotivo = 500;

    public static void ValidarNuevaContrasena(string? nuevaContrasena, string? confirmacion)
    {
        if (string.IsNullOrEmpty(nuevaContrasena) || string.IsNullOrWhiteSpace(nuevaContrasena))
        {
            throw new SeguridadTerritorialException(
                TipoErrorSeguridadTerritorial.DatosInvalidos,
                "La nueva contraseña es obligatoria y no puede estar vacía ni contener solo espacios.");
        }

        if (nuevaContrasena.Length < LongitudMinima)
        {
            throw new SeguridadTerritorialException(
                TipoErrorSeguridadTerritorial.DatosInvalidos,
                $"La nueva contraseña debe tener al menos {LongitudMinima} caracteres.");
        }

        if (nuevaContrasena.Length > LongitudMaxima)
        {
            throw new SeguridadTerritorialException(
                TipoErrorSeguridadTerritorial.DatosInvalidos,
                $"La nueva contraseña no puede superar los {LongitudMaxima} caracteres.");
        }

        if (confirmacion is null || !string.Equals(nuevaContrasena, confirmacion, StringComparison.Ordinal))
        {
            throw new SeguridadTerritorialException(
                TipoErrorSeguridadTerritorial.DatosInvalidos,
                "La nueva contraseña y su confirmación no coinciden.");
        }
    }

    public static string ValidarMotivo(string? motivo)
    {
        var limpio = (motivo ?? string.Empty).Trim();
        if (limpio.Length < LongitudMinimaMotivo)
        {
            throw new SeguridadTerritorialException(
                TipoErrorSeguridadTerritorial.DatosInvalidos,
                $"El motivo de recuperación es obligatorio y debe tener al menos {LongitudMinimaMotivo} caracteres.");
        }

        if (limpio.Length > LongitudMaximaMotivo)
        {
            throw new SeguridadTerritorialException(
                TipoErrorSeguridadTerritorial.DatosInvalidos,
                $"El motivo de recuperación no puede superar los {LongitudMaximaMotivo} caracteres.");
        }

        return limpio;
    }
}

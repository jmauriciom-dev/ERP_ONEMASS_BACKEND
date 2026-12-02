namespace ERP_ONEMASS_BACKEND.Servicios.Seguridad;

public static class PoliticaPasswordSeguridad
{
    public const int LongitudMinima = 12;
    public const int LongitudMaxima = 64;
    public const int LongitudMinimaMotivo = 5;
    public const int LongitudMaximaMotivo = 500;

    public static void ValidarContrasenaUnica(
        string? contrasena,
        string? usuarioName = null,
        string? correo = null)
    {
        if (string.IsNullOrEmpty(contrasena) || string.IsNullOrWhiteSpace(contrasena))
        {
            throw new SeguridadTerritorialException(
                TipoErrorSeguridadTerritorial.DatosInvalidos,
                "La contraseña es obligatoria y no puede estar vacía ni contener solo espacios.");
        }

        if (!string.Equals(contrasena, contrasena.Trim(), StringComparison.Ordinal))
        {
            throw new SeguridadTerritorialException(
                TipoErrorSeguridadTerritorial.DatosInvalidos,
                "La contraseña no puede contener espacios al inicio ni al final.");
        }

        if (contrasena.Length < LongitudMinima)
        {
            throw new SeguridadTerritorialException(
                TipoErrorSeguridadTerritorial.DatosInvalidos,
                $"La contraseña debe tener al menos {LongitudMinima} caracteres.");
        }

        if (contrasena.Length > LongitudMaxima)
        {
            throw new SeguridadTerritorialException(
                TipoErrorSeguridadTerritorial.DatosInvalidos,
                $"La contraseña no puede superar los {LongitudMaxima} caracteres.");
        }

        if (!contrasena.Any(char.IsUpper))
        {
            throw new SeguridadTerritorialException(
                TipoErrorSeguridadTerritorial.DatosInvalidos,
                "La contraseña debe incluir al menos una letra mayúscula.");
        }

        if (!contrasena.Any(char.IsLower))
        {
            throw new SeguridadTerritorialException(
                TipoErrorSeguridadTerritorial.DatosInvalidos,
                "La contraseña debe incluir al menos una letra minúscula.");
        }

        if (!contrasena.Any(char.IsDigit))
        {
            throw new SeguridadTerritorialException(
                TipoErrorSeguridadTerritorial.DatosInvalidos,
                "La contraseña debe incluir al menos un número.");
        }

        if (!contrasena.Any(c => !char.IsLetterOrDigit(c) && !char.IsWhiteSpace(c)))
        {
            throw new SeguridadTerritorialException(
                TipoErrorSeguridadTerritorial.DatosInvalidos,
                "La contraseña debe incluir al menos un carácter especial.");
        }

        ValidarContraIdentidad(contrasena, usuarioName, correo);
    }

    public static void ValidarContraIdentidad(
        string contrasena,
        string? usuarioName,
        string? correo)
    {
        if (string.IsNullOrEmpty(contrasena))
        {
            return;
        }

        var userLimpio = usuarioName?.Trim();
        if (!string.IsNullOrWhiteSpace(userLimpio) &&
            userLimpio.Length >= 3 &&
            contrasena.Contains(userLimpio, StringComparison.OrdinalIgnoreCase))
        {
            throw new SeguridadTerritorialException(
                TipoErrorSeguridadTerritorial.DatosInvalidos,
                "La contraseña no puede contener el nombre de usuario.");
        }

        var correoLimpio = correo?.Trim();
        if (!string.IsNullOrWhiteSpace(correoLimpio))
        {
            if (correoLimpio.Length >= 3 &&
                contrasena.Contains(correoLimpio, StringComparison.OrdinalIgnoreCase))
            {
                throw new SeguridadTerritorialException(
                    TipoErrorSeguridadTerritorial.DatosInvalidos,
                    "La contraseña no puede contener el correo electrónico del usuario.");
            }

            var indiceArroba = correoLimpio.IndexOf('@');
            if (indiceArroba >= 3)
            {
                var parteLocal = correoLimpio[..indiceArroba];
                if (contrasena.Contains(parteLocal, StringComparison.OrdinalIgnoreCase))
                {
                    throw new SeguridadTerritorialException(
                        TipoErrorSeguridadTerritorial.DatosInvalidos,
                        "La contraseña no puede contener la parte inicial del correo del usuario.");
                }
            }
        }
    }

    public static void ValidarNuevaContrasena(
        string? nuevaContrasena,
        string? confirmacion,
        string? usuarioName = null,
        string? correo = null)
    {
        ValidarContrasenaUnica(nuevaContrasena, usuarioName, correo);

        if (string.IsNullOrEmpty(confirmacion))
        {
            throw new SeguridadTerritorialException(
                TipoErrorSeguridadTerritorial.DatosInvalidos,
                "La confirmación de la nueva contraseña es obligatoria.");
        }

        if (!string.Equals(nuevaContrasena, confirmacion, StringComparison.Ordinal))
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

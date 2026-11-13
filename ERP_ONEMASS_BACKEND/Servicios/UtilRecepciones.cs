using System.Globalization;

namespace ERP_ONEMASS_BACKEND.Servicios;

public static class HoraPeru
{
    private static readonly TimeZoneInfo Zona = BuscarZona();

    private static TimeZoneInfo BuscarZona()
    {
        foreach (var id in new[] { "America/Lima", "SA Pacific Standard Time" })
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
            catch (TimeZoneNotFoundException) { }
            catch (InvalidTimeZoneException) { }
        }

        return TimeZoneInfo.CreateCustomTimeZone("PET", TimeSpan.FromHours(-5), "Perú", "Perú");
    }

    public static DateTime Ahora() => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Zona);

    public static DateOnly Hoy() => DateOnly.FromDateTime(Ahora());

    /// <summary>Lleva una fecha a hora de Lima. Si no trae zona, se asume que ya es de Lima.</summary>
    public static DateTime ALima(DateTime valor) => valor.Kind switch
    {
        DateTimeKind.Utc => TimeZoneInfo.ConvertTimeFromUtc(valor, Zona),
        DateTimeKind.Local => TimeZoneInfo.ConvertTimeFromUtc(valor.ToUniversalTime(), Zona),
        _ => valor
    };
}

public static class UtilTexto
{
    public static string Recortar(string texto, int max)
        => texto.Length <= max ? texto : texto[..max];

    public static DateOnly ParsearFecha(string? texto, string campo)
    {
        if (!DateOnly.TryParseExact(texto?.Trim(), "yyyy-MM-dd",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha))
            throw new InvalidOperationException($"{campo} debe tener el formato aaaa-mm-dd.");

        return fecha;
    }

    public static DateOnly? ParsearFechaOpcional(string? texto, string campo)
        => string.IsNullOrWhiteSpace(texto) ? null : ParsearFecha(texto, campo);

    public static string Fecha(DateOnly fecha)
        => fecha.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
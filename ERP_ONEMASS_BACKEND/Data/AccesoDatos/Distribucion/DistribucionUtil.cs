namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Distribucion
{
    internal static class DistribucionUtil
    {
        // Fecha de hoy en Perú (UTC-5), porque el servidor de Azure trabaja en UTC.
        public static DateOnly HoyPeru() => DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-5));

        public static string? Normalizar(string? texto)
            => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();

        public static string Truncar(string texto, int maximo)
            => texto.Length <= maximo ? texto : texto[..maximo];

        // Siguiente número: prefijo + secuencia (PR-2026-0001). 'digitos' = ancho de la secuencia.
        public static string SiguienteNumero(string prefijo, string? ultimoNumero, int digitos = 4)
        {
            var siguiente = 1;
            if (ultimoNumero is not null && int.TryParse(ultimoNumero[prefijo.Length..], out var n))
            {
                siguiente = n + 1;
            }
            return $"{prefijo}{siguiente.ToString().PadLeft(digitos, '0')}";
        }
    }
}

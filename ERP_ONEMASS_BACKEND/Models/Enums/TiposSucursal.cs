namespace ERP_ONEMASS_BACKEND.Models.Enums
{
    /// <summary>
    /// Catálogo centralizado de tipos válidos de Sucursal (Fase 1 multisucursal).
    /// </summary>
    public static class TiposSucursal
    {
        public const string Tienda = "TIENDA";
        public const string Cedi = "CEDI";
        public const string Administrativa = "ADMINISTRATIVA";

        private static readonly string[] Permitidos =
        [
            Tienda,
            Cedi,
            Administrativa
        ];

        public static IReadOnlyList<string> ObtenerPermitidos() => Permitidos;

        public static string Normalizar(string? tipoSucursal)
            => string.IsNullOrWhiteSpace(tipoSucursal)
                ? string.Empty
                : tipoSucursal.Trim().ToUpperInvariant();

        public static bool EsValido(string? tipoSucursal)
        {
            var normalizado = Normalizar(tipoSucursal);
            return Permitidos.Contains(normalizado, StringComparer.Ordinal);
        }

        public static bool SonIguales(string? tipoA, string? tipoB)
            => string.Equals(Normalizar(tipoA), Normalizar(tipoB), StringComparison.Ordinal);
    }
}

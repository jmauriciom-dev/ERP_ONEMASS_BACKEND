namespace ERP_ONEMASS_BACKEND.Models.Enums
{
    /// <summary>
    /// Catálogo de referencia de tipos funcionales de Almacén dentro de una Sucursal.
    /// En Fase 1 se mantiene únicamente como catálogo de referencia y no restringe
    /// registros históricos como CENTRAL o SUR.
    /// </summary>
    public static class TiposAlmacen
    {
        public const string Cedi = "CEDI";
        public const string Venta = "VENTA";
        public const string Reserva = "RESERVA";
        public const string Recepcion = "RECEPCION";
        public const string Merma = "MERMA";
        public const string Cuarentena = "CUARENTENA";
        public const string Transito = "TRANSITO";

        private static readonly string[] Catalogo =
        [
            Cedi,
            Venta,
            Reserva,
            Recepcion,
            Merma,
            Cuarentena,
            Transito
        ];

        public static IReadOnlyList<string> ObtenerPermitidos() => Catalogo;

        public static string Normalizar(string? tipoAlmacen)
            => string.IsNullOrWhiteSpace(tipoAlmacen)
                ? string.Empty
                : tipoAlmacen.Trim().ToUpperInvariant();

        public static bool EsTipoNormalizado(string? tipoAlmacen)
        {
            var normalizado = Normalizar(tipoAlmacen);
            return Catalogo.Contains(normalizado, StringComparer.Ordinal);
        }

        public static bool SonIguales(string? tipoA, string? tipoB)
            => string.Equals(Normalizar(tipoA), Normalizar(tipoB), StringComparison.Ordinal);
    }
}

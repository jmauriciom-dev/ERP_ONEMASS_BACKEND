namespace ERP_ONEMASS_BACKEND.Models.Enums;

public static class NotasCreditoDebitoConstantes
{
    public const string AmbitoVenta = "VENTA";
    public const string AmbitoCompra = "COMPRA";

    public const string TipoNotaCredito = "NOTA_CREDITO";
    public const string TipoNotaDebito = "NOTA_DEBITO";

    public const string SunatTipoNotaCredito = "07";
    public const string SunatTipoNotaDebito = "08";

    public const string EstadoBorrador = "BORRADOR";
    public const string EstadoEmitida = "EMITIDA";
    public const string EstadoAplicada = "APLICADA";
    public const string EstadoContabilizada = "CONTABILIZADA";
    public const string EstadoRevertida = "REVERTIDA";
    public const string EstadoAnulada = "ANULADA";

    public const string EstadoAplicacionAplicada = "APLICADA";
    public const string EstadoAplicacionRevertida = "REVERTIDA";

    /// <summary>
    /// Catálogo N° 09 SUNAT (Anexo N° 8 - R.S. N° 097-2012/SUNAT y modificatorias):
    /// Tipos de Nota de Crédito electrónica.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> Catalogo09MotivosNotaCredito =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["01"] = "Anulación de la operación",
            ["02"] = "Anulación por error en el RUC",
            ["03"] = "Corrección por error en la descripción",
            ["04"] = "Descuento global",
            ["05"] = "Descuento por ítem",
            ["06"] = "Devolución total",
            ["07"] = "Devolución por ítem",
            ["08"] = "Bonificación",
            ["09"] = "Disminución en el valor",
            ["10"] = "Otros conceptos"
        };

    /// <summary>
    /// Catálogo N° 10 SUNAT (Anexo N° 8 - R.S. N° 097-2012/SUNAT y modificatorias):
    /// Tipos de Nota de Débito electrónica.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> Catalogo10MotivosNotaDebito =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["01"] = "Intereses por mora",
            ["02"] = "Aumento en el valor",
            ["03"] = "Penalidades / otros conceptos"
        };
}

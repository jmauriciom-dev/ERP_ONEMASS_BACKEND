namespace ERP_ONEMASS_BACKEND.Models.Enumeraciones
{
    /// <summary>
    /// Valores de texto del campo OrdenCompra.Estado (la entidad lo guarda como string).
    /// No se usa el enum EstadoOrdenCompra de Estados.cs porque la columna es texto.
    /// </summary>
    public static class EstadoOC
    {
        public const string Borrador = "BORRADOR";
        public const string Emitida = "EMITIDA";
        public const string Enviada = "ENVIADA";
        public const string Anulada = "ANULADA";

        public const string DetallePendiente = "PENDIENTE";
        public const string DetalleAnulado = "ANULADO";
    }
}
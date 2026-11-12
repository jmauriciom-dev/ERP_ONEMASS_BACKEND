namespace ERP_ONEMASS_BACKEND.Models.Enums
{
    // Valores de texto que se guardan en las columnas Estado / Tipo del módulo Compras.

    public static class TipoSolicitudPedido
    {
        public const string Material = "MATERIAL";
        public const string Activo = "ACTIVO";
        public const string Servicio = "SERVICIO";
    }

    public static class EstadoSolicitudPedido
    {
        public const string PendienteAutorizacion = "PENDIENTE_AUTORIZACION";
        public const string Rechazada = "RECHAZADA";
        public const string Aprobada = "APROBADA";
        public const string EnCotizacion = "EN_COTIZACION";
        public const string ConOrdenCompra = "CON_ORDEN_COMPRA";
    }

    public static class EstadoSolicitudCotizacion
    {
        public const string Abierta = "ABIERTA";               // esperando cotizaciones
        public const string Cotizada = "COTIZADA";             // 3 o más cotizaciones registradas
        public const string Seleccionada = "SELECCIONADA";     // proveedor elegido, pendiente del comité
        public const string Adjudicada = "ADJUDICADA";         // comité aprobó al proveedor
        public const string ConOrdenCompra = "CON_ORDEN_COMPRA";
        public const string Anulada = "ANULADA";               // comité rechazó
    }

    public static class EstadoCotizacion
    {
        public const string Registrada = "REGISTRADA";
        public const string Seleccionada = "SELECCIONADA";
        public const string Descartada = "DESCARTADA";
    }
}

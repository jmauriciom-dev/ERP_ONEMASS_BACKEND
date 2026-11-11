namespace ERP_ONEMASS_BACKEND.Models.Enumeraciones
{
    // Valores de texto que se guardan en las columnas Estado / Prioridad del módulo Distribución.

    public static class PrioridadPedido
    {
        public const string Normal = "NORMAL";
        public const string Urgente = "URGENTE";
    }

    public static class EstadoPedidoReposicion
    {
        public const string Registrado = "REGISTRADO";
        public const string CompraRequerida = "COMPRA_REQUERIDA";
        public const string StockConfirmado = "STOCK_CONFIRMADO";
        public const string EnPicking = "EN_PICKING";
        public const string EnEmpaque = "EN_EMPAQUE";
        public const string PorDespachar = "POR_DESPACHAR";
        public const string EnRuta = "EN_RUTA";
        public const string Entregado = "ENTREGADO";
    }

    public static class EstadoHojaPicking
    {
        public const string Generada = "GENERADA";
        public const string EnRecoleccion = "EN_RECOLECCION";
        public const string Completada = "COMPLETADA";
    }

    public static class EstadoRecepcionTienda
    {
        public const string Conforme = "CONFORME";
        public const string ConObservaciones = "CON_OBSERVACIONES";
    }

    // Valores que Distribución escribe en las tablas de transporte (PA.07).
    // Confirma con quien mantiene PA.07 que usa los mismos textos.
    public static class EstadoTransporte
    {
        public const string Programada = "Programada";
        public const string EnRuta = "En ruta";
        public const string Completada = "Completada";
    }
}

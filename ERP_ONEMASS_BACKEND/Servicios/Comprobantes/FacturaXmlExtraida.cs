namespace ERP_ONEMASS_BACKEND.Services.Comprobantes
{
    public class FacturaXmlExtraida
    {
        public string RucEmisor { get; set; }
            = string.Empty;

        public string? RazonSocialEmisor { get; set; }

        public string TipoComprobanteCodigo { get; set; }
            = string.Empty;

        public string Serie { get; set; }
            = string.Empty;

        public string Numero { get; set; }
            = string.Empty;

        public DateOnly FechaEmision { get; set; }

        public string MonedaCodigo { get; set; }
            = string.Empty;

        public string? NumeroOrdenCompra { get; set; }

        public string? NumeroRecepcion { get; set; }

        public decimal Subtotal { get; set; }

        public decimal Impuesto { get; set; }

        public decimal ImporteTotal { get; set; }

        public List<FacturaXmlDetalleExtraido> Detalles
        {
            get;
            set;
        } = new();
    }

    public class FacturaXmlDetalleExtraido
    {
        public string CodigoProducto { get; set; }
            = string.Empty;

        public string Descripcion { get; set; }
            = string.Empty;

        public decimal Cantidad { get; set; }

        public decimal PrecioUnitario { get; set; }

        public decimal ImporteTotal { get; set; }
    }
}
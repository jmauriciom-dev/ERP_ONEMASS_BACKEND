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

        public DateOnly? FechaVencimiento { get; set; }

        public string MonedaCodigo { get; set; }
            = string.Empty;

        public string? NumeroOrdenCompra { get; set; }

        public string? NumeroRecepcion { get; set; }

        public List<string> ReferenciasRecepcion { get; set; } = new();

        public decimal BaseGravada { get; set; }

        public decimal BaseExonerada { get; set; }

        public decimal BaseInafecta { get; set; }

        public decimal DescuentoTotal { get; set; }

        public decimal Subtotal { get; set; }

        public decimal Impuesto { get; set; }

        public decimal ImporteTotal { get; set; }

        public bool ContieneFirmaDigital { get; set; }

        public string EstadoFirmaDigital { get; set; } = "SIN_FIRMA";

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

        public decimal DescuentoLinea { get; set; }

        public decimal PorcentajeImpuesto { get; set; } = 18m;

        public decimal ImporteImpuesto { get; set; }

        public decimal ImporteTotal { get; set; }
    }

    public sealed class CdrXmlExtraido
    {
        public string NombreArchivoXml { get; set; } = string.Empty;

        public string ContenidoXml { get; set; } = string.Empty;

        public long TamanoBytes { get; set; }

        public string HashSha256 { get; set; } = string.Empty;

        public string? RucEmisor { get; set; }

        public string? RucReceptor { get; set; }

        public string? DocumentReferenceId { get; set; }

        public string ResponseCode { get; set; } = string.Empty;

        public string? Description { get; set; }

        public bool ContieneFirmaDigital { get; set; }
    }
}

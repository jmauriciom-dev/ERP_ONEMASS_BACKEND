namespace ERP_ONEMASS_BACKEND.Models.DTOs.Recepciones;

public sealed class SimularFacturaProveedorDto
{
    public string TipoComprobanteCodigo { get; set; } = "FACTURA";

    public string Serie { get; set; } = string.Empty;

    public string Numero { get; set; } = string.Empty;

    public DateOnly FechaEmision { get; set; }

    public string? Observacion { get; set; }

    public string? IdempotencyKey { get; set; }
}

public sealed class FacturaProveedorSimuladaRespuestaDto
{
    public long ComprobanteProveedorId { get; set; }

    public long ValidacionDocumentariaId { get; set; }

    public long OrdenCompraId { get; set; }

    public long RecepcionId { get; set; }

    public string TipoComprobanteCodigo { get; set; } = string.Empty;

    public string Serie { get; set; } = string.Empty;

    public string Numero { get; set; } = string.Empty;

    public string MonedaCodigo { get; set; } = string.Empty;

    public decimal Subtotal { get; set; }

    public decimal Impuesto { get; set; }

    public decimal ImporteTotal { get; set; }

    public string ResultadoValidacion { get; set; } = string.Empty;

    public string TipoResultado { get; set; } = string.Empty;

    public string Mensaje { get; set; } = string.Empty;
}

using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Integraciones;

public sealed class FacturaProveedorNormalizadaDto
{
    public string CanalOrigen { get; set; } = "XML"; // "XML" | "SIMULADOR"
    public bool EsDocumentoSimulado { get; set; }
    public string RucEmisor { get; set; } = string.Empty;
    public int? ProveedorIdSolicitado { get; set; }
    public string? RazonSocialEmisor { get; set; }
    public string TipoComprobanteCodigo { get; set; } = "FACTURA";
    public string Serie { get; set; } = string.Empty;
    public string Numero { get; set; } = string.Empty;
    public DateOnly FechaEmision { get; set; }
    public DateOnly? FechaVencimiento { get; set; }
    public string MonedaCodigo { get; set; } = "PEN";
    public decimal? TipoCambioSolicitado { get; set; }
    public decimal BaseGravada { get; set; }
    public decimal BaseExonerada { get; set; }
    public decimal BaseInafecta { get; set; }
    public decimal Subtotal { get; set; }
    public decimal DescuentoTotal { get; set; }
    public decimal Impuesto { get; set; }
    public decimal ImporteTotal { get; set; }
    public string? NumeroOrdenCompraReferencia { get; set; }
    public List<string> ReferenciasRecepcion { get; set; } = [];
    public long? OrdenCompraIdSolicitada { get; set; }
    public List<long> RecepcionIdsSolicitadas { get; set; } = [];
    public int? SucursalIdSolicitada { get; set; }
    public List<FacturaProveedorNormalizadaLineaDto> Lineas { get; set; } = [];

    // Metadatos XML/CDR (null en canal SIMULADOR)
    public string? NombreArchivoXml { get; set; }
    public string? ContenidoXmlOriginal { get; set; }
    public long? TamanoBytesXml { get; set; }
    public string? HashSha256Xml { get; set; }
    public bool ContieneFirmaDigital { get; set; }
    public string EstadoFirmaDigital { get; set; } = "NO_APLICA";

    public string? NombreArchivoCdr { get; set; }
    public string? ContenidoCdrOriginal { get; set; }
    public long? TamanoBytesCdr { get; set; }
    public string? HashSha256Cdr { get; set; }
    public string? CodigoRespuestaCdr { get; set; }
    public string? DescripcionRespuestaCdr { get; set; }
    public string EstadoSunatCdr { get; set; } = "NO_APLICA";
}

public sealed class FacturaProveedorNormalizadaLineaDto
{
    public int NumeroLinea { get; set; }
    public string CodigoProducto { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public decimal Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
    public decimal Descuento { get; set; }
    public decimal Subtotal { get; set; }
    public decimal PorcentajeImpuesto { get; set; } = 18m;
    public decimal ImporteImpuesto { get; set; }
    public decimal ImporteTotal { get; set; }
    public long? RecepcionDetalleIdSolicitado { get; set; }
}

public sealed class SimularFacturaDualDto
{
    public string RucProveedor { get; set; } = string.Empty;
    public int? ProveedorId { get; set; }
    public string TipoComprobanteCodigo { get; set; } = "FACTURA";

    [Required]
    [MaxLength(10)]
    public string Serie { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    public string Numero { get; set; } = string.Empty;

    public DateOnly FechaEmision { get; set; }
    public DateOnly? FechaVencimiento { get; set; }
    public string MonedaCodigo { get; set; } = "PEN";
    public decimal? TipoCambio { get; set; }
    public decimal BaseGravada { get; set; }
    public decimal BaseExonerada { get; set; }
    public decimal BaseInafecta { get; set; }
    public decimal Subtotal { get; set; }
    public decimal DescuentoTotal { get; set; }
    public decimal Impuesto { get; set; }
    public decimal ImporteTotal { get; set; }
    public long? OrdenCompraId { get; set; }
    public List<long>? RecepcionIds { get; set; }
    public long? RecepcionId { get; set; }
    public int? SucursalId { get; set; }
    public string? Observacion { get; set; }
    public List<SimularFacturaDualLineaDto> Lineas { get; set; } = [];
}

public sealed class SimularFacturaDualLineaDto
{
    public string CodigoProducto { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public decimal Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
    public decimal Descuento { get; set; }
    public decimal Subtotal { get; set; }
    public decimal PorcentajeImpuesto { get; set; } = 18m;
    public decimal ImporteImpuesto { get; set; }
    public decimal ImporteTotal { get; set; }
    public long? RecepcionDetalleId { get; set; }
}

public sealed class SimularXmlFormularioMetadata
{
    public long? OrdenCompraId { get; set; }
    public string? RecepcionIds { get; set; } // CSV o lista simple opcional
    public int? SucursalId { get; set; }
    public decimal? TipoCambio { get; set; }
}

public sealed class ConfirmarSimulacionFacturaDto
{
    [Required]
    [MaxLength(64)]
    public string HashContenidoValidado { get; set; } = string.Empty;

    [MaxLength(150)]
    public string? IdempotencyKey { get; set; }

    public int? SucursalId { get; set; }
}

public sealed class DiferenciaSimulacionFacturaDto
{
    public string Codigo { get; set; } = string.Empty;
    public string Severidad { get; set; } = "ERROR"; // "ERROR" | "OBSERVACION" | "ADVERTENCIA"
    public string Campo { get; set; } = string.Empty;
    public string Mensaje { get; set; } = string.Empty;
    public string? ValorEsperado { get; set; }
    public string? ValorDocumento { get; set; }
}

public sealed class SimulacionLineaValidadaDto
{
    public int NumeroLinea { get; set; }
    public string CodigoProducto { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public int? ProductoId { get; set; }
    public string? ProductoNombre { get; set; }
    public long? OrdenCompraDetalleId { get; set; }
    public long? RecepcionId { get; set; }
    public long? RecepcionDetalleId { get; set; }
    public decimal CantidadDocumento { get; set; }
    public decimal? SaldoPendienteRecepcion { get; set; }
    public decimal? CantidadOrdenadaOc { get; set; }
    public decimal PrecioDocumento { get; set; }
    public decimal? PrecioOrdenCompra { get; set; }
    public decimal Subtotal { get; set; }
    public decimal PorcentajeImpuesto { get; set; }
    public decimal ImporteImpuesto { get; set; }
    public decimal ImporteTotal { get; set; }
    public bool CoincideCantidadExacta { get; set; }
    public bool ExcedeSaldoRecepcion { get; set; }
    public bool CoincidePrecio { get; set; }
}

public sealed class RecepcionPendienteFacturacionLineaDto
{
    public long RecepcionDetalleId { get; set; }
    public long OrdenCompraDetalleId { get; set; }
    public int NumeroLinea { get; set; }
    public int ProductoId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string ProductoNombre { get; set; } = string.Empty;
    public decimal CantidadAceptada { get; set; }
    public decimal CantidadFacturada { get; set; }
    public decimal SaldoPendienteFacturar { get; set; }
    public decimal PrecioUnitarioOc { get; set; }
    public decimal PorcentajeImpuesto { get; set; }
}

public sealed class RecepcionPendienteFacturacionDto
{
    public long RecepcionId { get; set; }
    public string Numero { get; set; } = string.Empty;
    public string Guia { get; set; } = string.Empty;
    public int? SucursalId { get; set; }
    public string? SucursalNombre { get; set; }
    public long OrdenCompraId { get; set; }
    public string NumeroOrdenCompra { get; set; } = string.Empty;
    public int ProveedorId { get; set; }
    public string ProveedorRuc { get; set; } = string.Empty;
    public string ProveedorRazonSocial { get; set; } = string.Empty;
    public string MonedaCodigo { get; set; } = "PEN";
    public decimal TipoCambioOc { get; set; } = 1m;
    public DateTime FechaLlegada { get; set; }
    public DateTime? FechaCierre { get; set; }
    public string EstadoRecepcion { get; set; } = "Conforme";
    public string EstadoFacturacion { get; set; } = "PENDIENTE_FACTURA"; // "PENDIENTE_FACTURA" | "FACTURADA_PARCIAL"
    public decimal CantidadAceptadaTotal { get; set; }
    public decimal CantidadFacturadaTotal { get; set; }
    public decimal SaldoPendienteTotal { get; set; }
    public decimal ValorPendienteEstimado { get; set; }
    public List<RecepcionPendienteFacturacionLineaDto> Lineas { get; set; } = [];
}

public sealed class SimulacionFacturaProveedorRespuestaDto
{
    public Guid SimulacionId { get; set; }
    public string HashContenidoValidado { get; set; } = string.Empty;
    public string CanalOrigen { get; set; } = "XML";
    public bool EsDocumentoSimulado { get; set; }
    public string EstadoSimulacion { get; set; } = "VIGENTE";
    public DateTime ExpiraEnUtc { get; set; }

    public int? ProveedorId { get; set; }
    public string RucEmisor { get; set; } = string.Empty;
    public string? RazonSocialProveedor { get; set; }
    public bool ProveedorValido { get; set; }

    public bool DuplicadoPorHash { get; set; }
    public bool DuplicadoPorSerieNumero { get; set; }
    public string TipoComprobanteCodigo { get; set; } = string.Empty;
    public string Serie { get; set; } = string.Empty;
    public string Numero { get; set; } = string.Empty;
    public DateOnly FechaEmision { get; set; }
    public DateOnly? FechaVencimiento { get; set; }

    public int? SucursalId { get; set; }
    public string? SucursalNombre { get; set; }
    public long? OrdenCompraId { get; set; }
    public string? NumeroOrdenCompra { get; set; }
    public List<long> RecepcionIds { get; set; } = [];
    public List<string> NumerosRecepcion { get; set; } = [];
    public List<RecepcionPendienteFacturacionDto> RecepcionesPropuestas { get; set; } = [];

    public string MonedaCodigo { get; set; } = "PEN";
    public decimal TipoCambio { get; set; } = 1m;
    public decimal BaseGravada { get; set; }
    public decimal BaseExonerada { get; set; }
    public decimal BaseInafecta { get; set; }
    public decimal Subtotal { get; set; }
    public decimal DescuentoTotal { get; set; }
    public decimal Impuesto { get; set; }
    public decimal ImporteTotal { get; set; }
    public decimal ImporteTotalMonedaBase { get; set; }

    public bool IgvValido { get; set; }
    public bool TotalesCuadran { get; set; }
    public bool CantidadesValidas { get; set; }
    public bool PreciosCoinciden { get; set; }
    public bool EsFacturacionParcial { get; set; }
    public string ResultadoEsperadoTresVias { get; set; } = "PENDIENTE";
    public bool PuedeConfirmar { get; set; }

    // Seguridad/Evidencia XML y CDR
    public string? NombreArchivoXml { get; set; }
    public long? TamanoBytesXml { get; set; }
    public string? HashSha256Xml { get; set; }
    public bool ContieneFirmaDigital { get; set; }
    public string EstadoFirmaDigital { get; set; } = "NO_APLICA";
    public bool FirmaDigitalVerificadaCriptograficamente => false;

    public string? NombreArchivoCdr { get; set; }
    public long? TamanoBytesCdr { get; set; }
    public string? HashSha256Cdr { get; set; }
    public string? CodigoRespuestaCdr { get; set; }
    public string? DescripcionRespuestaCdr { get; set; }
    public string EstadoSunatCdr { get; set; } = "NO_APLICA";
    public bool FirmaCdrVerificadaCriptograficamente => false;

    public List<SimulacionLineaValidadaDto> Lineas { get; set; } = [];
    public List<DiferenciaSimulacionFacturaDto> Diferencias { get; set; } = [];
    public List<string> Observaciones { get; set; } = [];
}

public sealed class ConfirmacionFacturaProveedorRespuestaDto
{
    public Guid SimulacionId { get; set; }
    public long ComprobanteProveedorId { get; set; }
    public long? DocumentoProveedorRecibidoId { get; set; }
    public string TipoComprobanteCodigo { get; set; } = string.Empty;
    public string Serie { get; set; } = string.Empty;
    public string Numero { get; set; } = string.Empty;
    public string SerieNumero { get; set; } = string.Empty;
    public string CanalOrigen { get; set; } = string.Empty;
    public bool EsDocumentoSimulado { get; set; }
    public int? SucursalId { get; set; }
    public long? OrdenCompraId { get; set; }
    public long? RecepcionPrincipalId { get; set; }
    public List<long> RecepcionIds { get; set; } = [];
    public string Estado { get; set; } = "PENDIENTE_VALIDACION";
    public string EstadoValidacionDocumentaria { get; set; } = "PENDIENTE";
    public string EstadoSunatCdr { get; set; } = "NO_APLICA";
    public string EstadoFirmaDigital { get; set; } = "NO_APLICA";
    public string SiguienteAccion { get; set; } = "VALIDAR_TRES_VIAS";
    public string RutaSiguienteAccion { get; set; } = string.Empty;
    public bool EsIdempotente { get; set; }
    public string Mensaje { get; set; } = string.Empty;
}

public sealed class AdjuntarCdrRespuestaDto
{
    public long DocumentoProveedorRecibidoId { get; set; }
    public long? ComprobanteProveedorId { get; set; }
    public string NombreArchivoCdr { get; set; } = string.Empty;
    public long TamanoBytesCdr { get; set; }
    public string HashSha256Cdr { get; set; } = string.Empty;
    public string? CodigoRespuestaCdr { get; set; }
    public string? DescripcionRespuestaCdr { get; set; }
    public string EstadoSunatCdr { get; set; } = string.Empty;
    public bool FirmaCdrVerificadaCriptograficamente => false;
    public DateTime FechaAdjuntoCdrUtc { get; set; }
    public string Mensaje { get; set; } = string.Empty;
}

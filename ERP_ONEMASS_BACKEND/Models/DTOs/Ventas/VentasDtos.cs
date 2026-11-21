using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Ventas;

public sealed class CrearClienteDto
{
    [Required, StringLength(20)]
    public string TipoDocumento { get; init; } = "RUC";

    [Required, StringLength(20, MinimumLength = 8)]
    public string NumeroDocumento { get; init; } = string.Empty;

    [Required, StringLength(200, MinimumLength = 2)]
    public string RazonSocial { get; init; } = string.Empty;

    [StringLength(150)]
    public string? NombreComercial { get; init; }

    [StringLength(250)]
    public string? Direccion { get; init; }

    [EmailAddress, StringLength(120)]
    public string? Correo { get; init; }

    [StringLength(30)]
    public string? Telefono { get; init; }

    [Required, RegularExpression("^[A-Z]{3}$")]
    public string MonedaCodigo { get; init; } = "PEN";

    [Range(1, int.MaxValue)]
    public int? CondicionPagoId { get; init; }

    [Range(0, 999999999.99)]
    public decimal LimiteCredito { get; init; }
}

public sealed record ClienteDto(
    int ClienteId,
    string TipoDocumento,
    string NumeroDocumento,
    string RazonSocial,
    string? NombreComercial,
    string? Direccion,
    string? Correo,
    string? Telefono,
    string MonedaCodigo,
    int? CondicionPagoId,
    decimal LimiteCredito,
    bool Habilitado,
    string RowVersion);

public sealed class CrearVentaLineaDto
{
    [Range(1, int.MaxValue)]
    public int ProductoId { get; init; }

    [Range(0.0001, 999999999)]
    public decimal Cantidad { get; init; }

    [Range(0.0001, 999999999)]
    public decimal PrecioUnitario { get; init; }

    [Range(0, 999999999)]
    public decimal Descuento { get; init; }

    public bool AfectoIgv { get; init; } = true;
}

public sealed class CrearVentaDto
{
    [Range(1, int.MaxValue)]
    public int ClienteId { get; init; }

    [Range(1, int.MaxValue)]
    public int AlmacenId { get; init; }

    [Range(1, int.MaxValue)]
    public int CondicionPagoId { get; init; }

    [Required, StringLength(10)]
    public string TipoComprobanteCodigo { get; init; } = "FACTURA";

    [Required, StringLength(10, MinimumLength = 1)]
    public string Serie { get; init; } = "F001";

    [Required, StringLength(20, MinimumLength = 1)]
    public string Numero { get; init; } = string.Empty;

    [Required, RegularExpression("^[A-Z]{3}$")]
    public string MonedaCodigo { get; init; } = "PEN";

    [Range(0.000001, 1000)]
    public decimal? TipoCambio { get; init; }

    public DateOnly? FechaVenta { get; init; }

    public bool EsAnticipo { get; init; }

    [StringLength(300)]
    public string? Observacion { get; init; }

    [Required, MinLength(1)]
    public List<CrearVentaLineaDto> Lineas { get; init; } = [];
}

public sealed class AnularVentaDto
{
    [Required]
    public string RowVersion { get; init; } = string.Empty;

    [StringLength(250)]
    public string? Motivo { get; init; }
}

public sealed record VentaDetalleDto(
    long VentaDetalleId,
    int NumeroLinea,
    int ProductoId,
    string? Sku,
    string? ProductoNombre,
    int AlmacenId,
    decimal Cantidad,
    decimal PrecioUnitario,
    decimal Descuento,
    decimal Subtotal,
    decimal Impuesto,
    decimal ImporteTotal,
    int? MovimientoInventarioId,
    int? KardexId,
    long? KardexValorizadoId);

public sealed record ComprobanteVentaDto(
    long ComprobanteVentaId,
    long VentaId,
    int ClienteId,
    string ClienteRazonSocial,
    int SucursalId,
    int CondicionPagoId,
    string CondicionPagoCodigo,
    bool EsContado,
    string TipoComprobanteCodigo,
    string Serie,
    string Numero,
    DateOnly FechaEmision,
    string MonedaCodigo,
    decimal TipoCambio,
    decimal Subtotal,
    decimal Descuento,
    decimal Impuesto,
    decimal ImporteTotal,
    string Estado,
    long? ComprobanteReferenciaId,
    long? AsientoReconocimientoId,
    string RowVersion);

public sealed record VentaDto(
    long VentaId,
    string Codigo,
    int ClienteId,
    string ClienteRazonSocial,
    int SucursalId,
    int AlmacenId,
    int CondicionPagoId,
    string CondicionPagoCodigo,
    bool EsContado,
    string MonedaCodigo,
    decimal TipoCambio,
    DateOnly FechaVenta,
    decimal Subtotal,
    decimal Descuento,
    decimal Impuesto,
    decimal ImporteTotal,
    bool EsAnticipo,
    string Estado,
    long? AsientoCostoVentaId,
    string? Observacion,
    string RowVersion,
    ComprobanteVentaDto? Comprobante,
    List<VentaDetalleDto> Detalles);

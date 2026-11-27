using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;

// =========================================================
// FASE 5B — NOTAS DE CRÉDITO Y DÉBITO (REQUESTS SIN CAMPOS DE AUDITORÍA/ESTADO/TOTALES)
// =========================================================

public sealed class NotaCreditoDebitoFiltroDto
{
    public string? Ambito { get; init; }
    public string? TipoNota { get; init; }
    public string? Estado { get; init; }
    public int? SucursalId { get; init; }
    public int? ClienteId { get; init; }
    public int? ProveedorId { get; init; }
    public long? ComprobanteVentaOrigenId { get; init; }
    public long? ComprobanteProveedorOrigenId { get; init; }
    public DateOnly? FechaDesde { get; init; }
    public DateOnly? FechaHasta { get; init; }
    public string? SerieNumero { get; init; }
    public int Pagina { get; init; } = 1;
    public int TamanoPagina { get; init; } = 20;
}

public sealed class NotaCreditoDebitoLineaInputDto
{
    [Range(1, int.MaxValue)]
    public int? ProductoId { get; set; }

    [Range(1, int.MaxValue)]
    public int? CuentaContableId { get; set; }

    [Range(1, int.MaxValue)]
    public int? CentroCostoId { get; set; }

    [Required, StringLength(300)]
    public string Descripcion { get; set; } = string.Empty;

    [Range(0.0001, double.MaxValue)]
    public decimal Cantidad { get; set; } = 1m;

    [Range(0, double.MaxValue)]
    public decimal ValorUnitario { get; set; }

    public bool AfectoIgv { get; set; } = true;
}

public sealed class CrearNotaCreditoDebitoDto
{
    [Required, StringLength(10)]
    public string Ambito { get; set; } = string.Empty; // VENTA | COMPRA

    [Required, StringLength(20)]
    public string TipoNota { get; set; } = string.Empty; // NOTA_CREDITO | NOTA_DEBITO

    [Required, StringLength(4)]
    public string CodigoMotivoSunat { get; set; } = string.Empty;

    [Required, StringLength(10)]
    public string Serie { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string Numero { get; set; } = string.Empty;

    [Required]
    public DateOnly FechaEmision { get; set; }

    public DateOnly? FechaContable { get; set; }

    [Range(1, long.MaxValue)]
    public long ComprobanteOrigenId { get; set; }

    [Required, StringLength(300, MinimumLength = 3)]
    public string MotivoSustento { get; set; } = string.Empty;

    [Required, StringLength(3)]
    public string MonedaCodigo { get; set; } = "PEN";

    [Range(0.0001, double.MaxValue)]
    public decimal? TipoCambio { get; set; }

    [Range(0, 100)]
    public decimal? PorcentajeIgv { get; set; }

    [Required, MinLength(1)]
    public List<NotaCreditoDebitoLineaInputDto> Lineas { get; set; } = [];
}

public sealed class EditarNotaCreditoDebitoDto
{
    [Required]
    public string RowVersion { get; set; } = string.Empty;

    [Required, StringLength(4)]
    public string CodigoMotivoSunat { get; set; } = string.Empty;

    [Required, StringLength(10)]
    public string Serie { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string Numero { get; set; } = string.Empty;

    [Required]
    public DateOnly FechaEmision { get; set; }

    public DateOnly? FechaContable { get; set; }

    [Required, StringLength(300, MinimumLength = 3)]
    public string MotivoSustento { get; set; } = string.Empty;

    [Range(0.0001, double.MaxValue)]
    public decimal? TipoCambio { get; set; }

    [Range(0, 100)]
    public decimal? PorcentajeIgv { get; set; }

    [Required, MinLength(1)]
    public List<NotaCreditoDebitoLineaInputDto> Lineas { get; set; } = [];
}

public sealed class EmitirNotaCreditoDebitoDto
{
    [Required]
    public string RowVersion { get; set; } = string.Empty;
}

public sealed class AplicarNotaCreditoDebitoDto
{
    [Required]
    public string RowVersionNota { get; set; } = string.Empty;

    [Range(1, long.MaxValue)]
    public long? CuentaPorCobrarId { get; set; }

    [Range(1, long.MaxValue)]
    public long? CuotaCuentaPorCobrarId { get; set; }

    [Range(1, long.MaxValue)]
    public long? CuentaPorPagarId { get; set; }

    [Range(1, long.MaxValue)]
    public long? CuotaCuentaPorPagarId { get; set; }

    [Required]
    public string RowVersionCuentaOrigen { get; set; } = string.Empty;

    [Range(0.01, double.MaxValue)]
    public decimal? ImporteAplicar { get; set; }

    public DateOnly? FechaAplicacion { get; set; }

    [StringLength(300)]
    public string? Observacion { get; set; }
}

public sealed class ContabilizarNotaCreditoDebitoDto
{
    [Required]
    public string RowVersion { get; set; } = string.Empty;

    public bool AplicarAutomaticamenteSiPendiente { get; set; } = true;
}

public sealed class RevertirNotaCreditoDebitoDto
{
    [Required]
    public string RowVersion { get; set; } = string.Empty;

    [Required, StringLength(300, MinimumLength = 5)]
    public string Motivo { get; set; } = string.Empty;

    public DateOnly? FechaReversion { get; set; }

    [Range(1, int.MaxValue)]
    public int? PeriodoReversionId { get; set; }
}

// =========================================================
// FASE 5B — RESPONSES
// =========================================================

public sealed record NotaCreditoDebitoDetalleDto(
    long NotaCreditoDebitoDetalleId,
    int NumeroLinea,
    int? ProductoId,
    string? ProductoNombre,
    int? CuentaContableId,
    string? CuentaCodigo,
    int? CentroCostoId,
    string? CentroCostoCodigo,
    string Descripcion,
    decimal Cantidad,
    decimal ValorUnitario,
    decimal BaseImponible,
    bool AfectoIgv,
    decimal PorcentajeIgv,
    decimal Igv,
    decimal ImporteTotal);

public sealed record AplicacionNotaCreditoDebitoDto(
    long AplicacionNotaCreditoDebitoId,
    long NotaCreditoDebitoId,
    long? CuentaPorCobrarId,
    long? CuotaCuentaPorCobrarId,
    long? CuentaPorPagarId,
    long? CuotaCuentaPorPagarId,
    DateOnly FechaAplicacion,
    decimal ImporteAplicado,
    decimal SaldoAnterior,
    decimal SaldoPosterior,
    string Estado,
    string? Observacion,
    DateTime FechaCreacion);

public sealed record NotaCreditoDebitoDto(
    long NotaCreditoDebitoId,
    string Codigo,
    string Ambito,
    string TipoNota,
    string TipoComprobanteCodigo,
    string CodigoSunatTipoDocumento,
    string CodigoMotivoSunat,
    string DescripcionMotivoSunat,
    string Serie,
    string Numero,
    DateOnly FechaEmision,
    DateOnly FechaContable,
    int SucursalId,
    string SucursalCodigo,
    int? ClienteId,
    string? ClienteRazonSocial,
    int? ProveedorId,
    string? ProveedorRazonSocial,
    long? ComprobanteVentaOrigenId,
    long? ComprobanteProveedorOrigenId,
    string DocumentoOrigenReferencia,
    long? CuentaPorCobrarOrigenId,
    long? CuentaPorPagarOrigenId,
    string MotivoSustento,
    string MonedaCodigo,
    decimal TipoCambio,
    decimal PorcentajeIgv,
    decimal BaseImponible,
    decimal Igv,
    decimal ImporteTotal,
    decimal ImporteAplicado,
    decimal SaldoDisponible,
    string Estado,
    long? AsientoContableId,
    string? NumeroAsiento,
    long? AsientoReversionId,
    DateTime? FechaReversionUtc,
    string? MotivoReversion,
    DateTime FechaCreacion,
    int? CreadoPorUsuarioId,
    string RowVersion,
    List<NotaCreditoDebitoDetalleDto> Lineas,
    List<AplicacionNotaCreditoDebitoDto> Aplicaciones);

public sealed record NotaCreditoDebitoPaginadoDto(
    int Pagina,
    int TamanoPagina,
    int TotalRegistros,
    int TotalPaginas,
    List<NotaCreditoDebitoDto> Items);

public sealed record ContabilizarNotaRespuestaDto(
    string TipoResultado,
    string Mensaje,
    NotaCreditoDebitoDto Nota,
    AsientoContableConsultaDto Asiento);

public sealed record RevertirNotaRespuestaDto(
    string AccionAsiento,
    string Mensaje,
    long? AsientoReversionId,
    NotaCreditoDebitoDto Nota);

using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;

// =========================================================
// FASE 5C — LIQUIDACIÓN MENSUAL DE IGV (REQUESTS SIN AUDITORÍA/TOTALES)
// =========================================================

public class GuardarParametrizacionIgvDto
{
    [Range(0, 100)]
    public decimal TasaIgvPorcentaje { get; set; } = 18m;

    [Range(1, int.MaxValue)]
    public int CuentaIgvDebitoFiscalId { get; set; }

    [Range(1, int.MaxValue)]
    public int CuentaIgvCreditoFiscalId { get; set; }

    [Range(1, int.MaxValue)]
    public int CuentaIgvPorPagarId { get; set; }

    [Range(1, int.MaxValue)]
    public int CuentaSaldoFavorIgvId { get; set; }

    [Required]
    public DateOnly FechaInicioVigencia { get; set; }

    public DateOnly? FechaFinVigencia { get; set; }

    public bool Activo { get; set; } = true;

    [StringLength(300)]
    public string? Observacion { get; set; }
}

public sealed class ActualizarParametrizacionIgvDto : GuardarParametrizacionIgvDto
{
    [Required]
    public string RowVersion { get; set; } = string.Empty;
}

public sealed class GenerarLiquidacionIgvDto
{
    [Range(2000, 2100)]
    public int Anio { get; set; }

    [Range(1, 12)]
    public int Mes { get; set; }

    [Range(1, int.MaxValue)]
    public int? SucursalId { get; set; }

    [Range(0, double.MaxValue)]
    public decimal? SaldoFavorInicialManual { get; set; }

    [StringLength(300)]
    public string? Observacion { get; set; }
}

public sealed class AccionRowVersionLiquidacionIgvDto
{
    [Required]
    public string RowVersion { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Observacion { get; set; }
}

public sealed class ReabrirLiquidacionIgvDto
{
    [Required]
    public string RowVersion { get; set; } = string.Empty;

    [Required, StringLength(300, MinimumLength = 5)]
    public string Motivo { get; set; } = string.Empty;
}

public sealed class RevertirLiquidacionIgvDto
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
// FASE 5C — RESPONSES
// =========================================================

public sealed record ParametrizacionTributariaIgvDto(
    int ParametrizacionTributariaIgvId,
    decimal TasaIgvPorcentaje,
    int CuentaIgvDebitoFiscalId,
    string CuentaDebitoCodigo,
    int CuentaIgvCreditoFiscalId,
    string CuentaCreditoCodigo,
    int CuentaIgvPorPagarId,
    string CuentaPorPagarCodigo,
    int CuentaSaldoFavorIgvId,
    string CuentaSaldoFavorCodigo,
    DateOnly FechaInicioVigencia,
    DateOnly? FechaFinVigencia,
    bool Activo,
    string? Observacion,
    string RowVersion);

public sealed record LiquidacionIgvDocumentoDto(
    string TipoOrigen,
    long DocumentoId,
    string SerieNumero,
    DateOnly FechaEmision,
    string MonedaCodigo,
    decimal TipoCambio,
    decimal BaseImponiblePen,
    decimal IgvPen,
    decimal ImporteTotalPen,
    int SignoTributario,
    bool Incluido,
    string? CodigoObservacion,
    string? DetalleObservacion,
    long? AsientoContableId);

public sealed record PrevalidacionLiquidacionIgvDto(
    int Anio,
    int Mes,
    string Periodo,
    int? SucursalId,
    bool PeriodoContableAbierto,
    bool TieneParametrizacionIgv,
    decimal? TasaIgvConfigurada,
    int TotalIncluidos,
    int TotalObservados,
    decimal TotalDebitoFiscalSimulado,
    decimal TotalCreditoFiscalSimulado,
    decimal IgvContableNeto,
    decimal DiferenciaContabilidad,
    bool PuedeGenerar,
    List<string> Bloqueos,
    List<string> Advertencias,
    List<LiquidacionIgvDocumentoDto> DocumentosIncluidos,
    List<LiquidacionIgvDocumentoDto> DocumentosObservados);

public sealed record SimulacionLiquidacionIgvDto(
    int Anio,
    int Mes,
    string Periodo,
    int? SucursalId,
    decimal TasaIgvAplicada,
    decimal BaseImponibleVentas,
    decimal IgvDebitoFiscalVentas,
    decimal AjusteIgvNotasCreditoVentas,
    decimal AjusteIgvNotasDebitoVentas,
    decimal TotalIgvDebitoFiscalNeto,
    decimal BaseImponibleCompras,
    decimal IgvCreditoFiscalCompras,
    decimal AjusteIgvNotasCreditoCompras,
    decimal AjusteIgvNotasDebitoCompras,
    decimal TotalIgvCreditoFiscalNeto,
    decimal SaldoFavorPeriodoAnterior,
    decimal CreditoFiscalUtilizado,
    decimal IgvPorPagarResultante,
    decimal SaldoFavorResultante,
    decimal IgvContableNeto,
    decimal DiferenciaContabilidad,
    int CantidadDocumentosIncluidos,
    int CantidadDocumentosObservados,
    List<LiquidacionIgvDocumentoDto> DocumentosIncluidos,
    List<LiquidacionIgvDocumentoDto> DocumentosObservados);

public sealed record LiquidacionMensualIgvDto(
    long LiquidacionMensualIgvId,
    string Codigo,
    int Anio,
    int Mes,
    string Periodo,
    int? SucursalId,
    int ParametrizacionTributariaIgvId,
    decimal TasaIgvAplicada,
    decimal BaseImponibleVentas,
    decimal IgvDebitoFiscalVentas,
    decimal AjusteIgvNotasCreditoVentas,
    decimal AjusteIgvNotasDebitoVentas,
    decimal TotalIgvDebitoFiscalNeto,
    decimal BaseImponibleCompras,
    decimal IgvCreditoFiscalCompras,
    decimal AjusteIgvNotasCreditoCompras,
    decimal AjusteIgvNotasDebitoCompras,
    decimal TotalIgvCreditoFiscalNeto,
    decimal SaldoFavorPeriodoAnterior,
    decimal CreditoFiscalUtilizado,
    decimal IgvPorPagarResultante,
    decimal SaldoFavorResultante,
    decimal IgvContableNeto,
    decimal DiferenciaContabilidad,
    int CantidadDocumentosIncluidos,
    int CantidadDocumentosObservados,
    string Estado,
    long? AsientoContableId,
    string? NumeroAsiento,
    long? AsientoReversionId,
    DateTime? FechaCierreUtc,
    DateTime? FechaReaperturaUtc,
    string? MotivoReapertura,
    DateTime? FechaReversionUtc,
    string? MotivoReversion,
    string? Observacion,
    DateTime FechaCreacion,
    string RowVersion);

public sealed record GenerarAsientoLiquidacionIgvRespuestaDto(
    string TipoResultado,
    string Mensaje,
    LiquidacionMensualIgvDto Liquidacion,
    AsientoContableConsultaDto Asiento);

public sealed record RevertirLiquidacionIgvRespuestaDto(
    string AccionAsiento,
    string Mensaje,
    long? AsientoReversionId,
    LiquidacionMensualIgvDto Liquidacion);

using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;

// =========================================================
// FASE 5D — DETRACCIONES (REQUESTS SIN AUDITORÍA/IMPORTES CALCULADOS)
// =========================================================

public class GuardarParametrizacionDetraccionDto
{
    [Required, StringLength(10)]
    public string CodigoBienServicioSunat { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string Descripcion { get; set; } = string.Empty;

    [Range(0.01, 100)]
    public decimal Porcentaje { get; set; }

    [Range(0, double.MaxValue)]
    public decimal ImporteMinimoSoles { get; set; }

    [Required, StringLength(20)]
    public string BaseCalculo { get; set; } = "IMPORTE_TOTAL";

    public bool RedondearAEntero { get; set; } = true;

    [Range(1, int.MaxValue)]
    public int CuentaDetraccionPorCobrarId { get; set; }

    [Range(1, int.MaxValue)]
    public int CuentaDetraccionPorPagarId { get; set; }

    [Range(1, int.MaxValue)]
    public int CuentaBancariaDetraccionesId { get; set; }

    [Required]
    public DateOnly FechaInicioVigencia { get; set; }

    public DateOnly? FechaFinVigencia { get; set; }

    public bool Activo { get; set; } = true;
}

public sealed class ActualizarParametrizacionDetraccionDto : GuardarParametrizacionDetraccionDto
{
    [Required]
    public string RowVersion { get; set; } = string.Empty;
}

public sealed class SimularDetraccionDto
{
    [Required, StringLength(10)]
    public string Ambito { get; set; } = string.Empty;

    [Range(1, long.MaxValue)]
    public long ComprobanteId { get; set; }

    [Range(1, int.MaxValue)]
    public int ParametrizacionDetraccionId { get; set; }
}

public sealed class GenerarDetraccionIndividualDto
{
    [Required, StringLength(10)]
    public string Ambito { get; set; } = string.Empty;

    [Range(1, long.MaxValue)]
    public long ComprobanteId { get; set; }

    [Range(1, int.MaxValue)]
    public int ParametrizacionDetraccionId { get; set; }

    public DateOnly? FechaOperacion { get; set; }

    [StringLength(300)]
    public string? Observacion { get; set; }
}

public sealed class GenerarDetraccionMasivaDto
{
    [Range(2000, 2100)]
    public int Anio { get; set; }

    [Range(1, 12)]
    public int Mes { get; set; }

    [StringLength(10)]
    public string? Ambito { get; set; }

    [Range(1, int.MaxValue)]
    public int ParametrizacionDetraccionId { get; set; }

    [Range(1, int.MaxValue)]
    public int? SucursalId { get; set; }
}

public sealed class RegistrarDepositoDetraccionDto
{
    [Required]
    public string RowVersion { get; set; } = string.Empty;

    [Required, StringLength(40)]
    public string NumeroConstancia { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string NumeroOperacionBancaria { get; set; } = string.Empty;

    [Required]
    public DateOnly FechaDeposito { get; set; }

    [Range(1, int.MaxValue)]
    public int EntidadBancariaId { get; set; }

    [Range(1, int.MaxValue)]
    public int CuentaBancariaId { get; set; }

    [StringLength(300)]
    public string? Observacion { get; set; }
}

public sealed class AplicarDetraccionDto
{
    [Required]
    public string RowVersionDetraccion { get; set; } = string.Empty;

    [Required]
    public string RowVersionCuentaOrigen { get; set; } = string.Empty;

    [Range(0.01, double.MaxValue)]
    public decimal? ImporteAplicarSoles { get; set; }

    [Range(1, long.MaxValue)]
    public long? CuotaId { get; set; }

    public DateOnly? FechaAplicacion { get; set; }

    [StringLength(300)]
    public string? Observacion { get; set; }
}

public sealed class ContabilizarDetraccionDto
{
    [Required]
    public string RowVersion { get; set; } = string.Empty;
}

public sealed class RevertirDetraccionDto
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
// FASE 5D — RESPONSES
// =========================================================

public sealed record ParametrizacionDetraccionDto(
    int ParametrizacionDetraccionId,
    string CodigoBienServicioSunat,
    string Descripcion,
    decimal Porcentaje,
    decimal ImporteMinimoSoles,
    string BaseCalculo,
    bool RedondearAEntero,
    int CuentaDetraccionPorCobrarId,
    string CuentaCobrarCodigo,
    int CuentaDetraccionPorPagarId,
    string CuentaPagarCodigo,
    int CuentaBancariaDetraccionesId,
    string NumeroCuentaBancaria,
    DateOnly FechaInicioVigencia,
    DateOnly? FechaFinVigencia,
    bool Activo,
    string RowVersion);

public sealed record OperacionSujetaDetraccionDto(
    string Ambito,
    long ComprobanteId,
    string SerieNumero,
    DateOnly FechaEmision,
    int TerceroId,
    string TerceroRazonSocial,
    int SucursalId,
    string MonedaCodigo,
    decimal TipoCambio,
    decimal BaseImponible,
    decimal ImporteTotal,
    decimal BaseSoles,
    bool YaTieneDetraccion,
    long? OperacionDetraccionId);

public sealed record SimulacionDetraccionRespuestaDto(
    string Ambito,
    long ComprobanteId,
    string SerieNumero,
    bool EsSujeta,
    string MotivoNoSujeta,
    string CodigoBienServicioSunat,
    decimal Porcentaje,
    decimal ImporteMinimoSoles,
    string BaseCalculoTipo,
    decimal BaseCalculoSoles,
    decimal ImporteDetraccionCalculado);

public sealed record AplicacionDetraccionDto(
    long AplicacionDetraccionId,
    long OperacionDetraccionId,
    long? CuentaPorPagarId,
    long? CuotaCuentaPorPagarId,
    long? CuentaPorCobrarId,
    long? CuotaCuentaPorCobrarId,
    DateOnly FechaAplicacion,
    decimal ImporteAplicadoSoles,
    decimal ImporteAplicadoDocumento,
    decimal SaldoAnterior,
    decimal SaldoPosterior,
    string Estado,
    string? Observacion);

public sealed record OperacionDetraccionDto(
    long OperacionDetraccionId,
    string Codigo,
    string Ambito,
    int ParametrizacionDetraccionId,
    string CodigoBienServicioSunat,
    long? ComprobanteProveedorId,
    long? ComprobanteVentaId,
    string DocumentoReferencia,
    long? CuentaPorPagarId,
    long? CuentaPorCobrarId,
    int? ProveedorId,
    string? ProveedorRazonSocial,
    int? ClienteId,
    string? ClienteRazonSocial,
    int SucursalId,
    string PeriodoTributario,
    DateOnly FechaOperacion,
    string MonedaDocumento,
    decimal TipoCambio,
    string BaseCalculoTipo,
    decimal BaseCalculoSoles,
    decimal PorcentajeAplicado,
    decimal ImporteDetraccion,
    decimal ImporteAplicado,
    decimal SaldoPendienteAplicar,
    string? NumeroConstancia,
    string? NumeroOperacionBancaria,
    DateOnly? FechaDeposito,
    int? EntidadBancariaId,
    int? CuentaBancariaId,
    string Estado,
    long? AsientoContableId,
    string? NumeroAsiento,
    long? AsientoReversionId,
    DateTime? FechaReversionUtc,
    string? MotivoReversion,
    string? Observacion,
    DateTime FechaCreacion,
    string RowVersion,
    List<AplicacionDetraccionDto> Aplicaciones);

public sealed record DetraccionMasivaRespuestaDto(
    string PeriodoTributario,
    int Evaluados,
    int Generados,
    int ExistentesIdempotentes,
    int OmitidosNoSujetos,
    decimal TotalDetraidoSoles,
    List<OperacionDetraccionDto> Operaciones);

public sealed record ContabilizarDetraccionRespuestaDto(
    string TipoResultado,
    string Mensaje,
    OperacionDetraccionDto Detraccion,
    AsientoContableConsultaDto Asiento);

public sealed record RevertirDetraccionRespuestaDto(
    string AccionAsiento,
    string Mensaje,
    long? AsientoReversionId,
    OperacionDetraccionDto Detraccion);

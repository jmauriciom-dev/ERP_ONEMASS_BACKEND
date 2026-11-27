using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.ActivosFijos;

// =========================================================
// FASE 5A — REQUESTS (SIN CAMPOS DE ACTOR NI AUDITORÍA)
// =========================================================

public class GuardarParametrizacionActivoFijoDto
{
    [Range(1, int.MaxValue)]
    public int ClaseActivoId { get; set; }

    [Range(1, int.MaxValue)]
    public int CuentaActivoId { get; set; }

    [Range(1, int.MaxValue)]
    public int CuentaDepreciacionAcumuladaId { get; set; }

    [Range(1, int.MaxValue)]
    public int CuentaGastoDepreciacionId { get; set; }

    [Range(1, int.MaxValue)]
    public int? CuentaOrigenCapitalizacionPorDefectoId { get; set; }

    [Range(1, int.MaxValue)]
    public int? CentroCostoId { get; set; }

    [Range(1, 1200)]
    public int VidaUtilMeses { get; set; }

    [Required, StringLength(30)]
    public string MetodoDepreciacion { get; set; } = "LINEA_RECTA";

    [Required, StringLength(30)]
    public string PoliticaInicioDepreciacion { get; set; } = "MES_CAPITALIZACION";

    [Range(0, double.MaxValue)]
    public decimal ValorResidualPorDefecto { get; set; }

    [Range(0, 99.99)]
    public decimal? PorcentajeValorResidual { get; set; }

    [Required]
    public DateOnly FechaInicioVigencia { get; set; }

    public DateOnly? FechaFinVigencia { get; set; }

    public bool Activo { get; set; } = true;
}

public sealed class ActualizarParametrizacionActivoFijoDto : GuardarParametrizacionActivoFijoDto
{
    [Required]
    public string RowVersion { get; set; } = string.Empty;
}

public sealed class CapitalizarActivoContableDto
{
    [Required]
    public string RowVersion { get; set; } = string.Empty;

    [Required]
    public DateOnly FechaCapitalizacion { get; set; }

    public DateOnly? FechaInicioDepreciacion { get; set; }

    [Range(1, int.MaxValue)]
    public int? CuentaOrigenId { get; set; }

    [Range(1, int.MaxValue)]
    public int? CentroCostoId { get; set; }

    [Range(0, double.MaxValue)]
    public decimal CostosAdicionalesCapitalizables { get; set; }

    [Range(0, double.MaxValue)]
    public decimal? ValorResidual { get; set; }

    [Range(1, 1200)]
    public int? VidaUtilMeses { get; set; }

    [StringLength(30)]
    public string? MetodoDepreciacion { get; set; }

    [StringLength(30)]
    public string? PoliticaInicioDepreciacion { get; set; }

    [StringLength(50)]
    public string? DocumentoOrigen { get; set; }

    [StringLength(300)]
    public string? Observacion { get; set; }
}

public sealed class RegistrarMejoraActivoFijoDto
{
    [Required]
    public string RowVersion { get; set; } = string.Empty;

    [Required]
    public DateOnly FechaMejora { get; set; }

    [Range(0.01, double.MaxValue)]
    public decimal ImporteMejora { get; set; }

    [Range(1, int.MaxValue)]
    public int? CuentaOrigenId { get; set; }

    [Range(0, 600)]
    public int? ExtensionVidaUtilMeses { get; set; }

    [Required, StringLength(300)]
    public string Motivo { get; set; } = string.Empty;

    [StringLength(50)]
    public string? DocumentoSustento { get; set; }
}

public sealed class TransferirCentroCostoActivoDto
{
    [Required]
    public string RowVersion { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int NuevoCentroCostoId { get; set; }

    [Required, StringLength(300)]
    public string Motivo { get; set; } = string.Empty;
}

public sealed class SuspenderDepreciacionActivoDto
{
    [Required]
    public string RowVersion { get; set; } = string.Empty;

    [Required]
    public DateOnly FechaSuspension { get; set; }

    [Required, StringLength(300)]
    public string Motivo { get; set; } = string.Empty;
}

public sealed class ReanudarDepreciacionActivoDto
{
    [Required]
    public string RowVersion { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Observacion { get; set; }
}

public sealed class SimularDepreciacionDto
{
    [Range(2000, 2100)]
    public int Anio { get; set; }

    [Range(1, 12)]
    public int Mes { get; set; }

    [Range(1, int.MaxValue)]
    public int? ActivoFijoId { get; set; }

    [Range(1, int.MaxValue)]
    public int? ClaseActivoId { get; set; }
}

public sealed class GenerarDepreciacionIndividualDto
{
    [Range(2000, 2100)]
    public int Anio { get; set; }

    [Range(1, 12)]
    public int Mes { get; set; }

    [Required]
    public string RowVersion { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Observacion { get; set; }
}

public sealed class GenerarDepreciacionMasivaDto
{
    [Range(2000, 2100)]
    public int Anio { get; set; }

    [Range(1, 12)]
    public int Mes { get; set; }

    [Range(1, int.MaxValue)]
    public int? ClaseActivoId { get; set; }

    [StringLength(300)]
    public string? Observacion { get; set; }
}

public sealed class ReversarDepreciacionDto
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
// FASE 5A — RESPONSES
// =========================================================

public sealed record ParametrizacionActivoFijoDto(
    int ParametrizacionContableActivoFijoId,
    int ClaseActivoId,
    string ClaseActivoCodigo,
    string ClaseActivoNombre,
    int CuentaActivoId,
    string CuentaActivoCodigo,
    string CuentaActivoNombre,
    int CuentaDepreciacionAcumuladaId,
    string CuentaDepreciacionAcumuladaCodigo,
    string CuentaDepreciacionAcumuladaNombre,
    int CuentaGastoDepreciacionId,
    string CuentaGastoDepreciacionCodigo,
    string CuentaGastoDepreciacionNombre,
    int? CuentaOrigenCapitalizacionPorDefectoId,
    string? CuentaOrigenCapitalizacionCodigo,
    string? CuentaOrigenCapitalizacionNombre,
    int? CentroCostoId,
    string? CentroCostoCodigo,
    string? CentroCostoNombre,
    int VidaUtilMeses,
    string MetodoDepreciacion,
    string PoliticaInicioDepreciacion,
    decimal ValorResidualPorDefecto,
    decimal? PorcentajeValorResidual,
    DateOnly FechaInicioVigencia,
    DateOnly? FechaFinVigencia,
    bool Activo,
    bool Habilitado,
    string RowVersion);

public sealed record ActivoPendienteCapitalizacionDto(
    int ActivoFijoId,
    string CodigoPatrimonial,
    string Nombre,
    int ClaseActivoId,
    string ClaseActivoCodigo,
    string ClaseActivoNombre,
    int AlmacenId,
    int SucursalId,
    int? CentroCostoId,
    DateOnly FechaAdquisicion,
    decimal ValorAdquisicion,
    decimal ValorResidual,
    string DocumentoOrigen,
    bool TieneParametrizacionVigente,
    int? ParametrizacionContableActivoFijoId,
    string Estado,
    string RowVersion);

public sealed record CapitalizacionActivoRespuestaDto(
    string TipoResultado,
    string Mensaje,
    int ActivoFijoId,
    string CodigoPatrimonial,
    string EstadoActivo,
    decimal ValorCapitalizado,
    decimal ValorResidual,
    decimal BaseDepreciable,
    DateOnly FechaCapitalizacion,
    DateOnly FechaInicioDepreciacion,
    string RowVersionActivo,
    AsientoContableConsultaDto Asiento);

public sealed record MejoraActivoRespuestaDto(
    string TipoResultado,
    string Mensaje,
    int ActivoFijoId,
    string CodigoPatrimonial,
    decimal ImporteMejora,
    decimal NuevoValorAdquisicion,
    decimal TotalMejorasCapitalizadas,
    decimal NuevoValorNetoLibros,
    int VidaUtilMeses,
    string EstadoActivo,
    string RowVersionActivo,
    AsientoContableConsultaDto Asiento);

public sealed record TransferenciaCentroCostoActivoRespuestaDto(
    int ActivoFijoId,
    string CodigoPatrimonial,
    int? CentroCostoAnteriorId,
    int NuevoCentroCostoId,
    string NuevoCentroCostoCodigo,
    string RowVersionActivo);

public sealed record EstadoSuspensionDepreciacionRespuestaDto(
    int ActivoFijoId,
    string CodigoPatrimonial,
    bool DepreciacionSuspendida,
    DateOnly? FechaSuspensionDepreciacion,
    string? MotivoSuspensionDepreciacion,
    string RowVersionActivo);

public sealed record SimulacionDepreciacionItemDto(
    int ActivoFijoId,
    string CodigoPatrimonial,
    string Nombre,
    int ClaseActivoId,
    string MetodoDepreciacion,
    string PoliticaInicioDepreciacion,
    int VidaUtilMeses,
    int MesesDepreciadosPrevios,
    int DiasDepreciados,
    decimal ValorAdquisicion,
    decimal ValorResidual,
    decimal BaseDepreciable,
    decimal DepreciacionAcumuladaActual,
    decimal CuotaSimulada,
    decimal DepreciacionAcumuladaProyectada,
    decimal ValorNetoLibrosProyectado,
    bool EsUltimaCuotaAjuste);

public sealed record SimulacionDepreciacionOmitidoDto(
    int ActivoFijoId,
    string CodigoPatrimonial,
    string Nombre,
    string CodigoMotivo,
    string Motivo);

public sealed record SimulacionDepreciacionRespuestaDto(
    string Periodo,
    int Anio,
    int Mes,
    decimal TotalCuotaSimulada,
    int ActivosEvaluados,
    int ActivosElegibles,
    int ActivosOmitidos,
    List<SimulacionDepreciacionItemDto> Items,
    List<SimulacionDepreciacionOmitidoDto> Omitidos);

public sealed record DepreciacionActivoRespuestaDto(
    string TipoResultado,
    string Mensaje,
    int DepreciacionActivoId,
    int ActivoFijoId,
    string CodigoPatrimonial,
    string Periodo,
    string MetodoDepreciacion,
    decimal BaseDepreciable,
    int DiasDepreciados,
    decimal CuotaDepreciacionMes,
    decimal DepreciacionAcumulada,
    decimal ValorNetoLibros,
    string EstadoActivo,
    string EstadoDepreciacion,
    string RowVersionActivo,
    string RowVersionDepreciacion,
    AsientoContableConsultaDto Asiento);

public sealed record DepreciacionMasivaRespuestaDto(
    string Periodo,
    decimal TotalDepreciado,
    int Procesados,
    int ExistentesIdempotentes,
    int Omitidos,
    List<DepreciacionActivoRespuestaDto> Resultados,
    List<SimulacionDepreciacionOmitidoDto> DetallesOmitidos);

public sealed record ReversionDepreciacionRespuestaDto(
    int DepreciacionActivoId,
    int ActivoFijoId,
    string CodigoPatrimonial,
    string Periodo,
    string AccionAsiento,
    long AsientoOriginalId,
    long? AsientoReversionId,
    decimal DepreciacionAcumuladaRestaurada,
    decimal ValorNetoLibrosRestaurado,
    string EstadoActivo,
    string RowVersionActivo);

public sealed record CronogramaDepreciacionCuotaDto(
    int NumeroCuota,
    int Anio,
    int Mes,
    string Periodo,
    bool EsEjecutada,
    string Estado,
    int? DepreciacionActivoId,
    long? AsientoContableId,
    int DiasDepreciados,
    decimal ValorLibrosInicial,
    decimal Cuota,
    decimal DepreciacionAcumulada,
    decimal ValorLibrosFinal,
    bool EsAjusteFinal);

public sealed record CronogramaDepreciacionDto(
    int ActivoFijoId,
    string CodigoPatrimonial,
    string Nombre,
    string EstadoActivo,
    string MetodoDepreciacion,
    string PoliticaInicioDepreciacion,
    DateOnly? FechaCapitalizacion,
    DateOnly? FechaInicioDepreciacion,
    int VidaUtilMeses,
    decimal ValorAdquisicion,
    decimal ValorResidual,
    decimal BaseDepreciable,
    decimal DepreciacionAcumuladaActual,
    decimal ValorNetoLibrosActual,
    List<CronogramaDepreciacionCuotaDto> Cuotas);

public sealed record MovimientoActivoFijoHistorialDto(
    int MovimientoActivoFijoId,
    string TipoMovimiento,
    DateTime FechaMovimiento,
    int? AlmacenOrigenId,
    int? AlmacenDestinoId,
    int? CentroCostoOrigenId,
    int? CentroCostoDestinoId,
    string CustodioOrigen,
    string CustodioDestino,
    decimal? Importe,
    string MotivoObservacion,
    string DocumentoSustento,
    long? AsientoContableId);

public sealed record DepreciacionActivoHistorialDto(
    int DepreciacionActivoId,
    int Anio,
    int Mes,
    string Periodo,
    DateTime FechaCalculo,
    string MetodoDepreciacion,
    decimal BaseDepreciableAplicada,
    int? DiasDepreciados,
    decimal ValorLibrosAnterior,
    decimal CuotaDepreciacionMes,
    decimal DepreciacionAcumuladaNueva,
    decimal ValorLibrosNuevo,
    string Estado,
    bool Contabilizado,
    long? AsientoContableId,
    long? AsientoReversionId,
    DateTime? FechaReversionUtc,
    string? MotivoReversion,
    string RowVersion);

public sealed record HistorialActivoContableDto(
    int ActivoFijoId,
    string CodigoPatrimonial,
    string Nombre,
    int ClaseActivoId,
    string ClaseActivoNombre,
    int AlmacenId,
    int SucursalId,
    int? CentroCostoId,
    DateOnly FechaAdquisicion,
    DateOnly? FechaCapitalizacion,
    DateOnly? FechaInicioDepreciacion,
    DateOnly? FechaBaja,
    decimal ValorAdquisicion,
    decimal TotalMejorasCapitalizadas,
    decimal ValorResidual,
    decimal BaseDepreciable,
    decimal DepreciacionAcumulada,
    decimal ValorNetoLibros,
    string Estado,
    bool DepreciacionSuspendida,
    DateOnly? FechaSuspensionDepreciacion,
    string? MotivoSuspensionDepreciacion,
    long? AsientoCapitalizacionId,
    string RowVersion,
    ParametrizacionActivoFijoDto? ParametrizacionVigente,
    List<MovimientoActivoFijoHistorialDto> Movimientos,
    List<DepreciacionActivoHistorialDto> Depreciaciones,
    List<AsientoContableConsultaDto> AsientosRelacionados);

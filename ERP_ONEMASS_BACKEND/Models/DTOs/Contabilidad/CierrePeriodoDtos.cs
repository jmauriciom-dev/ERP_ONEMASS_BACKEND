using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;

// =========================================================
// FASE 4C — REQUESTS (SIN CAMPOS DE ACTOR)
// =========================================================

public sealed class CerrarPeriodoContableDto
{
    [Required]
    public string RowVersion { get; init; } = string.Empty;

    public DateOnly? FechaCierre { get; init; }
}

public sealed class ReabrirPeriodoContableDto
{
    [Required, StringLength(500, MinimumLength = 10)]
    public string Motivo { get; init; } = string.Empty;

    [Required]
    public string RowVersion { get; init; } = string.Empty;
}

// =========================================================
// FASE 4C — RESPONSES
// =========================================================

public sealed record PrevalidacionCierreItemDto(
    string Codigo,
    string Descripcion,
    int Cantidad,
    List<string> Detalles);

public sealed record BalanceResumenPrevalidacionDto(
    decimal TotalMovimientoDebe,
    decimal TotalMovimientoHaber,
    decimal TotalSaldoFinalDebe,
    decimal TotalSaldoFinalHaber,
    bool CuadraMovimientos,
    bool CuadraSaldos);

public sealed record PrevalidacionCierrePeriodoDto(
    int PeriodoContableId,
    int Anio,
    int Mes,
    string EstadoActual,
    int AsientosPropuestosPendientes,
    int SesionesCajaAbiertas,
    int ConciliacionesBancariasNoCerradas,
    BalanceResumenPrevalidacionDto BalanceComprobacion,
    bool CuadraMovimientos,
    bool CuadraSaldos,
    List<PrevalidacionCierreItemDto> Bloqueos,
    List<string> Advertencias,
    bool PuedeCerrar);

public sealed record PeriodoContableHistorialDto(
    long PeriodoContableHistorialId,
    string Accion,
    string EstadoAnterior,
    string EstadoNuevo,
    string? Motivo,
    DateTimeOffset FechaEvento,
    int UsuarioId);

public sealed record OperacionPeriodoContableRespuestaDto(
    string TipoResultado,
    string Mensaje,
    PeriodoContableDto Periodo,
    PrevalidacionCierrePeriodoDto? Prevalidacion,
    PeriodoContableHistorialDto? UltimoEvento);

public sealed record AsientoCierreEjercicioRespuestaDto(
    string TipoResultado,
    string Mensaje,
    int Anio,
    decimal TotalIngresos,
    decimal TotalGastos,
    decimal ResultadoEjercicio,
    string CuentaResultadoCodigo,
    string CuentaAcumuladaCodigo,
    AsientoContableConsultaDto Asiento);

using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;

public class CuentaContableCrearDto
{
    [Required, StringLength(20, MinimumLength = 1)]
    public string Codigo { get; init; } = string.Empty;

    [Required, StringLength(200, MinimumLength = 1)]
    public string Nombre { get; init; } = string.Empty;

    [Required, StringLength(20, MinimumLength = 1)]
    public string NaturalezaCodigo { get; init; } = string.Empty;

    public bool PermiteMovimiento { get; init; }
}

public sealed class CuentaContableEditarDto : CuentaContableCrearDto
{
    [Required]
    public string RowVersion { get; init; } = string.Empty;
}

public sealed class EstadoMaestroContableDto
{
    public bool Habilitado { get; init; }

    [Required]
    public string RowVersion { get; init; } = string.Empty;
}

public sealed record CuentaContableDto(
    int CuentaContableId,
    string Codigo,
    string Nombre,
    string NaturalezaCodigo,
    bool PermiteMovimiento,
    bool Habilitado,
    string RowVersion);

public sealed class PeriodoContableCrearDto
{
    [Range(2000, 2100)]
    public int Anio { get; init; }

    [Range(1, 12)]
    public int Mes { get; init; }

    [Required]
    public string Estado { get; init; } = string.Empty;
}

public sealed class PeriodoContableEstadoDto
{
    [Required]
    public string Estado { get; init; } = string.Empty;

    [Required]
    public string RowVersion { get; init; } = string.Empty;
}

public sealed record PeriodoContableDto(
    int PeriodoContableId,
    int Anio,
    int Mes,
    string Estado,
    DateTimeOffset? FechaCierre,
    int? CerradoPorUsuarioId,
    DateTimeOffset? FechaReapertura,
    int? ReabiertoPorUsuarioId,
    bool Habilitado,
    string RowVersion);

public class ParametrizacionContableCrearDto
{
    [Required, StringLength(40, MinimumLength = 1)]
    public string TipoOperacionCodigo { get; init; } = string.Empty;

    [StringLength(40)]
    public string? TipoMovimientoCodigo { get; init; }

    [Range(1, int.MaxValue)]
    public int CuentaDebeId { get; init; }

    [Range(1, int.MaxValue)]
    public int CuentaHaberId { get; init; }

    [Range(1, int.MaxValue)]
    public int? CentroCostoId { get; init; }

    [Required, RegularExpression("^[A-Z]{3}$")]
    public string MonedaCodigo { get; init; } = string.Empty;

    public DateOnly FechaInicio { get; init; }

    public DateOnly? FechaFin { get; init; }
}

public sealed class ParametrizacionContableEditarDto : ParametrizacionContableCrearDto
{
    [Required]
    public string RowVersion { get; init; } = string.Empty;
}

public sealed record ParametrizacionContableDto(
    int ParametrizacionContableId,
    string TipoOperacionCodigo,
    string? TipoMovimientoCodigo,
    int CuentaDebeId,
    int CuentaHaberId,
    int? CentroCostoId,
    string MonedaCodigo,
    DateOnly FechaInicio,
    DateOnly? FechaFin,
    bool Habilitado,
    string RowVersion);

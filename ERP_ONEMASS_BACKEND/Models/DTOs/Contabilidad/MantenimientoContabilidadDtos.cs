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

    [StringLength(30)]
    public string? VersionPlanContable { get; init; }

    public DateOnly? VigenciaDesde { get; init; }

    public DateOnly? VigenciaHasta { get; init; }

    [StringLength(30)]
    public string? TipoCuenta { get; init; }

    [Range(1, 6)]
    public byte? Nivel { get; init; }

    [Range(1, int.MaxValue)]
    public int? CuentaPadreId { get; init; }

    public bool RequiereTercero { get; init; }

    public bool RequiereCentroCosto { get; init; }

    public bool RequiereSucursal { get; init; }

    public bool RequiereDocumento { get; init; }

    [StringLength(3)]
    public string? MonedaPermitida { get; init; }

    [StringLength(20)]
    public string? Estado { get; init; }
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
    string RowVersion,
    string VersionPlanContable = "PCGE_2019",
    DateOnly? VigenciaDesde = null,
    DateOnly? VigenciaHasta = null,
    string? TipoCuenta = null,
    byte Nivel = 1,
    int? CuentaPadreId = null,
    bool RequiereTercero = false,
    bool RequiereCentroCosto = false,
    bool RequiereSucursal = false,
    bool RequiereDocumento = false,
    string? MonedaPermitida = null,
    string Estado = "ACTIVA");

public sealed class CargarCatalogoPcgeDto
{
    [Required, StringLength(30)]
    public string VersionPlanContable { get; init; } = "PCGE_2026";
}

public sealed record CargarCatalogoPcgeRespuestaDto(
    string VersionPlanContable,
    int CuentasInsertadas,
    int CuentasActualizadasMetadata,
    int CuentasExistentesConservadas,
    string Mensaje);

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
    DateTimeOffset? FechaReapertura,
    bool Habilitado,
    string RowVersion);

public sealed class ParametrizacionContableDetalleCrearDto
{
    [Range(1, 100)]
    public int Orden { get; init; }

    [Required, StringLength(10)]
    public string TipoLinea { get; init; } = string.Empty; // DEBE | HABER

    [Required, StringLength(30)]
    public string Concepto { get; init; } = string.Empty; // BASE | IMPUESTO | TOTAL | INVENTARIO | COSTO_VENTA | DESCUENTO | RETENCION | DETRACCION | DIFERENCIA_CAMBIO | COMISION

    [Range(1, int.MaxValue)]
    public int CuentaContableId { get; init; }

    [StringLength(100)]
    public string? FormulaImporte { get; init; }

    public bool RequiereCentroCosto { get; init; }

    public bool RequiereTercero { get; init; }
}

public sealed record ParametrizacionContableDetalleDto(
    int ParametrizacionContableDetalleId,
    int Orden,
    string TipoLinea,
    string Concepto,
    int CuentaContableId,
    string? CodigoCuenta,
    string? NombreCuenta,
    string? FormulaImporte,
    bool RequiereCentroCosto,
    bool RequiereTercero,
    bool Habilitado);

public class ParametrizacionContableCrearDto
{
    [Required, StringLength(40, MinimumLength = 1)]
    public string TipoOperacionCodigo { get; init; } = string.Empty;

    [StringLength(40)]
    public string? TipoMovimientoCodigo { get; init; }

    [Range(0, int.MaxValue)]
    public int CuentaDebeId { get; init; }

    [Range(0, int.MaxValue)]
    public int CuentaHaberId { get; init; }

    [Range(1, int.MaxValue)]
    public int? CentroCostoId { get; init; }

    [Range(1, int.MaxValue)]
    public int? SucursalId { get; init; }

    [StringLength(30)]
    public string? TipoDocumento { get; init; }

    [Required, RegularExpression("^[A-Z]{3}$")]
    public string MonedaCodigo { get; init; } = string.Empty;

    public DateOnly FechaInicio { get; init; }

    public DateOnly? FechaFin { get; init; }

    public List<ParametrizacionContableDetalleCrearDto>? Detalles { get; init; }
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
    string RowVersion,
    int? SucursalId = null,
    string? TipoDocumento = null,
    List<ParametrizacionContableDetalleDto>? Detalles = null);

using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Maestros;

public sealed class CuentaBancariaCrearDto
{
    [Range(1, int.MaxValue)]
    public int EntidadBancariaId { get; init; }

    [Required, RegularExpression("^[A-Z]{3}$")]
    public string MonedaCodigo { get; init; } = string.Empty;

    [Required, RegularExpression("^[A-Za-z0-9 .-]{1,30}$")]
    public string NumeroCuenta { get; init; } = string.Empty;

    [RegularExpression("^$|^[0-9]{20}$")]
    public string? CodigoCuentaInterbancario { get; init; }

    [Required, StringLength(100, MinimumLength = 1)]
    public string Titular { get; init; } = string.Empty;

    [Required, RegularExpression("^(CORRIENTE|AHORROS)$")]
    public string TipoCuentaCodigo { get; init; } = string.Empty;

    [Range(
        typeof(decimal),
        "0.00",
        "9999999999999999.99",
        ErrorMessage = "El límite de operación debe estar entre 0.00 y 9999999999999999.99.",
        ParseLimitsInInvariantCulture = true)]
    public decimal LimiteOperacion { get; set; }

    public bool PermitePagos { get; init; } = true;

    [Range(1, int.MaxValue)]
    public int? CuentaContableId { get; init; }
}

public sealed class CuentaBancariaEditarDto
{
    [Range(1, int.MaxValue)]
    public int EntidadBancariaId { get; init; }

    [Required, RegularExpression("^[A-Z]{3}$")]
    public string MonedaCodigo { get; init; } = string.Empty;

    [Required, RegularExpression("^[A-Za-z0-9 .-]{1,30}$")]
    public string NumeroCuenta { get; init; } = string.Empty;

    [RegularExpression("^$|^[0-9]{20}$")]
    public string? CodigoCuentaInterbancario { get; init; }

    [Required, StringLength(100, MinimumLength = 1)]
    public string Titular { get; init; } = string.Empty;

    [Required, RegularExpression("^(CORRIENTE|AHORROS)$")]
    public string TipoCuentaCodigo { get; init; } = string.Empty;

    [Range(
        typeof(decimal),
        "0.00",
        "9999999999999999.99",
        ErrorMessage = "El límite de operación debe estar entre 0.00 y 9999999999999999.99.",
        ParseLimitsInInvariantCulture = true)]
    public decimal LimiteOperacion { get; set; }

    public bool PermitePagos { get; init; }

    [Range(1, int.MaxValue)]
    public int? CuentaContableId { get; init; }

    [Required]
    public string RowVersion { get; init; } = string.Empty;
}

public sealed class CuentaBancariaEstadoDto
{
    public bool Habilitado { get; init; }

    [Required]
    public string RowVersion { get; init; } = string.Empty;
}

public sealed record CuentaBancariaDto(
    int CuentaBancariaId,
    int EntidadBancariaId,
    string EntidadBancariaNombre,
    string MonedaCodigo,
    string MonedaNombre,
    string NumeroCuentaEnmascarado,
    string? CciEnmascarado,
    string Titular,
    string TipoCuentaCodigo,
    decimal LimiteOperacion,
    bool PermitePagos,
    bool Habilitado,
    int? CuentaContableId,
    string RowVersion);

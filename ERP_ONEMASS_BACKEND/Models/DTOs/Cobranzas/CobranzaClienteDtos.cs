using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Cobranzas;

public sealed class RegistrarCobranzaDto
{
    [Range(1, int.MaxValue)]
    public int ClienteId { get; init; }

    [Range(1, int.MaxValue)]
    public int SucursalId { get; init; }

    /// <summary>Sucursal contable opcional para cobranzas corporativas o depósito central.</summary>
    [Range(1, int.MaxValue)]
    public int? SucursalContableId { get; init; }

    [Required, RegularExpression("^[A-Z]{3}$")]
    public string MonedaCodigo { get; init; } = "PEN";

    [Range(0.000001, 1000)]
    public decimal? TipoCambio { get; init; }

    public DateOnly? FechaCobranza { get; init; }

    [Range(0.01, 999999999.99)]
    public decimal ImporteRecibido { get; init; }

    [Required, StringLength(30, MinimumLength = 2)]
    public string MedioPagoCodigo { get; init; } = "TRANSFERENCIA";

    [Range(1, int.MaxValue)]
    public int? CuentaBancariaId { get; init; }

    [Range(1, int.MaxValue)]
    public int? CajaId { get; init; }

    [Required, StringLength(100, MinimumLength = 2)]
    public string Referencia { get; init; } = string.Empty;

    [StringLength(300)]
    public string? Observacion { get; init; }
}

public sealed class ConfirmarCobranzaDto
{
    [Required]
    public string RowVersion { get; init; } = string.Empty;

    [StringLength(300)]
    public string? Observacion { get; init; }
}

public sealed class AplicacionCobranzaItemDto
{
    [Range(1, long.MaxValue)]
    public long CuentaPorCobrarId { get; init; }

    [Range(1, long.MaxValue)]
    public long? CuotaCuentaPorCobrarId { get; init; }

    [Range(0.01, 999999999.99)]
    public decimal ImporteAplicado { get; init; }

    [Required]
    public string RowVersionCuentaPorCobrar { get; init; } = string.Empty;
}

public sealed class AplicarCobranzaDto
{
    [Required]
    public string RowVersionCobranza { get; init; } = string.Empty;

    [Required, MinLength(1)]
    public List<AplicacionCobranzaItemDto> Aplicaciones { get; init; } = [];
}

public sealed record AplicacionCobranzaDto(
    long AplicacionCobranzaId,
    long CobranzaClienteId,
    long CuentaPorCobrarId,
    string CodigoCuentaPorCobrar,
    long? CuotaCuentaPorCobrarId,
    short? NumeroCuota,
    decimal ImporteAplicado,
    decimal SaldoAnterior,
    decimal SaldoPosterior,
    DateTime FechaCreacion,
    int? CreadoPorUsuarioId);

public sealed record CobranzaClienteDto(
    long CobranzaClienteId,
    string Codigo,
    int ClienteId,
    string ClienteRazonSocial,
    int SucursalId,
    int? SucursalContableId,
    string MonedaCodigo,
    decimal TipoCambio,
    DateOnly FechaCobranza,
    decimal ImporteRecibido,
    decimal ImporteAplicado,
    string MedioPagoCodigo,
    int? CuentaBancariaId,
    int? CajaId,
    string Referencia,
    string Estado,
    long? AsientoContableId,
    int? CreadoPorUsuarioId,
    int? ConfirmadoPorUsuarioId,
    int? AplicadoPorUsuarioId,
    DateTime FechaCreacion,
    string? Observacion,
    string RowVersion,
    List<AplicacionCobranzaDto> Aplicaciones);

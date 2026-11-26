using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Enums;

namespace ERP_ONEMASS_BACKEND.Servicios.Contabilidad;

public sealed class ComandoContabilizacion
{
    public string TipoOperacionCodigo { get; init; } = string.Empty;

    public string? TipoMovimientoCodigo { get; init; }

    public string? TipoDocumento { get; init; }

    public DateOnly FechaContable { get; init; }

    public string MonedaCodigo { get; init; } = "PEN";

    public decimal TipoCambio { get; init; } = 1m;

    public int? SucursalId { get; init; }

    public int? CentroCostoId { get; init; }

    public string? TerceroTipo { get; init; }

    public int? TerceroId { get; init; }

    public string DocumentoTipo { get; init; } = string.Empty;

    public long DocumentoId { get; init; }

    public string? Referencia { get; init; }

    public string Glosa { get; init; } = string.Empty;

    public decimal ImporteBase { get; init; }

    public decimal Impuesto { get; init; }

    public decimal Descuento { get; init; }

    public decimal DiferenciaCambio { get; init; }

    public decimal ImporteTotal { get; init; }

    /// <summary>
    /// Cuenta contable Debe derivada internamente por el servidor (ej. CuentaBancaria.CuentaContableId o Caja.CuentaContableId).
    /// Nunca debe aceptarse desde un DTO de cliente.
    /// </summary>
    public int? CuentaContableDebeOverrideId { get; init; }

    /// <summary>
    /// Cuenta contable Haber derivada internamente por el servidor (ej. CuentaBancaria origen, Caja, FondoFijo o Categoría).
    /// Nunca debe aceptarse desde un DTO de cliente.
    /// </summary>
    public int? CuentaContableHaberOverrideId { get; init; }

    /// <summary>
    /// Desglose Debe derivado internamente por el servidor cuando una operación agrupa múltiples cuentas/centros de costo (ej. Rendición de Fondo Fijo).
    /// Nunca debe aceptarse desde un DTO de cliente.
    /// </summary>
    public List<LineaContableOverride>? LineasDebeOverride { get; init; }

    public int ActorUsuarioId { get; init; }

    public string? RowVersionOrigen { get; init; }

    public EstadoAsientoContable EstadoInicial { get; init; } = EstadoAsientoContable.Propuesto;
}

public sealed record LineaContableOverride(
    int CuentaContableId,
    decimal Importe,
    int? CentroCostoId = null,
    string? Concepto = null);

public sealed record ResultadoMotorContableDto(
    long AsientoContableId,
    string NumeroAsiento,
    DateOnly FechaContable,
    string TipoOperacionCodigo,
    string? TipoDocumentoOrigen,
    long? DocumentoOrigenId,
    int? SucursalId,
    string MonedaCodigo,
    decimal TipoCambio,
    string Glosa,
    decimal TotalDebe,
    decimal TotalHaber,
    string Estado,
    string TipoResultado,
    string Mensaje,
    string RowVersion,
    List<AsientoContableDetalleDto> Detalles);

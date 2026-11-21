namespace ERP_ONEMASS_BACKEND.Models.DTOs.CuentasPorCobrar;

public sealed record CuotaCuentaPorCobrarDto(
    long CuotaCuentaPorCobrarId,
    short NumeroCuota,
    DateOnly FechaVencimiento,
    decimal ImporteCuota,
    decimal SaldoCuota,
    string Estado,
    string RowVersion);

public sealed record MovimientoCuentaPorCobrarDto(
    long MovimientoCuentaPorCobrarId,
    long CuentaPorCobrarId,
    long? CuotaCuentaPorCobrarId,
    string TipoMovimiento,
    decimal Importe,
    decimal SaldoAnterior,
    decimal SaldoPosterior,
    string? Referencia,
    string? DocumentoOrigen,
    DateTime FechaCreacion,
    int? CreadoPorUsuarioId);

public sealed record CuentaPorCobrarListaDto(
    long CuentaPorCobrarId,
    string Codigo,
    int ClienteId,
    string ClienteRazonSocial,
    long ComprobanteVentaId,
    string Comprobante,
    int SucursalId,
    DateOnly FechaRegistro,
    DateOnly FechaVencimiento,
    string MonedaCodigo,
    decimal TipoCambio,
    decimal ImporteOriginal,
    decimal ImporteMonedaBase,
    decimal SaldoPendiente,
    string Estado,
    bool Bloqueada,
    long? AsientoReconocimientoId,
    int CantidadCuotas,
    string RowVersion);

public sealed record CuentaPorCobrarDetalleDto(
    long CuentaPorCobrarId,
    string Codigo,
    int ClienteId,
    string ClienteRazonSocial,
    long ComprobanteVentaId,
    string Comprobante,
    int SucursalId,
    DateOnly FechaRegistro,
    DateOnly FechaVencimiento,
    string MonedaCodigo,
    decimal TipoCambio,
    decimal ImporteOriginal,
    decimal ImporteMonedaBase,
    decimal SaldoPendiente,
    string Estado,
    bool Bloqueada,
    string? MotivoBloqueo,
    long? AsientoReconocimientoId,
    DateTime FechaCreacion,
    int? CreadoPorUsuarioId,
    string RowVersion,
    List<CuotaCuentaPorCobrarDto> Cuotas);

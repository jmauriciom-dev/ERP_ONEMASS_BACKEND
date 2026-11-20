namespace ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;

// =========================================================
// LIBRO DIARIO
// =========================================================

public sealed class LibroDiarioFiltroDto
{
    public int? Ejercicio { get; init; }
    public int? Periodo { get; init; }
    public DateOnly? FechaDesde { get; init; }
    public DateOnly? FechaHasta { get; init; }
    public string? TipoOperacion { get; init; }
    public string? NumeroAsiento { get; init; }
    public string? Documento { get; init; }
    public int? TerceroId { get; init; }
    public int? SucursalId { get; init; }
    public int? CentroCostoId { get; init; }
    public string? CuentaCodigo { get; init; }
    public string? MonedaCodigo { get; init; }
    public string? Estado { get; init; }
    public int Pagina { get; init; } = 1;
    public int TamanoPagina { get; init; } = 50;
}

public sealed record LibroDiarioLineaDto(
    long AsientoContableId,
    long AsientoContableDetalleId,
    string NumeroAsiento,
    DateOnly FechaContable,
    string Glosa,
    string? Documento,
    string CodigoCuenta,
    string NombreCuenta,
    decimal Debe,
    decimal Haber,
    string MonedaCodigo,
    decimal TipoCambio,
    int? CentroCostoId,
    string? CodigoCentroCosto,
    int? SucursalId,
    string? CodigoSucursal,
    string? TerceroTipo,
    int? TerceroId,
    string TipoOperacionCodigo,
    string? TipoDocumentoOrigen,
    long? DocumentoOrigenId,
    string Estado);

public sealed record LibroDiarioPaginadoDto(
    int Pagina,
    int TamanoPagina,
    int TotalRegistros,
    int TotalPaginas,
    decimal TotalDebePagina,
    decimal TotalHaberPagina,
    decimal TotalDebeConsulta,
    decimal TotalHaberConsulta,
    List<LibroDiarioLineaDto> Items);

// =========================================================
// LIBRO MAYOR
// =========================================================

public sealed class LibroMayorFiltroDto
{
    public string? CuentaCodigo { get; init; }
    public string? CuentaDesde { get; init; }
    public string? CuentaHasta { get; init; }
    public int? Ejercicio { get; init; }
    public int? Periodo { get; init; }
    public DateOnly? FechaDesde { get; init; }
    public DateOnly? FechaHasta { get; init; }
    public int? SucursalId { get; init; }
    public int? CentroCostoId { get; init; }
    public int? TerceroId { get; init; }
    public string? MonedaCodigo { get; init; }
}

public sealed record LibroMayorMovimientoDto(
    long AsientoContableId,
    long AsientoContableDetalleId,
    string NumeroAsiento,
    DateOnly FechaContable,
    string Glosa,
    string? Referencia,
    string TipoOperacionCodigo,
    int? SucursalId,
    int? CentroCostoId,
    int? TerceroId,
    decimal Debe,
    decimal Haber,
    decimal SaldoAcumulado);

public sealed record LibroMayorCuentaDto(
    int CuentaContableId,
    string CodigoCuenta,
    string NombreCuenta,
    string Naturaleza,
    decimal SaldoInicial,
    decimal MovimientoDebe,
    decimal MovimientoHaber,
    decimal SaldoFinal,
    List<LibroMayorMovimientoDto> Movimientos);

public sealed record LibroMayorResumenDto(
    int TotalCuentas,
    decimal TotalMovimientoDebe,
    decimal TotalMovimientoHaber);

public sealed record LibroMayorRespuestaDto(
    DateOnly? FechaDesde,
    DateOnly? FechaHasta,
    string? MonedaCodigo,
    LibroMayorResumenDto Resumen,
    List<LibroMayorCuentaDto> Cuentas);

// =========================================================
// BALANCE DE COMPROBACIÓN
// =========================================================

public sealed class BalanceComprobacionFiltroDto
{
    public int? Ejercicio { get; init; }
    public int? Periodo { get; init; }
    public DateOnly? FechaDesde { get; init; }
    public DateOnly? FechaHasta { get; init; }
    public byte? Nivel { get; init; }
    public int? SucursalId { get; init; }
    public int? CentroCostoId { get; init; }
    public string? MonedaCodigo { get; init; }
    public bool SoloConMovimiento { get; init; } = true;
}

public sealed record BalanceComprobacionLineaDto(
    int CuentaContableId,
    string Codigo,
    string Nombre,
    byte Nivel,
    string Naturaleza,
    decimal SaldoInicialDebe,
    decimal SaldoInicialHaber,
    decimal MovimientoDebe,
    decimal MovimientoHaber,
    decimal SaldoFinalDebe,
    decimal SaldoFinalHaber);

public sealed record BalanceComprobacionRespuestaDto(
    DateOnly? FechaDesde,
    DateOnly? FechaHasta,
    string? MonedaCodigo,
    decimal TotalSaldoInicialDebe,
    decimal TotalSaldoInicialHaber,
    decimal TotalMovimientoDebe,
    decimal TotalMovimientoHaber,
    decimal TotalSaldoFinalDebe,
    decimal TotalSaldoFinalHaber,
    bool CuadraMovimientos,
    bool CuadraSaldos,
    List<BalanceComprobacionLineaDto> Lineas);

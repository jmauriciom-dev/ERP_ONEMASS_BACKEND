namespace ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;

// =========================================================
// FASE 4D — FILTROS DE ESTADOS FINANCIEROS
// =========================================================

public sealed class EstadoSituacionFinancieraFiltroDto
{
    public DateOnly? FechaCorte { get; init; }
    public int? Ejercicio { get; init; }
    public int? SucursalId { get; init; }
    public string? MonedaCodigo { get; init; }
}

public sealed class EstadoResultadosFiltroDto
{
    public int? Ejercicio { get; init; }
    public string? Periodo { get; init; }
    public DateOnly? FechaDesde { get; init; }
    public DateOnly? FechaHasta { get; init; }
    public int? SucursalId { get; init; }
    public int? CentroCostoId { get; init; }
    public string? MonedaCodigo { get; init; }
}

public sealed class FlujoEfectivoFiltroDto
{
    public int? Ejercicio { get; init; }
    public string? Periodo { get; init; }
    public DateOnly? FechaDesde { get; init; }
    public DateOnly? FechaHasta { get; init; }
    public int? SucursalId { get; init; }
    public string? MonedaCodigo { get; init; }
}

// =========================================================
// FASE 4D — ESTRUCTURAS COMUNES
// =========================================================

public sealed record LineaEstadoFinancieroDto(
    int CuentaContableId,
    string Codigo,
    string Nombre,
    string Subgrupo,
    decimal Importe);

public sealed record SeccionEstadoFinancieroDto(
    string Codigo,
    string Nombre,
    decimal Subtotal,
    List<LineaEstadoFinancieroDto> Lineas);

// =========================================================
// FASE 4D — ESTADO DE SITUACIÓN FINANCIERA
// =========================================================

public sealed record EstadoSituacionFinancieraDto(
    DateOnly FechaCorte,
    int? Ejercicio,
    int? SucursalId,
    string? MonedaCodigo,
    SeccionEstadoFinancieroDto ActivoCorriente,
    SeccionEstadoFinancieroDto ActivoNoCorriente,
    SeccionEstadoFinancieroDto PasivoCorriente,
    SeccionEstadoFinancieroDto PasivoNoCorriente,
    SeccionEstadoFinancieroDto Patrimonio,
    decimal ResultadoEjercicio,
    decimal TotalActivo,
    decimal TotalPasivo,
    decimal TotalPatrimonio,
    decimal TotalPasivoYPatrimonio,
    decimal Diferencia,
    bool Cuadra);

// =========================================================
// FASE 4D — ESTADO DE RESULTADOS
// =========================================================

public sealed record EstadoResultadosDto(
    int? Ejercicio,
    string? Periodo,
    DateOnly? FechaDesde,
    DateOnly? FechaHasta,
    int? SucursalId,
    int? CentroCostoId,
    string? MonedaCodigo,
    decimal IngresosOperacionales,
    decimal CostoVentas,
    decimal UtilidadBruta,
    decimal GastosVentas,
    decimal GastosAdministrativos,
    decimal OtrosIngresosOperativos,
    decimal OtrosGastosOperativos,
    decimal OtrosIngresos,
    decimal OtrosGastos,
    decimal IngresosFinancieros,
    decimal GastosFinancieros,
    decimal ResultadoOperativo,
    decimal ResultadoAntesImpuestos,
    decimal ImpuestoRenta,
    decimal ResultadoNeto,
    List<SeccionEstadoFinancieroDto> Secciones);

// =========================================================
// FASE 4D — FLUJO DE EFECTIVO (MÉTODO DIRECTO)
// =========================================================

public sealed record FlujoEfectivoItemDto(
    long AsientoContableId,
    string NumeroAsiento,
    DateOnly FechaContable,
    string TipoOperacionCodigo,
    string Glosa,
    string CuentaContrapartida,
    decimal Entrada,
    decimal Salida,
    decimal Neto);

public sealed record ActividadFlujoEfectivoDto(
    string Codigo,
    string Nombre,
    decimal TotalEntradas,
    decimal TotalSalidas,
    decimal FlujoNeto,
    List<FlujoEfectivoItemDto> Movimientos);

public sealed record FlujoEfectivoCuentaMayorDto(
    int CuentaContableId,
    string Codigo,
    string Nombre,
    decimal SaldoInicial,
    decimal MovimientoDebe,
    decimal MovimientoHaber,
    decimal SaldoFinal);

public sealed record FlujoEfectivoDto(
    int? Ejercicio,
    string? Periodo,
    DateOnly? FechaDesde,
    DateOnly? FechaHasta,
    int? SucursalId,
    string? MonedaCodigo,
    List<string> CuentasEfectivoIncluidas,
    decimal SaldoInicial,
    decimal TotalEntradas,
    decimal TotalSalidas,
    decimal FlujoNeto,
    decimal SaldoFinal,
    decimal SaldoFinalLibroMayor,
    decimal DiferenciaConciliacion,
    bool Conciliado,
    int MovimientosInternosExcluidos,
    ActividadFlujoEfectivoDto Operacion,
    ActividadFlujoEfectivoDto Inversion,
    ActividadFlujoEfectivoDto Financiamiento,
    List<FlujoEfectivoCuentaMayorDto> DetalleLibroMayorEfectivo);

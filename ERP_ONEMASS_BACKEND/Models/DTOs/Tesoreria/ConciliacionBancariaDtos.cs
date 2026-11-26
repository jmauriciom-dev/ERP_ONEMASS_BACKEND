using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Tesoreria;

// =========================================================
// CONCILIACIÓN BANCARIA — REQUESTS (SIN CAMPOS DE ACTOR)
// =========================================================

public sealed class CrearConciliacionBancariaDto
{
    [Range(1, int.MaxValue)]
    public int CuentaBancariaId { get; set; }

    [Range(2000, 2100)]
    public int Anio { get; set; }

    [Range(1, 12)]
    public int Mes { get; set; }

    public decimal SaldoInicialBanco { get; set; }

    public decimal SaldoFinalExtracto { get; set; }

    [StringLength(500)]
    public string? Observacion { get; set; }
}

public sealed class LineaExtractoEntradaDto
{
    [Required]
    public DateOnly Fecha { get; set; }

    [Required, StringLength(100)]
    public string Referencia { get; set; } = string.Empty;

    [Required, StringLength(300)]
    public string Descripcion { get; set; } = string.Empty;

    [Range(0, double.MaxValue)]
    public decimal Cargo { get; set; }

    [Range(0, double.MaxValue)]
    public decimal Abono { get; set; }
}

public sealed class RegistrarLineasExtractoDto
{
    [Required, MinLength(1)]
    public List<LineaExtractoEntradaDto> Lineas { get; set; } = [];
}

public sealed class ImportarExtractoCsvDto
{
    [Required]
    public string ContenidoCsv { get; set; } = string.Empty;

    public bool TieneEncabezado { get; set; } = true;
}

public sealed class EmparejarAutomaticoDto
{
    [Range(0, 30)]
    public int ToleranciaDias { get; set; } = 3;
}

public sealed class EmparejarManualLineaDto
{
    [Range(1, long.MaxValue)]
    public long MovimientoBancarioId { get; set; }
}

public sealed class CerrarConciliacionBancariaDto
{
    [Required]
    public string RowVersion { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Observacion { get; set; }
}

// =========================================================
// CONCILIACIÓN BANCARIA — RESPONSES (CUENTA ENMASCARADA ****XXXX)
// =========================================================

public sealed class ConciliacionBancariaResumenDto
{
    public long ConciliacionBancariaId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public int CuentaBancariaId { get; set; }
    public string EntidadBancariaNombre { get; set; } = string.Empty;
    public string NumeroCuentaEnmascarado { get; set; } = string.Empty;
    public string MonedaCodigo { get; set; } = string.Empty;
    public int Anio { get; set; }
    public int Mes { get; set; }
    public decimal SaldoInicialBanco { get; set; }
    public decimal SaldoFinalExtracto { get; set; }
    public decimal SaldoSegunLibros { get; set; }
    public decimal Diferencia { get; set; }
    public string Estado { get; set; } = string.Empty;
    public int TotalLineas { get; set; }
    public int LineasConciliadas { get; set; }
    public int LineasPendientes { get; set; }
    public DateTime? FechaCierreUtc { get; set; }
    public string RowVersion { get; set; } = string.Empty;
}

public sealed class ExtractoBancarioLineaDto
{
    public long ExtractoBancarioLineaId { get; set; }
    public int NumeroLinea { get; set; }
    public DateOnly Fecha { get; set; }
    public string Referencia { get; set; } = string.Empty;
    public string ReferenciaNormalizada { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public decimal Cargo { get; set; }
    public decimal Abono { get; set; }
    public string Estado { get; set; } = string.Empty;
    public long? MovimientoBancarioId { get; set; }
    public bool EsEmparejamientoManual { get; set; }
    public DateTime? FechaEmparejamientoUtc { get; set; }
    public string RowVersion { get; set; } = string.Empty;
}

public sealed class ConciliacionBancariaDetalleDto
{
    public long ConciliacionBancariaId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public int CuentaBancariaId { get; set; }
    public string EntidadBancariaNombre { get; set; } = string.Empty;
    public string NumeroCuentaEnmascarado { get; set; } = string.Empty;
    public string MonedaCodigo { get; set; } = string.Empty;
    public int Anio { get; set; }
    public int Mes { get; set; }
    public decimal SaldoInicialBanco { get; set; }
    public decimal SaldoFinalExtracto { get; set; }
    public decimal SaldoSegunLibros { get; set; }
    public decimal Diferencia { get; set; }
    public decimal TotalAbonosExtracto { get; set; }
    public decimal TotalCargosExtracto { get; set; }
    public decimal SaldoExtractoCalculado { get; set; }
    public decimal AbonosLibrosEnTransito { get; set; }
    public decimal CargosLibrosEnTransito { get; set; }
    public decimal AbonosBancoNoRegistrados { get; set; }
    public decimal CargosBancoNoRegistrados { get; set; }
    public decimal DiferenciaConciliada { get; set; }
    public string Estado { get; set; } = string.Empty;
    public string? Observacion { get; set; }
    public int? CerradoPorUsuarioId { get; set; }
    public DateTime? FechaCierreUtc { get; set; }
    public string RowVersion { get; set; } = string.Empty;
    public List<ExtractoBancarioLineaDto> Lineas { get; set; } = [];
}

public sealed class ResultadoEmparejamientoAutomaticoDto
{
    public long ConciliacionBancariaId { get; set; }
    public int ToleranciaDias { get; set; }
    public int LineasEvaluadas { get; set; }
    public int LineasEmparejadas { get; set; }
    public int LineasPendientesRestantes { get; set; }
    public ConciliacionBancariaDetalleDto Conciliacion { get; set; } = null!;
}

public sealed class PartidaLibroPendienteDto
{
    public long MovimientoBancarioId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public int SucursalId { get; set; }
    public DateOnly FechaOperacion { get; set; }
    public DateOnly? FechaValor { get; set; }
    public string TipoMovimiento { get; set; } = string.Empty;
    public string MonedaCodigo { get; set; } = string.Empty;
    public decimal Cargo { get; set; }
    public decimal Abono { get; set; }
    public string Referencia { get; set; } = string.Empty;
    public string ReferenciaNormalizada { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public string DocumentoOrigenTipo { get; set; } = string.Empty;
    public long DocumentoOrigenId { get; set; }
}

public sealed class PartidasPendientesConciliacionDto
{
    public long ConciliacionBancariaId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public int CuentaBancariaId { get; set; }
    public string NumeroCuentaEnmascarado { get; set; } = string.Empty;
    public string MonedaCodigo { get; set; } = string.Empty;
    public int Anio { get; set; }
    public int Mes { get; set; }
    public string Estado { get; set; } = string.Empty;
    public decimal SaldoFinalExtracto { get; set; }
    public decimal SaldoSegunLibros { get; set; }
    public decimal Diferencia { get; set; }
    public decimal AbonosLibrosEnTransito { get; set; }
    public decimal CargosLibrosEnTransito { get; set; }
    public decimal AbonosBancoNoRegistrados { get; set; }
    public decimal CargosBancoNoRegistrados { get; set; }
    public decimal DiferenciaConciliada { get; set; }
    public List<ExtractoBancarioLineaDto> LineasExtractoPendientes { get; set; } = [];
    public List<PartidaLibroPendienteDto> MovimientosLibrosEnTransito { get; set; } = [];
}

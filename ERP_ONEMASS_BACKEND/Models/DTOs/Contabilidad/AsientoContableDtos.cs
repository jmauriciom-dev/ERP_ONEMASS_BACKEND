using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad
{
    // =========================================================
    // DTO DE ENTRADA
    // =========================================================

    /// <summary>
    /// Solicitud opcional para la generación del asiento contable
    /// propuesto desde un PagoProveedor ya aplicado.
    /// </summary>
    public class GenerarAsientoPagoProveedorDto
    {
        [Required]
        public string RowVersionPagoProveedor { get; set; } = string.Empty;
    }

    /// <summary>
    /// Solicitud opcional para contabilizar un asiento contable en estado Propuesto.
    /// </summary>
    public class ContabilizarAsientoDto
    {
        [Required]
        public string RowVersion { get; set; } = string.Empty;
    }

    /// <summary>
    /// Filtros y paginación para el listado de asientos contables.
    /// </summary>
    public sealed class AsientoContableFiltroDto
    {
        public int? Ejercicio { get; set; }
        public string? Periodo { get; set; }
        public DateOnly? FechaDesde { get; set; }
        public DateOnly? FechaHasta { get; set; }
        public string? Estado { get; set; }
        public string? TipoOperacion { get; set; }
        public string? NumeroAsiento { get; set; }
        public int? SucursalId { get; set; }
        public int Pagina { get; set; } = 1;
        public int TamanoPagina { get; set; } = 20;
    }

    /// <summary>
    /// Línea contable para creación o edición de un asiento manual o ajuste.
    /// </summary>
    public sealed class LineaAsientoManualDto
    {
        [Range(1, int.MaxValue)]
        public int CuentaContableId { get; set; }

        public int? CentroCostoId { get; set; }

        public int? SucursalId { get; set; }

        [Range(0, double.MaxValue)]
        public decimal Debe { get; set; }

        [Range(0, double.MaxValue)]
        public decimal Haber { get; set; }

        [StringLength(200)]
        public string? Referencia { get; set; }
    }

    /// <summary>
    /// Solicitud de creación de asiento manual (ASIENTO_MANUAL) o ajuste contable (AJUSTE_CONTABLE).
    /// </summary>
    public sealed class CrearAsientoManualDto
    {
        [Required, StringLength(40)]
        public string TipoOperacionCodigo { get; set; } = "ASIENTO_MANUAL";

        [Required]
        public DateOnly FechaContable { get; set; }

        [Required, StringLength(3)]
        public string MonedaCodigo { get; set; } = "PEN";

        public decimal? TipoCambio { get; set; }

        public int? SucursalId { get; set; }

        [Required, StringLength(500)]
        public string Glosa { get; set; } = string.Empty;

        [Required, MinLength(2)]
        public List<LineaAsientoManualDto> Lineas { get; set; } = [];
    }

    /// <summary>
    /// Solicitud de edición de un asiento manual o ajuste en estado Propuesto.
    /// </summary>
    public sealed class EditarAsientoManualDto
    {
        [Required, StringLength(40)]
        public string TipoOperacionCodigo { get; set; } = "ASIENTO_MANUAL";

        [Required]
        public DateOnly FechaContable { get; set; }

        [Required, StringLength(3)]
        public string MonedaCodigo { get; set; } = "PEN";

        public decimal? TipoCambio { get; set; }

        public int? SucursalId { get; set; }

        [Required, StringLength(500)]
        public string Glosa { get; set; } = string.Empty;

        [Required]
        public string RowVersion { get; set; } = string.Empty;

        [Required, MinLength(2)]
        public List<LineaAsientoManualDto> Lineas { get; set; } = [];
    }

    /// <summary>
    /// Solicitud de reversión contable de un asiento en estado Contabilizado.
    /// </summary>
    public sealed class ReversarAsientoContableDto
    {
        [Required]
        public DateOnly FechaReversion { get; set; }

        [Range(1, int.MaxValue)]
        public int PeriodoReversionId { get; set; }

        [Required, StringLength(300)]
        public string Motivo { get; set; } = string.Empty;

        [Required]
        public string RowVersion { get; set; } = string.Empty;
    }

    // =========================================================
    // DTOs DE RESPUESTA
    // =========================================================

    /// <summary>
    /// Detalle de una línea del asiento contable generado.
    /// </summary>
    public record AsientoContableDetalleDto(
        long AsientoContableDetalleId,
        int CuentaContableId,
        string CodigoCuenta,
        string NombreCuenta,
        int? CentroCostoId,
        decimal Debe,
        decimal Haber,
        string? Referencia
    );

    /// <summary>
    /// Respuesta tipada de la generación del asiento contable propuesto
    /// para un PagoProveedor aplicado.
    /// </summary>
    public record GenerarAsientoPagoRespuestaDto(
        long AsientoContableId,
        string NumeroAsiento,
        long PagoProveedorId,
        DateOnly FechaContable,
        string TipoOperacionCodigo,
        string MonedaCodigo,
        string Glosa,
        decimal TotalDebe,
        decimal TotalHaber,
        string Estado,
        string TipoResultado,
        string Mensaje,
        string RowVersionAsiento,
        string RowVersionPagoProveedor,
        List<AsientoContableDetalleDto> Detalles
    );

    /// <summary>
    /// Detalle extendido de una línea de asiento contable para consulta.
    /// </summary>
    public record AsientoContableConsultaDetalleDto(
        long AsientoContableDetalleId,
        int CuentaContableId,
        string CodigoCuenta,
        string NombreCuenta,
        string NaturalezaCodigo,
        int? CentroCostoId,
        string? CodigoCentroCosto,
        string? NombreCentroCosto,
        decimal Debe,
        decimal Haber,
        string? Referencia,
        int? SucursalId = null
    );

    /// <summary>
    /// DTO completo de lectura de un asiento contable y su trazabilidad de pago y reversión.
    /// </summary>
    public record AsientoContableConsultaDto(
        long AsientoContableId,
        string NumeroAsiento,
        DateOnly FechaContable,
        string TipoOperacionCodigo,
        string MonedaCodigo,
        string Glosa,
        decimal TotalDebe,
        decimal TotalHaber,
        string Estado,
        DateTime FechaCreacion,
        string? Creador,
        DateTime? FechaModificacion,
        bool Habilitado,
        string RowVersion,
        long? PagoProveedorId,
        long? OrdenPagoId,
        string? ReferenciaBancaria,
        List<AsientoContableConsultaDetalleDto> Detalles,
        decimal TipoCambio = 1m,
        int? PeriodoContableId = null,
        int? SucursalId = null,
        int? CreadoPorUsuarioId = null,
        int? ModificadoPorUsuarioId = null,
        long? AsientoReversadoId = null,
        string? NumeroAsientoReversado = null,
        long? AsientoReversionId = null,
        string? NumeroAsientoReversion = null
    );

    /// <summary>
    /// Resultado paginado de consulta de asientos contables.
    /// </summary>
    public record AsientoContablePaginadoDto(
        int Pagina,
        int TamanoPagina,
        int TotalRegistros,
        int TotalPaginas,
        decimal TotalDebeConsulta,
        decimal TotalHaberConsulta,
        List<AsientoContableConsultaDto> Items
    );

    /// <summary>
    /// Respuesta tipada de la reversión de un asiento contable.
    /// </summary>
    public record ReversarAsientoRespuestaDto(
        string TipoResultado,
        string Mensaje,
        long AsientoOriginalId,
        string NumeroAsientoOriginal,
        AsientoContableConsultaDto AsientoReversion
    );

    /// <summary>
    /// Respuesta tipada de la contabilización de un asiento contable.
    /// </summary>
    public record ContabilizarAsientoRespuestaDto(
        long AsientoContableId,
        string NumeroAsiento,
        DateOnly FechaContable,
        string TipoOperacionCodigo,
        string MonedaCodigo,
        string Glosa,
        decimal TotalDebe,
        decimal TotalHaber,
        string Estado,
        DateTime? FechaModificacion,
        string RowVersion,
        string TipoResultado,
        string Mensaje,
        List<AsientoContableDetalleDto> Detalles
    );
}

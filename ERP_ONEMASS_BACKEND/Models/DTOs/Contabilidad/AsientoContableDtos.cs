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
        [System.ComponentModel.DataAnnotations.Required]
        public string RowVersionPagoProveedor { get; set; } = string.Empty;
    }

    /// <summary>
    /// Solicitud opcional para contabilizar un asiento contable en estado Propuesto.
    /// </summary>
    public class ContabilizarAsientoDto
    {
        [System.ComponentModel.DataAnnotations.Required]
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
        string? Referencia
    );

    /// <summary>
    /// DTO completo de lectura de un asiento contable y su trazabilidad de pago.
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
        List<AsientoContableConsultaDetalleDto> Detalles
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

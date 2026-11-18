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
        public string? RowVersionPagoProveedor { get; set; }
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
}

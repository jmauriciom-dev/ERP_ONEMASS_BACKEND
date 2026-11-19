namespace ERP_ONEMASS_BACKEND.Models.DTOs.Pagos
{
    // =========================================================
    // DTO DE ENTRADA
    // =========================================================

    /// <summary>
    /// Tokens opcionales de concurrencia optimista para aplicar
    /// un PagoProveedor confirmado. Todos los importes y destinos
    /// se derivan en el servidor a partir de la OrdenPago y la ProgramacionPago.
    /// </summary>
    public class AplicarPagoProveedorDto
    {
        [System.ComponentModel.DataAnnotations.Required]
        public string RowVersionPagoProveedor { get; set; } = string.Empty;

        [System.ComponentModel.DataAnnotations.Required]
        public string RowVersionProgramacionPago { get; set; } = string.Empty;
    }

    // =========================================================
    // DTOs DE RESPUESTA
    // =========================================================

    /// <summary>
    /// Detalle de una aplicación de pago sobre una cuenta por pagar y su cuota asociada.
    /// </summary>
    public record AplicacionPagoDetalleRespuestaDto(
        long AplicacionPagoId,
        long CuentaPorPagarId,
        long CuotaCuentaPorPagarId,
        decimal ImporteAplicado,
        decimal SaldoCuotaAnterior,
        decimal SaldoCuotaPosterior,
        decimal SaldoCuentaAnterior,
        decimal SaldoCuentaPosterior,
        string EstadoCuentaPorPagar,
        long MovimientoCuentaPorPagarId,
        string RowVersionCuentaPorPagar,
        string RowVersionCuota
    );

    /// <summary>
    /// Resultado de la aplicación transaccional de un PagoProveedor confirmado.
    /// </summary>
    public record AplicacionPagoRespuestaDto(
        long PagoProveedorId,
        long OrdenPagoId,
        long ProgramacionPagoId,
        string EstadoProgramacion,
        string MonedaCodigo,
        decimal ImporteConfirmado,
        decimal ImporteAplicadoTotal,
        decimal ImporteRestante,
        string RowVersionPagoProveedor,
        string RowVersionProgramacionPago,
        string TipoResultado,
        string Mensaje,
        List<AplicacionPagoDetalleRespuestaDto> Aplicaciones
    );
}

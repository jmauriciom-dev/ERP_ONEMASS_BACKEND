using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Pagos
{
    // =========================================================
    // DTO DE ENTRADA
    // =========================================================

    /// <summary>
    /// Parámetros para la ejecución simulada de una OrdenPago.
    /// Admite resultados explícitos y determinísticos: Confirmado, Rechazado o Error.
    /// </summary>
    public class EjecutarOrdenPagoDto
    {
        [Required(ErrorMessage = "El resultado es obligatorio.")]
        public string Resultado { get; set; } = string.Empty;

        [Required(ErrorMessage = "La referencia bancaria es obligatoria.")]
        [StringLength(100, ErrorMessage = "La referencia bancaria no puede exceder 100 caracteres.")]
        public string ReferenciaBancaria { get; set; } = string.Empty;

        [StringLength(30, ErrorMessage = "El código de respuesta no puede exceder 30 caracteres.")]
        public string? CodigoRespuesta { get; set; }

        [StringLength(500, ErrorMessage = "El mensaje de respuesta no puede exceder 500 caracteres.")]
        public string? MensajeRespuesta { get; set; }

        public decimal? ImporteConfirmado { get; set; }

        public int? UsuarioEjecutorId { get; set; }

        public string? RowVersion { get; set; }
    }

    // =========================================================
    // DTOs DE RESPUESTA
    // =========================================================

    /// <summary>
    /// Datos de la respuesta bancaria registrada.
    /// </summary>
    public record RespuestaBancariaDto(
        long RespuestaBancariaId,
        string ReferenciaBancaria,
        DateTimeOffset FechaRespuesta,
        string Resultado,
        string? CodigoRespuesta,
        string? MensajeRespuesta,
        decimal ImporteConfirmado
    );

    /// <summary>
    /// Datos del pago a proveedor generado tras una confirmación bancaria.
    /// </summary>
    public record PagoProveedorDto(
        long PagoProveedorId,
        long OrdenPagoId,
        int ProveedorId,
        DateOnly FechaPago,
        string MonedaCodigo,
        decimal ImporteConfirmado,
        string ReferenciaBancaria
    );

    /// <summary>
    /// Respuesta del endpoint de ejecución de orden de pago.
    /// </summary>
    public record EjecucionOrdenPagoRespuestaDto(
        long OrdenPagoId,
        string CodigoOrden,
        string EstadoOrden,
        DateTimeOffset? FechaEnvio,
        string? ReferenciaEnvio,
        int? UsuarioEjecutorId,
        RespuestaBancariaDto RespuestaBancaria,
        List<PagoProveedorDto> PagosProveedor,
        string RowVersion,
        string TipoResultado,
        string Mensaje
    );
}

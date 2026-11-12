using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Pagos
{
    // =========================================================
    // ENTRADA
    // =========================================================

    /// <summary>
    /// Datos requeridos para generar una OrdenPago a partir de
    /// una ProgramacionPago en estado Autorizada.
    /// </summary>
    public sealed class GenerarOrdenPagoDto
    {
        /// <summary>
        /// Identificador de la CuentaBancaria que actuará como
        /// cuenta origen del pago. Debe ser mayor que cero.
        /// </summary>
        [Required(ErrorMessage = "La cuenta bancaria de origen es obligatoria.")]
        [Range(1, int.MaxValue,
            ErrorMessage = "El identificador de cuenta bancaria debe ser mayor que cero.")]
        public int CuentaBancariaOrigenId { get; init; }

        /// <summary>
        /// Token de control de concurrencia de ProgramacionPago,
        /// codificado en Base64. Opcional; cuando se envía se
        /// valida contra el RowVersion almacenado.
        /// </summary>
        public string? RowVersion { get; init; }
    }

    // =========================================================
    // SALIDA
    // =========================================================

    /// <summary>
    /// Resultado de la operación de generación de OrdenPago.
    /// </summary>
    public sealed record OrdenPagoGeneradaDto(
        /// <summary>Clave primaria de la OrdenPago.</summary>
        long OrdenPagoId,

        /// <summary>FK a la ProgramacionPago que originó la orden.</summary>
        long ProgramacionPagoId,

        /// <summary>Código único de la orden, formato OP-{año}-{id:D8}.</summary>
        string CodigoOrden,

        /// <summary>FK a la CuentaBancaria origen del pago.</summary>
        int CuentaBancariaOrigenId,

        /// <summary>Código ISO-4217 de la moneda (ej. "PEN", "USD").</summary>
        string MonedaCodigo,

        /// <summary>Importe a pagar, igual a ProgramacionPago.ImporteTotal.</summary>
        decimal Importe,

        /// <summary>Estado actual de la OrdenPago (p. ej. "Generada").</summary>
        string Estado,

        /// <summary>Fecha UTC de creación del registro.</summary>
        DateTime FechaCreacion,

        /// <summary>RowVersion de la OrdenPago en Base64, para uso futuro.</summary>
        string RowVersion,

        /// <summary>"CREADO" si es nueva, "EXISTENTE" si ya existía.</summary>
        string TipoResultado,

        /// <summary>Mensaje descriptivo del resultado.</summary>
        string Mensaje
    );
}

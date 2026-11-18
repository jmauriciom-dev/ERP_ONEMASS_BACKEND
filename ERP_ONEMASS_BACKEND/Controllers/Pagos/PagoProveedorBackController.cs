using System.Security.Claims;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Pagos;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.DTOs.Pagos;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace ERP_ONEMASS_BACKEND.Controllers.Pagos
{
    [ApiController]
    [Route("api/pagos-proveedor")]
    public class PagoProveedorBackController : ControllerBase
    {
        private readonly DAAplicacionPago _daAplicacionPago;
        private readonly DAAsientoContable _daAsientoContable;
        private readonly ILogger<PagoProveedorBackController> _logger;

        public PagoProveedorBackController(
            DAAplicacionPago daAplicacionPago,
            DAAsientoContable daAsientoContable,
            ILogger<PagoProveedorBackController> logger)
        {
            _daAplicacionPago = daAplicacionPago;
            _daAsientoContable = daAsientoContable;
            _logger = logger;
        }

        // =====================================================
        // APLICACIÓN TRANSACCIONAL DE PAGO A PROVEEDOR
        // =====================================================

        /// <summary>
        /// Aplica un PagoProveedor confirmado sobre las cuotas y cuentas por pagar
        /// de la programación asociada, actualiza saldos y estados, genera
        /// AplicacionPago y MovimientoCuentaPorPagar, y marca ProgramacionPago
        /// como Ejecutada cuando se cubre completamente.
        /// </summary>
        [HttpPost("{pagoProveedorId:long}/aplicar")]
        [Authorize(Roles = "EJECUTOR_TESORERIA," + RolesErp.AccesoGeneralPruebas)]
        [ProducesResponseType(typeof(AplicacionPagoRespuestaDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Aplicar(
            long pagoProveedorId,
            [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)]
            AplicarPagoProveedorDto? solicitud,
            CancellationToken cancellationToken)
        {
            if (pagoProveedorId <= 0)
            {
                return BadRequest(new
                {
                    mensaje = "El identificador del pago a proveedor no es válido."
                });
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var claimUsuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(claimUsuarioId, out var usuarioId) || usuarioId <= 0)
            {
                return Forbid();
            }

            try
            {
                var resultado = await _daAplicacionPago.AplicarAsync(
                    pagoProveedorId,
                    usuarioId,
                    solicitud,
                    cancellationToken);

                return Ok(resultado);
            }
            catch (AplicacionPagoException ex)
            {
                var cuerpo = new { mensaje = ex.Message };

                return ex.Tipo switch
                {
                    TipoErrorAplicacionPago.NoEncontrado =>
                        NotFound(cuerpo),

                    TipoErrorAplicacionPago.Conflicto =>
                        Conflict(cuerpo),

                    TipoErrorAplicacionPago.NoProcesable =>
                        UnprocessableEntity(cuerpo),

                    _ => BadRequest(cuerpo)
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error inesperado al aplicar PagoProveedor {PagoProveedorId} por Usuario {UsuarioId}.",
                    pagoProveedorId,
                    usuarioId);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new { mensaje = "No fue posible aplicar el pago a proveedor." });
            }
        }

        // =====================================================
        // GENERACIÓN DE ASIENTO CONTABLE PROPUESTO
        // =====================================================

        /// <summary>
        /// Genera (o devuelve de forma idempotente) el AsientoContable en estado Propuesto
        /// para un PagoProveedor ya aplicado completamente.
        /// No realiza contabilización, anulación ni reversión.
        /// </summary>
        [HttpPost("{pagoProveedorId:long}/generar-asiento-contable")]
        [Authorize(Roles = "CONTADOR," + RolesErp.AccesoGeneralPruebas)]
        [ProducesResponseType(typeof(GenerarAsientoPagoRespuestaDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(GenerarAsientoPagoRespuestaDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GenerarAsientoContable(
            long pagoProveedorId,
            [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)]
            GenerarAsientoPagoProveedorDto? solicitud,
            CancellationToken cancellationToken)
        {
            if (pagoProveedorId <= 0)
            {
                return BadRequest(new
                {
                    mensaje = "El identificador del pago a proveedor no es válido."
                });
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var claimUsuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(claimUsuarioId, out var usuarioId) || usuarioId <= 0)
            {
                return Forbid();
            }

            try
            {
                var resultado = await _daAsientoContable.GenerarDesdePagoProveedorAsync(
                    pagoProveedorId,
                    usuarioId,
                    solicitud,
                    cancellationToken);

                if (resultado.TipoResultado == "EXISTENTE")
                {
                    return Ok(resultado);
                }

                return StatusCode(StatusCodes.Status201Created, resultado);
            }
            catch (AsientoContableException ex)
            {
                var cuerpo = new { mensaje = ex.Message };

                return ex.Tipo switch
                {
                    TipoErrorAsientoContable.NoEncontrado =>
                        NotFound(cuerpo),

                    TipoErrorAsientoContable.Conflicto =>
                        Conflict(cuerpo),

                    TipoErrorAsientoContable.NoProcesable =>
                        UnprocessableEntity(cuerpo),

                    _ => BadRequest(cuerpo)
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error inesperado al generar asiento contable para PagoProveedor {PagoProveedorId} por Usuario {UsuarioId}.",
                    pagoProveedorId,
                    usuarioId);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new { mensaje = "No fue posible generar el asiento contable para el pago." });
            }
        }

        // =====================================================
        // CONSULTA DE ASIENTO CONTABLE POR PAGO
        // =====================================================

        /// <summary>
        /// Obtiene el detalle completo del asiento contable asociado a un PagoProveedor.
        /// </summary>
        [HttpGet("{pagoProveedorId:long}/asiento-contable")]
        [Authorize(Roles =
            "CONTADOR,EJECUTOR_TESORERIA," +
            RolesErp.Auditor + "," +
            RolesErp.Gerencia + "," +
            RolesErp.AccesoGeneralPruebas)]
        [ProducesResponseType(typeof(AsientoContableConsultaDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ObtenerAsientoContable(
            long pagoProveedorId,
            CancellationToken cancellationToken)
        {
            if (pagoProveedorId <= 0)
            {
                return BadRequest(new
                {
                    mensaje = "El identificador del pago a proveedor no es válido."
                });
            }

            try
            {
                var asiento = await _daAsientoContable.ObtenerPorPagoProveedorIdAsync(
                    pagoProveedorId,
                    cancellationToken);

                return Ok(asiento);
            }
            catch (AsientoContableException ex)
            {
                var cuerpo = new { mensaje = ex.Message };

                return ex.Tipo switch
                {
                    TipoErrorAsientoContable.NoEncontrado =>
                        NotFound(cuerpo),

                    _ => BadRequest(cuerpo)
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error inesperado al consultar el asiento contable de PagoProveedor {PagoProveedorId}.",
                    pagoProveedorId);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new { mensaje = "No fue posible consultar el asiento contable del pago." });
            }
        }
    }
}

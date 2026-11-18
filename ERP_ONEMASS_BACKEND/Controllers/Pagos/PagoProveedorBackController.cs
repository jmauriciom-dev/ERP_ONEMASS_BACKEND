using System.Security.Claims;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Pagos;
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
        private readonly ILogger<PagoProveedorBackController> _logger;

        public PagoProveedorBackController(
            DAAplicacionPago daAplicacionPago,
            ILogger<PagoProveedorBackController> logger)
        {
            _daAplicacionPago = daAplicacionPago;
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
    }
}

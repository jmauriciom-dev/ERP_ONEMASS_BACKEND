using System.Security.Claims;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Pagos;
using ERP_ONEMASS_BACKEND.Models.DTOs.Pagos;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers.Pagos
{
    [ApiController]
    [Route("api/ordenes-pago")]
    public class OrdenPagoBackController : ControllerBase
    {
        private readonly DAEjecucionOrdenPago _daEjecucion;
        private readonly ILogger<OrdenPagoBackController> _logger;

        public OrdenPagoBackController(
            DAEjecucionOrdenPago daEjecucion,
            ILogger<OrdenPagoBackController> logger)
        {
            _daEjecucion = daEjecucion;
            _logger = logger;
        }

        // =====================================================
        // EJECUCIÓN BANCARIA DE ORDEN DE PAGO (FASE 1)
        // =====================================================

        /// <summary>
        /// Ejecuta de manera simulada y determinística una OrdenPago en estado Generada.
        /// Registra la RespuestaBancaria y, únicamente si el resultado es Confirmado,
        /// genera el PagoProveedor y actualiza el estado de la orden a Confirmada.
        /// Si el resultado es Rechazado o Error, actualiza el estado correspondiente sin crear pagos.
        /// </summary>
        [HttpPost("{ordenPagoId:long}/ejecutar")]
        [Authorize(Roles = "EJECUTOR_TESORERIA," + RolesErp.AccesoGeneralPruebas)]
        [ProducesResponseType(
            typeof(EjecucionOrdenPagoRespuestaDto),
            StatusCodes.Status200OK
        )]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Ejecutar(
            long ordenPagoId,
            [FromBody] EjecutarOrdenPagoDto solicitud,
            CancellationToken cancellationToken)
        {
            if (ordenPagoId <= 0)
            {
                return BadRequest(new
                {
                    mensaje = "El identificador de la orden de pago no es válido."
                });
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var usuarioId) || usuarioId <= 0)
                    return Forbid();
                var resultado = await _daEjecucion.EjecutarAsync(
                    ordenPagoId,
                    usuarioId,
                    solicitud,
                    cancellationToken
                );

                return Ok(resultado);
            }
            catch (EjecucionOrdenPagoException ex)
            {
                var cuerpo = new { mensaje = ex.Message };

                return ex.Tipo switch
                {
                    TipoErrorEjecucionOrdenPago.NoEncontrado =>
                        NotFound(cuerpo),

                    TipoErrorEjecucionOrdenPago.Conflicto =>
                        Conflict(cuerpo),

                    TipoErrorEjecucionOrdenPago.NoAutorizado =>
                        StatusCode(StatusCodes.Status403Forbidden, cuerpo),

                    TipoErrorEjecucionOrdenPago.EntidadInactiva =>
                        UnprocessableEntity(cuerpo),

                    _ => BadRequest(cuerpo)
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error inesperado al ejecutar OrdenPago {OrdenPagoId}.",
                    ordenPagoId);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new { mensaje = "No fue posible ejecutar la orden de pago." }
                );
            }
        }
    }
}

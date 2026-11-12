using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Pagos;
using ERP_ONEMASS_BACKEND.Models.DTOs.Pagos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace ERP_ONEMASS_BACKEND.Controllers.Pagos
{
    [ApiController]
    [Route("api/programaciones-pago")]
    public class ProgramacionPagoBackController : ControllerBase
    {
        private readonly DAProgramacionPago _daProgramacionPago;
        private readonly DAOrdenPago _daOrdenPago;
        private readonly ILogger<ProgramacionPagoBackController> _logger;

        public ProgramacionPagoBackController(
            DAProgramacionPago daProgramacionPago,
            DAOrdenPago daOrdenPago,
            ILogger<ProgramacionPagoBackController> logger)
        {
            _daProgramacionPago = daProgramacionPago;
            _daOrdenPago = daOrdenPago;
            _logger = logger;
        }

        [HttpGet]
        [ProducesResponseType(
            typeof(List<ProgramacionPagoListaDto>),
            StatusCodes.Status200OK
        )]
        public async Task<IActionResult> Listar(
            CancellationToken cancellationToken)
        {
            var programaciones = await _daProgramacionPago.ListarAsync(
                cancellationToken
            );

            return Ok(programaciones);
        }

        [HttpGet("{id:long}")]
        [ProducesResponseType(
            typeof(ProgramacionPagoDetalleRespuestaDto),
            StatusCodes.Status200OK
        )]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Obtener(
            long id,
            CancellationToken cancellationToken)
        {
            if (id <= 0)
            {
                return BadRequest(new
                {
                    mensaje = "El identificador no es válido."
                });
            }

            var programacion = await _daProgramacionPago.ObtenerPorIdAsync(
                id,
                cancellationToken
            );

            if (programacion is null)
            {
                return NotFound(new
                {
                    mensaje = "Programación de pago no encontrada."
                });
            }

            return Ok(programacion);
        }

        [HttpPost("{id:long}/enviar-autorizacion")]
        [ProducesResponseType(
            typeof(EnviarAutorizacionProgramacionPagoDto),
            StatusCodes.Status200OK
        )]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> EnviarAAutorizacion(
            long id,
            CancellationToken cancellationToken)
        {
            try
            {
                var respuesta = await _daProgramacionPago.EnviarAAutorizacionAsync(
                    id,
                    cancellationToken
                );

                return Ok(respuesta);
            }
            catch (ProgramacionPagoException ex)
            {
                var respuesta = new { mensaje = ex.Message };
                return ex.Tipo switch
                {
                    TipoErrorProgramacionPago.NoEncontrado => NotFound(respuesta),
                    TipoErrorProgramacionPago.Conflicto => Conflict(respuesta),
                    _ => BadRequest(respuesta)
                };
            }
        }

        [HttpGet("{id:long}/autorizaciones")]
        [ProducesResponseType(
            typeof(List<AutorizacionPagoDto>),
            StatusCodes.Status200OK
        )]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> ListarAutorizaciones(
            long id,
            CancellationToken cancellationToken)
        {
            if (id <= 0)
            {
                return BadRequest(new
                {
                    mensaje = "El identificador no es válido."
                });
            }

            var autorizaciones = await _daProgramacionPago.ListarAutorizacionesAsync(
                id,
                cancellationToken
            );

            if (autorizaciones is null)
            {
                return NotFound(new
                {
                    mensaje = "Programación de pago no encontrada."
                });
            }

            return Ok(autorizaciones);
        }

        [HttpPatch("{programacionId:long}/autorizaciones/{autorizacionId:long}/decision")]
        [ProducesResponseType(
            typeof(DecisionAutorizacionPagoRespuestaDto),
            StatusCodes.Status200OK
        )]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> DecidirAutorizacion(
            long programacionId,
            long autorizacionId,
            [FromBody] DecidirAutorizacionPagoDto solicitud,
            CancellationToken cancellationToken)
        {
            try
            {
                var respuesta = await _daProgramacionPago.DecidirAutorizacionAsync(
                    programacionId,
                    autorizacionId,
                    solicitud,
                    cancellationToken
                );

                return Ok(respuesta);
            }
            catch (ProgramacionPagoException ex)
            {
                var respuesta = new { mensaje = ex.Message };
                return ex.Tipo switch
                {
                    TipoErrorProgramacionPago.NoEncontrado => NotFound(respuesta),
                    TipoErrorProgramacionPago.Conflicto => Conflict(respuesta),
                    TipoErrorProgramacionPago.NoAutorizado =>
                        StatusCode(StatusCodes.Status403Forbidden, respuesta),
                    _ => BadRequest(respuesta)
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error inesperado al decidir la autorización {AutorizacionId} de la programación {ProgramacionId}",
                    autorizacionId,
                    programacionId);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new { mensaje = "No fue posible registrar la decisión de autorización." }
                );
            }
        }

        [HttpPost]
        [ProducesResponseType(
            typeof(ProgramacionPagoCreadaDto),
            StatusCodes.Status201Created
        )]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Crear(
            [FromBody] CrearProgramacionPagoDto solicitud,
            CancellationToken cancellationToken)
        {
            try
            {
                var programacion = await _daProgramacionPago.CrearAsync(
                    solicitud,
                    cancellationToken
                );

                return CreatedAtAction(
                    nameof(Obtener),
                    new { id = programacion.ProgramacionPagoId },
                    programacion
                );
            }
            catch (ProgramacionPagoException ex)
            {
                var respuesta = new { mensaje = ex.Message };
                return ex.Tipo switch
                {
                    TipoErrorProgramacionPago.NoEncontrado => NotFound(respuesta),
                    TipoErrorProgramacionPago.Conflicto => Conflict(respuesta),
                    _ => BadRequest(respuesta)
                };
            }
        }

        // =====================================================
        // GENERACIÓN DE ORDEN DE PAGO
        // =====================================================

        /// <summary>
        /// Genera una OrdenPago a partir de una ProgramacionPago
        /// en estado Autorizada.
        /// Si ya existe una OrdenPago en estado Generada para esta
        /// programación, la devuelve sin crear un duplicado (HTTP 200,
        /// TipoResultado = "EXISTENTE").
        /// </summary>
        [HttpPost("{programacionId:long}/generar-orden-pago")]
        [ProducesResponseType(
            typeof(OrdenPagoGeneradaDto),
            StatusCodes.Status201Created
        )]
        [ProducesResponseType(
            typeof(OrdenPagoGeneradaDto),
            StatusCodes.Status200OK
        )]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GenerarOrdenPago(
            long programacionId,
            [FromBody] GenerarOrdenPagoDto solicitud,
            CancellationToken cancellationToken)
        {
            // Validación básica de la ruta
            if (programacionId <= 0)
            {
                return BadRequest(new
                {
                    mensaje = "El identificador de programación de pago no es válido."
                });
            }

            // Validación del modelo (DataAnnotations)
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                var resultado = await _daOrdenPago.GenerarAsync(
                    programacionId,
                    solicitud,
                    cancellationToken
                );

                // Idempotencia: orden ya existía
                if (resultado.TipoResultado == "EXISTENTE")
                {
                    return Ok(resultado);
                }

                // Nueva orden creada
                return StatusCode(StatusCodes.Status201Created, resultado);
            }
            catch (OrdenPagoException ex)
            {
                var cuerpo = new { mensaje = ex.Message };

                return ex.Tipo switch
                {
                    TipoErrorOrdenPago.NoEncontrado =>
                        NotFound(cuerpo),

                    TipoErrorOrdenPago.Conflicto =>
                        Conflict(cuerpo),

                    TipoErrorOrdenPago.EntidadInactiva =>
                        UnprocessableEntity(cuerpo),

                    _ => BadRequest(cuerpo)
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error inesperado al generar OrdenPago para " +
                    "ProgramacionPago {ProgramacionId}.",
                    programacionId);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new { mensaje = "No fue posible generar la orden de pago." }
                );
            }
        }
    }
}

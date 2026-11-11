using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Pagos;
using ERP_ONEMASS_BACKEND.Models.DTOs.Pagos;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers.Pagos
{
    [ApiController]
    [Route("api/programaciones-pago")]
    public class ProgramacionPagoBackController : ControllerBase
    {
        private readonly DAProgramacionPago _daProgramacionPago;

        public ProgramacionPagoBackController(
            DAProgramacionPago daProgramacionPago)
        {
            _daProgramacionPago = daProgramacionPago;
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
    }
}

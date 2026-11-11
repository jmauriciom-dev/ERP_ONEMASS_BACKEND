using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Compras;
using ERP_ONEMASS_BACKEND.Models.DTOs.Compras;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers
{
    [ApiController]
    [Route("api/solicitudes-pedido")]
    public class SolicitudPedidoBackController : ControllerBase
    {
        private readonly DASolicitudPedido _daSolicitudPedido;

        public SolicitudPedidoBackController(DASolicitudPedido daSolicitudPedido)
        {
            _daSolicitudPedido = daSolicitudPedido;
        }

        // GET api/solicitudes-pedido?estado=PENDIENTE_AUTORIZACION
        [HttpGet]
        public async Task<IActionResult> Listar([FromQuery] string? estado)
        {
            return Ok(await _daSolicitudPedido.ListarAsync(estado));
        }

        [HttpGet("{id:long}")]
        public async Task<IActionResult> Obtener(long id)
        {
            var solicitud = await _daSolicitudPedido.ObtenerAsync(id);

            if (solicitud is null)
            {
                return NotFound(new { mensaje = "Solicitud de pedido no encontrada." });
            }

            return Ok(solicitud);
        }

        // Registrar solicitud de pedido (queda PENDIENTE_AUTORIZACION)
        [HttpPost]
        public async Task<IActionResult> Crear([FromBody] SolicitudPedidoGuardarDto dto)
        {
            try
            {
                var solicitud = await _daSolicitudPedido.CrearAsync(dto);
                return CreatedAtAction(nameof(Obtener), new { id = solicitud.Id }, solicitud);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        // Corregir solicitud (solo RECHAZADA): la reenvía a autorización
        [HttpPut("{id:long}")]
        public Task<IActionResult> Corregir(long id, [FromBody] SolicitudPedidoGuardarDto dto)
            => Ejecutar(() => _daSolicitudPedido.CorregirAsync(id, dto));

        [HttpPost("{id:long}/aprobar")]
        public Task<IActionResult> Aprobar(long id)
            => Ejecutar(() => _daSolicitudPedido.AprobarAsync(id));

        [HttpPost("{id:long}/rechazar")]
        public Task<IActionResult> Rechazar(long id, [FromBody] MotivoRechazoDto dto)
            => Ejecutar(() => _daSolicitudPedido.RechazarAsync(id, dto.Motivo));

        private async Task<IActionResult> Ejecutar(Func<Task<SolicitudPedidoDto?>> accion)
        {
            try
            {
                var solicitud = await accion();

                if (solicitud is null)
                {
                    return NotFound(new { mensaje = "Solicitud de pedido no encontrada." });
                }

                return Ok(solicitud);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }
    }
}

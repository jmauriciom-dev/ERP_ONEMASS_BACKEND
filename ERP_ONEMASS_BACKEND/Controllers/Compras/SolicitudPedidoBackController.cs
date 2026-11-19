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
        private readonly ILogger<SolicitudPedidoBackController> _logger;

        public SolicitudPedidoBackController(
            DASolicitudPedido daSolicitudPedido,
            ILogger<SolicitudPedidoBackController> logger)
        {
            _daSolicitudPedido = daSolicitudPedido;
            _logger = logger;
        }

        [HttpGet]
        public Task<IActionResult> Listar([FromQuery] string? estado, CancellationToken cancellationToken)
            => Ejecutar(async () => Ok(await _daSolicitudPedido.ListarAsync(
                estado, cancellationToken: cancellationToken)));

        [HttpGet("{id:long}")]
        public Task<IActionResult> Obtener(long id, CancellationToken cancellationToken)
            => Ejecutar(async () =>
            {
                var solicitud = await _daSolicitudPedido.ObtenerAsync(id, cancellationToken: cancellationToken);
                return solicitud is null
                    ? NotFound(new { mensaje = "Solicitud de pedido no encontrada." })
                    : Ok(solicitud);
            });

        [HttpPost]
        public Task<IActionResult> Crear(
            [FromBody] SolicitudPedidoGuardarDto dto,
            CancellationToken cancellationToken)
            => Ejecutar(async () =>
            {
                var solicitud = await _daSolicitudPedido.CrearAsync(dto, cancellationToken);
                return CreatedAtAction(nameof(Obtener), new { id = solicitud.Id }, solicitud);
            });

        [HttpPut("{id:long}")]
        public Task<IActionResult> Corregir(
            long id,
            [FromBody] SolicitudPedidoGuardarDto dto,
            CancellationToken cancellationToken)
            => Ejecutar(async () => Resultado(await _daSolicitudPedido.CorregirAsync(
                id, dto, cancellationToken: cancellationToken)));

        [HttpPost("{id:long}/aprobar")]
        public Task<IActionResult> Aprobar(long id, CancellationToken cancellationToken)
            => Ejecutar(async () => Resultado(await _daSolicitudPedido.AprobarAsync(id, cancellationToken)));

        [HttpPost("{id:long}/rechazar")]
        public Task<IActionResult> Rechazar(
            long id,
            [FromBody] MotivoRechazoDto dto,
            CancellationToken cancellationToken)
            => Ejecutar(async () => Resultado(await _daSolicitudPedido.RechazarAsync(
                id, dto.Motivo, cancellationToken)));

        private IActionResult Resultado(SolicitudPedidoDto? solicitud) => solicitud is null
            ? NotFound(new { mensaje = "Solicitud de pedido no encontrada." })
            : Ok(solicitud);

        private async Task<IActionResult> Ejecutar(Func<Task<IActionResult>> accion)
        {
            try
            {
                return await accion();
            }
            catch (Exception ex)
            {
                return SolicitudPedidoApiErrores.Mapear(ex, _logger);
            }
        }
    }
}

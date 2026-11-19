using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Compras;
using ERP_ONEMASS_BACKEND.Models.DTOs.Compras;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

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

        private int ActorId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        private bool EsGeneral => User.IsInRole(RolesErp.AccesoGeneralPruebas);
        private bool SoloSolicitante => User.IsInRole("SOLICITANTE_AREA") &&
            !User.IsInRole("JEFATURA_AREA") && !User.IsInRole("ANALISTA_COMPRAS") &&
            !User.IsInRole("COMITE_COMPRAS") && !EsGeneral;

        [HttpGet]
        public Task<IActionResult> Listar([FromQuery] string? estado, CancellationToken cancellationToken)
            => Ejecutar(async () => Ok(await _daSolicitudPedido.ListarAsync(
                estado, SoloSolicitante ? ActorId : null, cancellationToken)));

        [HttpGet("{id:long}")]
        public Task<IActionResult> Obtener(long id, CancellationToken cancellationToken)
            => Ejecutar(async () =>
            {
                var solicitud = await _daSolicitudPedido.ObtenerAsync(id, cancellationToken: cancellationToken);
                if (solicitud is null)
                    return NotFound(new { mensaje = "Solicitud de pedido no encontrada." });
                if (SoloSolicitante && !await _daSolicitudPedido.EsCreadorAsync(id, ActorId, cancellationToken))
                    return Forbid();
                return Ok(solicitud);
            });

        [HttpPost]
        public Task<IActionResult> Crear(
            [FromBody] SolicitudPedidoGuardarDto dto,
            CancellationToken cancellationToken)
            => Ejecutar(async () =>
            {
                var solicitud = await _daSolicitudPedido.CrearAsync(
                    dto, cancellationToken, actorId: ActorId);
                return CreatedAtAction(nameof(Obtener), new { id = solicitud.Id }, solicitud);
            });

        [HttpPut("{id:long}")]
        public Task<IActionResult> Corregir(
            long id,
            [FromBody] SolicitudPedidoGuardarDto dto,
            CancellationToken cancellationToken)
            => Ejecutar(async () =>
            {
                if (!EsGeneral && !await _daSolicitudPedido.EsCreadorAsync(id, ActorId, cancellationToken))
                    return Forbid();
                return Resultado(await _daSolicitudPedido.CorregirAsync(
                    id,
                    dto,
                    EsGeneral ? null : ActorId,
                    cancellationToken,
                    actorId: ActorId));
            });

        [HttpPost("{id:long}/aprobar")]
        public Task<IActionResult> Aprobar(long id, CancellationToken cancellationToken)
            => Ejecutar(async () =>
            {
                if (!await _daSolicitudPedido.PuedeDecidirAsync(id, ActorId, EsGeneral, cancellationToken))
                    return Forbid();
                return Resultado(await _daSolicitudPedido.AprobarAsync(
                    id, cancellationToken, actorId: ActorId));
            });

        [HttpPost("{id:long}/rechazar")]
        public Task<IActionResult> Rechazar(
            long id,
            [FromBody] MotivoRechazoDto dto,
            CancellationToken cancellationToken)
            => Ejecutar(async () =>
            {
                if (!await _daSolicitudPedido.PuedeDecidirAsync(id, ActorId, EsGeneral, cancellationToken))
                    return Forbid();
                return Resultado(await _daSolicitudPedido.RechazarAsync(
                    id, dto.Motivo, cancellationToken, actorId: ActorId));
            });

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

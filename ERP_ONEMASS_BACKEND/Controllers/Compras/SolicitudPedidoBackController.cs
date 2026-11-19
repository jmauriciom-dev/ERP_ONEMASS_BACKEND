using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Compras;
using ERP_ONEMASS_BACKEND.Data;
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
        private readonly ApplicationDbContext _db;

        public SolicitudPedidoBackController(DASolicitudPedido daSolicitudPedido, ApplicationDbContext db)
        {
            _daSolicitudPedido = daSolicitudPedido;
            _db = db;
        }

        private int ActorId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        private bool EsGeneral => User.IsInRole(RolesErp.AccesoGeneralPruebas);
        private bool SoloSolicitante => User.IsInRole("SOLICITANTE_AREA") &&
            !User.IsInRole("JEFATURA_AREA") && !User.IsInRole("ANALISTA_COMPRAS") &&
            !User.IsInRole("COMITE_COMPRAS") && !EsGeneral;

        // GET api/solicitudes-pedido?estado=PENDIENTE_AUTORIZACION
        [HttpGet]
        public async Task<IActionResult> Listar([FromQuery] string? estado)
        {
            return Ok(await _daSolicitudPedido.ListarAsync(estado, SoloSolicitante ? ActorId : null));
        }

        [HttpGet("{id:long}")]
        public async Task<IActionResult> Obtener(long id)
        {
            var solicitud = await _daSolicitudPedido.ObtenerAsync(id);

            if (solicitud is null)
            {
                return NotFound(new { mensaje = "Solicitud de pedido no encontrada." });
            }

            if (SoloSolicitante && !await EsCreador(id)) return Forbid();

            return Ok(solicitud);
        }

        // Registrar solicitud de pedido (queda PENDIENTE_AUTORIZACION)
        [HttpPost]
        public async Task<IActionResult> Crear([FromBody] SolicitudPedidoGuardarDto dto)
        {
            try
            {
                var solicitud = await _daSolicitudPedido.CrearAsync(dto, ActorId);
                return CreatedAtAction(nameof(Obtener), new { id = solicitud.Id }, solicitud);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        // Corregir solicitud (solo RECHAZADA): la reenvía a autorización
        [HttpPut("{id:long}")]
        public async Task<IActionResult> Corregir(long id, [FromBody] SolicitudPedidoGuardarDto dto)
        {
            if (!EsGeneral && !await EsCreador(id)) return Forbid();
            return await Ejecutar(() => _daSolicitudPedido.CorregirAsync(
                id, dto, EsGeneral ? null : ActorId, ActorId));
        }

        [HttpPost("{id:long}/aprobar")]
        public async Task<IActionResult> Aprobar(long id)
        {
            if (!await PuedeDecidir(id)) return Forbid();
            return await Ejecutar(() => _daSolicitudPedido.AprobarAsync(id, ActorId));
        }

        [HttpPost("{id:long}/rechazar")]
        public async Task<IActionResult> Rechazar(long id, [FromBody] MotivoRechazoDto dto)
        {
            if (!await PuedeDecidir(id)) return Forbid();
            return await Ejecutar(() => _daSolicitudPedido.RechazarAsync(id, dto.Motivo, ActorId));
        }

        private Task<bool> EsCreador(long id) => _db.SolicitudPedido.AsNoTracking()
            .AnyAsync(s => s.Id == id && s.CreadoPorUsuarioId == ActorId);

        private async Task<bool> PuedeDecidir(long id)
        {
            if (EsGeneral) return true;
            var creador = await _db.SolicitudPedido.AsNoTracking()
                .Where(s => s.Id == id).Select(s => s.CreadoPorUsuarioId).FirstOrDefaultAsync();
            return creador.HasValue && creador.Value != ActorId;
        }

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

using System.Security.Claims;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros;
using ERP_ONEMASS_BACKEND.Models.DTOs.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers.Maestros
{
    [ApiController]
    [Route("api/condiciones-pago")]
    public class CondicionPagoBackController
        : ControllerBase
    {
        private readonly DACondicionPago
            _daCondicionPago;

        public CondicionPagoBackController(
            DACondicionPago daCondicionPago)
        {
            _daCondicionPago = daCondicionPago;
        }

        [HttpGet]
        public async Task<IActionResult> Listar()
        {
            var condicionesPago =
                await _daCondicionPago.ListarAsync();

            return Ok(condicionesPago);
        }

        [HttpPost]
        [Authorize(Roles = "GESTOR_MAESTROS,CONTADOR," + RolesErp.AccesoGeneralPruebas)]
        [ProducesResponseType(typeof(CondicionPagoListaDto), StatusCodes.Status201Created)]
        public async Task<IActionResult> Crear([FromBody] CondicionPagoCrearDto dto, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var usuarioId) || usuarioId <= 0)
                return Forbid();

            var (creada, error, esConflicto) = await _daCondicionPago.CrearAsync(dto, usuarioId, cancellationToken);
            if (creada is null)
                return esConflicto ? Conflict(new { mensaje = error }) : BadRequest(new { mensaje = error });

            return StatusCode(StatusCodes.Status201Created, creada);
        }
    }
}
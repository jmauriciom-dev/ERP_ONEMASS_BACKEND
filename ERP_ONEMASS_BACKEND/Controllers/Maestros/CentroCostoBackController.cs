using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros;
using ERP_ONEMASS_BACKEND.Models.DTOs.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers.Maestros
{
    [ApiController]
    [Route("api/centros-costo")]
    public class CentroCostoBackController : ControllerBase
    {
        private readonly DACentroCosto _daCentroCosto;

        public CentroCostoBackController(DACentroCosto daCentroCosto)
        {
            _daCentroCosto = daCentroCosto;
        }

        [HttpGet]
        [Authorize]
        [ProducesResponseType(typeof(List<CentroCostoListaDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> Listar()
        {
            var items = await _daCentroCosto.ListarAsync();
            return Ok(items);
        }

        [HttpPost]
        [Authorize(Roles = "GESTOR_MAESTROS,CONTADOR,CONTADOR_GENERAL," + RolesErp.AccesoGeneralPruebas)]
        [ProducesResponseType(typeof(CentroCostoListaDto), StatusCodes.Status201Created)]
        public async Task<IActionResult> Crear([FromBody] CentroCostoCrearDto dto, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var (creado, error, esConflicto) = await _daCentroCosto.CrearAsync(dto, cancellationToken);
            if (creado is null)
                return esConflicto ? Conflict(new { mensaje = error }) : BadRequest(new { mensaje = error });

            return StatusCode(StatusCodes.Status201Created, creado);
        }
    }
}

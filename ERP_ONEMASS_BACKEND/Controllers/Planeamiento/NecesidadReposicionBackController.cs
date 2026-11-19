using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Planeamiento;
using ERP_ONEMASS_BACKEND.Models.DTOs.Planeamiento;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers.Planeamiento
{
    // PE.01.04.01 - Cálculo de necesidades netas de reposición
    [ApiController]
    [Authorize(Roles = RolesPlaneamiento)]
    [Route("api/planeamiento/necesidades")]
    public class NecesidadReposicionBackController : ControllerBase
    {
        private const string RolesPlaneamiento = "ANALISTA_PLANEAMIENTO," + RolesErp.AccesoGeneralPruebas;

        private readonly DANecesidadReposicion _daNecesidad;

        public NecesidadReposicionBackController(DANecesidadReposicion daNecesidad)
        {
            _daNecesidad = daNecesidad;
        }

        // GET api/planeamiento/necesidades/ciclo/3/resumen
        [HttpGet("ciclo/{cicloId:int}/resumen")]
        public async Task<IActionResult> Resumen(int cicloId)
        {
            var resumen = await _daNecesidad.ObtenerResumenAsync(cicloId);

            if (resumen is null)
            {
                return NotFound(new { mensaje = "Ciclo de planeamiento no encontrado." });
            }

            return Ok(resumen);
        }

        // GET api/planeamiento/necesidades/ciclo/3/almacenes
        [HttpGet("ciclo/{cicloId:int}/almacenes")]
        public async Task<IActionResult> ListarAlmacenes(int cicloId)
        {
            var almacenes = await _daNecesidad.ListarAlmacenesAsync(cicloId);

            if (almacenes is null)
            {
                return NotFound(new { mensaje = "Ciclo de planeamiento no encontrado." });
            }

            return Ok(almacenes);
        }

        // GET api/planeamiento/necesidades/ciclo/3?almacenId=2&claseId=1&soloRequiere=true&pagina=1&tamano=50
        [HttpGet("ciclo/{cicloId:int}")]
        public async Task<IActionResult> Listar(
            int cicloId,
            [FromQuery] int? almacenId,
            [FromQuery] short? claseId,
            [FromQuery] bool? soloRequiere,
            [FromQuery] int pagina = 1,
            [FromQuery] int tamano = 50)
        {
            var resultado = await _daNecesidad.ListarAsync(
                cicloId, almacenId, claseId, soloRequiere, pagina, tamano);

            if (resultado is null)
            {
                return NotFound(new { mensaje = "Ciclo de planeamiento no encontrado." });
            }

            return Ok(resultado);
        }

        // POST api/planeamiento/necesidades/calcular
        [HttpPost("calcular")]
        public async Task<IActionResult> Calcular([FromBody] CalcularNecesidadesDto dto)
        {
            try
            {
                var resumen = await _daNecesidad.CalcularAsync(dto);
                return Ok(resumen);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }
    }
}
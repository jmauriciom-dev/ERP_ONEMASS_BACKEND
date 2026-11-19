using System.Security.Claims;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Planeamiento;
using ERP_ONEMASS_BACKEND.Models.DTOs.Planeamiento;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers.Planeamiento
{
    // PE.01.03.01 - Clasificación ABC y análisis de rotación de SKU
    [ApiController]
    [Authorize(Roles = RolesPlaneamiento)]
    [Route("api/planeamiento/abc")]
    public class ClasificacionAbcBackController : ControllerBase
    {
        private const string RolesPlaneamiento = "ANALISTA_PLANEAMIENTO," + RolesErp.AccesoGeneralPruebas;

        private readonly DAClasificacionAbc _daClasificacion;

        private int? UsuarioActualId =>
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
                ? id
                : null;

        public ClasificacionAbcBackController(DAClasificacionAbc daClasificacion)
        {
            _daClasificacion = daClasificacion;
        }

        // GET api/planeamiento/abc/criterios
        [HttpGet("criterios")]
        public IActionResult ListarCriterios()
        {
            return Ok(_daClasificacion.ListarCriterios());
        }

        // GET api/planeamiento/abc/ciclo/3?claseId=1&soloBajaRotacion=true&pagina=1&tamano=50
        [HttpGet("ciclo/{cicloId:int}")]
        public async Task<IActionResult> Listar(
            int cicloId,
            [FromQuery] short? claseId,
            [FromQuery] bool? soloBajaRotacion,
            [FromQuery] int pagina = 1,
            [FromQuery] int tamano = 50)
        {
            var resultado = await _daClasificacion.ListarAsync(
                cicloId, claseId, soloBajaRotacion, pagina, tamano);

            if (resultado is null)
            {
                return NotFound(new { mensaje = "Ciclo de planeamiento no encontrado." });
            }

            return Ok(resultado);
        }

        // GET api/planeamiento/abc/ciclo/3/resumen
        [HttpGet("ciclo/{cicloId:int}/resumen")]
        public async Task<IActionResult> Resumen(int cicloId)
        {
            var resumen = await _daClasificacion.ObtenerResumenAsync(cicloId);

            if (resumen is null)
            {
                return NotFound(new { mensaje = "Ciclo de planeamiento no encontrado." });
            }

            return Ok(resumen);
        }

        // POST api/planeamiento/abc/generar
        [HttpPost("generar")]
        public async Task<IActionResult> Generar([FromBody] GenerarClasificacionAbcDto dto)
        {
            try
            {
                var resumen = await _daClasificacion.GenerarAsync(dto, UsuarioActualId);
                return Ok(resumen);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }
    }
}
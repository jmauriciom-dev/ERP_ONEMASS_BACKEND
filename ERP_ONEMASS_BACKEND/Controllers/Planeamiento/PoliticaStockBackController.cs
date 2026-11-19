using System.Security.Claims;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Planeamiento;
using ERP_ONEMASS_BACKEND.Models.DTOs.Planeamiento;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers.Planeamiento
{
    // PE.01.03.02 - Cálculo de stock mínimo, máximo y de seguridad
    [ApiController]
    [Authorize(Roles = RolesElaboracion)]
    [Route("api/planeamiento/politicas")]
    public class PoliticaStockBackController : ControllerBase
    {
        private const string RolesElaboracion = "ANALISTA_PLANEAMIENTO," + RolesErp.AccesoGeneralPruebas;

        // Aún no existe un rol "Jefatura de Logística" en RolesErp. Mientras tanto la decisión
        // la toma otro usuario con acceso al módulo (el DA impide que decida quien elaboró).
        // Cuando exista el rol, cámbielo aquí.
        private const string RolesDecision = "ANALISTA_PLANEAMIENTO," + RolesErp.AccesoGeneralPruebas;

        private readonly DAPoliticaStock _daPolitica;

        private int? UsuarioActualId =>
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
                ? id
                : null;

        public PoliticaStockBackController(DAPoliticaStock daPolitica)
        {
            _daPolitica = daPolitica;
        }

        // GET api/planeamiento/politicas/ciclo/3
        [HttpGet("ciclo/{cicloId:int}")]
        public async Task<IActionResult> ListarPorCiclo(int cicloId)
        {
            var politicas = await _daPolitica.ListarPorCicloAsync(cicloId);

            if (politicas is null)
            {
                return NotFound(new { mensaje = "Ciclo de planeamiento no encontrado." });
            }

            return Ok(politicas);
        }

        // GET api/planeamiento/politicas/5
        [HttpGet("{id:int}")]
        public async Task<IActionResult> Obtener(int id)
        {
            var politica = await _daPolitica.ObtenerAsync(id);

            if (politica is null)
            {
                return NotFound(new { mensaje = "Política de stock no encontrada." });
            }

            return Ok(politica);
        }

        // GET api/planeamiento/politicas/5/detalles?claseId=1&pagina=1&tamano=50
        [HttpGet("{id:int}/detalles")]
        public async Task<IActionResult> ListarDetalles(
            int id,
            [FromQuery] short? claseId,
            [FromQuery] int pagina = 1,
            [FromQuery] int tamano = 50)
        {
            var resultado = await _daPolitica.ListarDetallesAsync(id, claseId, pagina, tamano);

            if (resultado is null)
            {
                return NotFound(new { mensaje = "Política de stock no encontrada." });
            }

            return Ok(resultado);
        }

        // POST api/planeamiento/politicas/generar
        [HttpPost("generar")]
        public async Task<IActionResult> Generar([FromBody] GenerarPoliticaStockDto dto)
        {
            try
            {
                var politica = await _daPolitica.GenerarAsync(dto, UsuarioActualId);
                return CreatedAtAction(nameof(Obtener), new { id = politica.Id }, politica);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        // POST api/planeamiento/politicas/5/enviar
        [HttpPost("{id:int}/enviar")]
        public Task<IActionResult> Enviar(int id)
        {
            return EjecutarAsync(id, () => _daPolitica.EnviarARevisionAsync(id, UsuarioActualId));
        }

        // POST api/planeamiento/politicas/5/aprobar
        [HttpPost("{id:int}/aprobar")]
        [Authorize(Roles = RolesDecision)]
        public Task<IActionResult> Aprobar(int id, [FromBody] DecisionPoliticaStockDto dto)
        {
            return EjecutarAsync(id, () => _daPolitica.AprobarAsync(id, UsuarioActualId, dto.Comentario));
        }

        // POST api/planeamiento/politicas/5/devolver
        [HttpPost("{id:int}/devolver")]
        [Authorize(Roles = RolesDecision)]
        public Task<IActionResult> Devolver(int id, [FromBody] DecisionPoliticaStockDto dto)
        {
            return EjecutarAsync(id, () => _daPolitica.DevolverAsync(id, UsuarioActualId, dto.Comentario));
        }

        // Ejecuta una acción sobre la política y devuelve la política actualizada
        private async Task<IActionResult> EjecutarAsync(int id, Func<Task<bool>> accion)
        {
            try
            {
                if (!await accion())
                {
                    return NotFound(new { mensaje = "Política de stock no encontrada." });
                }

                return Ok(await _daPolitica.ObtenerAsync(id));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }
    }
}
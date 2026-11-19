using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Planeamiento;
using ERP_ONEMASS_BACKEND.Models.DTOs.Planeamiento;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers.Planeamiento
{
    // PE.01.02.02 - Validación y selección del modelo óptimo
    [ApiController]
    [Route("api/planeamiento/modelos/{modeloId:int}")]
    public class ValidacionModeloBackController : ControllerBase
    {
        private readonly DAValidacionModelo _daValidacion;
        private readonly DAModeloDemanda _daModelo;

        public ValidacionModeloBackController(
            DAValidacionModelo daValidacion,
            DAModeloDemanda daModelo)
        {
            _daValidacion = daValidacion;
            _daModelo = daModelo;
        }

        // GET api/planeamiento/modelos/5/validaciones
        [HttpGet("validaciones")]
        public async Task<IActionResult> ListarValidaciones(int modeloId)
        {
            var validaciones = await _daValidacion.ListarValidacionesAsync(modeloId);

            if (validaciones is null)
            {
                return NotFound(new { mensaje = "Modelo de demanda no encontrado." });
            }

            return Ok(validaciones);
        }

        // GET api/planeamiento/modelos/5/aprobacion
        [HttpGet("aprobacion")]
        public async Task<IActionResult> ObtenerAprobacion(int modeloId)
        {
            var aprobacion = await _daValidacion.ObtenerAprobacionAsync(modeloId);

            if (aprobacion is null)
            {
                return NotFound(new { mensaje = "Modelo de demanda no encontrado." });
            }

            return Ok(aprobacion);
        }

        // POST api/planeamiento/modelos/5/seleccionar
        [HttpPost("seleccionar")]
        public async Task<IActionResult> Seleccionar(int modeloId, [FromBody] SeleccionarModeloDto dto)
        {
            return await EjecutarAsync(
                modeloId,
                () => _daValidacion.SeleccionarAsync(modeloId, dto.UsuarioId));
        }

        // POST api/planeamiento/modelos/5/aprobar
        [HttpPost("aprobar")]
        public async Task<IActionResult> Aprobar(int modeloId, [FromBody] DecisionModeloDto dto)
        {
            return await EjecutarAsync(
                modeloId,
                () => _daValidacion.AprobarAsync(modeloId, dto.UsuarioId, dto.Comentario));
        }

        // POST api/planeamiento/modelos/5/rechazar
        [HttpPost("rechazar")]
        public async Task<IActionResult> Rechazar(int modeloId, [FromBody] DecisionModeloDto dto)
        {
            return await EjecutarAsync(
                modeloId,
                () => _daValidacion.RechazarAsync(modeloId, dto.UsuarioId, dto.Comentario));
        }

        // Ejecuta la acción y devuelve el modelo actualizado.
        private async Task<IActionResult> EjecutarAsync(int modeloId, Func<Task<bool>> accion)
        {
            try
            {
                var existe = await accion();

                if (!existe)
                {
                    return NotFound(new { mensaje = "Modelo de demanda no encontrado." });
                }

                var modelo = await _daModelo.ObtenerPorIdAsync(modeloId);
                return Ok(modelo);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }
    }
}
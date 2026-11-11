using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Planeamiento;
using ERP_ONEMASS_BACKEND.Models.DTOs.Planeamiento;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers.Planeamiento
{
    [ApiController]
    [Route("api/planeamiento/ciclos")]
    public class CicloPlaneamientoBackController : ControllerBase
    {
        private readonly DACicloPlaneamiento _daCicloPlaneamiento;

        public CicloPlaneamientoBackController(DACicloPlaneamiento daCicloPlaneamiento)
        {
            _daCicloPlaneamiento = daCicloPlaneamiento;
        }

        // GET api/planeamiento/ciclos
        [HttpGet]
        public async Task<IActionResult> Listar()
        {
            var ciclos = await _daCicloPlaneamiento.ListarAsync();
            return Ok(ciclos);
        }

        // GET api/planeamiento/ciclos/5
        [HttpGet("{id:int}")]
        public async Task<IActionResult> Obtener(int id)
        {
            var ciclo = await _daCicloPlaneamiento.ObtenerPorIdAsync(id);

            if (ciclo is null)
            {
                return NotFound(new { mensaje = "Ciclo de planeamiento no encontrado." });
            }

            return Ok(ciclo);
        }

        // POST api/planeamiento/ciclos
        [HttpPost]
        public async Task<IActionResult> Registrar([FromBody] CicloPlaneamientoGuardarDto dto)
        {
            try
            {
                var ciclo = await _daCicloPlaneamiento.RegistrarAsync(dto);

                if (ciclo is null)
                {
                    return Conflict(new { mensaje = "Ya existe un ciclo con ese código." });
                }

                return CreatedAtAction(nameof(Obtener), new { id = ciclo.Id }, ciclo);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        // PUT api/planeamiento/ciclos/5
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Actualizar(int id, [FromBody] CicloPlaneamientoGuardarDto dto)
        {
            try
            {
                var ciclo = await _daCicloPlaneamiento.ActualizarAsync(id, dto);

                if (ciclo is null)
                {
                    return NotFound(new { mensaje = "Ciclo de planeamiento no encontrado para actualizar." });
                }

                return Ok(ciclo);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }
    }
}

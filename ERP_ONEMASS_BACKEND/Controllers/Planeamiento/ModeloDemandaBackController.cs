using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Planeamiento;
using ERP_ONEMASS_BACKEND.Models.DTOs.Planeamiento;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers.Planeamiento
{
    // PE.01.02.01 - Entrenamiento de modelos de demanda
    [ApiController]
    [Route("api/planeamiento/modelos")]
    public class ModeloDemandaBackController : ControllerBase
    {
        private readonly DAModeloDemanda _daModelo;

        public ModeloDemandaBackController(DAModeloDemanda daModelo)
        {
            _daModelo = daModelo;
        }

        // GET api/planeamiento/modelos            (todos)
        // GET api/planeamiento/modelos?cicloId=3  (solo los de un ciclo)
        [HttpGet]
        public async Task<IActionResult> Listar([FromQuery] int? cicloId)
        {
            var modelos = await _daModelo.ListarAsync(cicloId);
            return Ok(modelos);
        }

        // GET api/planeamiento/modelos/algoritmos
        [HttpGet("algoritmos")]
        public IActionResult ListarAlgoritmos()
        {
            return Ok(_daModelo.ListarAlgoritmos());
        }

        // GET api/planeamiento/modelos/5
        [HttpGet("{id:int}")]
        public async Task<IActionResult> Obtener(int id)
        {
            var modelo = await _daModelo.ObtenerPorIdAsync(id);

            if (modelo is null)
            {
                return NotFound(new { mensaje = "Modelo de demanda no encontrado." });
            }

            return Ok(modelo);
        }

        // POST api/planeamiento/modelos
        [HttpPost]
        public async Task<IActionResult> Registrar([FromBody] ModeloDemandaGuardarDto dto)
        {
            try
            {
                var modelo = await _daModelo.RegistrarAsync(dto);
                return CreatedAtAction(nameof(Obtener), new { id = modelo.Id }, modelo);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        // GET api/planeamiento/modelos/5/pronosticos?pagina=1&tamano=50
        [HttpGet("{id:int}/pronosticos")]
        public async Task<IActionResult> ListarPronosticos(
            int id,
            [FromQuery] int pagina = 1,
            [FromQuery] int tamano = 50)
        {
            var resultado = await _daModelo.ListarPronosticosAsync(id, pagina, tamano);

            if (resultado is null)
            {
                return NotFound(new { mensaje = "Modelo de demanda no encontrado." });
            }

            return Ok(resultado);
        }
    }
}
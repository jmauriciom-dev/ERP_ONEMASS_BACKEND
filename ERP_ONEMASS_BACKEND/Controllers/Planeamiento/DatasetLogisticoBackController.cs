using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Planeamiento;
using ERP_ONEMASS_BACKEND.Models.DTOs.Planeamiento;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers.Planeamiento
{
    // PE.01.01.01 - Extracción y consolidación de datos de ventas e inventarios
    [ApiController]
    [Route("api/planeamiento/datasets")]
    public class DatasetLogisticoBackController : ControllerBase
    {
        private readonly DADatasetLogistico _daDataset;
        private readonly DADatosConsolidados _daDatos;

        public DatasetLogisticoBackController(
            DADatasetLogistico daDataset,
            DADatosConsolidados daDatos)
        {
            _daDataset = daDataset;
            _daDatos = daDatos;
        }

        // GET api/planeamiento/datasets            (todos)
        // GET api/planeamiento/datasets?cicloId=3  (solo los de un ciclo)
        [HttpGet]
        public async Task<IActionResult> Listar([FromQuery] int? cicloId)
        {
            var datasets = await _daDataset.ListarAsync(cicloId);
            return Ok(datasets);
        }

        // GET api/planeamiento/datasets/categorias  (opciones para el alcance de SKU)
        [HttpGet("categorias")]
        public async Task<IActionResult> ListarCategorias()
        {
            var categorias = await _daDataset.ListarCategoriasAsync();
            return Ok(categorias);
        }

        // GET api/planeamiento/datasets/5
        [HttpGet("{id:int}")]
        public async Task<IActionResult> Obtener(int id)
        {
            var dataset = await _daDataset.ObtenerPorIdAsync(id);

            if (dataset is null)
            {
                return NotFound(new { mensaje = "Dataset logístico no encontrado." });
            }

            return Ok(dataset);
        }

        // POST api/planeamiento/datasets
        [HttpPost]
        public async Task<IActionResult> Registrar([FromBody] DatasetLogisticoGuardarDto dto)
        {
            try
            {
                var dataset = await _daDataset.RegistrarAsync(dto);
                return CreatedAtAction(nameof(Obtener), new { id = dataset.Id }, dataset);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        // PUT api/planeamiento/datasets/5
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Actualizar(int id, [FromBody] DatasetLogisticoGuardarDto dto)
        {
            try
            {
                var dataset = await _daDataset.ActualizarAsync(id, dto);

                if (dataset is null)
                {
                    return NotFound(new { mensaje = "Dataset logístico no encontrado para actualizar." });
                }

                return Ok(dataset);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        // GET api/planeamiento/datasets/5/ventas?pagina=1&tamano=50
        [HttpGet("{id:int}/ventas")]
        public async Task<IActionResult> ListarVentas(
            int id,
            [FromQuery] int pagina = 1,
            [FromQuery] int tamano = 50)
        {
            var resultado = await _daDatos.ListarVentasAsync(id, pagina, tamano);

            if (resultado is null)
            {
                return NotFound(new { mensaje = "Dataset logístico no encontrado." });
            }

            return Ok(resultado);
        }

        // GET api/planeamiento/datasets/5/stock?pagina=1&tamano=50
        [HttpGet("{id:int}/stock")]
        public async Task<IActionResult> ListarStock(
            int id,
            [FromQuery] int pagina = 1,
            [FromQuery] int tamano = 50)
        {
            var resultado = await _daDatos.ListarStockAsync(id, pagina, tamano);

            if (resultado is null)
            {
                return NotFound(new { mensaje = "Dataset logístico no encontrado." });
            }

            return Ok(resultado);
        }
    }
}

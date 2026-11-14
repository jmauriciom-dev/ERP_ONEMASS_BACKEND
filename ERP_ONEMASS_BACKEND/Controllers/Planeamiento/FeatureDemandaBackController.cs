using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Planeamiento;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers.Planeamiento
{
    // PE.01.01.02 - Limpieza e ingeniería de variables (solo lectura)
    [ApiController]
    [Route("api/planeamiento/datasets/{datasetId:int}/features")]
    public class FeatureDemandaBackController : ControllerBase
    {
        private readonly DAFeatureDemanda _daFeature;

        public FeatureDemandaBackController(DAFeatureDemanda daFeature)
        {
            _daFeature = daFeature;
        }

        // GET api/planeamiento/datasets/5/features/resumen
        [HttpGet("resumen")]
        public async Task<IActionResult> Resumen(int datasetId)
        {
            var resumen = await _daFeature.ObtenerResumenAsync(datasetId);

            if (resumen is null)
            {
                return NotFound(new { mensaje = "Dataset logístico no encontrado." });
            }

            return Ok(resumen);
        }

        // GET api/planeamiento/datasets/5/features?pagina=1&tamano=50
        [HttpGet]
        public async Task<IActionResult> Listar(
            int datasetId,
            [FromQuery] int pagina = 1,
            [FromQuery] int tamano = 50)
        {
            var resultado = await _daFeature.ListarAsync(datasetId, pagina, tamano);

            if (resultado is null)
            {
                return NotFound(new { mensaje = "Dataset logístico no encontrado." });
            }

            return Ok(resultado);
        }
    }
}

using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Planeamiento;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers.Planeamiento
{
    // PE.01.01.01 - Calendario analítico (DimFecha), solo lectura
    [ApiController]
    [Route("api/planeamiento/calendario")]
    public class CalendarioAnaliticoBackController : ControllerBase
    {
        private readonly DADatosConsolidados _daDatos;

        public CalendarioAnaliticoBackController(DADatosConsolidados daDatos)
        {
            _daDatos = daDatos;
        }

        // GET api/planeamiento/calendario/2026
        [HttpGet("{anio:int}")]
        public async Task<IActionResult> Listar(int anio)
        {
            if (anio < 2000 || anio > 2100)
            {
                return BadRequest(new { mensaje = "El año debe estar entre 2000 y 2100." });
            }

            var dias = await _daDatos.ListarCalendarioAsync(anio);
            return Ok(dias);
        }
    }
}

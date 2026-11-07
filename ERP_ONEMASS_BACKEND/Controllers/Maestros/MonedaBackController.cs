using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers.Maestros
{
    [ApiController]
    [Route("api/monedas")]
    public class MonedaBackController : ControllerBase
    {
        private readonly DAMoneda _daMoneda;

        public MonedaBackController(DAMoneda daMoneda)
        {
            _daMoneda = daMoneda;
        }

        [HttpGet]
        public async Task<IActionResult> Listar()
        {
            var monedas = await _daMoneda.ListarAsync();

            return Ok(monedas);
        }
    }
}
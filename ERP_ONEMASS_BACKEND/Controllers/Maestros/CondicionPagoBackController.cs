using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers.Maestros
{
    [ApiController]
    [Route("api/condiciones-pago")]
    public class CondicionPagoBackController
        : ControllerBase
    {
        private readonly DACondicionPago
            _daCondicionPago;

        public CondicionPagoBackController(
            DACondicionPago daCondicionPago)
        {
            _daCondicionPago = daCondicionPago;
        }

        [HttpGet]
        public async Task<IActionResult> Listar()
        {
            var condicionesPago =
                await _daCondicionPago.ListarAsync();

            return Ok(condicionesPago);
        }
    }
}
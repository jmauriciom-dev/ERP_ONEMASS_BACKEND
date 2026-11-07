using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers.Maestros
{
    [ApiController]
    [Route("api/tipos-cambio")]
    public class TipoCambioBackController : ControllerBase
    {
        private readonly DATipoCambio _daTipoCambio;

        public TipoCambioBackController(
            DATipoCambio daTipoCambio)
        {
            _daTipoCambio = daTipoCambio;
        }

        [HttpGet]
        public async Task<IActionResult> Listar()
        {
            var tiposCambio =
                await _daTipoCambio.ListarAsync();

            return Ok(tiposCambio);
        }
    }
}

using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers.Maestros
{
    [ApiController]
    [Route("api/tipos-comprobante")]
    public class TipoComprobanteBackController
        : ControllerBase
    {
        private readonly DATipoComprobante
            _daTipoComprobante;

        public TipoComprobanteBackController(
            DATipoComprobante daTipoComprobante)
        {
            _daTipoComprobante = daTipoComprobante;
        }

        [HttpGet]
        public async Task<IActionResult> Listar()
        {
            var tiposComprobante =
                await _daTipoComprobante.ListarAsync();

            return Ok(tiposComprobante);
        }
    }
}
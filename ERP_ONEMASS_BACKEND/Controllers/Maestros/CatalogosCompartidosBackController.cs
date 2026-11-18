using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers.Maestros
{
    [ApiController]
    [Route("api/catalogos")]
    public class CatalogosCompartidosBackController : ControllerBase
    {
        private readonly DACatalogosCompartidos _catalogos;

        public CatalogosCompartidosBackController(
            DACatalogosCompartidos catalogos)
        {
            _catalogos = catalogos;
        }

        [HttpGet("productos")]
        public async Task<IActionResult> ListarProductos()
            => Ok(await _catalogos.ListarProductosAsync());

        [HttpGet("almacenes")]
        public async Task<IActionResult> ListarAlmacenes()
            => Ok(await _catalogos.ListarAlmacenesAsync());

        [HttpGet("sucursales")]
        public async Task<IActionResult> ListarSucursales()
            => Ok(await _catalogos.ListarSucursalesAsync());

        [HttpGet("vehiculos")]
        public async Task<IActionResult> ListarVehiculos()
            => Ok(await _catalogos.ListarVehiculosAsync());

        [HttpGet("conductores")]
        public async Task<IActionResult> ListarConductores()
            => Ok(await _catalogos.ListarConductoresAsync());

        [HttpGet("rutas")]
        public async Task<IActionResult> ListarRutas()
            => Ok(await _catalogos.ListarRutasAsync());
    }
}

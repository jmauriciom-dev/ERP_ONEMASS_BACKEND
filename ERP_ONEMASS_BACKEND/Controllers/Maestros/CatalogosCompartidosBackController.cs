using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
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
        public async Task<IActionResult> ListarProductos([FromQuery] string? tipo = null)
        {
            var tipoNormalizado = tipo?.Trim().ToUpperInvariant();
            if (tipoNormalizado is not null and not ("MATERIAL" or "ACTIVO"))
                return BadRequest(new { mensaje = "El tipo de catálogo debe ser MATERIAL o ACTIVO." });

            return Ok(await _catalogos.ListarProductosAsync(tipoNormalizado));
        }

        [HttpGet("categorias-producto")]
        public async Task<IActionResult> ListarCategoriasProducto()
            => Ok(await _catalogos.ListarCategoriasProductoAsync());

        [HttpGet("unidades-medida")]
        public async Task<IActionResult> ListarUnidadesMedida()
            => Ok(await _catalogos.ListarUnidadesMedidaAsync());

        [HttpGet("almacenes")]
        public async Task<IActionResult> ListarAlmacenes([FromQuery] int? sucursalId = null)
        {
            try
            {
                return Ok(await _catalogos.ListarAlmacenesAsync(sucursalId));
            }
            catch (AlcanceSucursalException ex)
            {
                return ex.MapearErrorHttp();
            }
        }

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

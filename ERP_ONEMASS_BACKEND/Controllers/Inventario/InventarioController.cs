using Microsoft.AspNetCore.Mvc;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Inventario;

namespace ERP_ONEMASS_BACKEND.Controllers.Inventario
{
    [ApiController]
    [Route("api/inventario")]
    public class InventarioController : ControllerBase
    {
        private readonly DAInventario _daInventario;

        public InventarioController(DAInventario daInventario)
        {
            _daInventario = daInventario;
        }

        [HttpGet("kardex")]
        public async Task<IActionResult> ListarKardex()
        {
            var lista = await _daInventario.ListarKardexAsync();
            return Ok(lista);
        }

        [HttpGet("kardex/{id:int}")]
        public async Task<IActionResult> ObtenerPorId(int id)
        {
            var mov = await _daInventario.ObtenerPorIdAsync(id);
            if (mov == null)
                return NotFound(new { mensaje = $"No se encontró el movimiento {id}." });

            return Ok(mov);
        }

        [HttpPost("ubicacion")]
        public async Task<IActionResult> RegistrarUbicacion([FromBody] RegistroUbicacionDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Sku) || dto.Cantidad <= 0)
                return BadRequest(new { mensaje = "El SKU y la cantidad mayor a cero son obligatorios." });

            var (movimiento, nuevoCostoPromedio) = await _daInventario.RegistrarUbicacionAsync(dto);
            return Ok(new
            {
                mensaje = $"Ingreso de {dto.Cantidad} und. de {dto.Sku} registrado en Kardex Valorizado.",
                costoPromedioUnitario = nuevoCostoPromedio,
                movimiento
            });
        }

        [HttpPost("regularizar-merma")]
        public async Task<IActionResult> RegularizarMerma([FromBody] RegularizarMermaDto payload)
        {
            if (payload.ItemsConDiferencia == null || payload.ItemsConDiferencia.Count == 0)
                return BadRequest(new { mensaje = "No se enviaron ítems con diferencia para regularizar." });

            int procesados = await _daInventario.RegularizarMermaAsync(payload);
            return Ok(new { mensaje = $"Se regularizaron {procesados} productos por merma en el Kardex." });
        }

        [HttpDelete("kardex/{id:int}")]
        public async Task<IActionResult> Eliminar(int id)
        {
            var ok = await _daInventario.EliminarMovimientoAsync(id);
            if (!ok) return NotFound(new { mensaje = "Movimiento no encontrado." });
            return NoContent();
        }
    }
}
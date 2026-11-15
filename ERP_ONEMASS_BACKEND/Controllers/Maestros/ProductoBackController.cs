using Microsoft.AspNetCore.Mvc;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros;
using ERP_ONEMASS_BACKEND.Models.DTOs.Maestros;

namespace ERP_ONEMASS_BACKEND.Controllers.Maestros
{
    [ApiController]
    [Route("api/productos")]
    public class ProductoBackController : ControllerBase
    {
        private readonly DAProducto _daProducto;

        public ProductoBackController(DAProducto daProducto)
        {
            _daProducto = daProducto;
        }

        [HttpGet]
        public async Task<IActionResult> Listar([FromQuery] bool soloActivos = false)
            => Ok(await _daProducto.ListarAsync(soloActivos));

        [HttpGet("{id:int}")]
        public async Task<IActionResult> ObtenerPorId(int id)
        {
            var producto = await _daProducto.ObtenerPorIdAsync(id);
            return producto is null
                ? NotFound(new { mensaje = $"No se encontró el producto con ID {id}." })
                : Ok(producto);
        }

        [HttpGet("sku/{sku}")]
        public async Task<IActionResult> ObtenerPorSku(string sku)
        {
            var producto = await _daProducto.ObtenerPorSkuAsync(sku);
            return producto is null
                ? NotFound(new { mensaje = $"No se encontró el producto con SKU {sku}." })
                : Ok(producto);
        }

        [HttpPost]
        public async Task<IActionResult> Crear([FromBody] ProductoGuardarDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.SKU) || string.IsNullOrWhiteSpace(dto.Nombre))
                return BadRequest(new { mensaje = "El SKU y el Nombre del producto son obligatorios." });

            try
            {
                var creado = await _daProducto.CrearAsync(dto);
                return CreatedAtAction(nameof(ObtenerPorId), new { id = creado.Id }, creado);
            }
            catch (InvalidOperationException ex) { return Conflict(new { mensaje = ex.Message }); }
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Editar(int id, [FromBody] ProductoGuardarDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.SKU) || string.IsNullOrWhiteSpace(dto.Nombre))
                return BadRequest(new { mensaje = "El SKU y el Nombre del producto son obligatorios." });

            try
            {
                var actualizado = await _daProducto.EditarAsync(id, dto);
                return actualizado is null
                    ? NotFound(new { mensaje = $"No se encontró el producto con ID {id} para editar." })
                    : Ok(actualizado);
            }
            catch (InvalidOperationException ex) { return Conflict(new { mensaje = ex.Message }); }
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Eliminar(int id)
        {
            try
            {
                return await _daProducto.EliminarAsync(id)
                    ? Ok(new { mensaje = $"Producto con ID {id} desactivado correctamente." })
                    : NotFound(new { mensaje = $"No se encontró el producto con ID {id} para eliminar." });
            }
            catch (InvalidOperationException ex) { return Conflict(new { mensaje = ex.Message }); }
        }
    }
}

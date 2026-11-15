using Microsoft.AspNetCore.Mvc;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;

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
        {
            var productos = await _daProducto.ListarAsync(soloActivos);
            return Ok(productos);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> ObtenerPorId(int id)
        {
            var producto = await _daProducto.ObtenerPorIdAsync(id);
            if (producto == null)
                return NotFound(new { mensaje = $"No se encontró el producto con ID {id}." });

            return Ok(producto);
        }

        [HttpGet("sku/{sku}")]
        public async Task<IActionResult> ObtenerPorSku(string sku)
        {
            var producto = await _daProducto.ObtenerPorSkuAsync(sku);
            if (producto == null)
                return NotFound(new { mensaje = $"No se encontró el producto con SKU {sku}." });

            return Ok(producto);
        }

        [HttpPost]
        public async Task<IActionResult> Crear([FromBody] Producto producto)
        {
            if (string.IsNullOrWhiteSpace(producto.SKU) || string.IsNullOrWhiteSpace(producto.Nombre))
                return BadRequest(new { mensaje = "El SKU y el Nombre del producto son obligatorios." });

            var existente = await _daProducto.ObtenerPorSkuAsync(producto.SKU);
            if (existente != null)
                return Conflict(new { mensaje = $"Ya existe un producto registrado con el SKU {producto.SKU}." });

            var creado = await _daProducto.CrearAsync(producto);
            return CreatedAtAction(nameof(ObtenerPorId), new { id = creado.Id }, creado);
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Editar(int id, [FromBody] Producto producto)
        {
            var actualizado = await _daProducto.EditarAsync(id, producto);
            if (actualizado == null)
                return NotFound(new { mensaje = $"No se encontró el producto con ID {id} para editar." });

            return Ok(actualizado);
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Eliminar(int id)
        {
            var eliminado = await _daProducto.EliminarAsync(id);
            if (!eliminado)
                return NotFound(new { mensaje = $"No se encontró el producto con ID {id} para eliminar." });

            return Ok(new { mensaje = $"Producto con ID {id} desactivado correctamente." });
        }
    }
}
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros;
using ERP_ONEMASS_BACKEND.Models.DTOs.Maestros;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers
{
    [ApiController]
    [Route("api/proveedores")]
    public class ProveedorBackController  : ControllerBase
    {
        private readonly DAProveedor _daProveedor;

        public ProveedorBackController(
            DAProveedor daProveedor)
        {
            _daProveedor = daProveedor;
        }

        [HttpGet]
        public async Task<IActionResult> Listar()
        {
            var proveedores =
                await _daProveedor.GetProveedorAsync();

            return Ok(proveedores);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> Obtener(int id)
        {
            var proveedor =
                await _daProveedor
                    .GetProveedorPorIdAsync(id);

            if (proveedor is null)
            {
                return NotFound(new
                {
                    mensaje = "Proveedor no encontrado."
                });
            }

            return Ok(proveedor);
        }

        [HttpPost]
        public async Task<IActionResult> Registrar(
            [FromBody] ProveedorGuardarDto dto)
        {
            try
            {
                var proveedor =
                    await _daProveedor
                        .RegistrarProveedorAsync(dto);

                if (proveedor is null)
                {
                    return Conflict(new
                    {
                        mensaje =
                            "Ya existe un proveedor con ese RUC."
                    });
                }

                return CreatedAtAction(
                    nameof(Obtener),
                    new
                    {
                        id = proveedor.ProveedorId
                    },
                    proveedor
                );
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new
                {
                    mensaje = ex.Message
                });
            }
        }
    }
}
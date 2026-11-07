using ERP_ONEMASS_BACKEND.Data.AccesoDatos.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Models.DTOs.CuentasPorPagar;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers.CuentasPorPagar
{
    [ApiController]
    [Route("api/comprobantes-proveedor")]
    public class ComprobanteProveedorBackController
        : ControllerBase
    {
        private readonly DAComprobanteProveedor
            _daComprobanteProveedor;

        public ComprobanteProveedorBackController(
            DAComprobanteProveedor daComprobanteProveedor)
        {
            _daComprobanteProveedor =
                daComprobanteProveedor;
        }

        [HttpGet]
        [ProducesResponseType(
            typeof(List<ComprobanteProveedorListaDto>),
            StatusCodes.Status200OK
        )]
        public async Task<IActionResult> Listar()
        {
            var comprobantes =
                await _daComprobanteProveedor
                    .ListarAsync();

            return Ok(comprobantes);
        }

        [HttpGet("{id:long}")]
        [ProducesResponseType(
            typeof(ComprobanteProveedorListaDto),
            StatusCodes.Status200OK
        )]
        [ProducesResponseType(
            StatusCodes.Status404NotFound
        )]
        public async Task<IActionResult> Obtener(
            long id)
        {
            if (id <= 0)
            {
                return BadRequest(new
                {
                    mensaje =
                        "El identificador no es válido."
                });
            }

            var comprobante =
                await _daComprobanteProveedor
                    .ObtenerPorIdAsync(id);

            if (comprobante is null)
            {
                return NotFound(new
                {
                    mensaje =
                        "Comprobante no encontrado."
                });
            }

            return Ok(comprobante);
        }
    }
}
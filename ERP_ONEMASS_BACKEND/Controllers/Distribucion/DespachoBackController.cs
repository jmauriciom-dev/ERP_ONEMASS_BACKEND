using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Distribucion;
using ERP_ONEMASS_BACKEND.Models.DTOs.Distribucion;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers
{
    [ApiController]
    [Route("api/pedidos-reposicion/{id:long}")]
    public class DespachoBackController : ControllerBase
    {
        private readonly DADespacho _daDespacho;

        public DespachoBackController(DADespacho daDespacho)
        {
            _daDespacho = daDespacho;
        }

        // Emitir guía de remisión
        [HttpGet("guia-remision")]
        public Task<IActionResult> ObtenerGuia(long id)
            => Ejecutar(() => _daDespacho.ObtenerGuiaAsync(id));

        [HttpPost("guia-remision")]
        public Task<IActionResult> EmitirGuia(long id, [FromBody] EmitirGuiaDto dto)
            => Ejecutar(() => _daDespacho.EmitirGuiaAsync(id, dto));

        // Asignar camión / Despachar pedido / Monitorear ruta
        [HttpGet("transporte")]
        public Task<IActionResult> ObtenerTransporte(long id)
            => Ejecutar(() => _daDespacho.ObtenerTransporteAsync(id));

        [HttpPost("transporte/asignar")]
        public Task<IActionResult> AsignarTransporte(long id, [FromBody] AsignarTransporteDto dto)
            => Ejecutar(() => _daDespacho.AsignarTransporteAsync(id, dto));

        [HttpPost("transporte/despachar")]
        public Task<IActionResult> Despachar(long id)
            => Ejecutar(() => _daDespacho.DespacharAsync(id));

        [HttpPost("transporte/llegada")]
        public Task<IActionResult> RegistrarLlegada(long id)
            => Ejecutar(() => _daDespacho.RegistrarLlegadaAsync(id));

        // Recibir pedido en la tienda
        [HttpGet("recepcion")]
        public Task<IActionResult> ObtenerRecepcion(long id)
            => Ejecutar(() => _daDespacho.ObtenerRecepcionAsync(id));

        [HttpPost("recepcion")]
        public Task<IActionResult> RegistrarRecepcion(long id, [FromBody] RecepcionTiendaGuardarDto dto)
            => Ejecutar(() => _daDespacho.RegistrarRecepcionAsync(id, dto));

        private async Task<IActionResult> Ejecutar<T>(Func<Task<T?>> accion) where T : class
        {
            try
            {
                var resultado = await accion();

                if (resultado is null)
                {
                    return NotFound(new { mensaje = "Registro no encontrado." });
                }

                return Ok(resultado);
            }
            catch (AlcanceSucursalException ex)
            {
                return ex.MapearErrorHttp();
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }
    }
}

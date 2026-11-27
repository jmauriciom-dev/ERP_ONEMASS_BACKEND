using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Distribucion;
using ERP_ONEMASS_BACKEND.Models.DTOs.Distribucion;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers
{
    [ApiController]
    [Route("api/pedidos-reposicion")]
    public class PedidoReposicionBackController : ControllerBase
    {
        private readonly DAPedidoReposicion _daPedido;

        public PedidoReposicionBackController(DAPedidoReposicion daPedido)
        {
            _daPedido = daPedido;
        }

        // GET api/pedidos-reposicion?estado=REGISTRADO&sucursalId=1
        [HttpGet]
        public async Task<IActionResult> Listar([FromQuery] string? estado, [FromQuery] int? sucursalId = null)
        {
            try
            {
                return Ok(await _daPedido.ListarAsync(estado, sucursalId));
            }
            catch (AlcanceSucursalException ex)
            {
                return ex.MapearErrorHttp();
            }
        }

        [HttpGet("{id:long}")]
        public Task<IActionResult> Obtener(long id)
            => Ejecutar(() => _daPedido.ObtenerAsync(id));

        // Registrar pedido de reposición (queda REGISTRADO)
        [HttpPost]
        public async Task<IActionResult> Crear([FromBody] PedidoReposicionGuardarDto dto)
        {
            try
            {
                var pedido = await _daPedido.CrearAsync(dto);
                return CreatedAtAction(nameof(Obtener), new { id = pedido.Id }, pedido);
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

        // Validar stock + ¿Hay stock? (STOCK_CONFIRMADO o COMPRA_REQUERIDA)
        [HttpPost("{id:long}/validar-stock")]
        public Task<IActionResult> ValidarStock(long id)
            => Ejecutar(() => _daPedido.ValidarStockAsync(id));

        // Generar hoja de picking
        [HttpPost("{id:long}/hoja-picking")]
        public Task<IActionResult> GenerarHojaPicking(long id, [FromBody] GenerarHojaPickingDto dto)
            => Ejecutar(() => _daPedido.GenerarHojaPickingAsync(id, dto));

        [HttpGet("{id:long}/hoja-picking")]
        public Task<IActionResult> ObtenerHojaPicking(long id)
            => Ejecutar(() => _daPedido.ObtenerHojaPickingAsync(id));

        // Recolectar productos (guarda lo recolectado línea por línea)
        [HttpPut("{id:long}/hoja-picking/recoleccion")]
        public Task<IActionResult> RegistrarRecoleccion(long id, [FromBody] RecoleccionGuardarDto dto)
            => Ejecutar(() => _daPedido.RegistrarRecoleccionAsync(id, dto));

        [HttpPost("{id:long}/hoja-picking/confirmar")]
        public Task<IActionResult> ConfirmarRecoleccion(long id)
            => Ejecutar(() => _daPedido.ConfirmarRecoleccionAsync(id));

        // Empaquetar pedido
        [HttpGet("{id:long}/empaque")]
        public Task<IActionResult> ObtenerEmpaque(long id)
            => Ejecutar(() => _daPedido.ObtenerEmpaqueAsync(id));

        [HttpPost("{id:long}/empaque")]
        public Task<IActionResult> RegistrarEmpaque(long id, [FromBody] EmpaqueGuardarDto dto)
            => Ejecutar(() => _daPedido.RegistrarEmpaqueAsync(id, dto));

        // Verificar pedido (deja el pedido POR_DESPACHAR)
        [HttpPost("{id:long}/empaque/verificar")]
        public Task<IActionResult> Verificar(long id)
            => Ejecutar(() => _daPedido.VerificarPedidoAsync(id));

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

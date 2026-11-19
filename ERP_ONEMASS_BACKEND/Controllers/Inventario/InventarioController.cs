using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Inventario;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Recepciones;
using ERP_ONEMASS_BACKEND.Models.DTOs.Inventario;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Controllers.Inventario
{
    [ApiController]
    [Route("api/inventario")]
    public class InventarioController : ControllerBase
    {
        private const string RolesControlInventario = "CONTROL_INVENTARIO," + RolesErp.AccesoGeneralPruebas;

        private readonly DAInventario _daInventario;
        private readonly DARecepcion _daRecepcion;

        public InventarioController(DAInventario daInventario, DARecepcion daRecepcion)
        {
            _daInventario = daInventario;
            _daRecepcion = daRecepcion;
        }

        [HttpGet("dashboard-kpis")]
        public async Task<IActionResult> DashboardKpis()
            => Ok(await _daRecepcion.ObtenerDashboardKpisAsync());

        [HttpGet("kardex")]
        public async Task<IActionResult> ListarKardex(
            [FromQuery] int? productoId, [FromQuery] int? almacenId,
            [FromQuery] DateTime? desde, [FromQuery] DateTime? hasta, [FromQuery] int max = 200)
            => Ok(await _daInventario.ListarKardexAsync(productoId, almacenId, desde, hasta, max));

        [HttpGet("kardex/{id:int}")]
        public async Task<IActionResult> ObtenerKardex(int id)
        {
            var mov = await _daInventario.ObtenerKardexAsync(id);
            return mov is null ? NotFound(new { mensaje = $"No se encontró el movimiento {id}." }) : Ok(mov);
        }

        [HttpGet("existencias")]
        public async Task<IActionResult> Existencias(
            [FromQuery] int? almacenId, [FromQuery] int? productoId, [FromQuery] bool soloAlertas = false)
            => Ok(await _daInventario.ListarExistenciasAsync(almacenId, productoId, soloAlertas));

        [HttpGet("stock-ubicaciones")]
        public async Task<IActionResult> StockUbicaciones(
            [FromQuery] int? almacenId, [FromQuery] int? productoId, [FromQuery] bool soloConStock = true)
            => Ok(await _daInventario.ListarStockPorUbicacionAsync(almacenId, productoId, soloConStock));

        [HttpGet("por-vencer")]
        public async Task<IActionResult> PorVencer([FromQuery] int dias = 30, [FromQuery] int? almacenId = null)
            => Ok(await _daInventario.ListarStockPorUbicacionAsync(almacenId, null, true, dias));


        [HttpPost("regularizar-diferencias")]
        [Authorize(Roles = RolesControlInventario)]
        public async Task<IActionResult> RegularizarDiferencias([FromBody] RegularizarDiferenciaDto dto)
        {
            try
            {
                var resultado = await _daInventario.RegularizarDiferenciasAsync(dto);
                return Ok(new
                {
                    mensaje = $"Se regularizaron {resultado.ItemsProcesados} ítem(s); " +
                              $"{resultado.ItemsSinDiferencia} sin diferencia.",
                    resultado
                });
            }
            catch (InvalidOperationException ex) { return BadRequest(new { mensaje = ex.Message }); }
            catch (DbUpdateConcurrencyException)
            {
                return Conflict(new { mensaje = "Otro usuario modificó el stock al mismo tiempo. Vuelve a intentar." });
            }
        }

        [HttpGet("ordenes-pendientes")]
        public async Task<IActionResult> OrdenesPendientes([FromQuery] int? almacenId = null, [FromQuery] string? ordenCompra = null)
                => Ok(await _daInventario.ListarOrdenesPendientesAsync(almacenId, ordenCompra));
    }
}
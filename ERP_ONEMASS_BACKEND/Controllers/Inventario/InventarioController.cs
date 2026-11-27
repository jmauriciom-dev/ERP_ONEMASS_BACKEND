using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Inventario;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Recepciones;
using ERP_ONEMASS_BACKEND.Models.DTOs.Inventario;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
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
        public Task<IActionResult> DashboardKpis([FromQuery] int? sucursalId = null)
            => EjecutarAsync(async () => Ok(await _daRecepcion.ObtenerDashboardKpisAsync(sucursalId)));

        [HttpGet("kardex")]
        public Task<IActionResult> ListarKardex(
            [FromQuery] int? productoId, [FromQuery] int? almacenId,
            [FromQuery] DateTime? desde, [FromQuery] DateTime? hasta, [FromQuery] int max = 200,
            [FromQuery] int? sucursalId = null)
            => EjecutarAsync(async () => Ok(await _daInventario.ListarKardexAsync(productoId, almacenId, desde, hasta, max, sucursalId)));

        [HttpGet("kardex/{id:int}")]
        public Task<IActionResult> ObtenerKardex(int id)
            => EjecutarAsync(async () =>
            {
                var mov = await _daInventario.ObtenerKardexAsync(id);
                return mov is null ? NotFound(new { mensaje = $"No se encontró el movimiento {id}." }) : Ok(mov);
            });

        [HttpGet("existencias")]
        public Task<IActionResult> Existencias(
            [FromQuery] int? almacenId, [FromQuery] int? productoId, [FromQuery] bool soloAlertas = false,
            [FromQuery] int? sucursalId = null)
            => EjecutarAsync(async () => Ok(await _daInventario.ListarExistenciasAsync(almacenId, productoId, soloAlertas, sucursalId)));

        [HttpGet("stock-ubicaciones")]
        public Task<IActionResult> StockUbicaciones(
            [FromQuery] int? almacenId, [FromQuery] int? productoId, [FromQuery] bool soloConStock = true,
            [FromQuery] int? sucursalId = null)
            => EjecutarAsync(async () => Ok(await _daInventario.ListarStockPorUbicacionAsync(almacenId, productoId, soloConStock, null, sucursalId)));

        [HttpGet("por-vencer")]
        public Task<IActionResult> PorVencer([FromQuery] int dias = 30, [FromQuery] int? almacenId = null, [FromQuery] int? sucursalId = null)
            => EjecutarAsync(async () => Ok(await _daInventario.ListarStockPorUbicacionAsync(almacenId, null, true, dias, sucursalId)));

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
            catch (AlcanceSucursalException ex) { return ex.MapearErrorHttp(); }
            catch (InvalidOperationException ex) { return BadRequest(new { mensaje = ex.Message }); }
            catch (DbUpdateConcurrencyException)
            {
                return Conflict(new { mensaje = "Otro usuario modificó el stock al mismo tiempo. Vuelve a intentar." });
            }
        }

        [HttpGet("ordenes-pendientes")]
        public Task<IActionResult> OrdenesPendientes(
            [FromQuery] int? almacenId = null, [FromQuery] string? ordenCompra = null, [FromQuery] int? sucursalId = null)
            => EjecutarAsync(async () => Ok(await _daInventario.ListarOrdenesPendientesAsync(almacenId, ordenCompra, sucursalId)));

        private async Task<IActionResult> EjecutarAsync(Func<Task<IActionResult>> accion)
        {
            try { return await accion(); }
            catch (AlcanceSucursalException ex) { return ex.MapearErrorHttp(); }
            catch (InvalidOperationException ex) { return BadRequest(new { mensaje = ex.Message }); }
        }
    }
}
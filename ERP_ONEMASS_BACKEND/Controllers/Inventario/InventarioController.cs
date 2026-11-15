using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Inventario;
using ERP_ONEMASS_BACKEND.Models.DTOs.Inventario;

namespace ERP_ONEMASS_BACKEND.Controllers.Inventario
{
    /// <summary>
    /// PO.03.03 Control de existencias, PO.03.04 Rotación, PO.03.05 Inventario físico
    /// y PO.03.06 Diferencias y mermas.
    /// La ubicación de mercadería recién recibida está en AlmacenController (api/almacenes/ubicar-mercaderia).
    /// </summary>
    [ApiController]
    [Route("api/inventario")]
    public class InventarioController : ControllerBase
    {
        private readonly DAInventario _daInventario;

        public InventarioController(DAInventario daInventario)
        {
            _daInventario = daInventario;
        }

        // ---------------------------- Kardex ----------------------------
        // El Kardex es un registro histórico: no se edita ni se elimina.
        // Las correcciones se hacen con un movimiento de ajuste (regularizar-diferencias).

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

        // ------------------------- Existencias -------------------------

        /// <summary>Stock por producto y almacén con estado (OPTIMO, BAJO_MINIMO, REPOSICION, SOBRESTOCK, SIN_STOCK).</summary>
        [HttpGet("existencias")]
        public async Task<IActionResult> Existencias(
            [FromQuery] int? almacenId, [FromQuery] int? productoId, [FromQuery] bool soloAlertas = false)
            => Ok(await _daInventario.ListarExistenciasAsync(almacenId, productoId, soloAlertas));

        /// <summary>Saldo por ubicación y lote (lo que se usa para el conteo físico).</summary>
        [HttpGet("stock-ubicaciones")]
        public async Task<IActionResult> StockUbicaciones(
            [FromQuery] int? almacenId, [FromQuery] int? productoId, [FromQuery] bool soloConStock = true)
            => Ok(await _daInventario.ListarStockPorUbicacionAsync(almacenId, productoId, soloConStock));

        /// <summary>Lotes que vencen dentro de N días, ordenados por vencimiento (FEFO).</summary>
        [HttpGet("por-vencer")]
        public async Task<IActionResult> PorVencer([FromQuery] int dias = 30, [FromQuery] int? almacenId = null)
            => Ok(await _daInventario.ListarStockPorUbicacionAsync(almacenId, null, true, dias));

        // ----------------- Inventario físico y mermas -----------------

        [HttpPost("regularizar-diferencias")]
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
    }
}

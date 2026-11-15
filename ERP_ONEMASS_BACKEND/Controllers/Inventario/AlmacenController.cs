using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Inventario;
using ERP_ONEMASS_BACKEND.Models.DTOs.Inventario;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Controllers.Inventario
{
    /// <summary>
    /// Almacenes, zonas y ubicaciones + pantalla "Clasificación y Ubicación de Mercadería" (PO.03.01 / PO.03.02).
    /// </summary>
    [ApiController]
    [Route("api/almacenes")]
    public class AlmacenController : ControllerBase
    {
        private readonly DAAlmacen _daAlmacen;
        private readonly DAInventario _daInventario;

        public AlmacenController(DAAlmacen daAlmacen, DAInventario daInventario)
        {
            _daAlmacen = daAlmacen;
            _daInventario = daInventario;
        }

        // ------------------------- Almacén -------------------------

        [HttpGet]
        public async Task<IActionResult> Listar([FromQuery] bool soloActivos = false)
            => Ok(await _daAlmacen.ListarAsync(soloActivos));

        [HttpGet("{id:int}")]
        public async Task<IActionResult> Obtener(int id)
        {
            var almacen = await _daAlmacen.ObtenerAsync(id);
            return almacen is null ? NotFound(new { mensaje = $"No existe el almacén {id}." }) : Ok(almacen);
        }

        [HttpPost]
        public async Task<IActionResult> Crear([FromBody] AlmacenGuardarDto dto)
        {
            try
            {
                var creado = await _daAlmacen.CrearAsync(dto);
                return CreatedAtAction(nameof(Obtener), new { id = creado.Id }, creado);
            }
            catch (InvalidOperationException ex) { return Conflict(new { mensaje = ex.Message }); }
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Editar(int id, [FromBody] AlmacenGuardarDto dto)
        {
            try
            {
                var editado = await _daAlmacen.EditarAsync(id, dto);
                return editado is null ? NotFound(new { mensaje = $"No existe el almacén {id}." }) : Ok(editado);
            }
            catch (InvalidOperationException ex) { return Conflict(new { mensaje = ex.Message }); }
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Desactivar(int id)
        {
            try
            {
                return await _daAlmacen.DesactivarAsync(id)
                    ? Ok(new { mensaje = "Almacén dado de baja." })
                    : NotFound(new { mensaje = $"No existe el almacén {id}." });
            }
            catch (InvalidOperationException ex) { return Conflict(new { mensaje = ex.Message }); }
        }

        // -------------------------- Zonas --------------------------

        [HttpGet("{id:int}/zonas")]
        public async Task<IActionResult> ListarZonas(int id, [FromQuery] bool soloActivas = false)
            => Ok(await _daAlmacen.ListarZonasAsync(id, soloActivas));

        [HttpPost("{id:int}/zonas")]
        public async Task<IActionResult> CrearZona(int id, [FromBody] ZonaGuardarDto dto)
        {
            try { return Ok(await _daAlmacen.CrearZonaAsync(id, dto)); }
            catch (KeyNotFoundException ex) { return NotFound(new { mensaje = ex.Message }); }
            catch (InvalidOperationException ex) { return Conflict(new { mensaje = ex.Message }); }
        }

        [HttpPut("zonas/{zonaId:int}")]
        public async Task<IActionResult> EditarZona(int zonaId, [FromBody] ZonaGuardarDto dto)
        {
            try
            {
                var zona = await _daAlmacen.EditarZonaAsync(zonaId, dto);
                return zona is null ? NotFound(new { mensaje = $"No existe la zona {zonaId}." }) : Ok(zona);
            }
            catch (InvalidOperationException ex) { return Conflict(new { mensaje = ex.Message }); }
        }

        // ----------------------- Ubicaciones -----------------------

        /// <summary>GET api/almacenes/1/ubicaciones?condicion=FRIO → ubicaciones aptas para productos de frío.</summary>
        [HttpGet("{id:int}/ubicaciones")]
        public async Task<IActionResult> ListarUbicaciones(
            int id, [FromQuery] string? condicion = null, [FromQuery] bool soloActivas = true)
            => Ok(await _daAlmacen.ListarUbicacionesAsync(id, condicion, soloActivas));

        [HttpPost("ubicaciones")]
        public async Task<IActionResult> CrearUbicacion([FromBody] UbicacionGuardarDto dto)
        {
            try { return Ok(await _daAlmacen.CrearUbicacionAsync(dto)); }
            catch (KeyNotFoundException ex) { return NotFound(new { mensaje = ex.Message }); }
            catch (InvalidOperationException ex) { return Conflict(new { mensaje = ex.Message }); }
        }

        [HttpPut("ubicaciones/{ubicacionId:int}")]
        public async Task<IActionResult> EditarUbicacion(int ubicacionId, [FromBody] UbicacionGuardarDto dto)
        {
            try
            {
                var ubicacion = await _daAlmacen.EditarUbicacionAsync(ubicacionId, dto);
                return ubicacion is null ? NotFound(new { mensaje = $"No existe la ubicación {ubicacionId}." }) : Ok(ubicacion);
            }
            catch (KeyNotFoundException ex) { return NotFound(new { mensaje = ex.Message }); }
            catch (InvalidOperationException ex) { return Conflict(new { mensaje = ex.Message }); }
        }

        // ------------- Clasificación y ubicación de mercadería -------------

        /// <summary>
        /// Órdenes de ingreso pendientes de ubicar. Cada una trae TODOS los productos de su OC.
        /// Filtros: ?almacenId=1&amp;ordenCompra=OC-2026
        /// </summary>
        [HttpGet("ordenes-pendientes")]
        public async Task<IActionResult> OrdenesPendientes(
            [FromQuery] int? almacenId = null, [FromQuery] string? ordenCompra = null)
            => Ok(await _daInventario.ListarOrdenesPendientesAsync(almacenId, ordenCompra));

        /// <summary>
        /// Asigna ubicación a todas las líneas de una orden de ingreso y las sube al Kardex
        /// en una sola transacción.
        /// </summary>
        [HttpPost("ubicar-mercaderia")]
        public async Task<IActionResult> UbicarMercaderia([FromBody] UbicarOrdenIngresoDto dto)
        {
            if (dto.Lineas.Count == 0)
                return BadRequest(new { mensaje = "Debes asignar ubicación a los productos de la orden." });

            try
            {
                var resultado = await _daInventario.UbicarOrdenIngresoAsync(dto);
                if (resultado is null)
                    return NotFound(new { mensaje = $"No existe la orden de ingreso {dto.OrdenIngresoId}." });

                return Ok(new
                {
                    mensaje = $"{resultado.LineasProcesadas} producto(s) de la OC {resultado.NumeroOrdenCompra} " +
                              $"ubicados y registrados en el Kardex.",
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

using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Inventario;
using ERP_ONEMASS_BACKEND.Models.DTOs.Inventario;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Controllers.Inventario
{
    [ApiController]
    [Route("api/almacenes")]
    public class AlmacenController : ControllerBase
    {
        private const string RolesUbicacion = "CONTROL_INVENTARIO," + RolesErp.AccesoGeneralPruebas;

        private readonly DAAlmacen _daAlmacen;
        private readonly DAInventario _daInventario;

        public AlmacenController(DAAlmacen daAlmacen, DAInventario daInventario)
        {
            _daAlmacen = daAlmacen;
            _daInventario = daInventario;
        }

        [HttpGet]
        public Task<IActionResult> Listar([FromQuery] bool soloActivos = false, [FromQuery] int? sucursalId = null)
            => EjecutarAsync(async () => Ok(await _daAlmacen.ListarAsync(soloActivos, sucursalId)));

        [HttpGet("{id:int}")]
        public Task<IActionResult> Obtener(int id)
            => EjecutarAsync(async () =>
            {
                var almacen = await _daAlmacen.ObtenerAsync(id);
                return almacen is null ? NotFound(new { mensaje = $"No existe el almacén {id}." }) : Ok(almacen);
            });

        [HttpPost]
        public Task<IActionResult> Crear([FromBody] AlmacenGuardarDto dto)
            => EjecutarAsync(async () =>
            {
                var creado = await _daAlmacen.CrearAsync(dto);
                return CreatedAtAction(nameof(Obtener), new { id = creado.Id }, creado);
            });

        [HttpPut("{id:int}")]
        public Task<IActionResult> Editar(int id, [FromBody] AlmacenGuardarDto dto)
            => EjecutarAsync(async () =>
            {
                var editado = await _daAlmacen.EditarAsync(id, dto);
                return editado is null ? NotFound(new { mensaje = $"No existe el almacén {id}." }) : Ok(editado);
            });

        [HttpDelete("{id:int}")]
        public Task<IActionResult> Desactivar(int id)
            => EjecutarAsync(async () =>
                await _daAlmacen.DesactivarAsync(id)
                    ? Ok(new { mensaje = "Almacén dado de baja." })
                    : NotFound(new { mensaje = $"No existe el almacén {id}." }));

        // -------------------------- Zonas --------------------------

        [HttpGet("{id:int}/zonas")]
        public Task<IActionResult> ListarZonas(int id, [FromQuery] bool soloActivas = false)
            => EjecutarAsync(async () => Ok(await _daAlmacen.ListarZonasAsync(id, soloActivas)));

        [HttpPost("{id:int}/zonas")]
        public Task<IActionResult> CrearZona(int id, [FromBody] ZonaGuardarDto dto)
            => EjecutarAsync(async () => Ok(await _daAlmacen.CrearZonaAsync(id, dto)));

        [HttpPut("zonas/{zonaId:int}")]
        public Task<IActionResult> EditarZona(int zonaId, [FromBody] ZonaGuardarDto dto)
            => EjecutarAsync(async () =>
            {
                var zona = await _daAlmacen.EditarZonaAsync(zonaId, dto);
                return zona is null ? NotFound(new { mensaje = $"No existe la zona {zonaId}." }) : Ok(zona);
            });

        // ----------------------- Ubicaciones -----------------------

        [HttpGet("{id:int}/ubicaciones")]
        public Task<IActionResult> ListarUbicaciones(
            int id, [FromQuery] string? condicion = null, [FromQuery] bool soloActivas = true)
            => EjecutarAsync(async () => Ok(await _daAlmacen.ListarUbicacionesAsync(id, condicion, soloActivas)));

        [HttpPost("ubicaciones")]
        public Task<IActionResult> CrearUbicacion([FromBody] UbicacionGuardarDto dto)
            => EjecutarAsync(async () => Ok(await _daAlmacen.CrearUbicacionAsync(dto)));

        [HttpPut("ubicaciones/{ubicacionId:int}")]
        public Task<IActionResult> EditarUbicacion(int ubicacionId, [FromBody] UbicacionGuardarDto dto)
            => EjecutarAsync(async () =>
            {
                var ubicacion = await _daAlmacen.EditarUbicacionAsync(ubicacionId, dto);
                return ubicacion is null ? NotFound(new { mensaje = $"No existe la ubicación {ubicacionId}." }) : Ok(ubicacion);
            });

        // ------------- Clasificación y ubicación de mercadería -------------

        [HttpGet("ordenes-pendientes")]
        public Task<IActionResult> OrdenesPendientes(
            [FromQuery] int? almacenId = null, [FromQuery] string? ordenCompra = null, [FromQuery] int? sucursalId = null)
            => EjecutarAsync(async () => Ok(await _daInventario.ListarOrdenesPendientesAsync(almacenId, ordenCompra, sucursalId)));

        [HttpPost("ubicar-mercaderia")]
        [Authorize(Roles = RolesUbicacion)]
        public async Task<IActionResult> UbicarMercaderia([FromBody] UbicarOrdenIngresoDto dto)
        {
            try
            {
                // MODO 1 está deshabilitado: el inventario solo puede ingresar
                // desde una OrdenIngreso válida generada por Recepción.
                if (!string.IsNullOrWhiteSpace(dto.Sku) || dto.Cantidad > 0)
                {
                    return StatusCode(
                        StatusCodes.Status403Forbidden,
                        new
                        {
                            mensaje = "No se permite el ingreso directo de mercadería. Debes ubicar una orden de ingreso generada desde Recepción."
                        });
                }
                // MODO 2: Flujo por OrdenIngresoId y lista de Lineas
                if (dto.Lineas == null || dto.Lineas.Count == 0)
                    return BadRequest(new { mensaje = "Debes asignar ubicación a los productos de la orden." });

                var resultado = await _daInventario.UbicarOrdenIngresoAsync(dto);
                if (resultado is null)
                    return NotFound(new { mensaje = $"No existe la orden de ingreso {dto.OrdenIngresoId}." });

                return Ok(new
                {
                    mensaje = $"{resultado.LineasProcesadas} producto(s) de la OC {resultado.NumeroOrdenCompra} " +
                              $"ubicados y registrados en el Kardex.",
                    costoPromedioUnitario = resultado.Movimientos.FirstOrDefault()?.CostoUnitario,
                    resultado
                });
            }
            catch (AlcanceSucursalException ex) { return ex.MapearErrorHttp(); }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(
                    StatusCodes.Status403Forbidden,
                    new { mensaje = ex.Message });
            }
            catch (InvalidOperationException ex) { return BadRequest(new { mensaje = ex.Message }); }
            catch (DbUpdateConcurrencyException)
            {
                return Conflict(new { mensaje = "Otro usuario modificó el stock al mismo tiempo. Vuelve a intentar." });
            }
        }

        private async Task<IActionResult> EjecutarAsync(Func<Task<IActionResult>> accion)
        {
            try { return await accion(); }
            catch (AlcanceSucursalException ex) { return ex.MapearErrorHttp(); }
            catch (ArgumentException ex) { return BadRequest(new { mensaje = ex.Message }); }
            catch (KeyNotFoundException ex) { return NotFound(new { mensaje = ex.Message }); }
            catch (InvalidOperationException ex) { return Conflict(new { mensaje = ex.Message }); }
        }
    }
}
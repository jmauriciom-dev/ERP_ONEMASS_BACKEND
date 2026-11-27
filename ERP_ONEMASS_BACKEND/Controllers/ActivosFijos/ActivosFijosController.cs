using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.ActivosFijos;
using ERP_ONEMASS_BACKEND.Models.DTOs.ActivosFijos;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;

namespace ERP_ONEMASS_BACKEND.Controllers.ActivosFijos
{
    [ApiController]
    [Route("api/activosfijos")]
    public class ActivosFijosController : ControllerBase
    {
        private readonly DAActivoFijo _daActivoFijo;

        public ActivosFijosController(DAActivoFijo daActivoFijo)
        {
            _daActivoFijo = daActivoFijo;
        }

        // ------------------------- Consulta -------------------------

        [HttpGet]
        public async Task<IActionResult> Listar(
            [FromQuery] string? estado = null,
            [FromQuery] int? sucursalId = null,
            [FromQuery] int? almacenId = null)
        {
            try
            {
                return Ok(await _daActivoFijo.ListarAsync(estado, sucursalId, almacenId));
            }
            catch (AlcanceSucursalException ex) { return ex.MapearErrorHttp(); }
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> ObtenerPorId(int id)
        {
            try
            {
                var af = await _daActivoFijo.ObtenerPorIdAsync(id);
                return af is null ? NotFound(new { mensaje = "Activo fijo no encontrado." }) : Ok(af);
            }
            catch (AlcanceSucursalException ex) { return ex.MapearErrorHttp(); }
        }

        [HttpGet("clases")]
        public async Task<IActionResult> ListarClases() => Ok(await _daActivoFijo.ListarClasesAsync());

        [HttpPost("clases")]
        public async Task<IActionResult> CrearClase([FromBody] ClaseActivoGuardarDto dto)
        {
            try { return Ok(await _daActivoFijo.CrearClaseAsync(dto)); }
            catch (InvalidOperationException ex) { return Conflict(new { mensaje = ex.Message }); }
        }

        // ---------------- Bandeja de control (recepción física) ----------------

        /// <summary>OC de activo fijo ya recibidas, con las unidades que aún no tienen ficha patrimonial.</summary>
        [HttpGet("pendientes")]
        public async Task<IActionResult> Pendientes([FromQuery] int? sucursalId = null)
        {
            try { return Ok(await _daActivoFijo.ListarPendientesAsync(sucursalId)); }
            catch (AlcanceSucursalException ex) { return ex.MapearErrorHttp(); }
        }

        /// <summary>Crea las fichas de todos los activos de una orden de ingreso (puede traer varios productos).</summary>
        [HttpPost("alta-desde-orden")]
        public async Task<IActionResult> AltaDesdeOrden([FromBody] AltaDesdeOrdenDto dto)
        {
            try
            {
                var fichas = await _daActivoFijo.CrearAltaDesdeOrdenAsync(dto);
                if (fichas is null)
                    return NotFound(new { mensaje = $"No existe la orden de ingreso {dto.OrdenIngresoId}." });

                return Ok(new
                {
                    mensaje = $"{fichas.Count} ficha(s) patrimonial(es) registrada(s) en estado PENDIENTE_CAPITALIZAR.",
                    activos = fichas
                });
            }
            catch (AlcanceSucursalException ex) { return ex.MapearErrorHttp(); }
            catch (InvalidOperationException ex) { return BadRequest(new { mensaje = ex.Message }); }
            catch (DbUpdateException)
            {
                return Conflict(new { mensaje = "No se pudo generar el código patrimonial. Vuelve a intentar." });
            }
        }

        /// <summary>Ficha manual para un activo que no viene de una OC.</summary>
        [HttpPost("alta")]
        public async Task<IActionResult> CrearAlta([FromBody] AltaActivoFijoDto dto)
        {
            try
            {
                var creado = await _daActivoFijo.CrearAltaAsync(dto);
                return Ok(new
                {
                    mensaje = $"Ficha patrimonial {creado.CodigoPatrimonial} registrada en estado PENDIENTE_CAPITALIZAR.",
                    activo = creado
                });
            }
            catch (AlcanceSucursalException ex) { return ex.MapearErrorHttp(); }
            catch (InvalidOperationException ex) { return BadRequest(new { mensaje = ex.Message }); }
        }

        [HttpPost("{id:int}/transferir")]
        public async Task<IActionResult> Transferir(int id, [FromBody] TransferirActivoDto dto)
        {
            try
            {
                var act = await _daActivoFijo.TransferirAsync(id, dto);
                return act is null
                    ? NotFound(new { mensaje = "Activo fijo no encontrado." })
                    : Ok(new
                    {
                        mensaje = $"Transferencia registrada para {act.CodigoPatrimonial}. Nuevo custodio: {act.Custodio}.",
                        activo = act
                    });
            }
            catch (AlcanceSucursalException ex) { return ex.MapearErrorHttp(); }
            catch (InvalidOperationException ex) { return BadRequest(new { mensaje = ex.Message }); }
        }

        // ------- Contabilidad (propiedad de Finanzas: migrar al módulo de Mauricio) -------

        [HttpPost("{id:int}/capitalizar")]
        public async Task<IActionResult> Capitalizar(int id, [FromBody] CapitalizarActivoDto? dto)
        {
            try
            {
                var act = await _daActivoFijo.CapitalizarAsync(id, dto?.CostosAdicionalesCapitalizables ?? 0);
                return act is null
                    ? NotFound(new { mensaje = "Activo fijo no encontrado." })
                    : Ok(new
                    {
                        mensaje = $"Activo {act.CodigoPatrimonial} CAPITALIZADO. Inicia depreciación mensual.",
                        activo = act
                    });
            }
            catch (AlcanceSucursalException ex) { return ex.MapearErrorHttp(); }
            catch (InvalidOperationException ex) { return BadRequest(new { mensaje = ex.Message }); }
        }

        [HttpPost("{id:int}/descapitalizar")]
        public async Task<IActionResult> RevertirCapitalizacion(int id)
        {
            try
            {
                var act = await _daActivoFijo.RevertirCapitalizacionAsync(id);
                return act is null
                    ? NotFound(new { mensaje = "Activo fijo no encontrado." })
                    : Ok(new
                    {
                        mensaje = $"Capitalización revertida: {act.CodigoPatrimonial} volvió al estado PENDIENTE_CAPITALIZAR.",
                        activo = act
                    });
            }
            catch (AlcanceSucursalException ex) { return ex.MapearErrorHttp(); }
            catch (InvalidOperationException ex) { return BadRequest(new { mensaje = ex.Message }); }
        }

        [HttpPost("calcular-depreciacion")]
        public async Task<IActionResult> CalcularDepreciacion([FromBody] CalcularDepreciacionDto dto)
        {
            try
            {
                var r = await _daActivoFijo.EjecutarDepreciacionMensualAsync(dto.Anio, dto.Mes);
                return Ok(new
                {
                    mensaje = $"Depreciación lineal del periodo {r.Periodo}: {r.Procesados} activo(s) procesado(s), " +
                              $"{r.YaDepreciados} ya depreciado(s) en ese periodo.",
                    totalDepreciadoMes = r.TotalDepreciado,
                    resultado = r
                });
            }
            catch (AlcanceSucursalException ex) { return ex.MapearErrorHttp(); }
            catch (InvalidOperationException ex) { return BadRequest(new { mensaje = ex.Message }); }
        }

        [HttpPost("{id:int}/baja")]
        public async Task<IActionResult> DarDeBaja(int id, [FromBody] BajaActivoDto dto)
        {
            try
            {
                var act = await _daActivoFijo.DarDeBajaAsync(id, dto.MotivoBaja);
                return act is null
                    ? NotFound(new { mensaje = "Activo fijo no encontrado." })
                    : Ok(new
                    {
                        mensaje = $"Activo {act.CodigoPatrimonial} dado de baja. Motivo: {dto.MotivoBaja}.",
                        activo = act
                    });
            }
            catch (AlcanceSucursalException ex) { return ex.MapearErrorHttp(); }
            catch (InvalidOperationException ex) { return BadRequest(new { mensaje = ex.Message }); }
        }

        [HttpDelete("{id:int}")]
        [HttpPost("{id:int}/eliminar")]
        public async Task<IActionResult> Eliminar(int id)
        {
            try
            {
                return await _daActivoFijo.EliminarAsync(id)
                    ? Ok(new { mensaje = "Registro eliminado correctamente." })
                    : NotFound(new { mensaje = "Activo fijo no encontrado." });
            }
            catch (AlcanceSucursalException ex) { return ex.MapearErrorHttp(); }
            catch (InvalidOperationException ex) { return BadRequest(new { mensaje = ex.Message }); }
        }
    }
}

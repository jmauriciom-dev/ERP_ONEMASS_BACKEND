using Microsoft.AspNetCore.Mvc;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.ActivosFijos;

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

        [HttpGet]
        public async Task<IActionResult> Listar()
        {
            var lista = await _daActivoFijo.ListarAsync();
            return Ok(lista);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> ObtenerPorId(int id)
        {
            var af = await _daActivoFijo.ObtenerPorIdAsync(id);
            if (af == null) return NotFound(new { mensaje = "Activo fijo no encontrado." });
            return Ok(af);
        }

        [HttpPost("alta")]
        public async Task<IActionResult> CrearAlta([FromBody] AltaActivoFijoDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Nombre) || dto.ValorAdquisicion <= 0)
                return BadRequest(new { mensaje = "El nombre y valor de adquisición son obligatorios." });

            var creado = await _daActivoFijo.CrearAltaAsync(dto);
            return Ok(new
            {
                mensaje = $"Ficha patrimonial {creado.CodigoPatrimonial} registrada en estado PENDIENTE_CAPITALIZAR.",
                activo = creado
            });
        }

        [HttpPost("{id:int}/capitalizar")]
        public async Task<IActionResult> Capitalizar(int id, [FromBody] CapitalizarActivoDto dto)
        {
            var act = await _daActivoFijo.CapitalizarAsync(id, dto?.CostosAdicionalesCapitalizables ?? 0);
            if (act == null) return NotFound(new { mensaje = "Activo fijo no encontrado." });

            return Ok(new
            {
                mensaje = $"Activo {act.CodigoPatrimonial} CAPITALIZADO. Inicia depreciación mensual.",
                activo = act
            });
        }

        [HttpPost("{id:int}/transferir")]
        public async Task<IActionResult> Transferir(int id, [FromBody] TransferirActivoDto dto)
        {
            var act = await _daActivoFijo.TransferirAsync(id, dto.NuevoCustodio, dto.NuevaAreaUbicacion);
            if (act == null) return NotFound(new { mensaje = "Activo fijo no encontrado." });

            return Ok(new
            {
                mensaje = $"Transferencia registrada para {act.CodigoPatrimonial}. Nuevo custodio: {act.Custodio}.",
                activo = act
            });
        }

        [HttpPost("calcular-depreciacion")]
        public async Task<IActionResult> CalcularDepreciacion([FromBody] CalcularDepreciacionDto dto)
        {
            decimal totalMes = await _daActivoFijo.EjecutarDepreciacionMensualAsync();
            return Ok(new
            {
                mensaje = $"Depreciación lineal ejecutada para el periodo {dto.Mes:D2}/{dto.Anio}.",
                totalDepreciadoMes = totalMes
            });
        }

        [HttpPost("{id:int}/baja")]
        public async Task<IActionResult> DarDeBaja(int id, [FromBody] BajaActivoDto dto)
        {
            var act = await _daActivoFijo.DarDeBajaAsync(id);
            if (act == null) return NotFound(new { mensaje = "Activo fijo no encontrado." });

            return Ok(new
            {
                mensaje = $"Activo {act.CodigoPatrimonial} dado de baja oficialmente. Motivo: {dto.MotivoBaja}.",
                activo = act
            });
        }

        [HttpDelete("{id:int}")]
        [HttpPost("{id:int}/eliminar")]
        public async Task<IActionResult> Eliminar(int id)
        {
            var ok = await _daActivoFijo.EliminarAsync(id);
            if (!ok)
            {
                return NotFound(new { mensaje = "Activo fijo no encontrado." });
            }
            return Ok(new { mensaje = "Registro eliminado correctamente." });
        }
    }
}
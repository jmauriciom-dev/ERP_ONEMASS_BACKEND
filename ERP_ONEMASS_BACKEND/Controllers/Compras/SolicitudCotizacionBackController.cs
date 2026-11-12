using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Compras;
using ERP_ONEMASS_BACKEND.Models.DTOs.Compras;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers
{
    [ApiController]
    [Route("api/solicitudes-cotizacion")]
    public class SolicitudCotizacionBackController : ControllerBase
    {
        private readonly DASolicitudCotizacion _daSolicitudCotizacion;

        public SolicitudCotizacionBackController(DASolicitudCotizacion daSolicitudCotizacion)
        {
            _daSolicitudCotizacion = daSolicitudCotizacion;
        }

        // GET api/solicitudes-cotizacion?estado=COTIZADA
        [HttpGet]
        public async Task<IActionResult> Listar([FromQuery] string? estado)
        {
            return Ok(await _daSolicitudCotizacion.ListarAsync(estado));
        }

        [HttpGet("{id:long}")]
        public Task<IActionResult> Obtener(long id)
            => Ejecutar(() => _daSolicitudCotizacion.ObtenerAsync(id));

        [HttpGet("{id:long}/saldo-orden")]
        public Task<IActionResult> SaldoOrden(long id)
            => Ejecutar(() => _daSolicitudCotizacion.ObtenerSaldoOrdenAsync(id));

        // Cuadro comparativo de cotizaciones
        [HttpGet("{id:long}/comparativo")]
        public Task<IActionResult> Comparativo(long id)
            => Ejecutar(() => _daSolicitudCotizacion.ObtenerComparativoAsync(id));

        // Consolidar solicitudes + solicitar cotizaciones (mínimo 3 proveedores)
        [HttpPost]
        public async Task<IActionResult> Consolidar([FromBody] ConsolidarSolicitudesDto dto)
        {
            try
            {
                var solicitud = await _daSolicitudCotizacion.ConsolidarAsync(dto);
                return CreatedAtAction(nameof(Obtener), new { id = solicitud.Id }, solicitud);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        // Registrar la cotización de un proveedor (si ya cotizó, la reemplaza)
        [HttpPut("{id:long}/cotizaciones/{proveedorId:int}")]
        public Task<IActionResult> RegistrarCotizacion(
            long id, int proveedorId, [FromBody] RegistrarCotizacionDto dto)
            => Ejecutar(() => _daSolicitudCotizacion.RegistrarCotizacionAsync(id, proveedorId, dto));

        // Seleccionar proveedor
        [HttpPost("{id:long}/seleccionar")]
        public Task<IActionResult> Seleccionar(long id, [FromBody] SeleccionarCotizacionDto dto)
            => Ejecutar(() => _daSolicitudCotizacion.SeleccionarAsync(id, dto));

        // ¿Proveedor aprobado? Decisión del comité de compras
        [HttpPost("{id:long}/aprobar-comite")]
        public Task<IActionResult> AprobarComite(long id)
            => Ejecutar(() => _daSolicitudCotizacion.AprobarComiteAsync(id));

        [HttpPost("{id:long}/rechazar-comite")]
        public Task<IActionResult> RechazarComite(long id, [FromBody] MotivoRechazoDto dto)
            => Ejecutar(() => _daSolicitudCotizacion.RechazarComiteAsync(id, dto.Motivo));

        // Emitir orden de compra a partir de la cotización ganadora
        [HttpPost("{id:long}/generar-orden-compra")]
        public Task<IActionResult> GenerarOrdenCompra(long id, [FromBody] GenerarOrdenCompraDto dto)
            => Ejecutar(() => _daSolicitudCotizacion.GenerarOrdenCompraAsync(id, dto));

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
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }
    }
}

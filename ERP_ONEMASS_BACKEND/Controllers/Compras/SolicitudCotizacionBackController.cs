using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Compras;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Models.DTOs.Compras;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ERP_ONEMASS_BACKEND.Controllers
{
    [ApiController]
    [Route("api/solicitudes-cotizacion")]
    public class SolicitudCotizacionBackController : ControllerBase
    {
        private readonly DASolicitudCotizacion _daSolicitudCotizacion;
        private readonly ApplicationDbContext _db;

        public SolicitudCotizacionBackController(DASolicitudCotizacion daSolicitudCotizacion, ApplicationDbContext db)
        {
            _daSolicitudCotizacion = daSolicitudCotizacion;
            _db = db;
        }

        private int ActorId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        private bool EsGeneral => User.IsInRole(RolesErp.AccesoGeneralPruebas);

        // GET api/solicitudes-cotizacion?estado=COTIZADA&sucursalId=1
        [HttpGet]
        public async Task<IActionResult> Listar([FromQuery] string? estado, [FromQuery] int? sucursalId = null)
        {
            try
            {
                return Ok(await _daSolicitudCotizacion.ListarAsync(estado, sucursalId));
            }
            catch (AlcanceSucursalException ex)
            {
                return ex.MapearErrorHttp();
            }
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
                var solicitud = await _daSolicitudCotizacion.ConsolidarAsync(dto, ActorId);
                return CreatedAtAction(nameof(Obtener), new { id = solicitud.Id }, solicitud);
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

        // Registrar la cotización de un proveedor (si ya cotizó, la reemplaza)
        [HttpPut("{id:long}/cotizaciones/{proveedorId:int}")]
        public Task<IActionResult> RegistrarCotizacion(
            long id, int proveedorId, [FromBody] RegistrarCotizacionDto dto)
            => Ejecutar(() => _daSolicitudCotizacion.RegistrarCotizacionAsync(id, proveedorId, dto));

        // Seleccionar proveedor
        [HttpPost("{id:long}/seleccionar")]
        public Task<IActionResult> Seleccionar(long id, [FromBody] SeleccionarCotizacionDto dto)
            => Ejecutar(() => _daSolicitudCotizacion.SeleccionarAsync(id, dto, ActorId));

        // ¿Proveedor aprobado? Decisión del comité de compras
        [HttpPost("{id:long}/aprobar-comite")]
        public async Task<IActionResult> AprobarComite(long id)
        {
            if (!await PuedeDecidir(id)) return Forbid();
            return await Ejecutar(() => _daSolicitudCotizacion.AprobarComiteAsync(id, ActorId));
        }

        [HttpPost("{id:long}/rechazar-comite")]
        public async Task<IActionResult> RechazarComite(long id, [FromBody] MotivoRechazoDto dto)
        {
            if (!await PuedeDecidir(id)) return Forbid();
            return await Ejecutar(() => _daSolicitudCotizacion.RechazarComiteAsync(id, dto.Motivo, ActorId));
        }

        private async Task<bool> PuedeDecidir(long id)
        {
            if (EsGeneral) return true;
            var proponente = await _db.SolicitudCotizacion.AsNoTracking()
                .Where(s => s.Id == id).Select(s => s.ModificadoPorUsuarioId).FirstOrDefaultAsync();
            return proponente.HasValue && proponente.Value != ActorId;
        }

        // Emitir orden de compra a partir de la cotización ganadora
        [HttpPost("{id:long}/generar-orden-compra")]
        public Task<IActionResult> GenerarOrdenCompra(long id, [FromBody] GenerarOrdenCompraDto dto)
            => Ejecutar(() => _daSolicitudCotizacion.GenerarOrdenCompraAsync(id, dto, ActorId));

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

using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Compras;
using ERP_ONEMASS_BACKEND.Models.DTOs.Compras;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers
{
    [ApiController]
    [Route("api/ordenes-compra")]
    public class OrdenCompraBackController : ControllerBase
    {
        private readonly DAOrdenCompra _daOrdenCompra;
        private readonly ApplicationDbContext _db;

        public OrdenCompraBackController(DAOrdenCompra daOrdenCompra, ApplicationDbContext db)
        {
            _daOrdenCompra = daOrdenCompra;
            _db = db;
        }

        private int ActorId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        private bool EsGeneral => User.IsInRole(RolesErp.AccesoGeneralPruebas);

        // GET api/ordenes-compra?estado=EMITIDA&sucursalId=1
        [HttpGet]
        public async Task<IActionResult> Listar([FromQuery] string? estado, [FromQuery] int? sucursalId = null)
        {
            try
            {
                return Ok(await _daOrdenCompra.ListarAsync(estado, sucursalId));
            }
            catch (AlcanceSucursalException ex)
            {
                return ex.MapearErrorHttp();
            }
        }

        [HttpGet("{id:long}")]
        public Task<IActionResult> Obtener(long id)
            => Ejecutar(() => _daOrdenCompra.ObtenerAsync(id));

        [HttpPut("{id:long}")]
        public Task<IActionResult> Actualizar(long id, [FromBody] OrdenCompraGuardarDto dto)
            => Ejecutar(() => _daOrdenCompra.ActualizarAsync(id, dto));

        [HttpPost("{id:long}/emitir")]
        public Task<IActionResult> Emitir(long id)
            => Ejecutar(() => _daOrdenCompra.EmitirAsync(id));

        [HttpPost("{id:long}/enviar")]
        public Task<IActionResult> Enviar(long id)
            => Ejecutar(() => _daOrdenCompra.EnviarAsync(id));

        [HttpPost("{id:long}/conformidad-servicio")]
        public async Task<IActionResult> RegistrarConformidadServicio(long id, [FromBody] ConformidadServicioDto dto)
        {
            if (!EsGeneral)
            {
                var creador = await _db.OrdenCompra.AsNoTracking().Where(o => o.Id == id)
                    .Select(o => o.CreadoPorUsuarioId).FirstOrDefaultAsync();
                if (!creador.HasValue || creador.Value == ActorId) return Forbid();
            }
            return await Ejecutar(() => _daOrdenCompra.RegistrarConformidadServicioAsync(id, dto.Observacion));
        }

        [HttpPost("{id:long}/anular")]
        public async Task<IActionResult> Anular(long id, [FromBody] AnularOrdenCompraDto dto)
        {
            var orden = await _db.OrdenCompra.AsNoTracking().Where(o => o.Id == id && o.Habilitado)
                .Select(o => new { o.Estado, o.CreadoPorUsuarioId }).FirstOrDefaultAsync();
            if (orden is null) return NotFound(new { mensaje = "Orden de compra no encontrada." });
            if (!EsGeneral)
            {
                if (orden.Estado == "BORRADOR" && !User.IsInRole("ANALISTA_COMPRAS")) return Forbid();
                if (orden.Estado != "BORRADOR" && (!User.IsInRole("COMITE_COMPRAS") || !orden.CreadoPorUsuarioId.HasValue || orden.CreadoPorUsuarioId == ActorId))
                    return Forbid();
            }
            return await Ejecutar(() => _daOrdenCompra.AnularAsync(id, dto.Motivo));
        }

        private async Task<IActionResult> Ejecutar(Func<Task<OrdenCompraDto?>> accion)
        {
            try
            {
                var orden = await accion();

                if (orden is null)
                {
                    return NotFound(new { mensaje = "Orden de compra no encontrada." });
                }

                return Ok(orden);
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

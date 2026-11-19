using System.Security.Claims;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Compras;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros;
using ERP_ONEMASS_BACKEND.Models.DTOs.Compras;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Controllers.Compras;

[ApiController]
[Authorize]
[Route("api/solicitudes-area")]
public sealed class SolicitudesAreaController(
    DASolicitudPedido solicitudes, DACatalogosCompartidos catalogos, ApplicationDbContext db) : ControllerBase
{
    private int UsuarioId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> Listar([FromQuery] string? estado) =>
        Ok(await solicitudes.ListarAsync(estado, UsuarioId));

    [HttpGet("{id:long}")]
    public async Task<IActionResult> Obtener(long id)
    {
        var solicitud = await solicitudes.ObtenerAsync(id, UsuarioId);
        return solicitud is null ? NotFound(new { mensaje = "Solicitud no encontrada." }) : Ok(solicitud);
    }

    [HttpPost]
    [Authorize(Roles = "SOLICITANTE_AREA," + RolesErp.AccesoGeneralPruebas)]
    public async Task<IActionResult> Crear(SolicitudPedidoGuardarDto datos)
    {
        try
        {
            var solicitud = await solicitudes.CrearAsync(datos, UsuarioId);
            return CreatedAtAction(nameof(Obtener), new { id = solicitud.Id }, solicitud);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
    }

    [HttpPut("{id:long}")]
    [Authorize(Roles = "SOLICITANTE_AREA," + RolesErp.AccesoGeneralPruebas)]
    public async Task<IActionResult> Corregir(long id, SolicitudPedidoGuardarDto datos)
    {
        try
        {
            var solicitud = await solicitudes.CorregirAsync(id, datos, UsuarioId, UsuarioId);
            return solicitud is null ? NotFound(new { mensaje = "Solicitud no encontrada." }) : Ok(solicitud);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
    }

    [HttpGet("catalogos/productos")]
    public async Task<IActionResult> Productos() => Ok(await catalogos.ListarProductosAsync());

    [HttpGet("seguimiento/{numero}")]
    public async Task<IActionResult> Seguimiento(string numero)
    {
        var codigo = numero.Trim().ToUpperInvariant();
        if (codigo.Length is 0 or > 30)
            return BadRequest(new { mensaje = "Ingresa el número completo de la solicitud." });

        var solicitud = await db.SolicitudPedido.AsNoTracking()
            .Where(s => s.Habilitado && s.Numero == codigo)
            .Select(s => new { s.Id, s.Numero, s.AreaSolicitante, s.Tipo, s.FechaSolicitud, s.Estado, s.FechaDecision })
            .SingleOrDefaultAsync();
        if (solicitud is null)
            return NotFound(new { mensaje = "No se encontró una solicitud con ese número." });

        var cotizacionIds = db.SolicitudCotizacionSolicitud
            .Where(v => v.SolicitudPedidoId == solicitud.Id).Select(v => v.SolicitudCotizacionId);
        var cotizaciones = await db.SolicitudCotizacion.AsNoTracking()
            .Where(c => c.Habilitado && cotizacionIds.Contains(c.Id))
            .OrderBy(c => c.Id)
            .Select(c => new { c.Numero, c.Estado, c.FechaSolicitud })
            .ToListAsync();
        var ordenes = await db.OrdenCompra.AsNoTracking()
            .Where(o => o.Habilitado && o.SolicitudCotizacionId != null && cotizacionIds.Contains(o.SolicitudCotizacionId.Value))
            .OrderBy(o => o.Id)
            .Select(o => new { o.Numero, o.Estado, o.FechaEmision })
            .ToListAsync();

        return Ok(new { Solicitud = solicitud, Cotizaciones = cotizaciones, Ordenes = ordenes });
    }

    [HttpGet("catalogos/servicios")]
    public async Task<IActionResult> Servicios() => Ok(await db.CatalogoServicio.AsNoTracking()
        .Where(s => s.Activo && s.Habilitado).OrderBy(s => s.Nombre)
        .Select(s => new { s.Id, s.Codigo, s.Nombre }).ToListAsync());
}

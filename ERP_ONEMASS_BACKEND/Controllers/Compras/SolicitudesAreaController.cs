using System.Security.Claims;
using ERP_ONEMASS_BACKEND.Controllers;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Compras;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros;
using ERP_ONEMASS_BACKEND.Models.DTOs.Compras;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Controllers.Compras;

[ApiController]
[Authorize]
[Route("api/solicitudes-area")]
public sealed class SolicitudesAreaController(
    DASolicitudPedido solicitudes,
    DACatalogosCompartidos catalogos,
    ApplicationDbContext db,
    ISucursalScopeService sucursalScope,
    ILogger<SolicitudesAreaController> logger) : ControllerBase
{
    private int UsuarioId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public Task<IActionResult> Listar([FromQuery] string? estado, CancellationToken cancellationToken = default, [FromQuery] int? sucursalId = null) =>
        Ejecutar(async () => Ok(await solicitudes.ListarAsync(estado, UsuarioId, cancellationToken, sucursalId)));

    [HttpGet("{id:long}")]
    public Task<IActionResult> Obtener(long id, CancellationToken cancellationToken) =>
        Ejecutar(async () =>
        {
            var solicitud = await solicitudes.ObtenerAsync(id, UsuarioId, cancellationToken);
            return solicitud is null ? NotFound(new { mensaje = "Solicitud no encontrada." }) : Ok(solicitud);
        });

    [HttpPost]
    [Authorize(Roles = "SOLICITANTE_AREA," + RolesErp.AccesoGeneralPruebas)]
    public Task<IActionResult> Crear(SolicitudPedidoGuardarDto datos, CancellationToken cancellationToken) =>
        Ejecutar(async () =>
        {
            var solicitud = await solicitudes.CrearAsync(datos, cancellationToken, actorId: UsuarioId);
            return CreatedAtAction(nameof(Obtener), new { id = solicitud.Id }, solicitud);
        });

    [HttpPut("{id:long}")]
    [Authorize(Roles = "SOLICITANTE_AREA," + RolesErp.AccesoGeneralPruebas)]
    public Task<IActionResult> Corregir(
        long id,
        SolicitudPedidoGuardarDto datos,
        CancellationToken cancellationToken) =>
        Ejecutar(async () =>
        {
            var solicitud = await solicitudes.CorregirAsync(
                id, datos, UsuarioId, cancellationToken, actorId: UsuarioId);
            return solicitud is null ? NotFound(new { mensaje = "Solicitud no encontrada." }) : Ok(solicitud);
        });

    [HttpGet("catalogos/productos")]
    public async Task<IActionResult> Productos() => Ok(await catalogos.ListarProductosAsync());

    [HttpGet("seguimiento/{numero}")]
    public Task<IActionResult> Seguimiento(string numero, CancellationToken cancellationToken) =>
        Ejecutar(async () =>
        {
            var codigo = numero.Trim().ToUpperInvariant();
            if (codigo.Length is 0 or > 30)
                return BadRequest(new { mensaje = "Ingresa el número completo de la solicitud." });

            var solicitud = await db.SolicitudPedido.AsNoTracking()
                .Where(s => s.Habilitado && s.Numero == codigo)
                .Select(s => new
                {
                    s.Id,
                    s.Numero,
                    s.AreaSolicitante,
                    s.Tipo,
                    s.FechaSolicitud,
                    s.Estado,
                    s.FechaDecision,
                    s.SucursalId,
                    SucursalCodigo = s.Sucursal == null ? null : s.Sucursal.Codigo,
                    SucursalNombre = s.Sucursal == null ? null : s.Sucursal.Nombre,
                    TipoSucursal = s.Sucursal == null ? null : s.Sucursal.TipoSucursal
                })
                .SingleOrDefaultAsync(cancellationToken);
            if (solicitud is null)
                return NotFound(new { mensaje = "No se encontró una solicitud con ese número." });

            if (solicitud.SucursalId is int sucursalId)
            {
                await sucursalScope.ValidarConsultaSucursalAsync(sucursalId, cancellationToken);
            }
            else if (!(await sucursalScope.ObtenerAlcanceActualAsync(cancellationToken)).AlcanceGlobalConsulta)
            {
                throw new AlcanceSucursalException(
                    TipoErrorAlcanceSucursal.AccesoDenegado,
                    "No tiene permiso para consultar una solicitud histórica sin sucursal asignada.");
            }

            var cotizacionIds = db.SolicitudCotizacionSolicitud
                .Where(v => v.SolicitudPedidoId == solicitud.Id).Select(v => v.SolicitudCotizacionId);
            var cotizaciones = await db.SolicitudCotizacion.AsNoTracking()
                .Where(c => c.Habilitado && cotizacionIds.Contains(c.Id))
                .OrderBy(c => c.Id)
                .Select(c => new { c.Numero, c.Estado, c.FechaSolicitud })
                .ToListAsync(cancellationToken);
            var ordenes = await db.OrdenCompra.AsNoTracking()
                .Where(o => o.Habilitado && o.SolicitudCotizacionId != null && cotizacionIds.Contains(o.SolicitudCotizacionId.Value))
                .OrderBy(o => o.Id)
                .Select(o => new { o.Numero, o.Estado, o.FechaEmision })
                .ToListAsync(cancellationToken);

            return Ok(new { Solicitud = solicitud, Cotizaciones = cotizaciones, Ordenes = ordenes });
        });

    [HttpGet("catalogos/servicios")]
    public async Task<IActionResult> Servicios() => Ok(await db.CatalogoServicio.AsNoTracking()
        .Where(s => s.Activo && s.Habilitado).OrderBy(s => s.Nombre)
        .Select(s => new { s.Id, s.Codigo, s.Nombre }).ToListAsync());

    private async Task<IActionResult> Ejecutar(Func<Task<IActionResult>> accion)
    {
        try
        {
            return await accion();
        }
        catch (Exception ex)
        {
            return SolicitudPedidoApiErrores.Mapear(ex, logger);
        }
    }
}

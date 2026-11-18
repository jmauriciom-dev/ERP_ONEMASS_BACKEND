using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Distribucion;
using ERP_ONEMASS_BACKEND.Models.Entidades.Logistica.Transporte;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Controllers.Transporte;

[ApiController]
[Route("api/transporte")]
public sealed class OperacionesTransporteController(ApplicationDbContext db, DADespacho despacho) : ControllerBase
{
    [HttpGet("solicitudes")]
    public async Task<IActionResult> Solicitudes(CancellationToken ct) =>
        Ok(await db.SolicitudTransporte.AsNoTracking().Where(x => x.Habilitado)
            .OrderByDescending(x => x.IdSolicitudTransporte).ToListAsync(ct));

    [HttpGet("programaciones")]
    public async Task<IActionResult> Programaciones([FromQuery] int? idSolicitud, CancellationToken ct)
    {
        var query = db.ProgramacionTransporte.AsNoTracking().Where(x => x.Habilitado);
        if (idSolicitud.HasValue)
            query = query.Where(x => x.IdSolicitudTransporte == idSolicitud);

        return Ok(await query.OrderByDescending(x => x.IdProgramacionTransporte).Select(x => new
        {
            x.IdProgramacionTransporte, x.IdSolicitudTransporte,
            x.SolicitudTransporte.CodigoSolicitud, x.SolicitudTransporte.Origen, x.SolicitudTransporte.Destino,
            x.IdVehiculo, x.Vehiculo.Placa, x.IdConductor,
            Conductor = x.Conductor.Nombres + " " + x.Conductor.Apellidos,
            x.IdRuta, x.Ruta.NombreRuta, x.Estado, x.Observaciones,
            x.FechaSalidaProgramada, x.FechaLlegadaEstimada, x.FechaSalidaReal, x.FechaLlegadaReal,
            EstadoRecepcion = db.RecepcionTienda
                .Where(r => r.Habilitado && r.PedidoReposicion.ProgramacionTransporteId == x.IdProgramacionTransporte)
                .OrderByDescending(r => r.Id).Select(r => r.Estado).FirstOrDefault(),
            FechaRecepcion = db.RecepcionTienda
                .Where(r => r.Habilitado && r.PedidoReposicion.ProgramacionTransporteId == x.IdProgramacionTransporte)
                .OrderByDescending(r => r.Id).Select(r => (DateTime?)r.FechaRecepcion).FirstOrDefault()
        }).ToListAsync(ct));
    }

    [HttpGet("programaciones/{id:int}/documentos")]
    public async Task<IActionResult> Documentos(int id, CancellationToken ct)
    {
        if (!await db.ProgramacionTransporte.AnyAsync(x => x.Habilitado && x.IdProgramacionTransporte == id, ct))
            return NotFound(new { mensaje = "El viaje no existe." });

        var pedido = await db.PedidoReposicion.AsNoTracking()
            .Where(x => x.Habilitado && x.ProgramacionTransporteId == id)
            .OrderByDescending(x => x.Id)
            .Select(x => new { x.Id, x.Numero })
            .FirstOrDefaultAsync(ct);

        if (pedido is null)
            return Ok(new { numeroPedido = (string?)null, guia = (object?)null, recepcion = (object?)null });

        var guia = await despacho.ObtenerGuiaAsync(pedido.Id);
        var recepcion = await despacho.ObtenerRecepcionAsync(pedido.Id);
        return Ok(new { numeroPedido = pedido.Numero, guia, recepcion });
    }

    [HttpGet("programaciones/{id:int}/incidencias")]
    public async Task<IActionResult> Incidencias(int id, CancellationToken ct) =>
        Ok(await db.IncidenciaTransporte.AsNoTracking()
            .Where(x => x.IdProgramacionTransporte == id && x.Habilitado)
            .OrderByDescending(x => x.IdIncidenciaTransporte).ToListAsync(ct));

    [HttpPost("programaciones/{id:int}/incidencias")]
    public async Task<IActionResult> RegistrarIncidencia(int id, NuevaIncidencia datos, CancellationToken ct)
    {
        if (!await db.ProgramacionTransporte.AnyAsync(x => x.IdProgramacionTransporte == id && x.Habilitado, ct))
            return NotFound();

        var incidencia = new IncidenciaTransporte
        {
            IdProgramacionTransporte = id,
            TipoIncidencia = datos.TipoIncidencia,
            Descripcion = datos.Descripcion,
            NivelGravedad = datos.NivelGravedad
        };
        db.IncidenciaTransporte.Add(incidencia);
        return await Guardar(incidencia, ct, 201);
    }

    [HttpPost("incidencias/{id:int}/resolver")]
    public async Task<IActionResult> ResolverIncidencia(int id, ResolverIncidenciaDatos datos, CancellationToken ct)
    {
        var incidencia = await db.IncidenciaTransporte.SingleOrDefaultAsync(
            x => x.IdIncidenciaTransporte == id && x.Habilitado, ct);
        if (incidencia is null)
            return NotFound();
        if (incidencia.Estado == "Resuelta")
            return NoContent();
        if (incidencia.Estado != "Pendiente")
            return Conflict(new { mensaje = "La incidencia debe estar pendiente para resolverla." });

        incidencia.AccionCorrectiva = datos.AccionCorrectiva;
        incidencia.Estado = "Resuelta";
        incidencia.FechaResolucion = DateTime.UtcNow;
        incidencia.FechaModificacion = incidencia.FechaResolucion;
        return await Guardar(null, ct, 204);
    }

    private async Task<IActionResult> Guardar(object? resultado, CancellationToken ct, int codigo)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return resultado is null ? StatusCode(codigo) : StatusCode(codigo, resultado);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflicto();
        }
    }

    private ConflictObjectResult Conflicto() =>
        Conflict(new { mensaje = "Otro proceso modificó el transporte. Actualiza la lista e inténtalo nuevamente." });
}

public sealed record NuevaIncidencia(
    [Required, MaxLength(50)] string TipoIncidencia, [Required, MaxLength(500)] string Descripcion,
    [Required, RegularExpression("Baja|Media|Alta")] string NivelGravedad);

public sealed record ResolverIncidenciaDatos([Required, MaxLength(500)] string AccionCorrectiva);

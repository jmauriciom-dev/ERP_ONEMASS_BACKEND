using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Controllers.Transporte;

[ApiController]
[Route("api/transporte/rutas")]
public sealed class RutasController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken ct) =>
        Ok(await db.Ruta.AsNoTracking().Where(x => x.Habilitado).OrderBy(x => x.IdRuta).ToListAsync(ct));

    [HttpPost]
    public Task<IActionResult> Crear(DatosRuta datos, CancellationToken ct) =>
        Guardar(null, datos, ct);

    [HttpPut("{id:int}")]
    public Task<IActionResult> Editar(int id, DatosRuta datos, CancellationToken ct) =>
        Guardar(id, datos, ct);

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct)
    {
        var habilitados = db.Ruta.Where(x => x.IdRuta == id && x.Habilitado);
        var ahora = DateTime.UtcNow;
        var eliminados = await habilitados
            .Where(x => !db.ProgramacionTransporte.Any(v => v.Habilitado && v.IdRuta == x.IdRuta
                && (v.Estado == EstadoTransporte.Programada || v.Estado == EstadoTransporte.EnRuta)))
            .ExecuteUpdateAsync(cambio => cambio
                .SetProperty(x => x.Habilitado, false)
                .SetProperty(x => x.FechaModificacion, ahora), ct);

        if (eliminados == 0 && await habilitados.AnyAsync(ct))
            return Conflict(new { mensaje = "Hay un viaje programado o en ruta que usa este registro." });

        return NoContent();
    }

    private async Task<IActionResult> Guardar(int? id, DatosRuta datos, CancellationToken ct)
    {
        var registro = id is null
            ? new Ruta()
            : await db.Ruta.SingleOrDefaultAsync(x => x.IdRuta == id && x.Habilitado, ct);

        if (registro is null)
            return NotFound();

        registro.CodigoRuta = datos.CodigoRuta;
        registro.NombreRuta = datos.NombreRuta;
        registro.Origen = datos.Origen;
        registro.Destino = datos.Destino;
        registro.DistanciaKm = datos.DistanciaKm;
        registro.TiempoEstimadoMinutos = datos.TiempoEstimadoMinutos;
        registro.Estado = datos.Estado;
        if (id is null)
            db.Ruta.Add(registro);
        else
            registro.FechaModificacion = DateTime.UtcNow;

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict(new { mensaje = "El registro cambió. Actualiza la lista e inténtalo de nuevo." });
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return Conflict(new { mensaje = "Ya existe un registro con el mismo identificador de negocio." });
        }

        return id is null ? StatusCode(201, registro) : Ok(registro);
    }
}

public sealed record DatosRuta(
    [Required, MaxLength(20)] string CodigoRuta, [Required, MaxLength(100)] string NombreRuta,
    [Required, MaxLength(200)] string Origen, [Required, MaxLength(200)] string Destino,
    [Range(typeof(decimal), "0", "999999.99")] decimal? DistanciaKm,
    [Range(1, int.MaxValue)] int? TiempoEstimadoMinutos,
    [Required, RegularExpression("Activa|Inactiva")] string Estado);

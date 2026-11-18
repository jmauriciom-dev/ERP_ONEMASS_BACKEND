using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Controllers.Transporte;

[ApiController]
[Route("api/transporte/conductores")]
public sealed class ConductoresController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken ct) =>
        Ok(await db.Conductor.AsNoTracking().Where(x => x.Habilitado).OrderBy(x => x.IdConductor).ToListAsync(ct));

    [HttpPost]
    public Task<IActionResult> Crear(DatosConductor datos, CancellationToken ct) =>
        Guardar(null, datos, ct);

    [HttpPut("{id:int}")]
    public Task<IActionResult> Editar(int id, DatosConductor datos, CancellationToken ct) =>
        Guardar(id, datos, ct);

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct)
    {
        var habilitados = db.Conductor.Where(x => x.IdConductor == id && x.Habilitado);
        var ahora = DateTime.UtcNow;
        var eliminados = await habilitados
            .Where(x => !db.ProgramacionTransporte.Any(v => v.Habilitado && v.IdConductor == x.IdConductor
                && (v.Estado == EstadoTransporte.Programada || v.Estado == EstadoTransporte.EnRuta)))
            .ExecuteUpdateAsync(cambio => cambio
                .SetProperty(x => x.Habilitado, false)
                .SetProperty(x => x.FechaModificacion, ahora), ct);

        if (eliminados == 0 && await habilitados.AnyAsync(ct))
            return Conflict(new { mensaje = "Hay un viaje programado o en ruta que usa este registro." });

        return NoContent();
    }

    private async Task<IActionResult> Guardar(int? id, DatosConductor datos, CancellationToken ct)
    {
        var registro = id is null
            ? new Conductor()
            : await db.Conductor.SingleOrDefaultAsync(x => x.IdConductor == id && x.Habilitado, ct);

        if (registro is null)
            return NotFound();

        registro.Nombres = datos.Nombres;
        registro.Apellidos = datos.Apellidos;
        registro.TipoDocumento = datos.TipoDocumento;
        registro.NumeroDocumento = datos.NumeroDocumento;
        registro.NumeroLicencia = datos.NumeroLicencia;
        registro.CategoriaLicencia = datos.CategoriaLicencia;
        registro.FechaVencimientoLicencia = datos.FechaVencimientoLicencia!.Value.Date;
        registro.Telefono = datos.Telefono;
        registro.CorreoElectronico = datos.CorreoElectronico;
        registro.Estado = datos.Estado;
        if (id is null)
            db.Conductor.Add(registro);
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

public sealed record DatosConductor(
    [Required, MaxLength(100)] string Nombres, [Required, MaxLength(100)] string Apellidos,
    [Required, MaxLength(20)] string TipoDocumento, [Required, MaxLength(20)] string NumeroDocumento,
    [Required, MaxLength(30)] string NumeroLicencia, [Required, MaxLength(20)] string CategoriaLicencia,
    [Required] DateTime? FechaVencimientoLicencia, [Phone, MaxLength(20)] string? Telefono,
    [EmailAddress, MaxLength(150)] string? CorreoElectronico,
    [Required, RegularExpression("Activo|Inactivo")] string Estado);

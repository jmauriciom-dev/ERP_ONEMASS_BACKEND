using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Controllers.Transporte;

[ApiController]
[Route("api/cadena-frio/camaras")]
public sealed class CamarasController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken ct) =>
        Ok(await db.CamaraFrio.AsNoTracking().Where(x => x.Habilitado).OrderBy(x => x.IdCamaraFrio).ToListAsync(ct));

    [HttpPost]
    public Task<IActionResult> Crear(DatosCamara datos, CancellationToken ct) =>
        Guardar(null, datos, ct);

    [HttpPut("{id:int}")]
    public Task<IActionResult> Editar(int id, DatosCamara datos, CancellationToken ct) =>
        Guardar(id, datos, ct);

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct)
    {
        var ahora = DateTime.UtcNow;
        await db.CamaraFrio.Where(x => x.IdCamaraFrio == id && x.Habilitado)
            .ExecuteUpdateAsync(cambio => cambio
                .SetProperty(x => x.Habilitado, false)
                .SetProperty(x => x.FechaModificacion, ahora), ct);

        return NoContent();
    }

    private async Task<IActionResult> Guardar(int? id, DatosCamara datos, CancellationToken ct)
    {
        var registro = id is null
            ? new CamaraFrio()
            : await db.CamaraFrio.SingleOrDefaultAsync(x => x.IdCamaraFrio == id && x.Habilitado, ct);

        if (registro is null)
            return NotFound();

        if (datos.TemperaturaMinima > datos.TemperaturaMaxima)
            return BadRequest(new { mensaje = "La temperatura mínima debe ser menor o igual a la máxima." });

        registro.CodigoCamara = datos.CodigoCamara;
        registro.NombreCamara = datos.NombreCamara;
        registro.Ubicacion = datos.Ubicacion;
        registro.CapacidadKg = datos.CapacidadKg;
        registro.TemperaturaMinima = datos.TemperaturaMinima;
        registro.TemperaturaMaxima = datos.TemperaturaMaxima;
        registro.Observaciones = datos.Observaciones;
        registro.Estado = datos.Estado;
        if (id is null)
            db.CamaraFrio.Add(registro);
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

public sealed record DatosCamara(
    [Required, MaxLength(20)] string CodigoCamara, [Required, MaxLength(100)] string NombreCamara,
    [Required, MaxLength(200)] string Ubicacion,
    [Range(typeof(decimal), "0.01", "9999999999.99")] decimal CapacidadKg,
    [Range(typeof(decimal), "-999.99", "999.99")] decimal TemperaturaMinima,
    [Range(typeof(decimal), "-999.99", "999.99")] decimal TemperaturaMaxima,
    [MaxLength(300)] string? Observaciones,
    [Required, RegularExpression("Operativa|Mantenimiento|Inactiva")] string Estado);

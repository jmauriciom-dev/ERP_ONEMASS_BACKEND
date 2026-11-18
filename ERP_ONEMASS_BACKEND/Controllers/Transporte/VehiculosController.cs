using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Controllers.Transporte;

[ApiController]
[Route("api/transporte/vehiculos")]
public sealed class VehiculosController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken ct) =>
        Ok(await db.Vehiculo.AsNoTracking().Where(x => x.Habilitado).OrderBy(x => x.IdVehiculo).ToListAsync(ct));

    [HttpPost]
    public Task<IActionResult> Crear(DatosVehiculo datos, CancellationToken ct) =>
        Guardar(null, datos, ct);

    [HttpPut("{id:int}")]
    public Task<IActionResult> Editar(int id, DatosVehiculo datos, CancellationToken ct) =>
        Guardar(id, datos, ct);

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct)
    {
        var habilitados = db.Vehiculo.Where(x => x.IdVehiculo == id && x.Habilitado);
        var ahora = DateTime.UtcNow;
        var eliminados = await habilitados
            .Where(x => !db.ProgramacionTransporte.Any(v => v.Habilitado && v.IdVehiculo == x.IdVehiculo
                && (v.Estado == EstadoTransporte.Programada || v.Estado == EstadoTransporte.EnRuta)))
            .ExecuteUpdateAsync(cambio => cambio
                .SetProperty(x => x.Habilitado, false)
                .SetProperty(x => x.FechaModificacion, ahora), ct);

        if (eliminados == 0 && await habilitados.AnyAsync(ct))
            return Conflict(new { mensaje = "Hay un viaje programado o en ruta que usa este registro." });

        return NoContent();
    }

    private async Task<IActionResult> Guardar(int? id, DatosVehiculo datos, CancellationToken ct)
    {
        var registro = id is null
            ? new Vehiculo()
            : await db.Vehiculo.SingleOrDefaultAsync(x => x.IdVehiculo == id && x.Habilitado, ct);

        if (registro is null)
            return NotFound();

        registro.Placa = datos.Placa;
        registro.Marca = datos.Marca;
        registro.Modelo = datos.Modelo;
        registro.TipoVehiculo = datos.TipoVehiculo;
        registro.AnioFabricacion = datos.AnioFabricacion;
        registro.CapacidadKg = datos.CapacidadKg;
        registro.EsRefrigerado = datos.EsRefrigerado;
        registro.FechaVencimientoSoat = datos.FechaVencimientoSoat;
        registro.FechaVencimientoRevisionTecnica = datos.FechaVencimientoRevisionTecnica;
        registro.Observaciones = datos.Observaciones;
        registro.Estado = datos.Estado;
        if (id is null)
            db.Vehiculo.Add(registro);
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

public sealed record DatosVehiculo(
    [Required, MaxLength(10)] string Placa, [Required, MaxLength(50)] string Marca,
    [Required, MaxLength(50)] string Modelo, [Required, MaxLength(30)] string TipoVehiculo,
    int? AnioFabricacion, [Range(typeof(decimal), "0.01", "999999999.99")] decimal CapacidadKg,
    bool EsRefrigerado, DateTime? FechaVencimientoSoat, DateTime? FechaVencimientoRevisionTecnica,
    [MaxLength(300)] string? Observaciones,
    [Required, RegularExpression("Disponible|Mantenimiento|Inactivo")] string Estado);

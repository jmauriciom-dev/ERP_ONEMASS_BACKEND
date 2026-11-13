using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Models.Entidades.Logistica.CadenaFrio;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Controllers.Transporte;

[ApiController]
[Route("api/cadena-frio")]
public sealed class TemperaturasController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet("camaras/{id:int}/lecturas")]
    public async Task<IActionResult> Lecturas(int id, CancellationToken ct) =>
        Ok(await db.RegistroTemperatura.AsNoTracking()
            .Where(x => x.IdCamaraFrio == id && x.Habilitado)
            .OrderByDescending(x => x.FechaLecturaUtc).ToListAsync(ct));

    [HttpPost("camaras/{id:int}/lecturas")]
    public async Task<IActionResult> Registrar(int id, NuevaLectura datos, CancellationToken ct)
    {
        var camara = await db.CamaraFrio.AsNoTracking().SingleOrDefaultAsync(x => x.IdCamaraFrio == id && x.Habilitado, ct);
        if (camara is null)
            return NotFound();
        if (camara.Estado != "Operativa")
            return Conflict(new { mensaje = "La cámara debe estar operativa." });

        var temperatura = decimal.Round(datos.TemperaturaRegistrada!.Value, 2);
        var lectura = new RegistroTemperatura
        {
            IdCamaraFrio = id,
            TemperaturaRegistrada = temperatura,
            Observaciones = datos.Observaciones
        };
        db.RegistroTemperatura.Add(lectura);
        var porDebajo = temperatura < camara.TemperaturaMinima;
        var fueraDeRango = porDebajo || temperatura > camara.TemperaturaMaxima;
        if (fueraDeRango)
        {
            db.AlertaTemperatura.Add(new AlertaTemperatura
            {
                RegistroTemperatura = lectura,
                TipoAlerta = porDebajo ? "Temperatura baja" : "Temperatura alta",
                Descripcion = $"Lectura de {temperatura} °C. Rango de la cámara: {camara.TemperaturaMinima} a {camara.TemperaturaMaxima} °C."
            });
        }

        await db.SaveChangesAsync(ct);
        return StatusCode(201, new { lectura.IdRegistroTemperatura, AlertaGenerada = fueraDeRango });
    }

    [HttpGet("camaras/{id:int}/alertas")]
    public async Task<IActionResult> Alertas(int id, CancellationToken ct) =>
        Ok(await db.AlertaTemperatura.AsNoTracking()
            .Where(x => x.RegistroTemperatura.IdCamaraFrio == id && x.Habilitado)
            .OrderByDescending(x => x.FechaAlertaUtc).ToListAsync(ct));

    [HttpPost("alertas/{id:int}/atender")]
    public async Task<IActionResult> Atender(int id, AtenderAlerta datos, CancellationToken ct)
    {
        var alerta = await db.AlertaTemperatura.SingleOrDefaultAsync(x => x.IdAlertaTemperatura == id && x.Habilitado, ct);
        if (alerta is null)
            return NotFound();
        if (alerta.Estado == "Atendida")
            return NoContent();
        if (alerta.Estado != "Pendiente")
            return Conflict(new { mensaje = "La alerta debe estar pendiente." });

        alerta.Estado = "Atendida";
        alerta.AccionCorrectiva = datos.AccionCorrectiva;
        alerta.FechaAtencionUtc = DateTime.UtcNow;
        alerta.FechaModificacion = alerta.FechaAtencionUtc;
        try
        {
            await db.SaveChangesAsync(ct);
            return NoContent();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict(new { mensaje = "La alerta cambió. Actualiza la lista." });
        }
    }
}

public sealed record NuevaLectura(
    [Required, Range(typeof(decimal), "-999.99", "999.99")] decimal? TemperaturaRegistrada,
    [MaxLength(300)] string? Observaciones);

public sealed record AtenderAlerta([Required, MaxLength(500)] string AccionCorrectiva);

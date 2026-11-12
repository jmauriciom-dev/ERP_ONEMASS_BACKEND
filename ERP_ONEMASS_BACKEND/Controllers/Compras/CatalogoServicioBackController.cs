using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Models.Entidades.Compras;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Controllers.Compras;

public record ServicioGuardarDto(
    [Required, StringLength(30)] string Codigo,
    [Required, StringLength(200)] string Nombre);

[ApiController]
[Route("api/catalogo-servicios")]
public class CatalogoServicioBackController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar() => Ok(await db.CatalogoServicio.AsNoTracking()
        .Where(s => s.Activo && s.Habilitado).OrderBy(s => s.Nombre)
        .Select(s => new { s.Id, s.Codigo, s.Nombre }).ToListAsync());

    [HttpPost]
    public async Task<IActionResult> Crear([FromBody] ServicioGuardarDto dto)
    {
        var codigo = dto.Codigo.Trim().ToUpperInvariant();
        var nombre = dto.Nombre.Trim();
        if (codigo.Length == 0 || nombre.Length == 0) return BadRequest(new { mensaje = "Código y nombre son obligatorios." });
        if (await db.CatalogoServicio.AnyAsync(s => s.Codigo == codigo))
            return BadRequest(new { mensaje = "El código del servicio ya existe." });
        var servicio = new CatalogoServicio { Codigo = codigo, Nombre = nombre, Activo = true, Habilitado = true, FechaCreacion = DateTime.UtcNow };
        db.CatalogoServicio.Add(servicio);
        await db.SaveChangesAsync();
        return Ok(new { servicio.Id, servicio.Codigo, servicio.Nombre });
    }
}

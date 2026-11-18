using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Models.Entidades.Compras;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Controllers.Compras;

public record ServicioGuardarDto(
    [Required, StringLength(30)] string Codigo,
    [Required, StringLength(200)] string Nombre);

public record ServicioEditarDto(
    [Required, StringLength(30)] string Codigo,
    [Required, StringLength(200)] string Nombre,
    bool Activo);

[ApiController]
[Route("api/catalogo-servicios")]
public class CatalogoServicioBackController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar([FromQuery] bool incluirInactivos = false) => Ok(await db.CatalogoServicio.AsNoTracking()
        .Where(s => s.Habilitado && (incluirInactivos || s.Activo)).OrderBy(s => s.Nombre)
        .Select(s => new { s.Id, s.Codigo, s.Nombre, s.Activo }).ToListAsync());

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
        return Ok(new { servicio.Id, servicio.Codigo, servicio.Nombre, servicio.Activo });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Editar(int id, [FromBody] ServicioEditarDto dto)
    {
        var codigo = dto.Codigo?.Trim().ToUpperInvariant() ?? string.Empty;
        var nombre = dto.Nombre?.Trim() ?? string.Empty;
        if (codigo.Length == 0 || nombre.Length == 0)
            return BadRequest(new { mensaje = "Código y nombre son obligatorios." });

        var servicio = await db.CatalogoServicio.FirstOrDefaultAsync(s => s.Id == id && s.Habilitado);
        if (servicio is null) return NotFound(new { mensaje = "No se encontró el servicio." });
        if (await db.CatalogoServicio.AnyAsync(s => s.Codigo == codigo && s.Id != id))
            return Conflict(new { mensaje = "El código del servicio ya existe." });

        servicio.Codigo = codigo;
        servicio.Nombre = nombre;
        servicio.Activo = dto.Activo;
        servicio.FechaModificacion = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return Ok(new { servicio.Id, servicio.Codigo, servicio.Nombre, servicio.Activo });
    }
}

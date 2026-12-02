using System.Reflection;
using ERP_ONEMASS_BACKEND.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros; 

namespace ERP_ONEMASS_BACKEND.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/[controller]")]
public class SaludController : ControllerBase
{
    private readonly ApplicationDbContext _db; 

    public SaludController(ApplicationDbContext db) 
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> Get()
    {
        var conectado = await _db.Database.CanConnectAsync();
        return Ok(new { estado = "ok", baseDeDatos = conectado, version = ObtenerVersionSegura() });
    }

    private static string ObtenerVersionSegura()
    {
        var raw = typeof(SaludController).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? typeof(SaludController).Assembly.GetName().Version?.ToString()
            ?? "desconocida";

        var plusIdx = raw.IndexOf('+');
        if (plusIdx < 0)
        {
            return raw;
        }

        var baseVer = raw[..plusIdx];
        var rev = raw[(plusIdx + 1)..];
        return rev.Length > 8 ? $"{baseVer}+{rev[..8]}" : raw;
    }
}

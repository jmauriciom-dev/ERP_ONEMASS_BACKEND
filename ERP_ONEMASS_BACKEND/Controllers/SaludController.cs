using ERP_ONEMASS_BACKEND.Data;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SaludController : ControllerBase
{
    private readonly AppDbContext _db;

    public SaludController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> Get()
    {
        var conectado = await _db.Database.CanConnectAsync();
        return Ok(new { estado = "ok", baseDeDatos = conectado });
    }
}
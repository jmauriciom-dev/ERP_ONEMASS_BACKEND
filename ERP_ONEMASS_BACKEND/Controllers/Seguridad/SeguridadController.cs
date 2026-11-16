using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Models.DTOs.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Controllers.Seguridad;

[ApiController]
[Route("api/seguridad")]
public class SeguridadController(SeguridadService seguridad, ApplicationDbContext db, IConfiguration configuracion) : ControllerBase
{
    [AllowAnonymous]
    [EnableRateLimiting("AccesoSeguridad")]
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        var sesion = await seguridad.LoginAsync(dto);
        return sesion is null ? Unauthorized(new { mensaje = "Correo o contraseña incorrectos." }) : Ok(sesion);
    }

    [AllowAnonymous]
    [EnableRateLimiting("AccesoSeguridad")]
    [HttpPost("bootstrap")]
    public async Task<IActionResult> Bootstrap([FromBody] CrearUsuarioDto dto, [FromHeader(Name = "X-Bootstrap-Key")] string? clave)
    {
        var esperada = configuracion["ERP_BOOTSTRAP_KEY"];
        if (string.IsNullOrEmpty(esperada) || esperada.Length < 32 || clave is null ||
            !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(esperada), Encoding.UTF8.GetBytes(clave)))
            return NotFound();
        try
        {
            var usuario = await seguridad.CrearAdministradorInicialAsync(dto);
            return usuario is null ? Conflict(new { mensaje = "El administrador inicial ya existe." }) : Ok(usuario);
        }
        catch (InvalidOperationException ex) { return BadRequest(new { mensaje = ex.Message }); }
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> Me()
    {
        var id = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var perfil = await seguridad.PerfilAsync(id);
        return perfil is null ? Unauthorized() : Ok(perfil);
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        var token = Request.Headers.Authorization.ToString()[7..].Trim();
        await seguridad.CerrarSesionAsync(token);
        return NoContent();
    }

    [Authorize(Roles = RolesErp.Administrador + "," + RolesErp.AccesoGeneralPruebas)]
    [HttpGet("roles")]
    public async Task<IActionResult> Roles() => Ok(await db.Rol.AsNoTracking().Where(x => x.Activo)
        .OrderBy(x => x.RolId).Select(x => new RolDto(x.Codigo, x.Nombre)).ToArrayAsync());

    [Authorize(Roles = RolesErp.Administrador + "," + RolesErp.AccesoGeneralPruebas)]
    [HttpGet("usuarios")]
    public async Task<IActionResult> Usuarios() => Ok(await seguridad.ListarUsuariosAsync());

    [Authorize(Roles = RolesErp.Administrador + "," + RolesErp.AccesoGeneralPruebas)]
    [HttpPost("usuarios")]
    public async Task<IActionResult> CrearUsuario([FromBody] CrearUsuarioDto dto)
    {
        try
        {
            var actorId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            return Ok(await seguridad.CrearUsuarioAsync(dto, actorId));
        }
        catch (InvalidOperationException ex) { return BadRequest(new { mensaje = ex.Message }); }
    }

    [Authorize(Roles = RolesErp.Administrador + "," + RolesErp.AccesoGeneralPruebas)]
    [HttpPut("usuarios/{id:int}/roles")]
    public async Task<IActionResult> AsignarRoles(int id, [FromBody] AsignarRolesDto dto)
    {
        try
        {
            var actorId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var usuario = await seguridad.AsignarRolesAsync(id, dto.Roles, actorId);
            return usuario is null ? NotFound() : Ok(usuario);
        }
        catch (InvalidOperationException ex) { return BadRequest(new { mensaje = ex.Message }); }
    }
}

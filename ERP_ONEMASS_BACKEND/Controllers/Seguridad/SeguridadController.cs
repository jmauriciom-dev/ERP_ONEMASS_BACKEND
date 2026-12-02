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
public class SeguridadController(
    SeguridadService seguridad,
    ISucursalScopeService sucursalScope,
    ApplicationDbContext db,
    IConfiguration configuracion,
    ILogger<SeguridadController> logger) : ControllerBase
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

    [Authorize(Roles = RolesErp.Administrador + "," + RolesErp.AccesoGeneralPruebas)]
    [HttpPut("usuarios/{id:int}/estado")]
    public async Task<IActionResult> CambiarEstadoUsuario(int id, [FromBody] CambiarEstadoUsuarioDto dto)
    {
        try
        {
            var actorId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var usuario = await seguridad.CambiarEstadoUsuarioAsync(id, dto.Activar, actorId);
            return usuario is null ? NotFound() : Ok(usuario);
        }
        catch (InvalidOperationException ex) { return BadRequest(new { mensaje = ex.Message }); }
    }

    [Authorize(Roles = RolesErp.Administrador)]
    [HttpPost("usuarios/{usuarioId:int}/restablecer-password")]
    [ProducesResponseType(typeof(RestablecerPasswordResultadoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RestablecerPasswordAdmin(
        int usuarioId,
        [FromBody] RestablecerPasswordAdminDto dto,
        CancellationToken cancellationToken = default)
    {
        if (usuarioId <= 0)
        {
            return BadRequest(new { mensaje = "El identificador del usuario no es válido." });
        }

        if (!TryObtenerUsuarioAutenticadoId(out var actorId))
        {
            return Forbid();
        }

        var rolesActor = User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToArray();
        var ambiente = HttpContext?.RequestServices.GetService<IHostEnvironment>()?.EnvironmentName ?? "Production";
        var actorTecnico = User.FindFirstValue(ClaimTypes.Email) ?? $"Usuario:{actorId}";
        var direccionIp = HttpContext?.Connection?.RemoteIpAddress?.ToString();

        try
        {
            var resultado = await seguridad.RestablecerPasswordPorAdminAsync(
                usuarioId,
                dto,
                actorId,
                rolesActor,
                ambiente,
                actorTecnico,
                cancellationToken,
                direccionIp);
            return Ok(resultado);
        }
        catch (SeguridadTerritorialException ex)
        {
            return MapearErrorTerritorial(ex);
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "Error inesperado al restablecer la contraseña del usuario {UsuarioId} por Actor {ActorId}.",
                usuarioId,
                actorId);

            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new { mensaje = "No fue posible restablecer la contraseña del usuario." });
        }
    }

    [Authorize(Roles = RolesErp.Administrador)]
    [HttpPatch("usuarios/{usuarioId:int}/restablecer-contrasena")]
    [ProducesResponseType(typeof(RestablecerContrasenaAdminResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RestablecerContrasenaAdmin(
        int usuarioId,
        [FromBody] RestablecerContrasenaAdminRequestDto dto,
        CancellationToken cancellationToken = default)
    {
        if (usuarioId <= 0)
        {
            return BadRequest(new { mensaje = "El identificador del usuario no es válido." });
        }

        if (!TryObtenerUsuarioAutenticadoId(out var actorId))
        {
            return Forbid();
        }

        var rolesActor = User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToArray();
        var ambiente = HttpContext?.RequestServices.GetService<IHostEnvironment>()?.EnvironmentName ?? "Production";
        var actorTecnico = User.FindFirstValue(ClaimTypes.Email) ?? $"Usuario:{actorId}";
        var direccionIp = HttpContext?.Connection?.RemoteIpAddress?.ToString();

        try
        {
            var resultado = await seguridad.RestablecerContrasenaPorAdminAsync(
                usuarioId,
                dto,
                actorId,
                rolesActor,
                ambiente,
                actorTecnico,
                direccionIp,
                cancellationToken);
            return Ok(resultado);
        }
        catch (SeguridadTerritorialException ex)
        {
            return MapearErrorTerritorial(ex);
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "Error inesperado en restablecimiento administrativo de contraseña del usuario {UsuarioId} por Actor {ActorId}.",
                usuarioId,
                actorId);

            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new { mensaje = "No fue posible restablecer la contraseña del usuario." });
        }
    }

    [Authorize]
    [HttpPost("cambiar-contrasena-obligatorio")]
    [ProducesResponseType(typeof(CambiarContrasenaObligatorioResultadoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CambiarContrasenaObligatorio(
        [FromBody] CambiarContrasenaObligatorioDto dto,
        CancellationToken cancellationToken = default)
    {
        if (!TryObtenerUsuarioAutenticadoId(out var usuarioId))
        {
            return Unauthorized();
        }

        var authHeader = Request?.Headers.Authorization.ToString();
        var tokenActual = !string.IsNullOrWhiteSpace(authHeader) && authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
            ? authHeader[7..].Trim()
            : null;
        var ambiente = HttpContext?.RequestServices.GetService<IHostEnvironment>()?.EnvironmentName ?? "Production";
        var actorTecnico = User.FindFirstValue(ClaimTypes.Email) ?? $"Usuario:{usuarioId}";
        var direccionIp = HttpContext?.Connection?.RemoteIpAddress?.ToString();

        try
        {
            var resultado = await seguridad.CambiarContrasenaObligatorioAsync(
                usuarioId,
                dto,
                tokenActual,
                ambiente,
                actorTecnico,
                direccionIp,
                cancellationToken);
            return Ok(resultado);
        }
        catch (SeguridadTerritorialException ex)
        {
            return MapearErrorTerritorial(ex);
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "Error inesperado al completar el cambio obligatorio de contraseña del usuario {UsuarioId}.",
                usuarioId);

            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new { mensaje = "No fue posible completar el cambio obligatorio de contraseña." });
        }
    }

    [Authorize]
    [HttpGet("me/sucursales")]
    [ProducesResponseType(typeof(AlcanceSucursalUsuarioDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> MisSucursales(CancellationToken cancellationToken = default)
    {
        if (!TryObtenerUsuarioAutenticadoId(out _))
        {
            return Forbid();
        }

        try
        {
            var alcance = await sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
            var puedeCambiar = alcance.AlcanceGlobalConsulta || alcance.SucursalesConsultaIds.Count > 1;

            var respuesta = new AlcanceSucursalUsuarioDto
            {
                UsuarioId = alcance.UsuarioId,
                AlcanceGlobalConsulta = alcance.AlcanceGlobalConsulta,
                AlcanceGlobalOperacion = alcance.AlcanceGlobalOperacion,
                PuedeCambiarSucursal = puedeCambiar,
                SucursalPrincipalId = alcance.SucursalPrincipalId,
                Sucursales = alcance.Sucursales.Select(s => new SucursalAutorizadaDto
                {
                    SucursalId = s.SucursalId,
                    Codigo = s.Codigo,
                    Nombre = s.Nombre,
                    TipoSucursal = s.TipoSucursal,
                    EsPrincipal = s.EsPrincipal,
                    PuedeConsultar = s.PuedeConsultar,
                    PuedeOperar = s.PuedeOperar
                }).ToList()
            };

            return Ok(respuesta);
        }
        catch (AlcanceSucursalException ex)
        {
            return ex.Tipo switch
            {
                TipoErrorAlcanceSucursal.NoAutenticado => Unauthorized(new { mensaje = ex.Message }),
                TipoErrorAlcanceSucursal.AccesoDenegado => StatusCode(StatusCodes.Status403Forbidden, new { mensaje = ex.Message }),
                _ => BadRequest(new { mensaje = ex.Message })
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error inesperado al resolver el alcance territorial del usuario actual.");
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new { mensaje = "No fue posible consultar el alcance territorial del usuario." });
        }
    }

    [Authorize(Roles = RolesErp.Administrador + "," + RolesErp.AccesoGeneralPruebas)]
    [HttpGet("usuarios/{usuarioId:int}/sucursales")]
    [ProducesResponseType(typeof(UsuarioSucursalesAdminDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerSucursalesUsuario(
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (usuarioId <= 0)
        {
            return BadRequest(new { mensaje = "El identificador del usuario no es válido." });
        }

        try
        {
            var resultado = await seguridad.ObtenerSucursalesUsuarioAsync(usuarioId, cancellationToken);
            return Ok(resultado);
        }
        catch (SeguridadTerritorialException ex)
        {
            return MapearErrorTerritorial(ex);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error inesperado al consultar las asignaciones territoriales del usuario {UsuarioId}.", usuarioId);
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new { mensaje = "No fue posible consultar las asignaciones territoriales del usuario." });
        }
    }

    [Authorize(Roles = RolesErp.Administrador + "," + RolesErp.AccesoGeneralPruebas)]
    [HttpPut("usuarios/{usuarioId:int}/sucursales")]
    [ProducesResponseType(typeof(UsuarioSucursalesAdminDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ActualizarSucursalesUsuario(
        int usuarioId,
        [FromBody] ActualizarUsuarioSucursalesDto dto,
        CancellationToken cancellationToken = default)
    {
        if (usuarioId <= 0)
        {
            return BadRequest(new { mensaje = "El identificador del usuario no es válido." });
        }

        if (!TryObtenerUsuarioAutenticadoId(out var actorId))
        {
            return Forbid();
        }

        try
        {
            var resultado = await seguridad.ActualizarSucursalesUsuarioAsync(
                usuarioId,
                dto,
                actorId,
                cancellationToken);

            return Ok(resultado);
        }
        catch (SeguridadTerritorialException ex)
        {
            return MapearErrorTerritorial(ex);
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "Error inesperado al actualizar las asignaciones territoriales del usuario {UsuarioId} por Actor {ActorId}.",
                usuarioId,
                actorId);

            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new { mensaje = "No fue posible actualizar las asignaciones territoriales del usuario." });
        }
    }

    private bool TryObtenerUsuarioAutenticadoId(out int usuarioId)
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(claim, out usuarioId) && usuarioId > 0;
    }

    private IActionResult MapearErrorTerritorial(SeguridadTerritorialException ex)
    {
        var cuerpo = new { mensaje = ex.Message };
        return ex.Tipo switch
        {
            TipoErrorSeguridadTerritorial.Prohibido => StatusCode(StatusCodes.Status403Forbidden, cuerpo),
            TipoErrorSeguridadTerritorial.NoEncontrado => NotFound(cuerpo),
            TipoErrorSeguridadTerritorial.Conflicto => Conflict(cuerpo),
            TipoErrorSeguridadTerritorial.NoProcesable => UnprocessableEntity(cuerpo),
            _ => BadRequest(cuerpo)
        };
    }
}

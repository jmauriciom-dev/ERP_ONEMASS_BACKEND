using System.Security.Claims;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Contabilidad;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers.Contabilidad;

[ApiController]
[Route("api/contabilidad/libros-electronicos")]
public sealed class LibrosElectronicosPleSireController : ControllerBase
{
    private const string RolesLectura =
        "CONTADOR,CONTADOR_GENERAL," +
        RolesErp.Auditor + "," + RolesErp.Gerencia + "," + RolesErp.AccesoGeneralPruebas;

    private const string RolesOperacion =
        "CONTADOR,CONTADOR_GENERAL," + RolesErp.AccesoGeneralPruebas;

    private const string RolesContadorGeneral =
        RolesErp.ContadorGeneral + "," + RolesErp.AccesoGeneralPruebas;

    private readonly LibrosElectronicosPleSireService _service;
    private readonly ILogger<LibrosElectronicosPleSireController> _logger;

    public LibrosElectronicosPleSireController(LibrosElectronicosPleSireService service, ILogger<LibrosElectronicosPleSireController> logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpGet("configuraciones")]
    [Authorize(Roles = RolesLectura)]
    public Task<IActionResult> ListarConfiguraciones([FromQuery] bool soloActivas = false, CancellationToken cancellationToken = default) =>
        EjecutarAsync(async () => Ok(await _service.ListarConfiguracionesAsync(soloActivas, cancellationToken)), "listar configuraciones PLE/SIRE");

    [HttpGet("configuraciones/{id:int}")]
    [Authorize(Roles = RolesLectura)]
    public Task<IActionResult> ObtenerConfiguracionPorId(int id, CancellationToken cancellationToken) =>
        EjecutarAsync(async () =>
        {
            var r = await _service.ObtenerConfiguracionPorIdAsync(id, cancellationToken);
            return r is null ? NotFound(new { mensaje = "Configuración de libro electrónico no encontrada." }) : Ok(r);
        }, "obtener configuración PLE/SIRE");

    [HttpPost("configuraciones")]
    [Authorize(Roles = RolesContadorGeneral)]
    public Task<IActionResult> CrearConfiguracion([FromBody] GuardarConfiguracionLibroElectronicoDto dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () =>
        {
            var c = await _service.CrearConfiguracionAsync(dto, usuarioId, cancellationToken);
            return CreatedAtAction(nameof(ObtenerConfiguracionPorId), new { id = c.ConfiguracionLibroElectronicoId }, c);
        }, "crear configuración PLE/SIRE");
    }

    [HttpPut("configuraciones/{id:int}")]
    [Authorize(Roles = RolesContadorGeneral)]
    public Task<IActionResult> ActualizarConfiguracion(int id, [FromBody] ActualizarConfiguracionLibroElectronicoDto dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () => Ok(await _service.ActualizarConfiguracionAsync(id, dto, usuarioId, cancellationToken)), "actualizar configuración PLE/SIRE");
    }

    [HttpGet("prevalidacion")]
    [Authorize(Roles = RolesLectura)]
    public Task<IActionResult> Prevalidar([FromQuery] string codigoLibro, [FromQuery] int anio, [FromQuery] int mes, [FromQuery] int? sucursalId = null, CancellationToken cancellationToken = default) =>
        EjecutarAsync(async () => Ok(await _service.PrevalidarAsync(codigoLibro, anio, mes, cancellationToken, sucursalId)), "prevalidar libro electrónico");

    [HttpGet("conciliacion")]
    [Authorize(Roles = RolesLectura)]
    public Task<IActionResult> Conciliar([FromQuery] int anio, [FromQuery] int mes, [FromQuery] int? sucursalId = null, CancellationToken cancellationToken = default) =>
        EjecutarAsync(async () => Ok(await _service.ConciliarPeriodoAsync(anio, mes, cancellationToken, sucursalId)), "conciliar período tributario-contable");

    [HttpPost("generaciones")]
    [Authorize(Roles = RolesOperacion)]
    public Task<IActionResult> Generar([FromBody] GenerarLibroElectronicoDto dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () =>
        {
            var g = await _service.GenerarAsync(dto, usuarioId, cancellationToken);
            return CreatedAtAction(nameof(ObtenerDetalle), new { id = g.GeneracionLibroElectronicoId }, g);
        }, "generar libro electrónico PLE/SIRE");
    }

    [HttpPost("regenerar")]
    [Authorize(Roles = RolesOperacion)]
    public Task<IActionResult> Regenerar([FromBody] GenerarLibroElectronicoDto dto, CancellationToken cancellationToken) =>
        Generar(dto, cancellationToken);

    [HttpPatch("generaciones/{id:long}/estado")]
    [Authorize(Roles = RolesContadorGeneral)]
    public Task<IActionResult> CambiarEstado(long id, [FromBody] CambiarEstadoLibroElectronicoDto dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () => Ok(await _service.CambiarEstadoAsync(id, dto, usuarioId, cancellationToken)), "cambiar estado de generación PLE/SIRE");
    }

    [HttpGet("generaciones")]
    [Authorize(Roles = RolesLectura)]
    public Task<IActionResult> Historial([FromQuery] string? codigoLibro, [FromQuery] int? anio, [FromQuery] int? mes, CancellationToken cancellationToken) =>
        EjecutarAsync(async () => Ok(await _service.ListarHistorialAsync(codigoLibro, anio, mes, cancellationToken)), "listar historial de generaciones PLE/SIRE");

    [HttpGet("generaciones/{id:long}")]
    [Authorize(Roles = RolesLectura)]
    public Task<IActionResult> ObtenerDetalle(long id, CancellationToken cancellationToken) =>
        EjecutarAsync(async () =>
        {
            var r = await _service.ObtenerGeneracionPorIdAsync(id, cancellationToken);
            return r is null ? NotFound(new { mensaje = "Generación PLE/SIRE no encontrada." }) : Ok(r);
        }, "obtener detalle de generación PLE/SIRE");

    [HttpGet("generaciones/{id:long}/observaciones")]
    [Authorize(Roles = RolesLectura)]
    public Task<IActionResult> Observaciones(long id, CancellationToken cancellationToken) =>
        EjecutarAsync(async () => Ok(await _service.ObtenerErroresYObservacionesAsync(id, cancellationToken)), "obtener errores y observaciones de libro electrónico");

    [HttpGet("generaciones/{id:long}/descargar")]
    [Authorize(Roles = RolesLectura)]
    public Task<IActionResult> Descargar(long id, CancellationToken cancellationToken) =>
        EjecutarAsync(async () =>
        {
            var (bytes, nombre, hash) = await _service.DescargarArchivoAsync(id, cancellationToken);
            Response.Headers["X-Content-SHA256"] = hash;
            return File(bytes, "text/plain; charset=utf-8", nombre);
        }, "descargar archivo TXT PLE/SIRE");

    private bool TryUsuarioId(out int usuarioId) =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out usuarioId) && usuarioId > 0;

    private async Task<IActionResult> EjecutarAsync(Func<Task<IActionResult>> accion, string descripcion)
    {
        try { return await accion(); }
        catch (AlcanceSucursalException ex)
        {
            return ex.Tipo switch
            {
                TipoErrorAlcanceSucursal.NoAutenticado => Unauthorized(new { mensaje = ex.Message }),
                TipoErrorAlcanceSucursal.AccesoDenegado => StatusCode(StatusCodes.Status403Forbidden, new { mensaje = ex.Message }),
                TipoErrorAlcanceSucursal.NoEncontrado => NotFound(new { mensaje = ex.Message }),
                _ => BadRequest(new { mensaje = ex.Message })
            };
        }
        catch (AsientoContableException ex)
        {
            var cuerpo = new { mensaje = ex.Message };
            return ex.Tipo switch
            {
                TipoErrorAsientoContable.NoEncontrado => NotFound(cuerpo),
                TipoErrorAsientoContable.Conflicto => Conflict(cuerpo),
                TipoErrorAsientoContable.NoAutorizado => StatusCode(StatusCodes.Status403Forbidden, cuerpo),
                TipoErrorAsientoContable.NoProcesable => UnprocessableEntity(cuerpo),
                _ => BadRequest(cuerpo)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al {Operacion}.", descripcion);
            return StatusCode(StatusCodes.Status500InternalServerError, new { mensaje = $"No fue posible {descripcion}." });
        }
    }
}

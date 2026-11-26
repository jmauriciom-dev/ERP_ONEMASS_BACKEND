using System.Security.Claims;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers.Contabilidad;

[ApiController]
[Route("api/contabilidad")]
public sealed class LibrosContablesController : ControllerBase
{
    private const string RolesLecturaLibros =
        "CONTADOR,CONTADOR_GENERAL,ANALISTA_CXP,ANALISTA_CXC,EJECUTOR_TESORERIA," +
        "ANALISTA_INGRESOS,ANALISTA_EGRESOS,CAJERO_TESORERIA,RESPONSABLE_FONDO_FIJO,APROBADOR_EGRESOS," +
        RolesErp.Auditor + "," +
        RolesErp.Gerencia + "," +
        RolesErp.AccesoGeneralPruebas;

    private readonly DALibrosContables _da;
    private readonly ILogger<LibrosContablesController> _logger;

    public LibrosContablesController(
        DALibrosContables da,
        ILogger<LibrosContablesController> logger)
    {
        _da = da;
        _logger = logger;
    }

    [HttpGet("libro-diario")]
    [Authorize(Roles = RolesLecturaLibros)]
    [ProducesResponseType(typeof(LibroDiarioPaginadoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> LibroDiario(
        [FromQuery] LibroDiarioFiltroDto filtro,
        CancellationToken cancellationToken) =>
        await EjecutarAsync(() => _da.ConsultarLibroDiarioAsync(filtro, cancellationToken), "consultar Libro Diario");

    [HttpGet("libro-diario/exportar")]
    [Authorize(Roles = RolesLecturaLibros)]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> ExportarLibroDiario(
        [FromQuery] LibroDiarioFiltroDto filtro,
        CancellationToken cancellationToken)
    {
        try
        {
            var usuario = User.FindFirstValue(ClaimTypes.Name) ?? User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "usuario";
            var bytes = await _da.ExportarLibroDiarioCsvAsync(filtro, usuario, cancellationToken);
            return File(bytes, "text/csv; charset=utf-8", $"libro-diario-{DateTime.UtcNow:yyyyMMddHHmmss}.csv");
        }
        catch (AlcanceSucursalException ex) { return MapearAlcance(ex); }
        catch (AsientoContableException ex) { return MapearContable(ex); }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al exportar Libro Diario.");
            return StatusCode(StatusCodes.Status500InternalServerError, new { mensaje = "No fue posible exportar el Libro Diario." });
        }
    }

    [HttpGet("libro-mayor")]
    [Authorize(Roles = RolesLecturaLibros)]
    [ProducesResponseType(typeof(LibroMayorRespuestaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> LibroMayor(
        [FromQuery] LibroMayorFiltroDto filtro,
        CancellationToken cancellationToken) =>
        await EjecutarAsync(() => _da.ConsultarLibroMayorAsync(filtro, cancellationToken), "consultar Libro Mayor");

    [HttpGet("balance-comprobacion")]
    [Authorize(Roles = RolesLecturaLibros)]
    [ProducesResponseType(typeof(BalanceComprobacionRespuestaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> BalanceComprobacion(
        [FromQuery] BalanceComprobacionFiltroDto filtro,
        CancellationToken cancellationToken) =>
        await EjecutarAsync(() => _da.ConsultarBalanceComprobacionAsync(filtro, cancellationToken), "consultar Balance de Comprobación");

    [HttpGet("balance-comprobacion/exportar")]
    [Authorize(Roles = RolesLecturaLibros)]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> ExportarBalanceComprobacion(
        [FromQuery] BalanceComprobacionFiltroDto filtro,
        CancellationToken cancellationToken)
    {
        try
        {
            var usuario = User.FindFirstValue(ClaimTypes.Name) ?? User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "usuario";
            var bytes = await _da.ExportarBalanceComprobacionCsvAsync(filtro, usuario, cancellationToken);
            return File(bytes, "text/csv; charset=utf-8", $"balance-comprobacion-{DateTime.UtcNow:yyyyMMddHHmmss}.csv");
        }
        catch (AlcanceSucursalException ex) { return MapearAlcance(ex); }
        catch (AsientoContableException ex) { return MapearContable(ex); }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al exportar Balance de Comprobación.");
            return StatusCode(StatusCodes.Status500InternalServerError, new { mensaje = "No fue posible exportar el Balance de Comprobación." });
        }
    }

    private async Task<IActionResult> EjecutarAsync<T>(Func<Task<T>> accion, string descripcion)
    {
        try
        {
            return Ok(await accion());
        }
        catch (AlcanceSucursalException ex) { return MapearAlcance(ex); }
        catch (AsientoContableException ex) { return MapearContable(ex); }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al {Operacion}.", descripcion);
            return StatusCode(StatusCodes.Status500InternalServerError, new { mensaje = $"No fue posible {descripcion}." });
        }
    }

    private IActionResult MapearAlcance(AlcanceSucursalException ex) => ex.Tipo switch
    {
        TipoErrorAlcanceSucursal.NoAutenticado => Unauthorized(new { mensaje = ex.Message }),
        TipoErrorAlcanceSucursal.AccesoDenegado => StatusCode(StatusCodes.Status403Forbidden, new { mensaje = ex.Message }),
        TipoErrorAlcanceSucursal.NoEncontrado => NotFound(new { mensaje = ex.Message }),
        _ => BadRequest(new { mensaje = ex.Message })
    };

    private IActionResult MapearContable(AsientoContableException ex) => ex.Tipo switch
    {
        TipoErrorAsientoContable.NoEncontrado => NotFound(new { mensaje = ex.Message }),
        TipoErrorAsientoContable.Conflicto => Conflict(new { mensaje = ex.Message }),
        TipoErrorAsientoContable.NoAutorizado => StatusCode(StatusCodes.Status403Forbidden, new { mensaje = ex.Message }),
        TipoErrorAsientoContable.NoProcesable => UnprocessableEntity(new { mensaje = ex.Message }),
        _ => BadRequest(new { mensaje = ex.Message })
    };
}

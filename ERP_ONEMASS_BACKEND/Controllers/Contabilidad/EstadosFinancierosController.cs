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
[Route("api/contabilidad")]
public sealed class EstadosFinancierosController : ControllerBase
{
    private const string RolesEstadosFinancieros =
        "CONTADOR,CONTADOR_GENERAL," +
        RolesErp.Auditor + "," +
        RolesErp.Gerencia + "," +
        RolesErp.AccesoGeneralPruebas;

    private readonly EstadosFinancierosService _service;
    private readonly ILogger<EstadosFinancierosController> _logger;

    public EstadosFinancierosController(
        EstadosFinancierosService service,
        ILogger<EstadosFinancierosController> logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpGet("estado-situacion-financiera")]
    [Authorize(Roles = RolesEstadosFinancieros)]
    [ProducesResponseType(typeof(EstadoSituacionFinancieraDto), StatusCodes.Status200OK)]
    public Task<IActionResult> EstadoSituacionFinanciera(
        [FromQuery] EstadoSituacionFinancieraFiltroDto filtro,
        CancellationToken cancellationToken) =>
        EjecutarAsync(() => _service.ConsultarEstadoSituacionFinancieraAsync(filtro, cancellationToken), "consultar Estado de Situación Financiera");

    [HttpGet("estado-situacion-financiera/exportar")]
    [Authorize(Roles = RolesEstadosFinancieros)]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    public Task<IActionResult> ExportarEstadoSituacionFinanciera(
        [FromQuery] EstadoSituacionFinancieraFiltroDto filtro,
        CancellationToken cancellationToken) =>
        ExportarAsync(
            u => _service.ExportarEstadoSituacionFinancieraCsvAsync(filtro, u, cancellationToken),
            $"estado-situacion-financiera-{DateTime.UtcNow:yyyyMMddHHmmss}.csv",
            "exportar Estado de Situación Financiera");

    [HttpGet("estado-resultados")]
    [Authorize(Roles = RolesEstadosFinancieros)]
    [ProducesResponseType(typeof(EstadoResultadosDto), StatusCodes.Status200OK)]
    public Task<IActionResult> EstadoResultados(
        [FromQuery] EstadoResultadosFiltroDto filtro,
        CancellationToken cancellationToken) =>
        EjecutarAsync(() => _service.ConsultarEstadoResultadosAsync(filtro, cancellationToken), "consultar Estado de Resultados");

    [HttpGet("estado-resultados/exportar")]
    [Authorize(Roles = RolesEstadosFinancieros)]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    public Task<IActionResult> ExportarEstadoResultados(
        [FromQuery] EstadoResultadosFiltroDto filtro,
        CancellationToken cancellationToken) =>
        ExportarAsync(
            u => _service.ExportarEstadoResultadosCsvAsync(filtro, u, cancellationToken),
            $"estado-resultados-{DateTime.UtcNow:yyyyMMddHHmmss}.csv",
            "exportar Estado de Resultados");

    [HttpGet("flujo-efectivo")]
    [Authorize(Roles = RolesEstadosFinancieros)]
    [ProducesResponseType(typeof(FlujoEfectivoDto), StatusCodes.Status200OK)]
    public Task<IActionResult> FlujoEfectivo(
        [FromQuery] FlujoEfectivoFiltroDto filtro,
        CancellationToken cancellationToken) =>
        EjecutarAsync(() => _service.ConsultarFlujoEfectivoAsync(filtro, cancellationToken), "consultar Flujo de Efectivo");

    [HttpGet("flujo-efectivo/exportar")]
    [Authorize(Roles = RolesEstadosFinancieros)]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    public Task<IActionResult> ExportarFlujoEfectivo(
        [FromQuery] FlujoEfectivoFiltroDto filtro,
        CancellationToken cancellationToken) =>
        ExportarAsync(
            u => _service.ExportarFlujoEfectivoCsvAsync(filtro, u, cancellationToken),
            $"flujo-efectivo-{DateTime.UtcNow:yyyyMMddHHmmss}.csv",
            "exportar Flujo de Efectivo");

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

    private async Task<IActionResult> ExportarAsync(Func<string, Task<byte[]>> generar, string nombreArchivo, string descripcion)
    {
        try
        {
            var usuario = User.FindFirstValue(ClaimTypes.Name) ?? User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "usuario";
            var bytes = await generar(usuario);
            return File(bytes, "text/csv; charset=utf-8", nombreArchivo);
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

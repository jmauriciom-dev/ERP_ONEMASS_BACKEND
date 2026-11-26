using System.Security.Claims;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Contabilidad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers.Contabilidad;

[ApiController]
[Route("api/periodos-contables")]
public sealed class PeriodoContableController : ControllerBase
{
    private const string Lectura = "CONTADOR,CONTADOR_GENERAL," + RolesErp.Auditor + "," + RolesErp.Gerencia + "," + RolesErp.AccesoGeneralPruebas;
    private const string Escritura = "CONTADOR,CONTADOR_GENERAL," + RolesErp.AccesoGeneralPruebas;
    private const string RolesCierre = "CONTADOR_GENERAL," + RolesErp.AccesoGeneralPruebas;
    private const string RolesReapertura = "CONTADOR_GENERAL," + RolesErp.Gerencia + "," + RolesErp.AccesoGeneralPruebas;
    private readonly DAPeriodoContable _da;
    private readonly ILogger<PeriodoContableController> _logger;

    public PeriodoContableController(DAPeriodoContable da, ILogger<PeriodoContableController> logger)
    {
        _da = da;
        _logger = logger;
    }

    [HttpGet]
    [Authorize(Roles = Lectura)]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken) =>
        await EjecutarLecturaAsync(() => _da.ListarAsync(cancellationToken), "listar períodos contables");

    [HttpGet("{id:int}")]
    [Authorize(Roles = Lectura)]
    public async Task<IActionResult> ObtenerPorId(int id, CancellationToken cancellationToken)
    {
        if (id <= 0) return BadRequest(new { mensaje = "El identificador de período contable no es válido." });
        var result = await EjecutarLecturaAsync(() => _da.ObtenerPorIdAsync(id, cancellationToken), "consultar período contable");
        return result is OkObjectResult { Value: null } ? NotFound(new { mensaje = "El período contable no existe." }) : result;
    }

    [HttpPost]
    [Authorize(Roles = Escritura)]
    public async Task<IActionResult> Crear([FromBody] PeriodoContableCrearDto dto, CancellationToken cancellationToken)
    {
        if (!TryUsuarioId(out var usuarioId)) return Forbid();
        try
        {
            var creado = await _da.CrearAsync(dto, usuarioId, cancellationToken);
            return CreatedAtAction(nameof(ObtenerPorId), new { id = creado.PeriodoContableId }, creado);
        }
        catch (ContabilidadMantenimientoException ex) { return Mapear(ex); }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al crear período contable por Usuario {UsuarioId}.", usuarioId);
            return StatusCode(500, new { mensaje = "No fue posible registrar el período contable." });
        }
    }

    [HttpPatch("{id:int}/estado")]
    [Authorize(Roles = RolesCierre)]
    public async Task<IActionResult> CambiarEstado(int id, [FromBody] PeriodoContableEstadoDto dto, CancellationToken cancellationToken)
    {
        if (id <= 0) return BadRequest(new { mensaje = "El identificador de período contable no es válido." });
        if (!TryUsuarioId(out var usuarioId)) return Forbid();
        try { return Ok(await _da.CambiarEstadoAsync(id, dto, usuarioId, cancellationToken)); }
        catch (ContabilidadMantenimientoException ex) { return Mapear(ex); }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al cambiar estado de período {PeriodoContableId} por Usuario {UsuarioId}.", id, usuarioId);
            return StatusCode(500, new { mensaje = "No fue posible cambiar el estado del período contable." });
        }
    }

    [HttpGet("{id:int}/prevalidacion-cierre")]
    [Authorize(Roles = Lectura)]
    public async Task<IActionResult> PrevalidarCierre(
        int id,
        [FromServices] CierrePeriodoContableService cierreService,
        CancellationToken cancellationToken)
    {
        if (id <= 0) return BadRequest(new { mensaje = "El identificador de período contable no es válido." });
        try { return Ok(await cierreService.PrevalidarCierreAsync(id, cancellationToken)); }
        catch (ContabilidadMantenimientoException ex) { return Mapear(ex); }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al prevalidar el cierre del período {PeriodoContableId}.", id);
            return StatusCode(500, new { mensaje = "No fue posible prevalidar el cierre del período contable." });
        }
    }

    [HttpPost("{id:int}/cerrar")]
    [Authorize(Roles = RolesCierre)]
    public async Task<IActionResult> Cerrar(
        int id,
        [FromBody] CerrarPeriodoContableDto dto,
        [FromServices] CierrePeriodoContableService cierreService,
        CancellationToken cancellationToken)
    {
        if (id <= 0) return BadRequest(new { mensaje = "El identificador de período contable no es válido." });
        if (!ModelState.IsValid) return BadRequest(ModelState);
        if (!TryUsuarioId(out var usuarioId)) return Forbid();
        try { return Ok(await cierreService.CerrarPeriodoAsync(id, dto, usuarioId, cancellationToken)); }
        catch (ContabilidadMantenimientoException ex) { return Mapear(ex); }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al cerrar período {PeriodoContableId} por Usuario {UsuarioId}.", id, usuarioId);
            return StatusCode(500, new { mensaje = "No fue posible cerrar el período contable." });
        }
    }

    [HttpPost("{id:int}/reabrir")]
    [Authorize(Roles = RolesReapertura)]
    public async Task<IActionResult> Reabrir(
        int id,
        [FromBody] ReabrirPeriodoContableDto dto,
        [FromServices] CierrePeriodoContableService cierreService,
        CancellationToken cancellationToken)
    {
        if (id <= 0) return BadRequest(new { mensaje = "El identificador de período contable no es válido." });
        if (!ModelState.IsValid) return BadRequest(ModelState);
        if (!TryUsuarioId(out var usuarioId)) return Forbid();
        try { return Ok(await cierreService.ReabrirPeriodoAsync(id, dto, usuarioId, cancellationToken)); }
        catch (ContabilidadMantenimientoException ex) { return Mapear(ex); }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al reabrir período {PeriodoContableId} por Usuario {UsuarioId}.", id, usuarioId);
            return StatusCode(500, new { mensaje = "No fue posible reabrir el período contable." });
        }
    }

    [HttpPost("ejercicio/{anio:int}/asiento-cierre")]
    [Authorize(Roles = RolesCierre)]
    public async Task<IActionResult> GenerarAsientoCierreEjercicio(
        int anio,
        [FromServices] CierrePeriodoContableService cierreService,
        CancellationToken cancellationToken)
    {
        if (anio is < 2000 or > 2100) return BadRequest(new { mensaje = "El ejercicio debe estar comprendido entre 2000 y 2100." });
        if (!TryUsuarioId(out var usuarioId)) return Forbid();
        try
        {
            var res = await cierreService.GenerarAsientoCierreEjercicioAsync(anio, usuarioId, cancellationToken);
            return res.TipoResultado == "CREADO"
                ? StatusCode(StatusCodes.Status201Created, res)
                : Ok(res);
        }
        catch (ContabilidadMantenimientoException ex) { return Mapear(ex); }
        catch (AsientoContableException ex)
        {
            return ex.Tipo switch
            {
                TipoErrorAsientoContable.NoEncontrado => NotFound(new { mensaje = ex.Message }),
                TipoErrorAsientoContable.Conflicto => Conflict(new { mensaje = ex.Message }),
                TipoErrorAsientoContable.NoAutorizado => StatusCode(StatusCodes.Status403Forbidden, new { mensaje = ex.Message }),
                TipoErrorAsientoContable.NoProcesable => UnprocessableEntity(new { mensaje = ex.Message }),
                _ => BadRequest(new { mensaje = ex.Message })
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al generar asiento de cierre del ejercicio {Anio} por Usuario {UsuarioId}.", anio, usuarioId);
            return StatusCode(500, new { mensaje = "No fue posible generar el asiento de cierre del ejercicio." });
        }
    }

    private async Task<IActionResult> EjecutarLecturaAsync<T>(Func<Task<T>> consultar, string operacion)
    {
        try { return Ok(await consultar()); }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al {Operacion}.", operacion);
            return StatusCode(500, new { mensaje = "No fue posible consultar los períodos contables." });
        }
    }

    private bool TryUsuarioId(out int usuarioId) => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out usuarioId) && usuarioId > 0;

    private IActionResult Mapear(ContabilidadMantenimientoException ex) => ex.Tipo switch
    {
        TipoErrorContabilidadMantenimiento.DatosInvalidos => BadRequest(new { mensaje = ex.Message }),
        TipoErrorContabilidadMantenimiento.NoEncontrado => NotFound(new { mensaje = ex.Message }),
        TipoErrorContabilidadMantenimiento.Conflicto => Conflict(new { mensaje = ex.Message }),
        TipoErrorContabilidadMantenimiento.Incompatible or TipoErrorContabilidadMantenimiento.Inactivo => UnprocessableEntity(new { mensaje = ex.Message }),
        _ => StatusCode(500, new { mensaje = "No fue posible procesar el período contable." })
    };
}

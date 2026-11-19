using System.Security.Claims;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers.Contabilidad;

[ApiController]
[Route("api/periodos-contables")]
public sealed class PeriodoContableController : ControllerBase
{
    private const string Lectura = "ANALISTA_CXP,PROGRAMADOR_PAGOS,AUTORIZADOR_PAGOS,EJECUTOR_TESORERIA,CONTADOR," + RolesErp.Auditor + "," + RolesErp.Gerencia + "," + RolesErp.AccesoGeneralPruebas;
    private const string Escritura = "CONTADOR," + RolesErp.AccesoGeneralPruebas;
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
    [Authorize(Roles = Escritura)]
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

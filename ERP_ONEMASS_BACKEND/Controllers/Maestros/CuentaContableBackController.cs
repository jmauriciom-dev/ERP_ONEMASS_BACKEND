using System.Security.Claims;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Contabilidad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers.Maestros;

[ApiController]
[Route("api/cuentas-contables")]
public sealed class CuentaContableBackController : ControllerBase
{
    private const string Lectura = "ANALISTA_CXP,PROGRAMADOR_PAGOS,AUTORIZADOR_PAGOS,EJECUTOR_TESORERIA,CONTADOR,CONTADOR_GENERAL,GESTOR_MAESTROS," + RolesErp.Auditor + "," + RolesErp.Gerencia + "," + RolesErp.AccesoGeneralPruebas;
    private const string Escritura = "CONTADOR,CONTADOR_GENERAL,GESTOR_MAESTROS," + RolesErp.AccesoGeneralPruebas;
    private readonly DACuentaContable _da;
    private readonly ILogger<CuentaContableBackController> _logger;

    public CuentaContableBackController(DACuentaContable da, ILogger<CuentaContableBackController> logger)
    {
        _da = da;
        _logger = logger;
    }

    [HttpGet]
    [Authorize(Roles = Lectura)]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken) =>
        await EjecutarLecturaAsync(() => _da.ListarAsync(cancellationToken), "listar cuentas contables");

    [HttpGet("{id:int}")]
    [Authorize(Roles = Lectura)]
    public async Task<IActionResult> ObtenerPorId(int id, CancellationToken cancellationToken)
    {
        if (id <= 0) return BadRequest(new { mensaje = "El identificador de cuenta contable no es válido." });
        var result = await EjecutarLecturaAsync(() => _da.ObtenerPorIdAsync(id, cancellationToken), "consultar cuenta contable");
        return result is OkObjectResult { Value: null } ? NotFound(new { mensaje = "La cuenta contable no existe." }) : result;
    }

    [HttpPost]
    [Authorize(Roles = Escritura)]
    public async Task<IActionResult> Crear([FromBody] CuentaContableCrearDto dto, CancellationToken cancellationToken)
    {
        if (!TryUsuarioId(out var usuarioId)) return Forbid();
        try
        {
            var creada = await _da.CrearAsync(dto, usuarioId, cancellationToken);
            return CreatedAtAction(nameof(ObtenerPorId), new { id = creada.CuentaContableId }, creada);
        }
        catch (ContabilidadMantenimientoException ex) { return Mapear(ex); }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al crear cuenta contable por Usuario {UsuarioId}.", usuarioId);
            return StatusCode(500, new { mensaje = "No fue posible registrar la cuenta contable." });
        }
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = Escritura)]
    public async Task<IActionResult> Actualizar(int id, [FromBody] CuentaContableEditarDto dto, CancellationToken cancellationToken)
    {
        if (id <= 0) return BadRequest(new { mensaje = "El identificador de cuenta contable no es válido." });
        if (!TryUsuarioId(out var usuarioId)) return Forbid();
        try { return Ok(await _da.ActualizarAsync(id, dto, usuarioId, cancellationToken)); }
        catch (ContabilidadMantenimientoException ex) { return Mapear(ex); }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al actualizar cuenta contable {CuentaContableId} por Usuario {UsuarioId}.", id, usuarioId);
            return StatusCode(500, new { mensaje = "No fue posible actualizar la cuenta contable." });
        }
    }

    [HttpPatch("{id:int}/estado")]
    [Authorize(Roles = Escritura)]
    public async Task<IActionResult> CambiarEstado(int id, [FromBody] EstadoMaestroContableDto dto, CancellationToken cancellationToken)
    {
        if (id <= 0) return BadRequest(new { mensaje = "El identificador de cuenta contable no es válido." });
        if (!TryUsuarioId(out var usuarioId)) return Forbid();
        try { return Ok(await _da.CambiarEstadoAsync(id, dto, usuarioId, cancellationToken)); }
        catch (ContabilidadMantenimientoException ex) { return Mapear(ex); }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al cambiar estado de cuenta contable {CuentaContableId} por Usuario {UsuarioId}.", id, usuarioId);
            return StatusCode(500, new { mensaje = "No fue posible cambiar el estado de la cuenta contable." });
        }
    }

    [HttpPost("cargar-pcge")]
    [Authorize(Roles = Escritura)]
    [ProducesResponseType(typeof(CargarCatalogoPcgeRespuestaDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> CargarCatalogoPcge(
        [FromBody] CargarCatalogoPcgeDto dto,
        [FromServices] PlanContablePcgeService pcgeService,
        CancellationToken cancellationToken)
    {
        if (!TryUsuarioId(out var usuarioId)) return Forbid();
        try
        {
            var resultado = await pcgeService.CargarCatalogoVersionadoAsync(dto.VersionPlanContable, usuarioId, cancellationToken);
            return Ok(resultado);
        }
        catch (ContabilidadMantenimientoException ex) { return Mapear(ex); }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al cargar catálogo PCGE por Usuario {UsuarioId}.", usuarioId);
            return StatusCode(500, new { mensaje = "No fue posible cargar el catálogo contable." });
        }
    }

    private async Task<IActionResult> EjecutarLecturaAsync<T>(Func<Task<T>> consultar, string operacion)
    {
        try { return Ok(await consultar()); }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al {Operacion}.", operacion);
            return StatusCode(500, new { mensaje = "No fue posible consultar las cuentas contables." });
        }
    }

    private bool TryUsuarioId(out int usuarioId) => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out usuarioId) && usuarioId > 0;

    private IActionResult Mapear(ContabilidadMantenimientoException ex) => ex.Tipo switch
    {
        TipoErrorContabilidadMantenimiento.DatosInvalidos => BadRequest(new { mensaje = ex.Message }),
        TipoErrorContabilidadMantenimiento.NoEncontrado => NotFound(new { mensaje = ex.Message }),
        TipoErrorContabilidadMantenimiento.Conflicto => Conflict(new { mensaje = ex.Message }),
        TipoErrorContabilidadMantenimiento.Incompatible or TipoErrorContabilidadMantenimiento.Inactivo => UnprocessableEntity(new { mensaje = ex.Message }),
        _ => StatusCode(500, new { mensaje = "No fue posible procesar la cuenta contable." })
    };
}

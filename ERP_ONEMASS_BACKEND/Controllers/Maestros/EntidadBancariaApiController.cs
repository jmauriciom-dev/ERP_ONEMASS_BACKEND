using System.Security.Claims;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros;
using ERP_ONEMASS_BACKEND.Models.DTOs.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers.Maestros;

[ApiController]
[Route("api/entidades-bancarias")]
public sealed class EntidadBancariaApiController : ControllerBase
{
    private const string RolesLectura =
        "ANALISTA_CXP,PROGRAMADOR_PAGOS,AUTORIZADOR_PAGOS,EJECUTOR_TESORERIA,CONTADOR,CONTADOR_GENERAL,GESTOR_MAESTROS,AUDITOR,GERENCIA," +
        RolesErp.AccesoGeneralPruebas;
    private const string RolesEscritura = "GESTOR_MAESTROS," + RolesErp.AccesoGeneralPruebas;

    private readonly DAEntidadBancaria _da;
    private readonly ILogger<EntidadBancariaApiController> _logger;

    public EntidadBancariaApiController(DAEntidadBancaria da, ILogger<EntidadBancariaApiController> logger)
    {
        _da = da;
        _logger = logger;
    }

    [HttpGet]
    [Authorize(Roles = RolesLectura)]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        try { return Ok(await _da.ListarMantenimientoAsync(cancellationToken)); }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al listar entidades bancarias.");
            return ErrorInterno("No fue posible consultar las entidades bancarias.");
        }
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = RolesLectura)]
    public async Task<IActionResult> ObtenerPorId(int id, CancellationToken cancellationToken)
    {
        if (id <= 0) return BadRequest(new { mensaje = "El identificador de entidad bancaria no es válido." });
        try
        {
            var entidad = await _da.ObtenerPorIdAsync(id, cancellationToken);
            return entidad is null ? NotFound(new { mensaje = "La entidad bancaria no existe." }) : Ok(entidad);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al consultar entidad bancaria {EntidadBancariaId}.", id);
            return ErrorInterno("No fue posible consultar la entidad bancaria.");
        }
    }

    [HttpPost]
    [Authorize(Roles = RolesEscritura)]
    public async Task<IActionResult> Crear([FromBody] EntidadBancariaCrearDto dto, CancellationToken cancellationToken)
    {
        if (!TryObtenerUsuarioId(out var usuarioId)) return Forbid();
        try
        {
            var creada = await _da.CrearAsync(dto, usuarioId, cancellationToken);
            return CreatedAtAction(nameof(ObtenerPorId), new { id = creada.EntidadBancariaId }, creada);
        }
        catch (EntidadBancariaError ex) { return Mapear(ex); }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al crear entidad bancaria por Usuario {UsuarioId}.", usuarioId);
            return ErrorInterno("No fue posible registrar la entidad bancaria.");
        }
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = RolesEscritura)]
    public async Task<IActionResult> Actualizar(int id, [FromBody] EntidadBancariaEditarDto dto, CancellationToken cancellationToken)
    {
        if (id <= 0) return BadRequest(new { mensaje = "El identificador de entidad bancaria no es válido." });
        if (!TryObtenerUsuarioId(out var usuarioId)) return Forbid();
        try { return Ok(await _da.ActualizarAsync(id, dto, usuarioId, cancellationToken)); }
        catch (EntidadBancariaError ex) { return Mapear(ex); }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al actualizar entidad bancaria {EntidadBancariaId} por Usuario {UsuarioId}.", id, usuarioId);
            return ErrorInterno("No fue posible actualizar la entidad bancaria.");
        }
    }

    [HttpPatch("{id:int}/estado")]
    [Authorize(Roles = RolesEscritura)]
    public async Task<IActionResult> CambiarEstado(int id, [FromBody] EntidadBancariaEstadoDto dto, CancellationToken cancellationToken)
    {
        if (id <= 0) return BadRequest(new { mensaje = "El identificador de entidad bancaria no es válido." });
        if (!TryObtenerUsuarioId(out var usuarioId)) return Forbid();
        try { return Ok(await _da.CambiarEstadoAsync(id, dto, usuarioId, cancellationToken)); }
        catch (EntidadBancariaError ex) { return Mapear(ex); }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al cambiar estado de entidad bancaria {EntidadBancariaId} por Usuario {UsuarioId}.", id, usuarioId);
            return ErrorInterno("No fue posible cambiar el estado de la entidad bancaria.");
        }
    }

    private bool TryObtenerUsuarioId(out int usuarioId) =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out usuarioId) && usuarioId > 0;

    private IActionResult Mapear(EntidadBancariaError error) => error.Tipo switch
    {
        TipoErrorEntidadBancaria.DatosInvalidos => BadRequest(new { mensaje = error.Message }),
        TipoErrorEntidadBancaria.NoEncontrado => NotFound(new { mensaje = error.Message }),
        TipoErrorEntidadBancaria.Incompatible => UnprocessableEntity(new { mensaje = error.Message }),
        TipoErrorEntidadBancaria.Conflicto => Conflict(new { mensaje = error.Message }),
        _ => ErrorInterno("No fue posible procesar la entidad bancaria.")
    };

    private ObjectResult ErrorInterno(string mensaje) => StatusCode(StatusCodes.Status500InternalServerError, new { mensaje });
}

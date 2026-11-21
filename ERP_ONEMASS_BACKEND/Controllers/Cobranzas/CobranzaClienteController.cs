using System.Security.Claims;
using ERP_ONEMASS_BACKEND.Models.DTOs.Cobranzas;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Cobranzas;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Ventas;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers.Cobranzas;

[ApiController]
[Route("api/cobranzas")]
public sealed class CobranzaClienteController : ControllerBase
{
    private const string RolesLectura =
        "ANALISTA_CXC,EJECUTOR_TESORERIA,CONTADOR," +
        RolesErp.Auditor + "," + RolesErp.Gerencia + "," + RolesErp.AccesoGeneralPruebas;

    private const string RolesRegistrar = "ANALISTA_CXC," + RolesErp.AccesoGeneralPruebas;
    private const string RolesTesoreria = "EJECUTOR_TESORERIA," + RolesErp.AccesoGeneralPruebas;

    private readonly ICobranzaService _cobranzas;

    public CobranzaClienteController(ICobranzaService cobranzas) => _cobranzas = cobranzas;

    [HttpGet]
    [Authorize(Roles = RolesLectura)]
    [ProducesResponseType(typeof(List<CobranzaClienteDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar(
        [FromQuery] int? sucursalId,
        [FromQuery] int? clienteId,
        [FromQuery] string? estado,
        CancellationToken cancellationToken)
    {
        try { return Ok(await _cobranzas.ListarAsync(sucursalId, clienteId, estado, cancellationToken)); }
        catch (AlcanceSucursalException ex) { return MapearAlcance(ex); }
    }

    [HttpGet("{id:long}")]
    [Authorize(Roles = RolesLectura)]
    [ProducesResponseType(typeof(CobranzaClienteDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerPorId(long id, CancellationToken cancellationToken)
    {
        try
        {
            var cob = await _cobranzas.ObtenerPorIdAsync(id, cancellationToken);
            return cob is null ? NotFound(new { mensaje = "Cobranza no encontrada." }) : Ok(cob);
        }
        catch (AlcanceSucursalException ex) { return MapearAlcance(ex); }
    }

    [HttpPost]
    [Authorize(Roles = RolesRegistrar)]
    [ProducesResponseType(typeof(CobranzaClienteDto), StatusCodes.Status201Created)]
    public async Task<IActionResult> Registrar([FromBody] RegistrarCobranzaDto dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        if (!TryUsuarioId(out var usuarioId)) return Forbid();

        try
        {
            var creada = await _cobranzas.RegistrarAsync(dto, usuarioId, cancellationToken);
            return CreatedAtAction(nameof(ObtenerPorId), new { id = creada.CobranzaClienteId }, creada);
        }
        catch (Fase2OperacionException ex) { return MapearError(ex); }
        catch (AlcanceSucursalException ex) { return MapearAlcance(ex); }
    }

    [HttpPost("{id:long}/confirmar")]
    [Authorize(Roles = RolesTesoreria)]
    [ProducesResponseType(typeof(CobranzaClienteDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Confirmar(long id, [FromBody] ConfirmarCobranzaDto dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        if (!TryUsuarioId(out var usuarioId)) return Forbid();

        try { return Ok(await _cobranzas.ConfirmarAsync(id, dto, usuarioId, cancellationToken)); }
        catch (Fase2OperacionException ex) { return MapearError(ex); }
        catch (AlcanceSucursalException ex) { return MapearAlcance(ex); }
    }

    [HttpPost("{id:long}/aplicar")]
    [Authorize(Roles = RolesTesoreria)]
    [ProducesResponseType(typeof(CobranzaClienteDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Aplicar(long id, [FromBody] AplicarCobranzaDto dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        if (!TryUsuarioId(out var usuarioId)) return Forbid();

        try { return Ok(await _cobranzas.AplicarAsync(id, dto, usuarioId, cancellationToken)); }
        catch (Fase2OperacionException ex) { return MapearError(ex); }
        catch (AlcanceSucursalException ex) { return MapearAlcance(ex); }
    }

    [HttpGet("{id:long}/aplicaciones")]
    [Authorize(Roles = RolesLectura)]
    [ProducesResponseType(typeof(List<AplicacionCobranzaDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarAplicaciones(long id, CancellationToken cancellationToken)
    {
        try { return Ok(await _cobranzas.ListarAplicacionesAsync(id, cancellationToken)); }
        catch (Fase2OperacionException ex) { return MapearError(ex); }
        catch (AlcanceSucursalException ex) { return MapearAlcance(ex); }
    }

    private bool TryUsuarioId(out int usuarioId)
        => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out usuarioId) && usuarioId > 0;

    private IActionResult MapearError(Fase2OperacionException ex) => ex.Tipo switch
    {
        TipoErrorFase2.NoEncontrado => NotFound(new { mensaje = ex.Message }),
        TipoErrorFase2.NoAutorizado => StatusCode(StatusCodes.Status403Forbidden, new { mensaje = ex.Message }),
        TipoErrorFase2.Conflicto => Conflict(new { mensaje = ex.Message }),
        TipoErrorFase2.NoProcesable => UnprocessableEntity(new { mensaje = ex.Message }),
        _ => BadRequest(new { mensaje = ex.Message })
    };

    private IActionResult MapearAlcance(AlcanceSucursalException ex) => ex.Tipo switch
    {
        TipoErrorAlcanceSucursal.NoAutenticado => Unauthorized(new { mensaje = ex.Message }),
        TipoErrorAlcanceSucursal.AccesoDenegado => StatusCode(StatusCodes.Status403Forbidden, new { mensaje = ex.Message }),
        TipoErrorAlcanceSucursal.NoEncontrado => NotFound(new { mensaje = ex.Message }),
        _ => BadRequest(new { mensaje = ex.Message })
    };
}

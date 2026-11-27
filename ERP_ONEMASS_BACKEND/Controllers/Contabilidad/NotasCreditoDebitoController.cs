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
[Route("api/contabilidad/notas-credito-debito")]
public sealed class NotasCreditoDebitoController : ControllerBase
{
    private const string RolesLectura =
        "CONTADOR,CONTADOR_GENERAL,ANALISTA_CXC,ANALISTA_CXP," +
        RolesErp.Auditor + "," + RolesErp.Gerencia + "," + RolesErp.AccesoGeneralPruebas;

    private const string RolesOperacion =
        "CONTADOR,CONTADOR_GENERAL,ANALISTA_CXC,ANALISTA_CXP," + RolesErp.AccesoGeneralPruebas;

    private const string RolesContables =
        "CONTADOR,CONTADOR_GENERAL," + RolesErp.AccesoGeneralPruebas;

    private readonly NotasCreditoDebitoService _service;
    private readonly ILogger<NotasCreditoDebitoController> _logger;

    public NotasCreditoDebitoController(
        NotasCreditoDebitoService service,
        ILogger<NotasCreditoDebitoController> logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpGet]
    [Authorize(Roles = RolesLectura)]
    public Task<IActionResult> Listar([FromQuery] NotaCreditoDebitoFiltroDto filtro, CancellationToken cancellationToken) =>
        EjecutarAsync(async () => Ok(await _service.ListarAsync(filtro, cancellationToken)), "listar notas de crédito y débito");

    [HttpGet("{id:long}")]
    [Authorize(Roles = RolesLectura)]
    public Task<IActionResult> ObtenerPorId(long id, CancellationToken cancellationToken) =>
        EjecutarAsync(async () =>
        {
            var res = await _service.ObtenerPorIdAsync(id, cancellationToken);
            return res is null ? NotFound(new { mensaje = "Nota de crédito/débito no encontrada." }) : Ok(res);
        }, "consultar nota de crédito y débito");

    [HttpPost]
    [Authorize(Roles = RolesOperacion)]
    public Task<IActionResult> Crear([FromBody] CrearNotaCreditoDebitoDto dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () =>
        {
            var creado = await _service.CrearAsync(dto, usuarioId, cancellationToken);
            return CreatedAtAction(nameof(ObtenerPorId), new { id = creado.NotaCreditoDebitoId }, creado);
        }, "crear nota de crédito/débito");
    }

    [HttpPut("{id:long}")]
    [Authorize(Roles = RolesOperacion)]
    public Task<IActionResult> Editar(long id, [FromBody] EditarNotaCreditoDebitoDto dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () => Ok(await _service.EditarAsync(id, dto, usuarioId, cancellationToken)), "editar nota de crédito/débito");
    }

    [HttpPost("{id:long}/emitir")]
    [Authorize(Roles = RolesOperacion)]
    public Task<IActionResult> Emitir(long id, [FromBody] EmitirNotaCreditoDebitoDto dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () => Ok(await _service.ValidarYEmitirAsync(id, dto, usuarioId, cancellationToken)), "validar y emitir nota de crédito/débito");
    }

    [HttpPost("{id:long}/aplicar")]
    [Authorize(Roles = RolesOperacion)]
    public Task<IActionResult> Aplicar(long id, [FromBody] AplicarNotaCreditoDebitoDto dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () => Ok(await _service.AplicarAsync(id, dto, usuarioId, cancellationToken)), "aplicar nota a CxC/CxP");
    }

    [HttpGet("{id:long}/aplicaciones")]
    [Authorize(Roles = RolesLectura)]
    public Task<IActionResult> ListarAplicaciones(long id, CancellationToken cancellationToken) =>
        EjecutarAsync(async () => Ok(await _service.ListarAplicacionesAsync(id, cancellationToken)), "listar aplicaciones de nota");

    [HttpPost("{id:long}/contabilizar")]
    [Authorize(Roles = RolesContables)]
    public Task<IActionResult> Contabilizar(long id, [FromBody] ContabilizarNotaCreditoDebitoDto dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () =>
        {
            var res = await _service.ContabilizarAsync(id, dto, usuarioId, cancellationToken);
            return res.TipoResultado == "CREADO"
                ? StatusCode(StatusCodes.Status201Created, res)
                : Ok(res);
        }, "generar asiento contable de nota");
    }

    [HttpPost("{id:long}/revertir")]
    [Authorize(Roles = RolesContables)]
    public Task<IActionResult> Revertir(long id, [FromBody] RevertirNotaCreditoDebitoDto dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () => Ok(await _service.RevertirAsync(id, dto, usuarioId, cancellationToken)), "revertir nota de crédito/débito");
    }

    private bool TryUsuarioId(out int usuarioId) =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out usuarioId) && usuarioId > 0;

    private async Task<IActionResult> EjecutarAsync(Func<Task<IActionResult>> accion, string descripcion)
    {
        try
        {
            return await accion();
        }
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

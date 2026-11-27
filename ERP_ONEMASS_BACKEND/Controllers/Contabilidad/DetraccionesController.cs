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
[Route("api/contabilidad/detracciones")]
public sealed class DetraccionesController : ControllerBase
{
    private const string RolesLectura =
        "CONTADOR,CONTADOR_GENERAL,EJECUTOR_TESORERIA," +
        RolesErp.Auditor + "," + RolesErp.Gerencia + "," + RolesErp.AccesoGeneralPruebas;

    private const string RolesContables =
        "CONTADOR,CONTADOR_GENERAL," + RolesErp.AccesoGeneralPruebas;

    private const string RolesTesoreriaYContables =
        "CONTADOR,CONTADOR_GENERAL,EJECUTOR_TESORERIA," + RolesErp.AccesoGeneralPruebas;

    private const string RolesContadorGeneral =
        RolesErp.ContadorGeneral + "," + RolesErp.AccesoGeneralPruebas;

    private readonly DetraccionesService _service;
    private readonly ILogger<DetraccionesController> _logger;

    public DetraccionesController(DetraccionesService service, ILogger<DetraccionesController> logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpGet("parametrizaciones")]
    [Authorize(Roles = RolesLectura)]
    public Task<IActionResult> ListarParametrizaciones([FromQuery] bool soloActivas = false, CancellationToken cancellationToken = default) =>
        EjecutarAsync(async () => Ok(await _service.ListarParametrizacionesAsync(soloActivas, cancellationToken)), "listar parametrizaciones de detracción");

    [HttpGet("parametrizaciones/{id:int}")]
    [Authorize(Roles = RolesLectura)]
    public Task<IActionResult> ObtenerParametrizacionPorId(int id, CancellationToken cancellationToken) =>
        EjecutarAsync(async () =>
        {
            var r = await _service.ObtenerParametrizacionPorIdAsync(id, cancellationToken);
            return r is null ? NotFound(new { mensaje = "Parametrización de detracción no encontrada." }) : Ok(r);
        }, "obtener parametrización de detracción");

    [HttpPost("parametrizaciones")]
    [Authorize(Roles = RolesContadorGeneral)]
    public Task<IActionResult> CrearParametrizacion([FromBody] GuardarParametrizacionDetraccionDto dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () =>
        {
            var c = await _service.CrearParametrizacionAsync(dto, usuarioId, cancellationToken);
            return CreatedAtAction(nameof(ObtenerParametrizacionPorId), new { id = c.ParametrizacionDetraccionId }, c);
        }, "crear parametrización de detracción");
    }

    [HttpPut("parametrizaciones/{id:int}")]
    [Authorize(Roles = RolesContadorGeneral)]
    public Task<IActionResult> ActualizarParametrizacion(int id, [FromBody] ActualizarParametrizacionDetraccionDto dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () => Ok(await _service.ActualizarParametrizacionAsync(id, dto, usuarioId, cancellationToken)), "actualizar parametrización de detracción");
    }

    [HttpGet("operaciones-sujetas")]
    [Authorize(Roles = RolesLectura)]
    public Task<IActionResult> OperacionesSujetas([FromQuery] int? anio, [FromQuery] int? mes, [FromQuery] string? ambito, [FromQuery] decimal? importeMinimo, [FromQuery] int? sucursalId, CancellationToken cancellationToken) =>
        EjecutarAsync(async () => Ok(await _service.ListarOperacionesSujetasAsync(anio, mes, ambito, importeMinimo, sucursalId, cancellationToken)), "listar operaciones sujetas a detracción");

    [HttpPost("simular")]
    [Authorize(Roles = RolesLectura)]
    public Task<IActionResult> Simular([FromBody] SimularDetraccionDto dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        return EjecutarAsync(async () => Ok(await _service.SimularAsync(dto, cancellationToken)), "simular detracción");
    }

    [HttpPost("calcular")]
    [Authorize(Roles = RolesContables)]
    public Task<IActionResult> CalcularIndividual([FromBody] GenerarDetraccionIndividualDto dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () =>
        {
            var c = await _service.CalcularIndividualAsync(dto, usuarioId, cancellationToken);
            return CreatedAtAction(nameof(ObtenerPorId), new { id = c.OperacionDetraccionId }, c);
        }, "generar detracción individual");
    }

    [HttpPost("masiva")]
    [Authorize(Roles = RolesContables)]
    public Task<IActionResult> CalcularMasivo([FromBody] GenerarDetraccionMasivaDto dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () => Ok(await _service.CalcularMasivoAsync(dto, usuarioId, cancellationToken)), "generar detracciones masivas");
    }

    [HttpPost("{id:long}/deposito")]
    [Authorize(Roles = RolesTesoreriaYContables)]
    public Task<IActionResult> RegistrarDeposito(long id, [FromBody] RegistrarDepositoDetraccionDto dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () => Ok(await _service.RegistrarDepositoAsync(id, dto, usuarioId, cancellationToken)), "registrar depósito de detracción");
    }

    [HttpPost("{id:long}/aplicar")]
    [Authorize(Roles = RolesTesoreriaYContables)]
    public Task<IActionResult> Aplicar(long id, [FromBody] AplicarDetraccionDto dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () => Ok(await _service.AplicarAsync(id, dto, usuarioId, cancellationToken)), "aplicar detracción a CxC/CxP");
    }

    [HttpPost("{id:long}/contabilizar")]
    [Authorize(Roles = RolesContables)]
    public Task<IActionResult> Contabilizar(long id, [FromBody] ContabilizarDetraccionDto dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () =>
        {
            var r = await _service.ContabilizarAsync(id, dto, usuarioId, cancellationToken);
            return r.TipoResultado == "CREADO" ? StatusCode(StatusCodes.Status201Created, r) : Ok(r);
        }, "contabilizar detracción");
    }

    [HttpPost("{id:long}/reversar")]
    [Authorize(Roles = RolesContables)]
    public Task<IActionResult> Reversar(long id, [FromBody] RevertirDetraccionDto dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () => Ok(await _service.RevertirAsync(id, dto, usuarioId, cancellationToken)), "revertir detracción");
    }

    [HttpGet("pendientes")]
    [Authorize(Roles = RolesLectura)]
    public Task<IActionResult> Pendientes([FromQuery] string? periodo, [FromQuery] string? ambito, [FromQuery] int? sucursalId, CancellationToken cancellationToken) =>
        EjecutarAsync(async () => Ok(await _service.ListarAsync(true, periodo, ambito, null, sucursalId, cancellationToken)), "listar detracciones pendientes");

    [HttpGet("historial")]
    [Authorize(Roles = RolesLectura)]
    public Task<IActionResult> Historial([FromQuery] string? periodo, [FromQuery] string? ambito, [FromQuery] string? estado, [FromQuery] int? sucursalId, CancellationToken cancellationToken) =>
        EjecutarAsync(async () => Ok(await _service.ListarAsync(false, periodo, ambito, estado, sucursalId, cancellationToken)), "listar historial de detracciones");

    [HttpGet("{id:long}")]
    [Authorize(Roles = RolesLectura)]
    public Task<IActionResult> ObtenerPorId(long id, CancellationToken cancellationToken) =>
        EjecutarAsync(async () =>
        {
            var r = await _service.ObtenerPorIdAsync(id, cancellationToken);
            return r is null ? NotFound(new { mensaje = "Operación de detracción no encontrada." }) : Ok(r);
        }, "obtener detalle de detracción");

    [HttpGet("exportar")]
    [Authorize(Roles = RolesLectura)]
    public Task<IActionResult> Exportar([FromQuery] string? periodo, [FromQuery] string? ambito, [FromQuery] int? sucursalId, CancellationToken cancellationToken) =>
        EjecutarAsync(async () =>
        {
            var (bytes, nombre) = await _service.ExportarCsvAsync(periodo, ambito, sucursalId, cancellationToken);
            return File(bytes, "text/csv; charset=utf-8", nombre);
        }, "exportar detracciones a CSV");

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

using System.Security.Claims;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.DTOs.ActivosFijos;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Contabilidad;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers.Contabilidad;

[ApiController]
[Route("api/contabilidad/activos-fijos")]
public sealed class ActivosFijosContabilidadController : ControllerBase
{
    private const string RolesLectura =
        "CONTADOR,CONTADOR_GENERAL," +
        RolesErp.Auditor + "," +
        RolesErp.Gerencia + "," +
        RolesErp.AccesoGeneralPruebas;

    private const string RolesOperacionContable =
        "CONTADOR,CONTADOR_GENERAL," + RolesErp.AccesoGeneralPruebas;

    private const string RolesParametrizacion =
        RolesErp.ContadorGeneral + "," + RolesErp.AccesoGeneralPruebas;

    private readonly ActivosFijosContabilidadService _service;
    private readonly ILogger<ActivosFijosContabilidadController> _logger;

    public ActivosFijosContabilidadController(
        ActivosFijosContabilidadService service,
        ILogger<ActivosFijosContabilidadController> logger)
    {
        _service = service;
        _logger = logger;
    }

    // =========================================================
    // PARAMETRIZACIÓN POR CATEGORÍA (CONTADOR_GENERAL)
    // =========================================================

    [HttpGet("parametrizaciones")]
    [Authorize(Roles = RolesLectura)]
    public Task<IActionResult> ListarParametrizaciones(
        [FromQuery] int? claseActivoId,
        [FromQuery] bool soloActivas = false,
        CancellationToken cancellationToken = default) =>
        EjecutarAsync(async () => Ok(await _service.ListarParametrizacionesAsync(claseActivoId, soloActivas, cancellationToken)),
            "listar parametrizaciones de activos fijos");

    [HttpGet("parametrizaciones/{id:int}")]
    [Authorize(Roles = RolesLectura)]
    public Task<IActionResult> ObtenerParametrizacionPorId(int id, CancellationToken cancellationToken) =>
        EjecutarAsync(async () =>
        {
            var res = await _service.ObtenerParametrizacionPorIdAsync(id, cancellationToken);
            return res is null ? NotFound(new { mensaje = "Parametrización de activo fijo no encontrada." }) : Ok(res);
        }, "consultar parametrización de activo fijo");

    [HttpPost("parametrizaciones")]
    [Authorize(Roles = RolesParametrizacion)]
    public Task<IActionResult> CrearParametrizacion(
        [FromBody] GuardarParametrizacionActivoFijoDto dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryObtenerUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () =>
        {
            var creado = await _service.CrearParametrizacionAsync(dto, usuarioId, cancellationToken);
            return CreatedAtAction(nameof(ObtenerParametrizacionPorId), new { id = creado.ParametrizacionContableActivoFijoId }, creado);
        }, "crear parametrización de activo fijo");
    }

    [HttpPut("parametrizaciones/{id:int}")]
    [Authorize(Roles = RolesParametrizacion)]
    public Task<IActionResult> ActualizarParametrizacion(
        int id,
        [FromBody] ActualizarParametrizacionActivoFijoDto dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryObtenerUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () => Ok(await _service.ActualizarParametrizacionAsync(id, dto, usuarioId, cancellationToken)),
            "actualizar parametrización de activo fijo");
    }

    // =========================================================
    // PENDIENTES, CAPITALIZACIÓN Y GESTIÓN CONTABLE
    // =========================================================

    [HttpGet("pendientes-capitalizacion")]
    [Authorize(Roles = RolesLectura)]
    public Task<IActionResult> ListarPendientesCapitalizacion(
        [FromQuery] int? claseActivoId,
        [FromQuery] int? sucursalId,
        CancellationToken cancellationToken) =>
        EjecutarAsync(async () => Ok(await _service.ListarPendientesCapitalizacionAsync(claseActivoId, cancellationToken, sucursalId)),
            "listar activos pendientes de capitalización");

    [HttpPost("{activoFijoId:int}/capitalizar")]
    [Authorize(Roles = RolesOperacionContable)]
    public Task<IActionResult> Capitalizar(
        int activoFijoId,
        [FromBody] CapitalizarActivoContableDto dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryObtenerUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () =>
        {
            var res = await _service.CapitalizarAsync(activoFijoId, dto, usuarioId, cancellationToken);
            return res.TipoResultado == "CREADO"
                ? StatusCode(StatusCodes.Status201Created, res)
                : Ok(res);
        }, "capitalizar activo fijo");
    }

    [HttpPost("{activoFijoId:int}/mejoras")]
    [Authorize(Roles = RolesOperacionContable)]
    public Task<IActionResult> RegistrarMejora(
        int activoFijoId,
        [FromBody] RegistrarMejoraActivoFijoDto dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryObtenerUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () =>
        {
            var res = await _service.RegistrarMejoraAsync(activoFijoId, dto, usuarioId, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, res);
        }, "registrar mejora capitalizable de activo fijo");
    }

    [HttpPost("{activoFijoId:int}/transferir-centro-costo")]
    [Authorize(Roles = RolesOperacionContable)]
    public Task<IActionResult> TransferirCentroCosto(
        int activoFijoId,
        [FromBody] TransferirCentroCostoActivoDto dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryObtenerUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () => Ok(await _service.TransferirCentroCostoAsync(activoFijoId, dto, usuarioId, cancellationToken)),
            "transferir centro de costo de activo fijo");
    }

    [HttpPost("{activoFijoId:int}/suspender-depreciacion")]
    [Authorize(Roles = RolesOperacionContable)]
    public Task<IActionResult> SuspenderDepreciacion(
        int activoFijoId,
        [FromBody] SuspenderDepreciacionActivoDto dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryObtenerUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () => Ok(await _service.SuspenderDepreciacionAsync(activoFijoId, dto, usuarioId, cancellationToken)),
            "suspender depreciación de activo fijo");
    }

    [HttpPost("{activoFijoId:int}/reanudar-depreciacion")]
    [Authorize(Roles = RolesOperacionContable)]
    public Task<IActionResult> ReanudarDepreciacion(
        int activoFijoId,
        [FromBody] ReanudarDepreciacionActivoDto dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryObtenerUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () => Ok(await _service.ReanudarDepreciacionAsync(activoFijoId, dto, usuarioId, cancellationToken)),
            "reanudar depreciación de activo fijo");
    }

    // =========================================================
    // DEPRECIACIÓN: SIMULACIÓN, INDIVIDUAL, MASIVA Y REVERSIÓN
    // =========================================================

    [HttpPost("depreciacion/simular")]
    [Authorize(Roles = RolesLectura)]
    public Task<IActionResult> SimularDepreciacion(
        [FromBody] SimularDepreciacionDto dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        return EjecutarAsync(async () => Ok(await _service.SimularDepreciacionAsync(dto, cancellationToken)),
            "simular depreciación de activos fijos");
    }

    [HttpPost("{activoFijoId:int}/depreciar")]
    [Authorize(Roles = RolesOperacionContable)]
    public Task<IActionResult> DepreciarIndividual(
        int activoFijoId,
        [FromBody] GenerarDepreciacionIndividualDto dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryObtenerUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () =>
        {
            var res = await _service.DepreciarIndividualAsync(activoFijoId, dto, usuarioId, cancellationToken);
            return res.TipoResultado == "CREADO"
                ? StatusCode(StatusCodes.Status201Created, res)
                : Ok(res);
        }, "generar depreciación individual");
    }

    [HttpPost("depreciacion/masiva")]
    [Authorize(Roles = RolesOperacionContable)]
    public Task<IActionResult> DepreciarMasiva(
        [FromBody] GenerarDepreciacionMasivaDto dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryObtenerUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () => Ok(await _service.DepreciarMasivaAsync(dto, usuarioId, cancellationToken)),
            "ejecutar depreciación masiva por período");
    }

    [HttpPost("depreciaciones/{depreciacionActivoId:int}/reversar")]
    [Authorize(Roles = RolesOperacionContable)]
    public Task<IActionResult> ReversarDepreciacion(
        int depreciacionActivoId,
        [FromBody] ReversarDepreciacionDto dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryObtenerUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () => Ok(await _service.ReversarDepreciacionAsync(depreciacionActivoId, dto, usuarioId, cancellationToken)),
            "reversar depreciación");
    }

    // =========================================================
    // CRONOGRAMA E HISTORIAL + ASIENTOS RELACIONADOS
    // =========================================================

    [HttpGet("{activoFijoId:int}/cronograma-depreciacion")]
    [Authorize(Roles = RolesLectura)]
    public Task<IActionResult> ConsultarCronograma(int activoFijoId, CancellationToken cancellationToken) =>
        EjecutarAsync(async () => Ok(await _service.ConsultarCronogramaAsync(activoFijoId, cancellationToken)),
            "consultar cronograma de depreciación");

    [HttpGet("{activoFijoId:int}/historial-contable")]
    [Authorize(Roles = RolesLectura)]
    public Task<IActionResult> ConsultarHistorial(int activoFijoId, CancellationToken cancellationToken) =>
        EjecutarAsync(async () => Ok(await _service.ConsultarHistorialAsync(activoFijoId, cancellationToken)),
            "consultar historial contable de activo fijo");

    // =========================================================
    // HELPERS
    // =========================================================

    private bool TryObtenerUsuarioId(out int usuarioId) =>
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

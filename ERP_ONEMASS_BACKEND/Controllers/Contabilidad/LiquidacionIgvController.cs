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
[Route("api/contabilidad/igv")]
public sealed class LiquidacionIgvController : ControllerBase
{
    private const string RolesLectura =
        "CONTADOR,CONTADOR_GENERAL," +
        RolesErp.Auditor + "," + RolesErp.Gerencia + "," + RolesErp.AccesoGeneralPruebas;

    private const string RolesOperacion =
        "CONTADOR,CONTADOR_GENERAL," + RolesErp.AccesoGeneralPruebas;

    private const string RolesContadorGeneral =
        RolesErp.ContadorGeneral + "," + RolesErp.AccesoGeneralPruebas;

    private const string RolesReapertura =
        RolesErp.ContadorGeneral + "," + RolesErp.Gerencia + "," + RolesErp.AccesoGeneralPruebas;

    private readonly LiquidacionIgvService _service;
    private readonly ILogger<LiquidacionIgvController> _logger;

    public LiquidacionIgvController(LiquidacionIgvService service, ILogger<LiquidacionIgvController> logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpGet("parametrizaciones")]
    [Authorize(Roles = RolesLectura)]
    public Task<IActionResult> ListarParametrizaciones([FromQuery] bool soloActivas = false, CancellationToken cancellationToken = default) =>
        EjecutarAsync(async () => Ok(await _service.ListarParametrizacionesAsync(soloActivas, cancellationToken)), "listar parametrizaciones IGV");

    [HttpGet("parametrizaciones/{id:int}")]
    [Authorize(Roles = RolesLectura)]
    public Task<IActionResult> ObtenerParametrizacionPorId(int id, CancellationToken cancellationToken) =>
        EjecutarAsync(async () =>
        {
            var r = await _service.ObtenerParametrizacionPorIdAsync(id, cancellationToken);
            return r is null ? NotFound(new { mensaje = "Parametrización IGV no encontrada." }) : Ok(r);
        }, "obtener parametrización IGV");

    [HttpPost("parametrizaciones")]
    [Authorize(Roles = RolesContadorGeneral)]
    public Task<IActionResult> CrearParametrizacion([FromBody] GuardarParametrizacionIgvDto dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () =>
        {
            var c = await _service.CrearParametrizacionAsync(dto, usuarioId, cancellationToken);
            return CreatedAtAction(nameof(ObtenerParametrizacionPorId), new { id = c.ParametrizacionTributariaIgvId }, c);
        }, "crear parametrización IGV");
    }

    [HttpPut("parametrizaciones/{id:int}")]
    [Authorize(Roles = RolesContadorGeneral)]
    public Task<IActionResult> ActualizarParametrizacion(int id, [FromBody] ActualizarParametrizacionIgvDto dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () => Ok(await _service.ActualizarParametrizacionAsync(id, dto, usuarioId, cancellationToken)), "actualizar parametrización IGV");
    }

    [HttpGet("prevalidacion")]
    [Authorize(Roles = RolesLectura)]
    public Task<IActionResult> Prevalidar([FromQuery] int anio, [FromQuery] int mes, [FromQuery] int? sucursalId, CancellationToken cancellationToken) =>
        EjecutarAsync(async () => Ok(await _service.PrevalidarAsync(anio, mes, sucursalId, cancellationToken)), "prevalidar liquidación IGV");

    [HttpPost("simular")]
    [Authorize(Roles = RolesLectura)]
    public Task<IActionResult> Simular([FromBody] GenerarLiquidacionIgvDto dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        return EjecutarAsync(async () => Ok(await _service.SimularAsync(dto, cancellationToken)), "simular liquidación IGV");
    }

    [HttpGet("liquidaciones")]
    [Authorize(Roles = RolesLectura)]
    public Task<IActionResult> Listar([FromQuery] int? anio, [FromQuery] int? sucursalId, [FromQuery] string? estado, CancellationToken cancellationToken) =>
        EjecutarAsync(async () => Ok(await _service.ListarAsync(anio, sucursalId, estado, cancellationToken)), "listar liquidaciones IGV");

    [HttpGet("liquidaciones/{id:long}")]
    [Authorize(Roles = RolesLectura)]
    public Task<IActionResult> ObtenerPorId(long id, CancellationToken cancellationToken) =>
        EjecutarAsync(async () =>
        {
            var r = await _service.ObtenerPorIdAsync(id, cancellationToken);
            return r is null ? NotFound(new { mensaje = "Liquidación IGV no encontrada." }) : Ok(r);
        }, "obtener liquidación IGV");

    [HttpPost("liquidaciones")]
    [Authorize(Roles = RolesOperacion)]
    public Task<IActionResult> Generar([FromBody] GenerarLiquidacionIgvDto dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () =>
        {
            var c = await _service.GenerarAsync(dto, usuarioId, cancellationToken);
            return CreatedAtAction(nameof(ObtenerPorId), new { id = c.LiquidacionMensualIgvId }, c);
        }, "generar liquidación mensual IGV");
    }

    [HttpGet("liquidaciones/{id:long}/documentos-incluidos")]
    [Authorize(Roles = RolesLectura)]
    public Task<IActionResult> DocumentosIncluidos(long id, CancellationToken cancellationToken) =>
        EjecutarAsync(async () => Ok(await _service.ListarDocumentosAsync(id, true, cancellationToken)), "listar documentos incluidos en liquidación IGV");

    [HttpGet("liquidaciones/{id:long}/documentos-observados")]
    [Authorize(Roles = RolesLectura)]
    public Task<IActionResult> DocumentosObservados(long id, CancellationToken cancellationToken) =>
        EjecutarAsync(async () => Ok(await _service.ListarDocumentosAsync(id, false, cancellationToken)), "listar documentos observados en liquidación IGV");

    [HttpPost("liquidaciones/{id:long}/cerrar")]
    [Authorize(Roles = RolesContadorGeneral)]
    public Task<IActionResult> Cerrar(long id, [FromBody] AccionRowVersionLiquidacionIgvDto dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () => Ok(await _service.CerrarAsync(id, dto, usuarioId, cancellationToken)), "cerrar liquidación IGV");
    }

    [HttpPost("liquidaciones/{id:long}/reabrir")]
    [Authorize(Roles = RolesReapertura)]
    public Task<IActionResult> Reabrir(long id, [FromBody] ReabrirLiquidacionIgvDto dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () => Ok(await _service.ReabrirAsync(id, dto, usuarioId, cancellationToken)), "reabrir liquidación IGV");
    }

    [HttpPost("liquidaciones/{id:long}/asiento")]
    [Authorize(Roles = RolesOperacion)]
    public Task<IActionResult> GenerarAsiento(long id, [FromBody] AccionRowVersionLiquidacionIgvDto dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () =>
        {
            var res = await _service.GenerarAsientoAsync(id, dto, usuarioId, cancellationToken);
            return res.TipoResultado == "CREADO"
                ? StatusCode(StatusCodes.Status201Created, res)
                : Ok(res);
        }, "generar asiento de liquidación IGV");
    }

    [HttpPost("liquidaciones/{id:long}/revertir")]
    [Authorize(Roles = RolesOperacion)]
    public Task<IActionResult> Revertir(long id, [FromBody] RevertirLiquidacionIgvDto dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () => Ok(await _service.RevertirAsync(id, dto, usuarioId, cancellationToken)), "revertir liquidación IGV");
    }

    [HttpGet("liquidaciones/{id:long}/exportar")]
    [Authorize(Roles = RolesLectura)]
    public Task<IActionResult> Exportar(long id, CancellationToken cancellationToken) =>
        EjecutarAsync(async () =>
        {
            var (bytes, nombre) = await _service.ExportarCsvAsync(id, cancellationToken);
            return File(bytes, "text/csv; charset=utf-8", nombre);
        }, "exportar liquidación IGV a CSV");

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

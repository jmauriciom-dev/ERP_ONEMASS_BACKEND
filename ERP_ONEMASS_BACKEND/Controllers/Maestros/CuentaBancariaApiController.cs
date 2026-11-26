using System.Security.Claims;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros;
using ERP_ONEMASS_BACKEND.Models.DTOs.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers.Maestros;

[ApiController]
[Route("api/cuentas-bancarias")]
public sealed class CuentaBancariaApiController : ControllerBase
{
    private const string RolesLectura =
        "ANALISTA_CXP,ANALISTA_CXC,ANALISTA_INGRESOS,ANALISTA_EGRESOS,CAJERO_TESORERIA,RESPONSABLE_FONDO_FIJO,APROBADOR_EGRESOS," +
        "PROGRAMADOR_PAGOS,AUTORIZADOR_PAGOS,EJECUTOR_TESORERIA,CONTADOR,CONTADOR_GENERAL,GESTOR_MAESTROS,AUDITOR,GERENCIA," +
        RolesErp.AccesoGeneralPruebas;
    private const string RolesEscritura = "GESTOR_MAESTROS,CONTADOR,CONTADOR_GENERAL," + RolesErp.AccesoGeneralPruebas;

    private readonly DACuentaBancaria _da;
    private readonly ILogger<CuentaBancariaApiController> _logger;

    public CuentaBancariaApiController(DACuentaBancaria da, ILogger<CuentaBancariaApiController> logger)
    {
        _da = da;
        _logger = logger;
    }

    [HttpGet]
    [Authorize(Roles = RolesLectura)]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken) =>
        await EjecutarLecturaAsync(() => _da.ListarAsync(cancellationToken), "listar cuentas bancarias");

    [HttpGet("{id:int}")]
    [Authorize(Roles = RolesLectura)]
    public async Task<IActionResult> ObtenerPorId(int id, CancellationToken cancellationToken)
    {
        if (id <= 0) return BadRequest(new { mensaje = "El identificador de cuenta bancaria no es válido." });
        var resultado = await EjecutarLecturaAsync(() => _da.ObtenerPorIdAsync(id, cancellationToken), "consultar cuenta bancaria");
        return resultado is OkObjectResult { Value: null }
            ? NotFound(new { mensaje = "La cuenta bancaria no existe." })
            : resultado;
    }

    [HttpPost]
    [Authorize(Roles = RolesEscritura)]
    public async Task<IActionResult> Crear([FromBody] CuentaBancariaCrearDto dto, CancellationToken cancellationToken)
    {
        if (!TryObtenerUsuarioId(out var usuarioId)) return Forbid();
        try
        {
            var creada = await _da.CrearAsync(dto, usuarioId, cancellationToken);
            return CreatedAtAction(nameof(ObtenerPorId), new { id = creada.CuentaBancariaId }, creada);
        }
        catch (CuentaBancariaError ex) { return Mapear(ex); }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al crear cuenta bancaria por Usuario {UsuarioId}.", usuarioId);
            return StatusCode(StatusCodes.Status500InternalServerError, new { mensaje = "No fue posible registrar la cuenta bancaria." });
        }
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = RolesEscritura)]
    public async Task<IActionResult> Actualizar(int id, [FromBody] CuentaBancariaEditarDto dto, CancellationToken cancellationToken)
    {
        if (id <= 0) return BadRequest(new { mensaje = "El identificador de cuenta bancaria no es válido." });
        if (!TryObtenerUsuarioId(out var usuarioId)) return Forbid();
        try { return Ok(await _da.ActualizarAsync(id, dto, usuarioId, cancellationToken)); }
        catch (CuentaBancariaError ex) { return Mapear(ex); }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al actualizar cuenta bancaria {CuentaBancariaId} por Usuario {UsuarioId}.", id, usuarioId);
            return StatusCode(StatusCodes.Status500InternalServerError, new { mensaje = "No fue posible actualizar la cuenta bancaria." });
        }
    }

    [HttpPatch("{id:int}/estado")]
    [Authorize(Roles = RolesEscritura)]
    public async Task<IActionResult> CambiarEstado(int id, [FromBody] CuentaBancariaEstadoDto dto, CancellationToken cancellationToken)
    {
        if (id <= 0) return BadRequest(new { mensaje = "El identificador de cuenta bancaria no es válido." });
        if (!TryObtenerUsuarioId(out var usuarioId)) return Forbid();
        try { return Ok(await _da.CambiarEstadoAsync(id, dto, usuarioId, cancellationToken)); }
        catch (CuentaBancariaError ex) { return Mapear(ex); }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al cambiar estado de cuenta bancaria {CuentaBancariaId} por Usuario {UsuarioId}.", id, usuarioId);
            return StatusCode(StatusCodes.Status500InternalServerError, new { mensaje = "No fue posible cambiar el estado de la cuenta bancaria." });
        }
    }

    private async Task<IActionResult> EjecutarLecturaAsync<T>(Func<Task<T>> consultar, string operacion)
    {
        try { return Ok(await consultar()); }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al {Operacion}.", operacion);
            return StatusCode(StatusCodes.Status500InternalServerError, new { mensaje = "No fue posible consultar las cuentas bancarias." });
        }
    }

    private bool TryObtenerUsuarioId(out int usuarioId) =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out usuarioId) && usuarioId > 0;

    private IActionResult Mapear(CuentaBancariaError error) => error.Tipo switch
    {
        TipoErrorCuentaBancaria.DatosInvalidos => BadRequest(new { mensaje = error.Message }),
        TipoErrorCuentaBancaria.NoEncontrado => NotFound(new { mensaje = error.Message }),
        TipoErrorCuentaBancaria.Inactivo => UnprocessableEntity(new { mensaje = error.Message }),
        TipoErrorCuentaBancaria.Conflicto => Conflict(new { mensaje = error.Message }),
        _ => StatusCode(StatusCodes.Status500InternalServerError, new { mensaje = "No fue posible procesar la cuenta bancaria." })
    };
}

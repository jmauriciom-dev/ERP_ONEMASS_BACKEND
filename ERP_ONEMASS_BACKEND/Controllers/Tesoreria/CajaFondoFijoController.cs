using ERP_ONEMASS_BACKEND.Models.DTOs.Tesoreria;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Tesoreria;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers.Tesoreria;

[ApiController]
public class CajaFondoFijoController : TesoreriaControllerBase
{
    private const string RolesLecturaTesoreria =
        "ANALISTA_INGRESOS,ANALISTA_EGRESOS,APROBADOR_EGRESOS,CAJERO_TESORERIA,RESPONSABLE_FONDO_FIJO," +
        "EJECUTOR_TESORERIA,PROGRAMADOR_PAGOS,AUTORIZADOR_PAGOS,ANALISTA_CXP,ANALISTA_CXC," +
        "CONTADOR,CONTADOR_GENERAL,JEFATURA_AREA," +
        RolesErp.Auditor + "," + RolesErp.Gerencia + "," + RolesErp.AccesoGeneralPruebas;

    private readonly CajaFondoFijoService _service;
    private readonly ILogger<CajaFondoFijoController> _logger;

    public CajaFondoFijoController(
        CajaFondoFijoService service,
        ILogger<CajaFondoFijoController> logger)
    {
        _service = service;
        _logger = logger;
    }

    // =========================================================
    // CAJA, SESIONES, MOVIMIENTOS Y ARQUEOS
    // =========================================================

    [HttpGet("/api/cajas")]
    [Authorize(Roles = RolesLecturaTesoreria)]
    public Task<IActionResult> ListarCajas([FromQuery] int? sucursalId, CancellationToken cancellationToken) =>
        EjecutarAsync(async () => Ok(await _service.ListarCajasAsync(sucursalId, cancellationToken)),
            _logger, "No fue posible listar las cajas.");

    [HttpGet("/api/cajas/{id:int}")]
    [Authorize(Roles = RolesLecturaTesoreria)]
    public Task<IActionResult> ObtenerCajaPorId(int id, CancellationToken cancellationToken) =>
        EjecutarAsync(async () => Ok(await _service.ObtenerCajaPorIdAsync(id, cancellationToken)),
            _logger, "No fue posible obtener la caja.");

    [HttpPost("/api/cajas")]
    [Authorize(Roles = "CONTADOR,CONTADOR_GENERAL,GESTOR_MAESTROS," + RolesErp.AccesoGeneralPruebas)]
    public Task<IActionResult> CrearCaja([FromBody] CrearCajaDto dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryObtenerUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () =>
        {
            var creado = await _service.CrearCajaAsync(dto, usuarioId, cancellationToken);
            return Created($"/api/cajas/{creado.CajaId}", creado);
        }, _logger, "No fue posible crear la caja.");
    }

    [HttpGet("/api/cajas/{id:int}/sesiones")]
    [Authorize(Roles = RolesLecturaTesoreria)]
    public Task<IActionResult> ListarSesionesCaja(int id, CancellationToken cancellationToken) =>
        EjecutarAsync(async () => Ok(await _service.ListarSesionesCajaAsync(id, cancellationToken)),
            _logger, "No fue posible listar las sesiones de caja.");

    [HttpPost("/api/cajas/{id:int}/abrir")]
    [Authorize(Roles = "CAJERO_TESORERIA," + RolesErp.AccesoGeneralPruebas)]
    public Task<IActionResult> AbrirCaja(int id, [FromBody] AbrirCajaDto dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryObtenerUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () =>
        {
            var sesion = await _service.AbrirCajaAsync(id, dto, usuarioId, cancellationToken);
            return Created($"/api/cajas/{id}/sesiones", sesion);
        }, _logger, "No fue posible abrir la caja.");
    }

    [HttpPost("/api/cajas/{id:int}/movimientos")]
    [Authorize(Roles = "CAJERO_TESORERIA," + RolesErp.AccesoGeneralPruebas)]
    public Task<IActionResult> RegistrarMovimientoCaja(
        int id,
        [FromBody] RegistrarMovimientoCajaDto dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryObtenerUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () =>
        {
            var mov = await _service.RegistrarMovimientoCajaAsync(id, dto, usuarioId, cancellationToken);
            return Created($"/api/cajas/{id}/sesiones", mov);
        }, _logger, "No fue posible registrar el movimiento de caja.");
    }

    [HttpPost("/api/cajas/{id:int}/arqueos")]
    [Authorize(Roles = "CAJERO_TESORERIA," + RolesErp.AccesoGeneralPruebas)]
    public Task<IActionResult> RegistrarArqueo(
        int id,
        [FromBody] RegistrarArqueoCajaDto dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryObtenerUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () =>
        {
            var arqueo = await _service.RegistrarArqueoAsync(id, dto, usuarioId, cancellationToken);
            return Created($"/api/cajas/{id}/sesiones", arqueo);
        }, _logger, "No fue posible registrar el arqueo de caja.");
    }

    [HttpPost("/api/cajas/{id:int}/cerrar")]
    [Authorize(Roles = "CAJERO_TESORERIA," + RolesErp.AccesoGeneralPruebas)]
    public Task<IActionResult> CerrarCaja(
        int id,
        [FromBody] CerrarCajaDto dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryObtenerUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () => Ok(await _service.CerrarCajaAsync(id, dto, usuarioId, cancellationToken)),
            _logger, "No fue posible cerrar la caja.");
    }

    // =========================================================
    // FONDO FIJO / CAJA CHICA
    // =========================================================

    [HttpGet("/api/fondos-fijos")]
    [Authorize(Roles = RolesLecturaTesoreria)]
    public Task<IActionResult> ListarFondosFijos([FromQuery] int? sucursalId, CancellationToken cancellationToken) =>
        EjecutarAsync(async () => Ok(await _service.ListarFondosFijosAsync(sucursalId, cancellationToken)),
            _logger, "No fue posible listar los fondos fijos.");

    [HttpGet("/api/fondos-fijos/{id:int}")]
    [Authorize(Roles = RolesLecturaTesoreria)]
    public Task<IActionResult> ObtenerFondoFijoPorId(int id, CancellationToken cancellationToken) =>
        EjecutarAsync(async () => Ok(await _service.ObtenerFondoFijoPorIdAsync(id, cancellationToken)),
            _logger, "No fue posible obtener el fondo fijo.");

    [HttpPost("/api/fondos-fijos")]
    [Authorize(Roles = "CONTADOR,CONTADOR_GENERAL,GESTOR_MAESTROS,APROBADOR_EGRESOS," + RolesErp.AccesoGeneralPruebas)]
    public Task<IActionResult> CrearFondoFijo([FromBody] CrearFondoFijoDto dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryObtenerUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () =>
        {
            var creado = await _service.CrearFondoFijoAsync(dto, usuarioId, cancellationToken);
            return Created($"/api/fondos-fijos/{creado.FondoFijoId}", creado);
        }, _logger, "No fue posible crear el fondo fijo.");
    }

    [HttpPost("/api/fondos-fijos/{id:int}/entregar")]
    [Authorize(Roles = "EJECUTOR_TESORERIA,CAJERO_TESORERIA," + RolesErp.AccesoGeneralPruebas)]
    public Task<IActionResult> EntregarFondoFijo(
        int id,
        [FromBody] EntregarFondoFijoDto dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryObtenerUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () =>
        {
            var entrega = await _service.EntregarFondoFijoAsync(id, dto, usuarioId, cancellationToken);
            return Created($"/api/fondos-fijos/{id}", entrega);
        }, _logger, "No fue posible entregar el fondo fijo.");
    }

    [HttpGet("/api/rendiciones-fondo")]
    [Authorize(Roles = RolesLecturaTesoreria)]
    public Task<IActionResult> ListarRendiciones([FromQuery] int? fondoFijoId, [FromQuery] int? sucursalId, CancellationToken cancellationToken) =>
        EjecutarAsync(async () => Ok(await _service.ListarRendicionesAsync(fondoFijoId, cancellationToken, sucursalId)),
            _logger, "No fue posible listar las rendiciones de fondo fijo.");

    [HttpGet("/api/rendiciones-fondo/{id:long}")]
    [Authorize(Roles = RolesLecturaTesoreria)]
    public Task<IActionResult> ObtenerRendicionPorId(long id, CancellationToken cancellationToken) =>
        EjecutarAsync(async () => Ok(await _service.ObtenerRendicionPorIdAsync(id, cancellationToken)),
            _logger, "No fue posible obtener la rendición de fondo fijo.");

    [HttpPost("/api/rendiciones-fondo")]
    [Authorize(Roles = "RESPONSABLE_FONDO_FIJO," + RolesErp.AccesoGeneralPruebas)]
    public Task<IActionResult> RegistrarRendicion(
        [FromBody] RegistrarRendicionFondoDto dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryObtenerUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () =>
        {
            var creado = await _service.RegistrarRendicionAsync(dto, usuarioId, cancellationToken);
            return Created($"/api/rendiciones-fondo/{creado.RendicionFondoFijoId}", creado);
        }, _logger, "No fue posible registrar la rendición de fondo fijo.");
    }

    [HttpPost("/api/rendiciones-fondo/{id:long}/decidir")]
    [Authorize(Roles = "APROBADOR_EGRESOS,JEFATURA_AREA," + RolesErp.AccesoGeneralPruebas)]
    public Task<IActionResult> DecidirRendicion(
        long id,
        [FromBody] DecidirRendicionFondoDto dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryObtenerUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () => Ok(await _service.DecidirRendicionAsync(id, dto, usuarioId, cancellationToken)),
            _logger, "No fue posible decidir sobre la rendición de fondo fijo.");
    }

    [HttpPost("/api/rendiciones-fondo/{id:long}/reponer")]
    [Authorize(Roles = "EJECUTOR_TESORERIA,CAJERO_TESORERIA," + RolesErp.AccesoGeneralPruebas)]
    public Task<IActionResult> ReponerFondoFijo(
        long id,
        [FromBody] ReponerFondoFijoDto dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryObtenerUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () =>
        {
            var rep = await _service.ReponerFondoFijoAsync(id, dto, usuarioId, cancellationToken);
            return Created($"/api/rendiciones-fondo/{id}", rep);
        }, _logger, "No fue posible reponer el fondo fijo.");
    }
}

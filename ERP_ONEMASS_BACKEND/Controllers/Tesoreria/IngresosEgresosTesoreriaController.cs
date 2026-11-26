using ERP_ONEMASS_BACKEND.Models.DTOs.Tesoreria;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Tesoreria;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers.Tesoreria;

[ApiController]
public class IngresosEgresosTesoreriaController : TesoreriaControllerBase
{
    private const string RolesLecturaTesoreria =
        "ANALISTA_INGRESOS,ANALISTA_EGRESOS,APROBADOR_EGRESOS,CAJERO_TESORERIA,RESPONSABLE_FONDO_FIJO," +
        "EJECUTOR_TESORERIA,PROGRAMADOR_PAGOS,AUTORIZADOR_PAGOS,ANALISTA_CXP,ANALISTA_CXC," +
        "CONTADOR,CONTADOR_GENERAL,JEFATURA_AREA," +
        RolesErp.Auditor + "," + RolesErp.Gerencia + "," + RolesErp.AccesoGeneralPruebas;

    private readonly IngresosEgresosTesoreriaService _service;
    private readonly ILogger<IngresosEgresosTesoreriaController> _logger;

    public IngresosEgresosTesoreriaController(
        IngresosEgresosTesoreriaService service,
        ILogger<IngresosEgresosTesoreriaController> logger)
    {
        _service = service;
        _logger = logger;
    }

    // =========================================================
    // CATEGORÍAS DE INGRESO Y EGRESO
    // =========================================================

    [HttpGet("/api/categorias-ingreso")]
    [Authorize(Roles = RolesLecturaTesoreria + ",GESTOR_MAESTROS")]
    public Task<IActionResult> ListarCategoriasIngreso(CancellationToken cancellationToken) =>
        EjecutarAsync(async () => Ok(await _service.ListarCategoriasIngresoAsync(cancellationToken)),
            _logger, "No fue posible listar las categorías de ingreso.");

    [HttpPost("/api/categorias-ingreso")]
    [Authorize(Roles = "CONTADOR,CONTADOR_GENERAL,GESTOR_MAESTROS," + RolesErp.AccesoGeneralPruebas)]
    public Task<IActionResult> CrearCategoriaIngreso(
        [FromBody] CrearCategoriaIngresoDto dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryObtenerUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () =>
        {
            var creado = await _service.CrearCategoriaIngresoAsync(dto, usuarioId, cancellationToken);
            return Created($"/api/categorias-ingreso/{creado.CategoriaIngresoId}", creado);
        }, _logger, "No fue posible crear la categoría de ingreso.");
    }

    [HttpGet("/api/categorias-egreso")]
    [Authorize(Roles = RolesLecturaTesoreria + ",GESTOR_MAESTROS")]
    public Task<IActionResult> ListarCategoriasEgreso(CancellationToken cancellationToken) =>
        EjecutarAsync(async () => Ok(await _service.ListarCategoriasEgresoAsync(cancellationToken)),
            _logger, "No fue posible listar las categorías de egreso.");

    [HttpPost("/api/categorias-egreso")]
    [Authorize(Roles = "CONTADOR,CONTADOR_GENERAL,GESTOR_MAESTROS," + RolesErp.AccesoGeneralPruebas)]
    public Task<IActionResult> CrearCategoriaEgreso(
        [FromBody] CrearCategoriaEgresoDto dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryObtenerUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () =>
        {
            var creado = await _service.CrearCategoriaEgresoAsync(dto, usuarioId, cancellationToken);
            return Created($"/api/categorias-egreso/{creado.CategoriaEgresoId}", creado);
        }, _logger, "No fue posible crear la categoría de egreso.");
    }

    // =========================================================
    // INGRESOS DE TESORERÍA NO COMERCIALES
    // =========================================================

    [HttpGet("/api/ingresos-tesoreria")]
    [Authorize(Roles = RolesLecturaTesoreria)]
    public Task<IActionResult> ListarIngresos([FromQuery] int? sucursalId, CancellationToken cancellationToken) =>
        EjecutarAsync(async () => Ok(await _service.ListarIngresosAsync(sucursalId, cancellationToken)),
            _logger, "No fue posible listar los ingresos de tesorería.");

    [HttpGet("/api/ingresos-tesoreria/{id:long}")]
    [Authorize(Roles = RolesLecturaTesoreria)]
    public Task<IActionResult> ObtenerIngresoPorId(long id, CancellationToken cancellationToken) =>
        EjecutarAsync(async () => Ok(await _service.ObtenerIngresoPorIdAsync(id, cancellationToken)),
            _logger, "No fue posible obtener el ingreso de tesorería.");

    [HttpPost("/api/ingresos-tesoreria")]
    [Authorize(Roles = "ANALISTA_INGRESOS," + RolesErp.AccesoGeneralPruebas)]
    public Task<IActionResult> RegistrarIngreso(
        [FromBody] RegistrarIngresoTesoreriaDto dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryObtenerUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () =>
        {
            var creado = await _service.RegistrarIngresoAsync(dto, usuarioId, cancellationToken);
            return Created($"/api/ingresos-tesoreria/{creado.IngresoTesoreriaId}", creado);
        }, _logger, "No fue posible registrar el ingreso de tesorería.");
    }

    [HttpPost("/api/ingresos-tesoreria/{id:long}/confirmar")]
    [Authorize(Roles = "ANALISTA_INGRESOS,EJECUTOR_TESORERIA," + RolesErp.AccesoGeneralPruebas)]
    public Task<IActionResult> ConfirmarIngreso(
        long id,
        [FromBody] ConfirmarIngresoTesoreriaDto dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryObtenerUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () => Ok(await _service.ConfirmarIngresoAsync(id, dto, usuarioId, cancellationToken)),
            _logger, "No fue posible confirmar el ingreso de tesorería.");
    }

    // =========================================================
    // SOLICITUDES, APROBACIONES Y EGRESOS DE TESORERÍA
    // =========================================================

    [HttpGet("/api/solicitudes-egreso")]
    [Authorize(Roles = RolesLecturaTesoreria)]
    public Task<IActionResult> ListarSolicitudes([FromQuery] int? sucursalId, CancellationToken cancellationToken) =>
        EjecutarAsync(async () => Ok(await _service.ListarSolicitudesEgresoAsync(sucursalId, cancellationToken)),
            _logger, "No fue posible listar las solicitudes de egreso.");

    [HttpGet("/api/solicitudes-egreso/{id:long}")]
    [Authorize(Roles = RolesLecturaTesoreria)]
    public Task<IActionResult> ObtenerSolicitudPorId(long id, CancellationToken cancellationToken) =>
        EjecutarAsync(async () => Ok(await _service.ObtenerSolicitudEgresoPorIdAsync(id, cancellationToken)),
            _logger, "No fue posible obtener la solicitud de egreso.");

    [HttpPost("/api/solicitudes-egreso")]
    [Authorize(Roles = "ANALISTA_EGRESOS,SOLICITANTE_AREA," + RolesErp.AccesoGeneralPruebas)]
    public Task<IActionResult> CrearSolicitud(
        [FromBody] CrearSolicitudEgresoDto dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryObtenerUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () =>
        {
            var creado = await _service.CrearSolicitudEgresoAsync(dto, usuarioId, cancellationToken);
            return Created($"/api/solicitudes-egreso/{creado.SolicitudEgresoId}", creado);
        }, _logger, "No fue posible crear la solicitud de egreso.");
    }

    [HttpPost("/api/solicitudes-egreso/{id:long}/enviar-aprobacion")]
    [Authorize(Roles = "ANALISTA_EGRESOS,SOLICITANTE_AREA," + RolesErp.AccesoGeneralPruebas)]
    public Task<IActionResult> EnviarSolicitud(
        long id,
        [FromBody] EnviarSolicitudEgresoDto dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryObtenerUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () => Ok(await _service.EnviarSolicitudEgresoAsync(id, dto, usuarioId, cancellationToken)),
            _logger, "No fue posible enviar la solicitud de egreso a aprobación.");
    }

    [HttpPost("/api/solicitudes-egreso/{id:long}/decidir")]
    [Authorize(Roles = "APROBADOR_EGRESOS,AUTORIZADOR_PAGOS,JEFATURA_AREA," + RolesErp.AccesoGeneralPruebas)]
    public Task<IActionResult> DecidirSolicitud(
        long id,
        [FromBody] DecidirSolicitudEgresoDto dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryObtenerUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () => Ok(await _service.DecidirSolicitudEgresoAsync(id, dto, usuarioId, cancellationToken)),
            _logger, "No fue posible decidir sobre la solicitud de egreso.");
    }

    [HttpGet("/api/egresos-tesoreria")]
    [Authorize(Roles = RolesLecturaTesoreria)]
    public Task<IActionResult> ListarEgresos([FromQuery] int? sucursalId, CancellationToken cancellationToken) =>
        EjecutarAsync(async () => Ok(await _service.ListarEgresosAsync(sucursalId, cancellationToken)),
            _logger, "No fue posible listar los egresos de tesorería.");

    [HttpGet("/api/egresos-tesoreria/{id:long}")]
    [Authorize(Roles = RolesLecturaTesoreria)]
    public Task<IActionResult> ObtenerEgresoPorId(long id, CancellationToken cancellationToken) =>
        EjecutarAsync(async () => Ok(await _service.ObtenerEgresoPorIdAsync(id, cancellationToken)),
            _logger, "No fue posible obtener el egreso de tesorería.");

    [HttpPost("/api/egresos-tesoreria")]
    [Authorize(Roles = "EJECUTOR_TESORERIA," + RolesErp.AccesoGeneralPruebas)]
    public Task<IActionResult> RegistrarEgreso(
        [FromBody] RegistrarEgresoTesoreriaDto dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryObtenerUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () =>
        {
            var creado = await _service.RegistrarEgresoAsync(dto, usuarioId, cancellationToken);
            return Created($"/api/egresos-tesoreria/{creado.EgresoTesoreriaId}", creado);
        }, _logger, "No fue posible registrar el egreso de tesorería.");
    }

    [HttpPost("/api/egresos-tesoreria/{id:long}/ejecutar")]
    [Authorize(Roles = "EJECUTOR_TESORERIA," + RolesErp.AccesoGeneralPruebas)]
    public Task<IActionResult> EjecutarEgreso(
        long id,
        [FromBody] EjecutarEgresoTesoreriaDto dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryObtenerUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () => Ok(await _service.EjecutarEgresoAsync(id, dto, usuarioId, cancellationToken)),
            _logger, "No fue posible ejecutar el egreso de tesorería.");
    }
}

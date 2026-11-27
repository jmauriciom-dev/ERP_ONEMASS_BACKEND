using ERP_ONEMASS_BACKEND.Models.DTOs.Tesoreria;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Tesoreria;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers.Tesoreria;

[ApiController]
public class BancosTesoreriaController : TesoreriaControllerBase
{
    private const string RolesLecturaTesoreria =
        "ANALISTA_INGRESOS,ANALISTA_EGRESOS,APROBADOR_EGRESOS,CAJERO_TESORERIA,RESPONSABLE_FONDO_FIJO," +
        "EJECUTOR_TESORERIA,PROGRAMADOR_PAGOS,AUTORIZADOR_PAGOS,ANALISTA_CXP,ANALISTA_CXC," +
        "CONTADOR,CONTADOR_GENERAL,JEFATURA_AREA," +
        RolesErp.Auditor + "," + RolesErp.Gerencia + "," + RolesErp.AccesoGeneralPruebas;

    private readonly BancosTesoreriaService _service;
    private readonly ILogger<BancosTesoreriaController> _logger;

    public BancosTesoreriaController(
        BancosTesoreriaService service,
        ILogger<BancosTesoreriaController> logger)
    {
        _service = service;
        _logger = logger;
    }

    // =========================================================
    // MOVIMIENTOS BANCARIOS Y OPERACIONES CAJA <-> BANCO
    // =========================================================

    [HttpGet("/api/movimientos-bancarios")]
    [Authorize(Roles = RolesLecturaTesoreria)]
    public Task<IActionResult> ListarMovimientosBancarios(
        [FromQuery] int? cuentaBancariaId,
        [FromQuery] DateOnly? desde,
        [FromQuery] DateOnly? hasta,
        [FromQuery] int? sucursalId,
        CancellationToken cancellationToken) =>
        EjecutarAsync(async () => Ok(await _service.ListarMovimientosBancariosAsync(cuentaBancariaId, desde, hasta, cancellationToken, sucursalId)),
            _logger, "No fue posible listar los movimientos bancarios.");

    [HttpGet("/api/movimientos-bancarios/{id:long}")]
    [Authorize(Roles = RolesLecturaTesoreria)]
    public Task<IActionResult> ObtenerMovimientoBancarioPorId(long id, CancellationToken cancellationToken) =>
        EjecutarAsync(async () => Ok(await _service.ObtenerMovimientoBancarioPorIdAsync(id, cancellationToken)),
            _logger, "No fue posible obtener el movimiento bancario.");

    [HttpPost("/api/movimientos-bancarios/deposito-caja-banco")]
    [Authorize(Roles = "CAJERO_TESORERIA,EJECUTOR_TESORERIA," + RolesErp.AccesoGeneralPruebas)]
    public Task<IActionResult> RegistrarDepositoCajaBanco(
        [FromBody] OperacionCajaBancoDto dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryObtenerUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () =>
        {
            var res = await _service.RegistrarDepositoCajaBancoAsync(dto, usuarioId, cancellationToken);
            return Created($"/api/movimientos-bancarios/{res.MovimientoBancarioId}", res);
        }, _logger, "No fue posible registrar el depósito de caja a banco.");
    }

    [HttpPost("/api/movimientos-bancarios/retiro-banco-caja")]
    [Authorize(Roles = "CAJERO_TESORERIA,EJECUTOR_TESORERIA," + RolesErp.AccesoGeneralPruebas)]
    public Task<IActionResult> RegistrarRetiroBancoCaja(
        [FromBody] OperacionCajaBancoDto dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryObtenerUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () =>
        {
            var res = await _service.RegistrarRetiroBancoCajaAsync(dto, usuarioId, cancellationToken);
            return Created($"/api/movimientos-bancarios/{res.MovimientoBancarioId}", res);
        }, _logger, "No fue posible registrar el retiro de banco a caja.");
    }

    // =========================================================
    // TRANSFERENCIAS BANCARIAS ENTRE CUENTAS PROPIAS
    // =========================================================

    [HttpGet("/api/transferencias-bancarias")]
    [Authorize(Roles = RolesLecturaTesoreria)]
    public Task<IActionResult> ListarTransferencias([FromQuery] int? sucursalId, CancellationToken cancellationToken) =>
        EjecutarAsync(async () => Ok(await _service.ListarTransferenciasAsync(cancellationToken, sucursalId)),
            _logger, "No fue posible listar las transferencias bancarias.");

    [HttpGet("/api/transferencias-bancarias/{id:long}")]
    [Authorize(Roles = RolesLecturaTesoreria)]
    public Task<IActionResult> ObtenerTransferenciaPorId(long id, CancellationToken cancellationToken) =>
        EjecutarAsync(async () => Ok(await _service.ObtenerTransferenciaPorIdAsync(id, cancellationToken)),
            _logger, "No fue posible obtener la transferencia bancaria.");

    [HttpPost("/api/transferencias-bancarias")]
    [Authorize(Roles = "PROGRAMADOR_PAGOS,EJECUTOR_TESORERIA," + RolesErp.AccesoGeneralPruebas)]
    public Task<IActionResult> CrearTransferencia(
        [FromBody] CrearTransferenciaBancariaDto dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryObtenerUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () =>
        {
            var creado = await _service.CrearTransferenciaAsync(dto, usuarioId, cancellationToken);
            return Created($"/api/transferencias-bancarias/{creado.TransferenciaBancariaId}", creado);
        }, _logger, "No fue posible registrar la transferencia bancaria.");
    }

    [HttpPost("/api/transferencias-bancarias/{id:long}/autorizar")]
    [Authorize(Roles = "AUTORIZADOR_PAGOS,APROBADOR_EGRESOS," + RolesErp.AccesoGeneralPruebas)]
    public Task<IActionResult> AutorizarTransferencia(
        long id,
        [FromBody] AutorizarTransferenciaBancariaDto dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryObtenerUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () => Ok(await _service.AutorizarTransferenciaAsync(id, dto, usuarioId, cancellationToken)),
            _logger, "No fue posible autorizar la transferencia bancaria.");
    }

    [HttpPost("/api/transferencias-bancarias/{id:long}/ejecutar")]
    [Authorize(Roles = "EJECUTOR_TESORERIA," + RolesErp.AccesoGeneralPruebas)]
    public Task<IActionResult> EjecutarTransferencia(
        long id,
        [FromBody] EjecutarTransferenciaBancariaDto dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryObtenerUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () => Ok(await _service.EjecutarTransferenciaAsync(id, dto, usuarioId, cancellationToken)),
            _logger, "No fue posible ejecutar la transferencia bancaria.");
    }

    // =========================================================
    // COMISIONES Y CARGOS BANCARIOS
    // =========================================================

    [HttpGet("/api/comisiones-bancarias")]
    [Authorize(Roles = RolesLecturaTesoreria)]
    public Task<IActionResult> ListarComisiones([FromQuery] int? cuentaBancariaId, [FromQuery] int? sucursalId, CancellationToken cancellationToken) =>
        EjecutarAsync(async () => Ok(await _service.ListarComisionesAsync(cuentaBancariaId, cancellationToken, sucursalId)),
            _logger, "No fue posible listar las comisiones bancarias.");

    [HttpPost("/api/comisiones-bancarias")]
    [Authorize(Roles = "EJECUTOR_TESORERIA," + RolesErp.AccesoGeneralPruebas)]
    public Task<IActionResult> RegistrarComisionBancaria(
        [FromBody] RegistrarComisionBancariaDto dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryObtenerUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () =>
        {
            var creado = await _service.RegistrarComisionBancariaAsync(dto, usuarioId, cancellationToken);
            return Created($"/api/comisiones-bancarias/{creado.ComisionBancariaId}", creado);
        }, _logger, "No fue posible registrar la comisión bancaria.");
    }
}

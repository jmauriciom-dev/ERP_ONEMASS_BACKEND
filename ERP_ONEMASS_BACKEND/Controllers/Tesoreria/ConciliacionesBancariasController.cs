using ERP_ONEMASS_BACKEND.Models.DTOs.Tesoreria;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Tesoreria;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers.Tesoreria;

[ApiController]
[Route("api/conciliaciones-bancarias")]
public class ConciliacionesBancariasController : TesoreriaControllerBase
{
    private const string RolesLecturaConciliacion =
        "CONTADOR,CONTADOR_GENERAL,EJECUTOR_TESORERIA," +
        RolesErp.Auditor + "," + RolesErp.Gerencia + "," + RolesErp.AccesoGeneralPruebas;

    private const string RolesEscrituraConciliacion =
        "CONTADOR,CONTADOR_GENERAL,EJECUTOR_TESORERIA," + RolesErp.AccesoGeneralPruebas;

    private readonly ConciliacionBancariaService _service;
    private readonly ILogger<ConciliacionesBancariasController> _logger;

    public ConciliacionesBancariasController(
        ConciliacionBancariaService service,
        ILogger<ConciliacionesBancariasController> logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpGet]
    [Authorize(Roles = RolesLecturaConciliacion)]
    public Task<IActionResult> Listar(
        [FromQuery] int? cuentaBancariaId,
        [FromQuery] int? anio,
        [FromQuery] int? mes,
        [FromQuery] string? estado,
        CancellationToken cancellationToken) =>
        EjecutarAsync(
            async () => Ok(await _service.ListarAsync(cuentaBancariaId, anio, mes, estado, cancellationToken)),
            _logger,
            "No fue posible listar las conciliaciones bancarias.");

    [HttpGet("{id:long}")]
    [Authorize(Roles = RolesLecturaConciliacion)]
    public Task<IActionResult> ObtenerPorId(long id, CancellationToken cancellationToken) =>
        EjecutarAsync(
            async () => Ok(await _service.ObtenerPorIdAsync(id, cancellationToken)),
            _logger,
            "No fue posible obtener el detalle de la conciliación bancaria.");

    [HttpGet("{id:long}/partidas-pendientes")]
    [Authorize(Roles = RolesLecturaConciliacion)]
    public Task<IActionResult> ObtenerPartidasPendientes(long id, CancellationToken cancellationToken) =>
        EjecutarAsync(
            async () => Ok(await _service.ObtenerPartidasPendientesAsync(id, cancellationToken)),
            _logger,
            "No fue posible obtener las partidas pendientes de la conciliación bancaria.");

    [HttpPost]
    [Authorize(Roles = RolesEscrituraConciliacion)]
    public Task<IActionResult> Crear(
        [FromBody] CrearConciliacionBancariaDto dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryObtenerUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(async () =>
        {
            var creado = await _service.CrearAsync(dto, usuarioId, cancellationToken);
            return Created($"/api/conciliaciones-bancarias/{creado.ConciliacionBancariaId}", creado);
        }, _logger, "No fue posible crear la conciliación bancaria.");
    }

    [HttpPost("{id:long}/lineas")]
    [Authorize(Roles = RolesEscrituraConciliacion)]
    public Task<IActionResult> RegistrarLineas(
        long id,
        [FromBody] RegistrarLineasExtractoDto dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryObtenerUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(
            async () => Ok(await _service.RegistrarLineasJsonAsync(id, dto, usuarioId, cancellationToken)),
            _logger,
            "No fue posible registrar las líneas del extracto bancario.");
    }

    [HttpPost("{id:long}/importar-csv")]
    [Authorize(Roles = RolesEscrituraConciliacion)]
    public Task<IActionResult> ImportarCsv(
        long id,
        [FromBody] ImportarExtractoCsvDto dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryObtenerUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(
            async () => Ok(await _service.ImportarLineasCsvAsync(id, dto, usuarioId, cancellationToken)),
            _logger,
            "No fue posible importar las líneas CSV del extracto bancario.");
    }

    [HttpPost("{id:long}/importar-csv-archivo")]
    [Authorize(Roles = RolesEscrituraConciliacion)]
    [Consumes("multipart/form-data")]
    public Task<IActionResult> ImportarCsvArchivo(
        long id,
        IFormFile archivo,
        [FromQuery] bool tieneEncabezado = true,
        CancellationToken cancellationToken = default)
    {
        if (archivo is null || archivo.Length == 0)
            return Task.FromResult<IActionResult>(BadRequest(new { mensaje = "Debe adjuntar un archivo CSV no vacío." }));
        if (archivo.Length > 5 * 1024 * 1024)
            return Task.FromResult<IActionResult>(BadRequest(new { mensaje = "El archivo CSV no puede exceder los 5 MB." }));
        if (!TryObtenerUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());

        return EjecutarAsync(async () =>
        {
            using var reader = new StreamReader(archivo.OpenReadStream());
            var contenido = await reader.ReadToEndAsync(cancellationToken);
            var res = await _service.ImportarLineasCsvAsync(
                id,
                new ImportarExtractoCsvDto { ContenidoCsv = contenido, TieneEncabezado = tieneEncabezado },
                usuarioId,
                cancellationToken);
            return Ok(res);
        }, _logger, "No fue posible importar el archivo CSV del extracto bancario.");
    }

    [HttpPost("{id:long}/emparejar-automatico")]
    [Authorize(Roles = RolesEscrituraConciliacion)]
    public Task<IActionResult> EmparejarAutomatico(
        long id,
        [FromBody] EmparejarAutomaticoDto? dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryObtenerUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(
            async () => Ok(await _service.EmparejarAutomaticoAsync(id, dto ?? new EmparejarAutomaticoDto(), usuarioId, cancellationToken)),
            _logger,
            "No fue posible ejecutar el emparejamiento automático.");
    }

    [HttpPost("{id:long}/lineas/{lineaId:long}/emparejar")]
    [Authorize(Roles = RolesEscrituraConciliacion)]
    public Task<IActionResult> EmparejarManual(
        long id,
        long lineaId,
        [FromBody] EmparejarManualLineaDto dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryObtenerUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(
            async () => Ok(await _service.EmparejarManualAsync(id, lineaId, dto, usuarioId, cancellationToken)),
            _logger,
            "No fue posible emparejar manualmente la línea del extracto.");
    }

    [HttpPost("{id:long}/lineas/{lineaId:long}/desemparejar")]
    [Authorize(Roles = RolesEscrituraConciliacion)]
    public Task<IActionResult> Desemparejar(
        long id,
        long lineaId,
        CancellationToken cancellationToken)
    {
        if (!TryObtenerUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(
            async () => Ok(await _service.DesemparejarAsync(id, lineaId, usuarioId, cancellationToken)),
            _logger,
            "No fue posible desemparejar la línea del extracto.");
    }

    [HttpPost("{id:long}/cerrar")]
    [Authorize(Roles = RolesEscrituraConciliacion)]
    public Task<IActionResult> Cerrar(
        long id,
        [FromBody] CerrarConciliacionBancariaDto dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Task.FromResult<IActionResult>(BadRequest(ModelState));
        if (!TryObtenerUsuarioId(out var usuarioId)) return Task.FromResult<IActionResult>(Forbid());
        return EjecutarAsync(
            async () => Ok(await _service.CerrarAsync(id, dto, usuarioId, cancellationToken)),
            _logger,
            "No fue posible cerrar la conciliación bancaria.");
    }
}

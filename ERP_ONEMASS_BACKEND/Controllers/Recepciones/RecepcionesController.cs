using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Recepciones;
using ERP_ONEMASS_BACKEND.Models.DTOs.Recepciones;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Controllers;

[ApiController]
[Route("api/recepciones")]
public class RecepcionesController : ControllerBase
{
    private readonly DARecepcion _da;
    private readonly DARecepcionDocumental _documental;
    private readonly DAConteoRecepcion _conteo;
    private readonly DAInspeccionCalidad _calidad;
    private readonly DAComprobanteRecepcion _comprobante;
    private readonly DACierreRecepcion _cierre;
    private readonly ILogger<RecepcionesController> _logger;

    public RecepcionesController(
        DARecepcion da,
        DARecepcionDocumental documental,
        DAConteoRecepcion conteo,
        DAInspeccionCalidad calidad,
        DAComprobanteRecepcion comprobante,
        DACierreRecepcion cierre,
        ILogger<RecepcionesController> logger)
    {
        _da = da;
        _documental = documental;
        _conteo = conteo;
        _calidad = calidad;
        _comprobante = comprobante;
        _cierre = cierre;
        _logger = logger;
    }

    [HttpGet]
    public Task<IActionResult> Listar([FromQuery] string? estado)
        => Ejecutar(() => _da.ListarAsync(estado));

    // ====================================================================
    // NUEVO ENDPOINT: RUTA PAGINADA PARA LA BANDEJA DEL FRONTEND EN ANGULAR
    // ====================================================================
    [HttpGet("bandeja")]
    public Task<IActionResult> ListarBandeja(
        [FromQuery] string? estado,
        [FromQuery] string? buscarTexto,
        [FromQuery] int pagina = 1)
    {
        // Se limitan los registros por página a 15 para un rendimiento óptimo en tablets del CEDI
        return Ejecutar(() => _da.ListarBandejaAsync(estado, buscarTexto, pagina, 15));
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> Obtener(long id)
    {
        var recepcion = await _da.ObtenerAsync(id);

        if (recepcion is null)
            return NotFound(new { mensaje = "Recepción no encontrada." });

        return Ok(recepcion);
    }

    [HttpGet("almacenes")]
    public Task<IActionResult> Almacenes()
        => Ejecutar(() => _cierre.ListarAlmacenesAsync());

    [HttpGet("{id:long}/bitacora")]
    public Task<IActionResult> Bitacora(long id)
        => Ejecutar(() => _cierre.ListarBitacoraAsync(id));

    [HttpGet("{id:long}/discrepancias")]
    public Task<IActionResult> ResumenDiscrepancias(long id)
        => Ejecutar(() => _cierre.ObtenerResumenAsync(id));

    [HttpGet("ordenes-pendientes")]
    public Task<IActionResult> OrdenesPendientes()
        => Ejecutar(() => _documental.ListarOrdenesPendientesAsync());

    [HttpPost]
    public Task<IActionResult> RegistrarLlegada([FromBody] RegistrarLlegadaDto dto)
        => Ejecutar(
            () => _documental.RegistrarLlegadaAsync(dto),
            r => CreatedAtAction(nameof(Obtener), new { id = r.Id }, r));

    [HttpPost("{id:long}/guia")]
    public Task<IActionResult> VerificarGuia(long id, [FromBody] VerificarGuiaDto dto)
        => Ejecutar(() => _documental.VerificarGuiaAsync(id, dto));

    [HttpPost("{id:long}/descarga")]
    public Task<IActionResult> RegistrarDescarga(long id, [FromBody] RegistrarDescargaDto dto)
        => Ejecutar(() => _conteo.RegistrarDescargaAsync(id, dto));

    [HttpPost("{id:long}/conteo")]
    public Task<IActionResult> RegistrarConteo(long id, [FromBody] RegistrarConteoDto dto)
        => Ejecutar(() => _conteo.RegistrarConteoAsync(id, dto));

    [HttpPost("{id:long}/inspeccion")]
    public Task<IActionResult> RegistrarInspeccion(long id, [FromBody] RegistrarInspeccionDto dto)
        => Ejecutar(() => _calidad.RegistrarInspeccionAsync(id, dto));

    [HttpPost("{id:long}/clasificacion")]
    public Task<IActionResult> ClasificarLotes(long id)
        => Ejecutar(() => _calidad.ClasificarLotesAsync(id));

    [HttpPost("{id:long}/comprobante")]
    public Task<IActionResult> RegistrarComprobante(long id, [FromBody] RegistrarComprobanteDto dto)
        => Ejecutar(() => _comprobante.RegistrarComprobanteAsync(id, dto));

    [HttpPost("{id:long}/comprobante/validar")]
    public Task<IActionResult> ValidarComprobante(long id)
        => Ejecutar(() => _comprobante.ValidarComprobanteAsync(id));
    
    [HttpGet("dashboard-kpis")]
    public Task<IActionResult> ObtenerDashboardKpis()
    {
        // Conecta con la capa de acceso a datos para extraer los indicadores del CEDI
        return Ejecutar(() => _da.ObtenerDashboardKpisAsync());
    }

    [HttpPost("{id:long}/discrepancias")]
    public Task<IActionResult> RegistrarDiscrepancias(long id, [FromBody] RegistrarDiscrepanciasDto dto)
        => Ejecutar(() => _cierre.RegistrarDiscrepanciasAsync(id, dto));

    [HttpPost("{id:long}/orden-ingreso")]
    public Task<IActionResult> EmitirOrdenIngreso(long id, [FromBody] EmitirOrdenIngresoDto dto)
        => Ejecutar(() => _cierre.EmitirOrdenIngresoAsync(id, dto));

    private async Task<IActionResult> Ejecutar<T>(Func<Task<T>> accion, Func<T, IActionResult>? exito = null)
    {
        try
        {
            var resultado = await accion();
            return exito is null ? Ok(resultado) : exito(resultado);
        }
        catch (InvalidOperationException ex)
        {
            if (ex.Message.Contains("no encontrada", StringComparison.OrdinalIgnoreCase))
                return NotFound(new { mensaje = ex.Message });

            return BadRequest(new { mensaje = ex.Message });
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Conflicto de concurrencia en recepciones.");
            return Conflict(new
            {
                mensaje = "Otro usuario modificó esta recepción al mismo tiempo. Recargue los datos e intente de nuevo."
            });
        }
        catch (DbUpdateException ex)
        {
            var sqlEx = ex.InnerException as SqlException;
            _logger.LogError(ex, "Error SQL ({SqlNumber}) al guardar en recepciones: {Detalle}",
                sqlEx?.Number, sqlEx?.Message ?? ex.InnerException?.Message);

            if (sqlEx is { Number: 2601 or 2627 })
            {
                return Conflict(new
                {
                    mensaje = "Ya existe un registro con la misma serie, número o clave única.",
                    detalle = sqlEx.Message
                });
            }

            if (sqlEx is { Number: 547 })
            {
                return BadRequest(new
                {
                    mensaje = "Error de integridad referencial: un código o ID relacionado no existe en los maestros.",
                    detalle = sqlEx.Message
                });
            }

            return BadRequest(new
            {
                mensaje = "No se pudo guardar el registro en base de datos por validación de esquema.",
                detalle = sqlEx?.Message ?? ex.InnerException?.Message ?? ex.Message
            });
        }
    }
}
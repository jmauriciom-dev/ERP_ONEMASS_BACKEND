using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Recepciones;
using ERP_ONEMASS_BACKEND.Models.DTOs.Recepciones;
using Microsoft.AspNetCore.Mvc;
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

    // ---------- Consultas ----------

    // GET api/recepciones?estado=EnProceso
    [HttpGet]
    public Task<IActionResult> Listar([FromQuery] string? estado)
        => Ejecutar(() => _da.ListarAsync(estado));

    // GET api/recepciones/5
    [HttpGet("{id:long}")]
    public async Task<IActionResult> Obtener(long id)
    {
        var recepcion = await _da.ObtenerAsync(id);

        if (recepcion is null)
            return NotFound(new { mensaje = "Recepción no encontrada." });

        return Ok(recepcion);
    }

    // GET api/recepciones/almacenes   (destinos para la orden de ingreso)
    [HttpGet("almacenes")]
    public Task<IActionResult> Almacenes()
        => Ejecutar(() => _cierre.ListarAlmacenesAsync());

    // GET api/recepciones/5/bitacora
    [HttpGet("{id:long}/bitacora")]
    public Task<IActionResult> Bitacora(long id)
        => Ejecutar(() => _cierre.ListarBitacoraAsync(id));

    // GET api/recepciones/5/discrepancias   (resumen sin guardar)
    [HttpGet("{id:long}/discrepancias")]
    public Task<IActionResult> ResumenDiscrepancias(long id)
        => Ejecutar(() => _cierre.ObtenerResumenAsync(id));

    // ---------- PO.02.01 Recepción y validación documental ----------

    // GET api/recepciones/ordenes-pendientes
    [HttpGet("ordenes-pendientes")]
    public Task<IActionResult> OrdenesPendientes()
        => Ejecutar(() => _documental.ListarOrdenesPendientesAsync());

    // POST api/recepciones
    [HttpPost]
    public Task<IActionResult> RegistrarLlegada([FromBody] RegistrarLlegadaDto dto)
        => Ejecutar(
            () => _documental.RegistrarLlegadaAsync(dto),
            r => CreatedAtAction(nameof(Obtener), new { id = r.Id }, r));

    // POST api/recepciones/5/guia
    [HttpPost("{id:long}/guia")]
    public Task<IActionResult> VerificarGuia(long id, [FromBody] VerificarGuiaDto dto)
        => Ejecutar(() => _documental.VerificarGuiaAsync(id, dto));

    // ---------- PO.02.02 Conteo y verificación física ----------

    // POST api/recepciones/5/descarga
    [HttpPost("{id:long}/descarga")]
    public Task<IActionResult> RegistrarDescarga(long id, [FromBody] RegistrarDescargaDto dto)
        => Ejecutar(() => _conteo.RegistrarDescargaAsync(id, dto));

    // POST api/recepciones/5/conteo
    [HttpPost("{id:long}/conteo")]
    public Task<IActionResult> RegistrarConteo(long id, [FromBody] RegistrarConteoDto dto)
        => Ejecutar(() => _conteo.RegistrarConteoAsync(id, dto));

    // ---------- PO.02.03 Inspección de calidad y vencimiento ----------

    // POST api/recepciones/5/inspeccion
    [HttpPost("{id:long}/inspeccion")]
    public Task<IActionResult> RegistrarInspeccion(long id, [FromBody] RegistrarInspeccionDto dto)
        => Ejecutar(() => _calidad.RegistrarInspeccionAsync(id, dto));

    // POST api/recepciones/5/clasificacion
    [HttpPost("{id:long}/clasificacion")]
    public Task<IActionResult> ClasificarLotes(long id)
        => Ejecutar(() => _calidad.ClasificarLotesAsync(id));

    // ---------- PO.02.04 Validación del comprobante ----------

    // POST api/recepciones/5/comprobante
    [HttpPost("{id:long}/comprobante")]
    public Task<IActionResult> RegistrarComprobante(long id, [FromBody] RegistrarComprobanteDto dto)
        => Ejecutar(() => _comprobante.RegistrarComprobanteAsync(id, dto));

    // POST api/recepciones/5/comprobante/validar
    [HttpPost("{id:long}/comprobante/validar")]
    public Task<IActionResult> ValidarComprobante(long id)
        => Ejecutar(() => _comprobante.ValidarComprobanteAsync(id));

    // ---------- PO.02.05 Registro y cierre ----------

    // POST api/recepciones/5/discrepancias
    [HttpPost("{id:long}/discrepancias")]
    public Task<IActionResult> RegistrarDiscrepancias(long id, [FromBody] RegistrarDiscrepanciasDto dto)
        => Ejecutar(() => _cierre.RegistrarDiscrepanciasAsync(id, dto));

    // POST api/recepciones/5/orden-ingreso
    [HttpPost("{id:long}/orden-ingreso")]
    public Task<IActionResult> EmitirOrdenIngreso(long id, [FromBody] EmitirOrdenIngresoDto dto)
        => Ejecutar(() => _cierre.EmitirOrdenIngresoAsync(id, dto));

    // ---------- Apoyo ----------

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
            _logger.LogError(ex, "No se pudo guardar el cambio en recepciones.");
            return Conflict(new
            {
                mensaje = "No se pudo guardar: los datos entran en conflicto con otro registro (por ejemplo, un duplicado)."
            });
        }
    }
}
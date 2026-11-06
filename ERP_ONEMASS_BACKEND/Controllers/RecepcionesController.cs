using ERP_ONEMASS_BACKEND.Data.AccesoDatos;
using ERP_ONEMASS_BACKEND.Models.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RecepcionesController : ControllerBase
{
    private readonly DARecepcion _da;

    public RecepcionesController(DARecepcion da)
    {
        _da = da;
    }

    [HttpPost("llegada")]
    public async Task<IActionResult> RegistrarLlegada([FromBody] RegistrarLlegadaDto dto)
    {
        var (recepcion, error) = await _da.RegistrarLlegadaAsync(dto);

        if (error != null)
            return BadRequest(new { mensaje = error });

        return CreatedAtAction(nameof(Obtener), new { id = recepcion!.Id }, recepcion);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Obtener(int id)
    {
        var recepcion = await _da.ObtenerAsync(id);

        if (recepcion == null)
            return NotFound(new { mensaje = $"No existe la recepción {id}." });

        return Ok(recepcion);
    }

    [HttpPost("{id:int}/guia")]
    public async Task<IActionResult> VerificarGuia(int id, [FromBody] VerificarGuiaDto dto)
    {
        if (!await _da.ExisteAsync(id))
            return NotFound(new { mensaje = $"No existe la recepción {id}." });

        var (resultado, error) = await _da.VerificarGuiaAsync(id, dto);

        if (error != null)
            return BadRequest(new { mensaje = error });

        return Ok(resultado);
    }

    [HttpPost("{id:int}/descarga")]
    public async Task<IActionResult> RegistrarDescarga(int id, [FromBody] RegistrarDescargaDto dto)
    {
        if (!await _da.ExisteAsync(id))
            return NotFound(new { mensaje = $"No existe la recepción {id}." });

        var (resultado, error) = await _da.RegistrarDescargaAsync(id, dto);

        if (error != null)
            return BadRequest(new { mensaje = error });

        return Ok(resultado);
    }

    [HttpPost("{id:int}/conteo")]
    public async Task<IActionResult> RegistrarConteo(int id, [FromBody] RegistrarConteoDto dto)
    {
        if (!await _da.ExisteAsync(id))
            return NotFound(new { mensaje = $"No existe la recepción {id}." });

        var (resultado, error) = await _da.RegistrarConteoAsync(id, dto);

        if (error != null)
            return BadRequest(new { mensaje = error });

        return Ok(resultado);
    }

    [HttpPost("{id:int}/conteo/contrastar")]
    public async Task<IActionResult> ContrastarConteo(int id)
    {
        if (!await _da.ExisteAsync(id))
            return NotFound(new { mensaje = $"No existe la recepción {id}." });

        var (resultado, error) = await _da.ContrastarConteoAsync(id);

        if (error != null)
            return BadRequest(new { mensaje = error });

        return Ok(resultado);
    }

    [HttpPost("{id:int}/inspeccion")]
    public async Task<IActionResult> RegistrarInspeccion(int id, [FromBody] RegistrarInspeccionDto dto)
    {
        if (!await _da.ExisteAsync(id))
            return NotFound(new { mensaje = $"No existe la recepción {id}." });

        var (resultado, error) = await _da.RegistrarInspeccionAsync(id, dto);

        if (error != null)
            return BadRequest(new { mensaje = error });

        return Ok(resultado);
    }

    [HttpPost("{id:int}/lotes/clasificar")]
    public async Task<IActionResult> ClasificarLotes(int id)
    {
        if (!await _da.ExisteAsync(id))
            return NotFound(new { mensaje = $"No existe la recepción {id}." });

        var (resultado, error) = await _da.ClasificarLotesAsync(id);

        if (error != null)
            return BadRequest(new { mensaje = error });

        return Ok(resultado);
    }

    [HttpPost("{id:int}/comprobante")]
    public async Task<IActionResult> RegistrarComprobante(int id, [FromBody] RegistrarComprobanteDto dto)
    {
        if (!await _da.ExisteAsync(id))
            return NotFound(new { mensaje = $"No existe la recepción {id}." });

        var (resultado, error) = await _da.RegistrarComprobanteAsync(id, dto);

        if (error != null)
            return BadRequest(new { mensaje = error });

        return Ok(resultado);
    }

    [HttpPost("{id:int}/comprobante/validar")]
    public async Task<IActionResult> ValidarComprobante(int id)
    {
        if (!await _da.ExisteAsync(id))
            return NotFound(new { mensaje = $"No existe la recepción {id}." });

        var (resultado, error) = await _da.ValidarComprobanteAsync(id);

        if (error != null)
            return BadRequest(new { mensaje = error });

        return Ok(resultado);
    }

    [HttpPost("{id:int}/comprobante/refacturacion")]
    public async Task<IActionResult> SolicitarRefacturacion(int id)
    {
        if (!await _da.ExisteAsync(id))
            return NotFound(new { mensaje = $"No existe la recepción {id}." });

        var (mensaje, error) = await _da.SolicitarRefacturacionAsync(id);

        if (error != null)
            return BadRequest(new { mensaje = error });

        return Ok(new { recepcionId = id, refacturacionSolicitada = true, mensaje });
    }

    [HttpPost("{id:int}/discrepancias")]
    public async Task<IActionResult> RegistrarDiscrepancias(int id, [FromBody] RegistrarDiscrepanciasDto dto)
    {
        if (!await _da.ExisteAsync(id))
            return NotFound(new { mensaje = $"No existe la recepción {id}." });

        var (resultado, error) = await _da.RegistrarDiscrepanciasAsync(id, dto);

        if (error != null)
            return BadRequest(new { mensaje = error });

        return Ok(resultado);
    }

    [HttpPost("{id:int}/orden-ingreso")]
    public async Task<IActionResult> EmitirOrdenIngreso(int id, [FromBody] EmitirOrdenIngresoDto dto)
    {
        if (!await _da.ExisteAsync(id))
            return NotFound(new { mensaje = $"No existe la recepción {id}." });

        var (resultado, error) = await _da.EmitirOrdenIngresoAsync(id, dto);

        if (error != null)
            return BadRequest(new { mensaje = error });

        return Ok(resultado);
    }
}
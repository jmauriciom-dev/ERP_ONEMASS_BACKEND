using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Models.Entidades.Distribucion;
using ERP_ONEMASS_BACKEND.Models.Entidades.Logistica.Transporte;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Controllers.Transporte;

[ApiController]
[Route("api/transporte/programaciones/{id:int}")]
public sealed class EntregaFleteController(ApplicationDbContext db) : ControllerBase
{
    private const int MaximoArchivo = 5 * 1024 * 1024;

    [HttpGet("evidencias")]
    public async Task<IActionResult> Evidencias(int id, CancellationToken ct)
    {
        if (!await ExisteViaje(id, ct))
            return NotFound(new { mensaje = "El viaje no existe." });

        var recepciones = RecepcionesDelViaje(id);
        var archivos = await EvidenciasDelViaje(id).AsNoTracking()
            .OrderByDescending(x => x.FechaCreacion)
            .ThenByDescending(x => x.Id)
            .Select(x => new EvidenciaEntregaDto(x.Id, x.NombreArchivo, x.TamanoBytes, x.FechaCreacion))
            .ToListAsync(ct);

        return Ok(new { RecepcionRegistrada = await recepciones.AnyAsync(ct), Archivos = archivos });
    }

    [HttpPost("evidencias")]
    [RequestSizeLimit(MaximoArchivo + 65536)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaximoArchivo + 65536)]
    public async Task<IActionResult> Adjuntar(int id, [FromForm] IFormFile archivo, CancellationToken ct)
    {
        if (archivo.Length is <= 0 or > MaximoArchivo)
            return BadRequest(new { mensaje = "Selecciona un archivo de hasta 5 MB." });

        var recepcionId = await RecepcionesDelViaje(id)
            .OrderByDescending(x => x.Id).Select(x => (long?)x.Id).FirstOrDefaultAsync(ct);
        if (recepcionId is null)
            return Conflict(new { mensaje = "Registra la recepción en tienda antes de adjuntar la evidencia." });

        using var buffer = new MemoryStream((int)archivo.Length);
        await archivo.CopyToAsync(buffer, ct);
        var contenido = buffer.ToArray();
        var (tipo, extension) = IdentificarArchivo(contenido);
        if (tipo is null)
            return BadRequest(new { mensaje = "Adjunta un PDF, JPG o PNG válido." });

        var nombre = Path.GetFileNameWithoutExtension(archivo.FileName.Replace('\\', '/'));
        nombre = string.Concat(nombre.Select(c => char.IsControl(c) || "<>:\"/\\|?*".Contains(c) ? '_' : c)).Trim();
        if (string.IsNullOrWhiteSpace(nombre)) nombre = "evidencia";

        var evidencia = new EvidenciaEntregaTransporte
        {
            RecepcionTiendaId = recepcionId.Value,
            NombreArchivo = nombre[..Math.Min(nombre.Length, 170)] + extension,
            TipoContenido = tipo,
            Contenido = contenido,
            TamanoBytes = contenido.Length,
            CreadoPorUsuarioId = UsuarioActual()
        };
        db.EvidenciaEntregaTransporte.Add(evidencia);
        await db.SaveChangesAsync(ct);

        return StatusCode(201, new EvidenciaEntregaDto(evidencia.Id, evidencia.NombreArchivo,
            evidencia.TamanoBytes, evidencia.FechaCreacion));
    }

    [HttpGet("evidencias/{archivoId:int}")]
    public async Task<IActionResult> Descargar(int id, int archivoId, CancellationToken ct)
    {
        var evidencia = await EvidenciasDelViaje(id).AsNoTracking().Where(x => x.Id == archivoId)
            .Select(x => new { x.Contenido, x.TipoContenido, x.NombreArchivo }).SingleOrDefaultAsync(ct);
        if (evidencia is null) return NotFound(new { mensaje = "No se encontró la evidencia de este viaje." });

        Response.Headers["Cache-Control"] = "private, no-store";
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(evidencia.Contenido, evidencia.TipoContenido, evidencia.NombreArchivo);
    }

    [HttpGet("flete")]
    public async Task<IActionResult> ConsultarFlete(int id, CancellationToken ct)
    {
        if (!await ExisteViaje(id, ct))
            return NotFound(new { mensaje = "El viaje no existe." });

        var flete = await db.FleteTransporte.AsNoTracking().SingleOrDefaultAsync(x => x.IdProgramacionTransporte == id, ct);
        var monedas = await db.Moneda.AsNoTracking()
            .Where(x => x.Habilitada)
            .OrderByDescending(x => x.EsMonedaBase).ThenBy(x => x.MonedaCodigo)
            .Select(x => new { Codigo = x.MonedaCodigo, x.Nombre })
            .ToListAsync(ct);

        return Ok(new { Flete = flete is null ? null : Datos(flete), Monedas = monedas });
    }

    [HttpPut("flete")]
    public async Task<IActionResult> GuardarFlete(int id, GuardarFleteDto datos, CancellationToken ct)
    {
        if (!await ExisteViaje(id, ct))
            return NotFound(new { mensaje = "El viaje no existe." });

        var moneda = datos.MonedaCodigo.Trim().ToUpperInvariant();
        if (!await db.Moneda.AnyAsync(x => x.MonedaCodigo == moneda && x.Habilitada, ct))
            return BadRequest(new { mensaje = "Selecciona una moneda habilitada." });

        if (decimal.Round(datos.Importe, 2) != datos.Importe)
            return BadRequest(new { mensaje = "El importe admite hasta dos decimales." });

        var flete = await db.FleteTransporte.SingleOrDefaultAsync(x => x.IdProgramacionTransporte == id, ct);
        if (flete is null)
        {
            if (datos.Version is not null) return FleteModificado();

            flete = new FleteTransporte { IdProgramacionTransporte = id, CreadoPorUsuarioId = UsuarioActual() };
            db.FleteTransporte.Add(flete);
        }
        else
        {
            if (datos.Version is null || !flete.RowVersion.AsSpan().SequenceEqual(datos.Version))
                return FleteModificado();

            flete.FechaModificacion = DateTime.UtcNow;
            flete.ModificadoPorUsuarioId = UsuarioActual();
        }

        flete.Importe = datos.Importe;
        flete.MonedaCodigo = moneda;
        flete.Referencia = datos.Referencia?.Trim();
        flete.Observacion = datos.Observacion?.Trim();

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return FleteModificado();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return FleteModificado();
        }

        return Ok(Datos(flete));
    }

    private Task<bool> ExisteViaje(int id, CancellationToken ct) =>
        db.ProgramacionTransporte.AnyAsync(x => x.Habilitado && x.IdProgramacionTransporte == id, ct);

    private IQueryable<RecepcionTienda> RecepcionesDelViaje(int id) =>
        db.RecepcionTienda.Where(x => x.Habilitado && x.PedidoReposicion.Habilitado
            && x.PedidoReposicion.ProgramacionTransporteId == id
            && x.PedidoReposicion.ProgramacionTransporte!.Habilitado);

    private IQueryable<EvidenciaEntregaTransporte> EvidenciasDelViaje(int id)
    {
        var recepciones = RecepcionesDelViaje(id);
        return db.EvidenciaEntregaTransporte.Where(x => x.Habilitado
            && recepciones.Any(r => r.Id == x.RecepcionTiendaId));
    }

    private int? UsuarioActual() =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var usuarioId) ? usuarioId : null;

    private ConflictObjectResult FleteModificado() =>
        Conflict(new { mensaje = "El flete cambió. Actualiza los datos antes de volver a guardar." });

    private static FleteDto Datos(FleteTransporte flete) =>
        new(flete.Importe, flete.MonedaCodigo, flete.Referencia, flete.Observacion, flete.RowVersion);

    private static (string? Tipo, string Extension) IdentificarArchivo(ReadOnlySpan<byte> archivo)
    {
        if (archivo.StartsWith("%PDF-"u8)) return ("application/pdf", ".pdf");
        if (archivo.StartsWith(new byte[] { 0xFF, 0xD8, 0xFF })) return ("image/jpeg", ".jpg");
        if (archivo.StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })) return ("image/png", ".png");
        return (null, string.Empty);
    }
}

public sealed record EvidenciaEntregaDto(int Id, string NombreArchivo, int TamanoBytes, DateTime FechaCreacion);

public sealed record FleteDto(decimal Importe, string MonedaCodigo, string? Referencia, string? Observacion, byte[] Version);

public sealed record GuardarFleteDto(
    [Range(typeof(decimal), "0.01", "9999999999999999.99")] decimal Importe,
    [Required, StringLength(3, MinimumLength = 3)] string MonedaCodigo,
    [MaxLength(120)] string? Referencia,
    [MaxLength(300)] string? Observacion,
    byte[]? Version);

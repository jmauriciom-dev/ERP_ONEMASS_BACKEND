using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;

namespace ERP_ONEMASS_BACKEND.Servicios.Seguridad;

public sealed record EventoAuditoriaSeguridad(
    Guid EventoId,
    DateTime FechaHoraUtc,
    string TipoOperacion,
    int? UsuarioIdAfectado,
    string CorreoAfectado,
    int? ActorUsuarioId,
    string? ActorTecnico,
    string Ambiente,
    string Motivo,
    string Resultado,
    int SesionesRevocadas,
    string? Detalle = null,
    string? DireccionIp = null,
    bool? CerrarSesiones = null,
    bool? DebeCambiarContrasena = null);

public interface IAuditoriaSeguridadService
{
    Task RegistrarAsync(EventoAuditoriaSeguridad evento, CancellationToken cancellationToken = default);
    IReadOnlyList<EventoAuditoriaSeguridad> ObtenerEventosRecientes();
}

public sealed class AuditoriaSeguridadService : IAuditoriaSeguridadService
{
    private const int MaxEventosEnMemoria = 200;
    private static readonly JsonSerializerOptions JsonOpciones = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly ILogger<AuditoriaSeguridadService> _logger;
    private readonly string _rutaBitacora;
    private readonly SemaphoreSlim _lockArchivo = new(1, 1);
    private readonly ConcurrentQueue<EventoAuditoriaSeguridad> _eventosMemoria = new();

    public AuditoriaSeguridadService(
        ILogger<AuditoriaSeguridadService> logger,
        IConfiguration? configuracion = null)
    {
        _logger = logger;
        var configurada = configuracion?["Seguridad:RutaBitacoraAuditoria"];
        if (!string.IsNullOrWhiteSpace(configurada))
        {
            _rutaBitacora = configurada.Trim();
        }
        else
        {
            var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var baseDir = string.IsNullOrWhiteSpace(localAppData) ? Path.GetTempPath() : localAppData;
            _rutaBitacora = Path.Combine(baseDir, "ERP_ONEMASS", "auditoria", "seguridad-recuperacion.jsonl");
        }
    }

    public async Task RegistrarAsync(EventoAuditoriaSeguridad evento, CancellationToken cancellationToken = default)
    {
        _eventosMemoria.Enqueue(evento);
        while (_eventosMemoria.Count > MaxEventosEnMemoria && _eventosMemoria.TryDequeue(out _))
        {
        }

        _logger.LogInformation(
            "AUDITORIA_SEGURIDAD EventoId={EventoId} Operacion={TipoOperacion} Resultado={Resultado} UsuarioId={UsuarioId} Correo={Correo} ActorUsuarioId={ActorUsuarioId} ActorTecnico={ActorTecnico} Ambiente={Ambiente} SesionesRevocadas={SesionesRevocadas} DireccionIp={DireccionIp} CerrarSesiones={CerrarSesiones} DebeCambiarContrasena={DebeCambiarContrasena} Motivo={Motivo}",
            evento.EventoId,
            evento.TipoOperacion,
            evento.Resultado,
            evento.UsuarioIdAfectado,
            evento.CorreoAfectado,
            evento.ActorUsuarioId,
            evento.ActorTecnico ?? "N/A",
            evento.Ambiente,
            evento.SesionesRevocadas,
            evento.DireccionIp ?? "N/A",
            evento.CerrarSesiones?.ToString() ?? "N/A",
            evento.DebeCambiarContrasena?.ToString() ?? "N/A",
            evento.Motivo);

        try
        {
            var dir = Path.GetDirectoryName(_rutaBitacora);
            if (!string.IsNullOrWhiteSpace(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var linea = JsonSerializer.Serialize(evento, JsonOpciones) + Environment.NewLine;
            await _lockArchivo.WaitAsync(cancellationToken);
            try
            {
                await File.AppendAllTextAsync(_rutaBitacora, linea, Encoding.UTF8, cancellationToken);
            }
            finally
            {
                _lockArchivo.Release();
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(
                ex,
                "No fue posible escribir la bitácora de auditoría en disco ({Ruta}), el evento {EventoId} quedó en el log estructurado.",
                _rutaBitacora,
                evento.EventoId);
        }
    }

    public IReadOnlyList<EventoAuditoriaSeguridad> ObtenerEventosRecientes() => _eventosMemoria.ToArray();
}

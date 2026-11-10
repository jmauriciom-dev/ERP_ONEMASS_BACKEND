namespace ERP_ONEMASS_BACKEND.Models.DTOs.Integraciones
{
    public record DocumentoProveedorRecibidoRespuestaDto(
        long DocumentoProveedorRecibidoId,
        string EstadoProcesamiento,
        DateTime FechaRecepcionUtc,
        string NombreArchivo,
        long TamanoBytes,
        string HashSha256,
        string IdempotencyKey,
        string CanalRecepcion,
        string Mensaje
    );
}
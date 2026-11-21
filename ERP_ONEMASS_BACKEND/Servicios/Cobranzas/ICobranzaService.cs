using ERP_ONEMASS_BACKEND.Models.DTOs.Cobranzas;

namespace ERP_ONEMASS_BACKEND.Servicios.Cobranzas;

public interface ICobranzaService
{
    Task<CobranzaClienteDto> RegistrarAsync(RegistrarCobranzaDto dto, int usuarioId, CancellationToken cancellationToken = default);
    Task<CobranzaClienteDto> ConfirmarAsync(long cobranzaId, ConfirmarCobranzaDto dto, int usuarioId, CancellationToken cancellationToken = default);
    Task<CobranzaClienteDto> AplicarAsync(long cobranzaId, AplicarCobranzaDto dto, int usuarioId, CancellationToken cancellationToken = default);
    Task<List<CobranzaClienteDto>> ListarAsync(int? sucursalId = null, int? clienteId = null, string? estado = null, CancellationToken cancellationToken = default);
    Task<CobranzaClienteDto?> ObtenerPorIdAsync(long cobranzaId, CancellationToken cancellationToken = default);
    Task<List<AplicacionCobranzaDto>> ListarAplicacionesAsync(long cobranzaId, CancellationToken cancellationToken = default);
}

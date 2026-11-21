using ERP_ONEMASS_BACKEND.Models.DTOs.CuentasPorCobrar;

namespace ERP_ONEMASS_BACKEND.Servicios.CuentasPorCobrar;

public interface ICuentaPorCobrarService
{
    Task<CuentaPorCobrarDetalleDto> GenerarDesdeComprobanteAsync(long comprobanteVentaId, int usuarioId, CancellationToken cancellationToken = default);
    Task<List<CuentaPorCobrarListaDto>> ListarAsync(int? sucursalId = null, int? clienteId = null, string? estado = null, CancellationToken cancellationToken = default);
    Task<CuentaPorCobrarDetalleDto?> ObtenerPorIdAsync(long cuentaPorCobrarId, CancellationToken cancellationToken = default);
    Task<List<MovimientoCuentaPorCobrarDto>> ListarMovimientosAsync(long cuentaPorCobrarId, CancellationToken cancellationToken = default);
}

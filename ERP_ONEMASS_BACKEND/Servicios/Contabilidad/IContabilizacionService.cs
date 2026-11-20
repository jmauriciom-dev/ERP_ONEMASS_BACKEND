namespace ERP_ONEMASS_BACKEND.Servicios.Contabilidad;

public interface IContabilizacionService
{
    Task<ResultadoMotorContableDto> GenerarAsientoAsync(
        ComandoContabilizacion comando,
        CancellationToken cancellationToken = default);
}

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Maestros
{
    public record CuentaBancariaListaDto(
        int CuentaBancariaId,
        int EntidadBancariaId,
        string EntidadBancariaNombre,
        string MonedaCodigo,
        string MonedaNombre,
        string NumeroCuenta,
        string? CodigoCuentaInterbancario,
        string Titular,
        string TipoCuentaCodigo,
        decimal LimiteOperacion,
        bool PermitePagos,
        bool Habilitado
    );
}
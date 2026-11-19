namespace ERP_ONEMASS_BACKEND.Models.DTOs.Maestros
{
    public record CuentaBancariaListaDto(
        int CuentaBancariaId,
        int EntidadBancariaId,
        string EntidadBancariaNombre,
        string MonedaCodigo,
        string MonedaNombre,
        string NumeroCuentaEnmascarado,
        string? CciEnmascarado,
        string Titular,
        string TipoCuentaCodigo,
        decimal LimiteOperacion,
        bool PermitePagos,
        bool Habilitado,
        string RowVersion
    );
}
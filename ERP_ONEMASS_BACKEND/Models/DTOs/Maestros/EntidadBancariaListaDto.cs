namespace ERP_ONEMASS_BACKEND.Models.DTOs.Maestros
{
    public record EntidadBancariaListaDto(
        int EntidadBancariaId,
        string Codigo,
        string Nombre,
        string? Ruc,
        string? CodigoSbs,
        bool Habilitado
    );
}
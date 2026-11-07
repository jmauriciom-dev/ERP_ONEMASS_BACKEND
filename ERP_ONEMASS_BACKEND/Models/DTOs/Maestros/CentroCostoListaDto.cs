namespace ERP_ONEMASS_BACKEND.Models.DTOs.Maestros
{
    public record CentroCostoListaDto(
        int CentroCostoId,
        string Codigo,
        string Nombre,
        string? Descripcion,
        int? CentroCostoPadreId,
        bool Habilitado
    );
}
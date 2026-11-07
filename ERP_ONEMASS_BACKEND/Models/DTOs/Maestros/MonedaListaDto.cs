namespace ERP_ONEMASS_BACKEND.Models.DTOs.Maestros
{
    public record MonedaListaDto(
        string MonedaCodigo,
        string Nombre,
        string Simbolo,
        bool EsMonedaBase,
        bool Habilitada
    );
}
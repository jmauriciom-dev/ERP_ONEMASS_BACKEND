namespace ERP_ONEMASS_BACKEND.Models.DTOs.Maestros
{
    public record CuentaContableListaDto(
        int CuentaContableId,
        string Codigo,
        string Nombre,
        string NaturalezaCodigo,
        bool PermiteMovimiento,
        bool Habilitado
    );
}
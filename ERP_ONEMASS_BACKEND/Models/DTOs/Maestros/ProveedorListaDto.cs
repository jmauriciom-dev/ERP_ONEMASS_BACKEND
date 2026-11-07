namespace ERP_ONEMASS_BACKEND.Models.DTOs.Maestros
{
    public record ProveedorListaDto
(
        int ProveedorId,
        string Ruc,
        string RazonSocial,
        string? NombreComercial,
        string? Correo,
        string? Telefono,
        string? Direccion,
        string MonedaCodigo,
        string MonedaNombre,
        int CondicionPagoDias,
        string Estado,
        bool Habilitado
    );
}

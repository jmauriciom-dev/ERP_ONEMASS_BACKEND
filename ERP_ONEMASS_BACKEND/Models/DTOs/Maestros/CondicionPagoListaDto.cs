namespace ERP_ONEMASS_BACKEND.Models.DTOs.Maestros
{
    public record CondicionPagoListaDto(
        int CondicionPagoId,
        string Codigo,
        string Nombre,
        short DiasCredito,
        bool EsContado,
        bool PermiteCuotas,
        short? CantidadCuotas,
        bool Habilitado
    );
}
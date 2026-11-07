namespace ERP_ONEMASS_BACKEND.Models.DTOs.Maestros
{
    public record TipoComprobanteListaDto(
        string TipoComprobanteCodigo,
        string Nombre,
        string? CodigoSunat,
        bool IncrementaDeuda,
        bool DisminuyeDeuda,
        bool RequiereSerie,
        bool Habilitado
    );
}
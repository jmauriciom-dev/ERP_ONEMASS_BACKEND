namespace ERP_ONEMASS_BACKEND.Models.DTOs.Maestros
{
    public record TipoCambioListaDto(
        long TipoCambioId,
        DateOnly Fecha,
        string MonedaOrigenCodigo,
        string MonedaDestinoCodigo,
        decimal TasaCompra,
        decimal TasaVenta,
        string Fuente
    );
}
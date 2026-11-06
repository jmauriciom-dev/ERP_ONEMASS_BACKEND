namespace ERP_ONEMASS_BACKEND.Models.Dtos;

public class ComprobanteRegistradoDto
{
    public int RecepcionId { get; set; }
    public string SerieNumero { get; set; } = "";
    public string RucProveedor { get; set; } = "";
    public string FechaEmision { get; set; } = "";
    public decimal? Importe { get; set; }
    public string Mensaje { get; set; } = "";
    public List<ItemDto> Items { get; set; } = new();

    public class ItemDto
    {
        public string Sku { get; set; } = "";
        public string Producto { get; set; } = "";
        public int CantidadFacturada { get; set; }
    }
}
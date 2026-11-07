namespace ERP_ONEMASS_BACKEND.Models.Dtos;

public class RecepcionDto
{
    public int Id { get; set; }
    public string NumeroOC { get; set; } = "";
    public string Proveedor { get; set; } = "";
    public string Placa { get; set; } = "";
    public string Transportista { get; set; } = "";
    public DateTime FechaLlegada { get; set; }
    public string Estado { get; set; } = "";
    public List<ItemDto> Items { get; set; } = new();

    public class ItemDto
    {
        public string Sku { get; set; } = "";
        public string Producto { get; set; } = "";
        public int CantidadOC { get; set; }
    }
}
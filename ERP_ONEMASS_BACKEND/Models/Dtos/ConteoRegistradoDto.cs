namespace ERP_ONEMASS_BACKEND.Models.Dtos;

public class ConteoRegistradoDto
{
    public int RecepcionId { get; set; }
    public bool Completo { get; set; }
    public string Mensaje { get; set; } = "";
    public List<ItemDto> Items { get; set; } = new();

    public class ItemDto
    {
        public string Sku { get; set; } = "";
        public string Producto { get; set; } = "";
        public int? CantidadContada { get; set; }
    }
}
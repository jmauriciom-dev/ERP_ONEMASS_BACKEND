namespace ERP_ONEMASS_BACKEND.Models.Dtos;

public class InspeccionRegistradaDto
{
    public int RecepcionId { get; set; }
    public bool Completa { get; set; }
    public string Mensaje { get; set; } = "";
    public List<ItemDto> Items { get; set; } = new();

    public class ItemDto
    {
        public int PrioridadFefo { get; set; }
        public string Sku { get; set; } = "";
        public string Producto { get; set; } = "";
        public string Lote { get; set; } = "";
        public string FechaVencimiento { get; set; } = "";
        public int DiasRestantes { get; set; }
        public int VidaUtilPct { get; set; }
    }
}
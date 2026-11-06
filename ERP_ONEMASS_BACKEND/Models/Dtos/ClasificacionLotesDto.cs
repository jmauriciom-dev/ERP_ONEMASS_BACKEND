namespace ERP_ONEMASS_BACKEND.Models.Dtos;

public class ClasificacionLotesDto
{
    public int RecepcionId { get; set; }
    public bool TodosAprobados { get; set; }
    public int LotesBloqueados { get; set; }
    public string Mensaje { get; set; } = "";
    public List<LoteDto> Lotes { get; set; } = new();

    public class LoteDto
    {
        public string Sku { get; set; } = "";
        public string Producto { get; set; } = "";
        public string Lote { get; set; } = "";
        public string FechaVencimiento { get; set; } = "";
        public int DiasRestantes { get; set; }
        public int VidaUtilPct { get; set; }
        public string Resultado { get; set; } = "";
        public string Fefo { get; set; } = "";
    }
}
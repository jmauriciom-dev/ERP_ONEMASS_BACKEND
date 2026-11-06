namespace ERP_ONEMASS_BACKEND.Models.Dtos;

public class ComprobanteValidadoDto
{
    public int RecepcionId { get; set; }
    public string Resultado { get; set; } = "";
    public int TotalExceso { get; set; }
    public string Mensaje { get; set; } = "";
    public List<FilaDto> Filas { get; set; } = new();

    public class FilaDto
    {
        public string Sku { get; set; } = "";
        public string Producto { get; set; } = "";
        public int CantidadFacturada { get; set; }
        public int CantidadGuia { get; set; }
        public int CantidadContada { get; set; }
        public int CantidadOC { get; set; }
        public string Cotejo { get; set; } = "";
        public string ControlOC { get; set; } = "";
        public int Exceso { get; set; }
    }
}
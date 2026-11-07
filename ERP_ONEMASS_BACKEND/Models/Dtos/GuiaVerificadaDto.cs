namespace ERP_ONEMASS_BACKEND.Models.Dtos;

public class GuiaVerificadaDto
{
    public int RecepcionId { get; set; }
    public string Guia { get; set; } = "";
    public string EstadoGuia { get; set; } = "";
    public string Mensaje { get; set; } = "";
    public bool DocumentosConformes { get; set; }
    public List<FilaCotejoDto> Cotejo { get; set; } = new();

    public class FilaCotejoDto
    {
        public string Sku { get; set; } = "";
        public string Producto { get; set; } = "";
        public int CantidadOC { get; set; }
        public int CantidadGuia { get; set; }
        public int Diferencia { get; set; }
        public string Estado { get; set; } = "";
    }
}
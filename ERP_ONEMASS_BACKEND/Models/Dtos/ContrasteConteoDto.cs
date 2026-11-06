namespace ERP_ONEMASS_BACKEND.Models.Dtos;

public class ContrasteConteoDto
{
    public int RecepcionId { get; set; }
    public bool ConteoConforme { get; set; }
    public string Mensaje { get; set; } = "";
    public List<FilaDto> Filas { get; set; } = new();

    public class FilaDto
    {
        public string Sku { get; set; } = "";
        public string Producto { get; set; } = "";
        public int CantidadGuia { get; set; }
        public int CantidadContada { get; set; }
        public int Diferencia { get; set; }
        public string Estado { get; set; } = "";
    }
}
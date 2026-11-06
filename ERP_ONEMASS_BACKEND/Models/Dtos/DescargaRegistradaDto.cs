namespace ERP_ONEMASS_BACKEND.Models.Dtos;

public class DescargaRegistradaDto
{
    public int RecepcionId { get; set; }
    public string Muelle { get; set; } = "";
    public string HoraInicio { get; set; } = "";
    public string HoraFin { get; set; } = "";
    public int Bultos { get; set; }
    public string Mensaje { get; set; } = "";
}
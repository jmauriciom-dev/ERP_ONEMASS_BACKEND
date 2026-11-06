namespace ERP_ONEMASS_BACKEND.Models.Dtos;

public class DiscrepanciasRegistradasDto
{
    public int RecepcionId { get; set; }
    public bool HayDiscrepancias { get; set; }
    public bool RequiereEvidencia { get; set; }
    public bool EvidenciaRegistrada { get; set; }
    public string Mensaje { get; set; } = "";
    public List<DiscrepanciaDto> Discrepancias { get; set; } = new();
    public List<ItemIngresoDto> ItemsIngreso { get; set; } = new();
}
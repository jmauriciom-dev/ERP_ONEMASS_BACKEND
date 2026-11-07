namespace ERP_ONEMASS_BACKEND.Models.Dtos;

public class ItemIngresoDto
{
    public string Sku { get; set; } = "";
    public string Producto { get; set; } = "";
    public string Lote { get; set; } = "";
    public int CantidadOC { get; set; }
    public int? CantidadContada { get; set; }
    public int CantidadAceptada { get; set; }
    public string Estado { get; set; } = "";
    public string Motivo { get; set; } = "";
}
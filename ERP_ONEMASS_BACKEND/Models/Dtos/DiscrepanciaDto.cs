namespace ERP_ONEMASS_BACKEND.Models.Dtos;

public class DiscrepanciaDto
{
    public string Etapa { get; set; } = "";
    public string Sku { get; set; } = "";
    public string Producto { get; set; } = "";
    public string Tipo { get; set; } = "";
    public int Cantidad { get; set; }
    public string Detalle { get; set; } = "";
}
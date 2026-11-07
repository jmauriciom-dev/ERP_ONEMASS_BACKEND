using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Entidades;

public class Producto
{
    public int Id { get; set; }
    [MaxLength(20)] public string Sku { get; set; } = "";
    [MaxLength(150)] public string Nombre { get; set; } = "";
    public int VidaUtilTotalDias { get; set; }
}
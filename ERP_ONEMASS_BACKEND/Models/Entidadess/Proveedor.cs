using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Entidades;

public class Proveedor
{
    public int Id { get; set; }
    [MaxLength(11)] public string Ruc { get; set; } = "";
    [MaxLength(150)] public string RazonSocial { get; set; } = "";
}
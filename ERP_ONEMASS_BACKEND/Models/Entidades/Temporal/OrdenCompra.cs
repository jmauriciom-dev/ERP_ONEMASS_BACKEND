using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Enumeraciones;

namespace ERP_ONEMASS_BACKEND.Models.Entidades;

public class OrdenCompra
{
    public long Id { get; set; }   
    [MaxLength(30)] public string Numero { get; set; } = "";
}
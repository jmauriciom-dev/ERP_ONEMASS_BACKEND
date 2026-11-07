using ERP_ONEMASS_BACKEND.Models.Entidades;
using System.ComponentModel.DataAnnotations;

public class OrdenIngreso
{
    public int Id { get; set; }
    public long RecepcionId { get; set; }   
    public Recepcion Recepcion { get; set; } = null!;

    [MaxLength(20)] public string Numero { get; set; } = "";
    public DateTime Fecha { get; set; }
    [MaxLength(60)] public string AlmacenDestino { get; set; } = "";
    [MaxLength(100)] public string AutorizadoPor { get; set; } = "";
}
using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Entidades;

public class OrdenIngreso
{
    public int Id { get; set; }
    public int RecepcionId { get; set; }
    public Recepcion Recepcion { get; set; } = null!;

    [MaxLength(20)] public string Numero { get; set; } = "";
    public DateTime Fecha { get; set; }
    [MaxLength(60)] public string AlmacenDestino { get; set; } = "";
    [MaxLength(100)] public string AutorizadoPor { get; set; } = "";
}
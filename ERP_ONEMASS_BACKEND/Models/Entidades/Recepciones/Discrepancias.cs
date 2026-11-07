using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Enumeraciones;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
namespace ERP_ONEMASS_BACKEND.Models.Entidades;

public class Discrepancias
{
    public int Id { get; set; }
    public long RecepcionId { get; set; }
    public Recepcion Recepcion { get; set; } = null!;

    [MaxLength(10)] public string Etapa { get; set; } = "";
    public int? ProductoId { get; set; }
    public Producto? Producto { get; set; }
    public TipoDiscrepancia Tipo { get; set; }
    public int Cantidad { get; set; }
    [MaxLength(300)] public string Detalle { get; set; } = "";
}
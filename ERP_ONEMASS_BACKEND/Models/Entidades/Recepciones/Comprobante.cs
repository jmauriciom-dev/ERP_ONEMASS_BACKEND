using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Enumeraciones;

namespace ERP_ONEMASS_BACKEND.Models.Entidades;

public class Comprobante
{
    public int Id { get; set; }
    public long RecepcionId { get; set; }
    public Recepcion Recepcion { get; set; } = null!;

    [MaxLength(30)] public string SerieNumero { get; set; } = "";
    [MaxLength(11)] public string RucProveedor { get; set; } = "";
    public DateOnly FechaEmision { get; set; }
    public decimal? Importe { get; set; }
    public ResultadoComprobante Resultado { get; set; } = ResultadoComprobante.Pendiente;
    public bool RefacturacionSolicitada { get; set; }
}

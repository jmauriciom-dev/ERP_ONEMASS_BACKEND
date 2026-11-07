using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Enumeraciones;

namespace ERP_ONEMASS_BACKEND.Models.Entidades;

public class InspeccionLote
{
    public int Id { get; set; }
    public long RecepcionDetalleId { get; set; }
    public RecepcionDetalle RecepcionDetalle { get; set; } = null!;

    [MaxLength(30)] public string Lote { get; set; } = "";
    public DateOnly FechaVencimiento { get; set; }
    public bool EmpaqueIntegro { get; set; }
    public bool SinDanos { get; set; }
    public decimal? VidaUtilPct { get; set; }
    public ResultadoLote Resultado { get; set; } = ResultadoLote.Pendiente;
}
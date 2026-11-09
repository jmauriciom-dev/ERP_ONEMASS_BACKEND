using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Enumeraciones;

namespace ERP_ONEMASS_BACKEND.Models.Entidades;

public class InspeccionLote : EntidadAuditable
{
    public long Id { get; set; }

    public long RecepcionDetalleId { get; set; }
    public RecepcionDetalle RecepcionDetalle { get; set; } = null!;

    // Lote oficial (Maestros, de Deisler). Se asigna al aprobar el lote.
    public int? LoteId { get; set; }
    public Lote? Lote { get; set; }

    // Lo que capturó el operario en el muelle
    [Required, MaxLength(50)]
    public string CodigoLote { get; set; } = string.Empty;
    public DateOnly? FechaFabricacion { get; set; }
    public DateOnly FechaVencimiento { get; set; }

    [Column(TypeName = "decimal(18,3)")]
    public decimal CantidadLote { get; set; }

    [Column(TypeName = "decimal(18,3)")]
    public decimal CantidadDanada { get; set; }

    // PO.02.03.01 Inspeccionar calidad
    public bool EmpaqueIntegro { get; set; }
    public bool SinDanos { get; set; }

    [MaxLength(300)]
    public string? ObservacionCalidad { get; set; }

    // PO.02.03.02 Verificar vencimiento (FEFO)
    public int DiasParaVencer { get; set; }

    [Column(TypeName = "decimal(5,2)")]
    public decimal? VidaUtilPct { get; set; }

    /// <summary>1 = sale primero. Se calcula por fecha de vencimiento.</summary>
    public int? PrioridadFefo { get; set; }

    // PO.02.03.03 Clasificar lote
    public ResultadoLote Resultado { get; set; } = ResultadoLote.Pendiente;

    [MaxLength(300)]
    public string? MotivoResultado { get; set; }

    /// <summary>Vida útil mínima que se aplicó al clasificar (regla vigente).</summary>
    [Column(TypeName = "decimal(5,2)")]
    public decimal VidaUtilMinimaPct { get; set; } = 50m;

    // Trazabilidad
    public DateTime? FechaInspeccion { get; set; }
    public int? InspeccionadoPorUsuarioId { get; set; }
    public Usuario? InspeccionadoPor { get; set; }
}
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;

namespace ERP_ONEMASS_BACKEND.Models.Entidades;


public class OrdenIngresoDetalle : EntidadAuditable
{
    public long Id { get; set; }

    public long OrdenIngresoId { get; set; }
    public OrdenIngreso OrdenIngreso { get; set; } = null!;

    public int NumeroLinea { get; set; }

    public long RecepcionDetalleId { get; set; }
    public RecepcionDetalle RecepcionDetalle { get; set; } = null!;

    public int ProductoId { get; set; }
    public Producto Producto { get; set; } = null!;

    // Lote oficial (Maestros). Puede ser nulo hasta que Inventario lo cree.
    public int? LoteId { get; set; }
    public Lote? Lote { get; set; }

    [Required, MaxLength(50)]
    public string CodigoLote { get; set; } = string.Empty;
    public DateOnly FechaVencimiento { get; set; }

    /// <summary>1 = sale primero (FEFO).</summary>
    public int? PrioridadFefo { get; set; }

    [Column(TypeName = "decimal(18,3)")]
    public decimal CantidadAceptada { get; set; }

    /// <summary>Precio de la OC (manda la OC). Lo usa Inventario para el Kardex.</summary>
    [Column(TypeName = "decimal(18,4)")]
    public decimal CostoUnitario { get; set; }

    [MaxLength(300)]
    public string? Observacion { get; set; }
}
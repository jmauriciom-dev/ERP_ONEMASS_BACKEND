using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Enumeraciones;

namespace ERP_ONEMASS_BACKEND.Models.Entidades;

public class RecepcionDetalle : EntidadAuditable
{
    public long Id { get; set; }

    public long RecepcionId { get; set; }
    public Recepcion Recepcion { get; set; } = null!;

    public int NumeroLinea { get; set; }

    public long OrdenCompraDetalleId { get; set; }
    public OrdenCompraDetalle OrdenCompraDetalle { get; set; } = null!;

    public int ProductoId { get; set; }
    public Producto Producto { get; set; } = null!;

    /// <summary>Saldo pendiente de la OC al momento de recibir.</summary>
    [Column(TypeName = "decimal(18,3)")]
    public decimal CantidadOC { get; set; }

    [Column(TypeName = "decimal(18,3)")]
    public decimal CantidadGuia { get; set; }

    [Column(TypeName = "decimal(18,3)")]
    public decimal? CantidadContada { get; set; }

    public EstadoConteo EstadoConteo { get; set; } = EstadoConteo.Pendiente;

    [Column(TypeName = "decimal(18,3)")]
    public decimal? CantidadAceptada { get; set; }

    /// <summary>Mercadería dañada o devuelta.</summary>
    [Column(TypeName = "decimal(18,3)")]
    public decimal? CantidadRechazada { get; set; }

    /// <summary>Precio de la OC al recibir (manda la OC).</summary>
    [Column(TypeName = "decimal(18,4)")]
    public decimal PrecioUnitarioOC { get; set; }

    [MaxLength(250)]
    public string? Observacion { get; set; }

    public List<InspeccionLote> Inspecciones { get; set; } = new();
}
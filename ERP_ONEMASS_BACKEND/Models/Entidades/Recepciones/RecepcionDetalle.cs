using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ERP_ONEMASS_BACKEND.Models.Enumeraciones;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;

namespace ERP_ONEMASS_BACKEND.Models.Entidades;

public class RecepcionDetalle
{
    public long Id { get; set; }

    public long RecepcionId { get; set; }
    public Recepcion Recepcion { get; set; } = null!;

    public int NumeroLinea { get; set; }

    public long OrdenCompraDetalleId { get; set; }
    public OrdenCompraDetalle OrdenCompraDetalle { get; set; } = null!;

    public int ProductoId { get; set; }
    public Producto Producto { get; set; } = null!;

    [Column(TypeName = "decimal(18,3)")]
    public decimal CantidadOC { get; set; } 

    [Column(TypeName = "decimal(18,3)")]
    public decimal CantidadGuia { get; set; } 

    [Column(TypeName = "decimal(18,3)")]
    public decimal? CantidadContada { get; set; } 

    public EstadoConteo EstadoConteo { get; set; } = EstadoConteo.Pendiente;

    [Column(TypeName = "decimal(18,3)")]
    public decimal? CantidadAceptada { get; set; } 

    [Column(TypeName = "decimal(18,3)")]
    public decimal? CantidadRechazada { get; set; } // Mercadería dañada / devuelta

    [Column(TypeName = "decimal(18,4)")] 
    public decimal PrecioUnitarioOC { get; set; }

    [MaxLength(250)]
    public string? Observacion { get; set; }

    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
    public int CreadoPorUsuarioId { get; set; }
    public DateTime? FechaModificacion { get; set; }
    public int? ModificadoPorUsuarioId { get; set; }

    [Timestamp]
    public byte[] RowVersion { get; set; } = null!; // Evita colisiones si dos operarios cuentan la misma línea

    public List<InspeccionLote> Inspecciones { get; set; } = new();
}

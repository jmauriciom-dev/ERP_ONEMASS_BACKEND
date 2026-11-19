using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;

public class PrecioProveedorProducto : EntidadAuditable
{
    [Key]
    public int Id { get; set; }
    public int ProveedorId { get; set; }
    public int ProductoId { get; set; }
    [Column(TypeName = "decimal(18,2)")]
    public decimal PrecioUnitario { get; set; }
    [MaxLength(3)]
    public string MonedaCodigo { get; set; } = "PEN";
    public int PlazoEntregaDias { get; set; }
    [MaxLength(30)]
    public string Fuente { get; set; } = "REFERENCIAL_DEMO";
    public DateOnly? VigenteHasta { get; set; }

    public Proveedor Proveedor { get; set; } = null!;
    public Producto Producto { get; set; } = null!;
    public Moneda Moneda { get; set; } = null!;
}

using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Costos;
using ERP_ONEMASS_BACKEND.Models.Entidades.Inventario;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Ventas;

public class VentaDetalle : EntidadAuditable
{
    [Key]
    public long VentaDetalleId { get; set; }

    public long VentaId { get; set; }

    public int NumeroLinea { get; set; }

    public int ProductoId { get; set; }

    public int AlmacenId { get; set; }

    [Precision(18, 4)]
    public decimal Cantidad { get; set; }

    [Precision(18, 4)]
    public decimal PrecioUnitario { get; set; }

    [Precision(18, 2)]
    public decimal Descuento { get; set; }

    [Precision(18, 2)]
    public decimal Subtotal { get; set; }

    [Precision(18, 2)]
    public decimal Impuesto { get; set; }

    [Precision(18, 2)]
    public decimal ImporteTotal { get; set; }

    public int? MovimientoInventarioId { get; set; }

    public int? KardexId { get; set; }

    public long? KardexValorizadoId { get; set; }

    public Venta Venta { get; set; } = null!;

    public Producto Producto { get; set; } = null!;

    public Almacen Almacen { get; set; } = null!;

    public MovimientoInventario? MovimientoInventario { get; set; }

    public Kardex? Kardex { get; set; }

    public KardexValorizado? KardexValorizado { get; set; }
}

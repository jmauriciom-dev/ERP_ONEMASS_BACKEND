using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Ventas;

public class Venta : EntidadAuditable
{
    [Key]
    public long VentaId { get; set; }

    [Required, StringLength(30)]
    public string Codigo { get; set; } = string.Empty;

    public int ClienteId { get; set; }

    public int SucursalId { get; set; }

    public int AlmacenId { get; set; }

    public int CondicionPagoId { get; set; }

    [Required, StringLength(3)]
    public string MonedaCodigo { get; set; } = "PEN";

    [Precision(18, 6)]
    public decimal TipoCambio { get; set; } = 1m;

    public DateOnly FechaVenta { get; set; }

    [Precision(18, 2)]
    public decimal Subtotal { get; set; }

    [Precision(18, 2)]
    public decimal Descuento { get; set; }

    [Precision(18, 2)]
    public decimal Impuesto { get; set; }

    [Precision(18, 2)]
    public decimal ImporteTotal { get; set; }

    public bool EsAnticipo { get; set; }

    public EstadoVenta Estado { get; set; } = EstadoVenta.Confirmada;

    [StringLength(300)]
    public string? Observacion { get; set; }

    public long? AsientoCostoVentaId { get; set; }

    public Cliente Cliente { get; set; } = null!;

    public Sucursal Sucursal { get; set; } = null!;

    public Almacen Almacen { get; set; } = null!;

    public CondicionPago CondicionPago { get; set; } = null!;

    public Moneda Moneda { get; set; } = null!;

    public AsientoContable? AsientoCostoVenta { get; set; }

    public ICollection<VentaDetalle> Detalles { get; set; } = [];

    public ICollection<ComprobanteVenta> Comprobantes { get; set; } = [];
}

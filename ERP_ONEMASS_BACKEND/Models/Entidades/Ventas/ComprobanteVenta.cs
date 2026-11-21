using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Ventas;

public class ComprobanteVenta : EntidadAuditable
{
    [Key]
    public long ComprobanteVentaId { get; set; }

    public long VentaId { get; set; }

    public int ClienteId { get; set; }

    public int SucursalId { get; set; }

    public int CondicionPagoId { get; set; }

    [Required, StringLength(10)]
    public string TipoComprobanteCodigo { get; set; } = "FACTURA";

    [Required, StringLength(10)]
    public string Serie { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string Numero { get; set; } = string.Empty;

    public DateOnly FechaEmision { get; set; }

    [Required, StringLength(3)]
    public string MonedaCodigo { get; set; } = "PEN";

    [Precision(18, 6)]
    public decimal TipoCambio { get; set; } = 1m;

    [Precision(18, 2)]
    public decimal Subtotal { get; set; }

    [Precision(18, 2)]
    public decimal Descuento { get; set; }

    [Precision(18, 2)]
    public decimal Impuesto { get; set; }

    [Precision(18, 2)]
    public decimal ImporteTotal { get; set; }

    public EstadoComprobanteVenta Estado { get; set; } = EstadoComprobanteVenta.Emitido;

    /// <summary>
    /// Referencia reservada para notas de crédito/débito en fases futuras.
    /// </summary>
    public long? ComprobanteReferenciaId { get; set; }

    public long? AsientoReconocimientoId { get; set; }

    public Venta Venta { get; set; } = null!;

    public Cliente Cliente { get; set; } = null!;

    public Sucursal Sucursal { get; set; } = null!;

    public CondicionPago CondicionPago { get; set; } = null!;

    public TipoComprobante TipoComprobante { get; set; } = null!;

    public Moneda Moneda { get; set; } = null!;

    public ComprobanteVenta? ComprobanteReferencia { get; set; }

    public AsientoContable? AsientoReconocimiento { get; set; }
}

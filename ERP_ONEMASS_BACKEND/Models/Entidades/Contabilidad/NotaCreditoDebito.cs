using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorCobrar;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Ventas;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;

public class NotaCreditoDebito : EntidadAuditable
{
    [Key]
    public long NotaCreditoDebitoId { get; set; }

    [Required, StringLength(30)]
    public string Codigo { get; set; } = string.Empty;

    [Required, StringLength(10)]
    public string Ambito { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string TipoNota { get; set; } = string.Empty;

    [Required, StringLength(10)]
    public string TipoComprobanteCodigo { get; set; } = string.Empty;

    [Required, StringLength(4)]
    public string CodigoSunatTipoDocumento { get; set; } = string.Empty;

    [Required, StringLength(4)]
    public string CodigoMotivoSunat { get; set; } = string.Empty;

    [Required, StringLength(150)]
    public string DescripcionMotivoSunat { get; set; } = string.Empty;

    [Required, StringLength(10)]
    public string Serie { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string Numero { get; set; } = string.Empty;

    public DateOnly FechaEmision { get; set; }

    public DateOnly FechaContable { get; set; }

    public int SucursalId { get; set; }

    public int? ClienteId { get; set; }

    public int? ProveedorId { get; set; }

    public long? ComprobanteVentaOrigenId { get; set; }

    public long? ComprobanteProveedorOrigenId { get; set; }

    public long? CuentaPorCobrarOrigenId { get; set; }

    public long? CuentaPorPagarOrigenId { get; set; }

    [Required, StringLength(300)]
    public string MotivoSustento { get; set; } = string.Empty;

    [Required, StringLength(3)]
    public string MonedaCodigo { get; set; } = "PEN";

    [Precision(18, 6)]
    public decimal TipoCambio { get; set; } = 1m;

    [Precision(9, 4)]
    public decimal PorcentajeIgv { get; set; } = 18m;

    [Precision(18, 2)]
    public decimal BaseImponible { get; set; }

    [Precision(18, 2)]
    public decimal Igv { get; set; }

    [Precision(18, 2)]
    public decimal ImporteTotal { get; set; }

    [Precision(18, 2)]
    public decimal ImporteAplicado { get; set; }

    [Precision(18, 2)]
    public decimal SaldoDisponible { get; set; }

    [Required, StringLength(20)]
    public string Estado { get; set; } = "BORRADOR";

    public long? AsientoContableId { get; set; }

    public long? AsientoReversionId { get; set; }

    public DateTime? FechaReversionUtc { get; set; }

    [StringLength(300)]
    public string? MotivoReversion { get; set; }

    public TipoComprobante TipoComprobante { get; set; } = null!;
    public Sucursal Sucursal { get; set; } = null!;
    public Cliente? Cliente { get; set; }
    public Proveedor? Proveedor { get; set; }
    public ComprobanteVenta? ComprobanteVentaOrigen { get; set; }
    public ComprobanteProveedor? ComprobanteProveedorOrigen { get; set; }
    public CuentaPorCobrar? CuentaPorCobrarOrigen { get; set; }
    public CuentaPorPagar? CuentaPorPagarOrigen { get; set; }
    public Moneda Moneda { get; set; } = null!;
    public AsientoContable? AsientoContable { get; set; }
    public AsientoContable? AsientoReversion { get; set; }

    public ICollection<NotaCreditoDebitoDetalle> Detalles { get; set; } = [];
    public ICollection<AplicacionNotaCreditoDebito> Aplicaciones { get; set; } = [];
}

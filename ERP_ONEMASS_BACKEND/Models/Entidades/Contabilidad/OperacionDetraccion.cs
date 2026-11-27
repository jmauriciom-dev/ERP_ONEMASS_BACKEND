using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorCobrar;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Ventas;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;

public class OperacionDetraccion : EntidadAuditable
{
    [Key]
    public long OperacionDetraccionId { get; set; }

    [Required, StringLength(30)]
    public string Codigo { get; set; } = string.Empty;

    [Required, StringLength(10)]
    public string Ambito { get; set; } = string.Empty; // COMPRA | VENTA

    public int ParametrizacionDetraccionId { get; set; }

    public long? ComprobanteProveedorId { get; set; }

    public long? ComprobanteVentaId { get; set; }

    public long? CuentaPorPagarId { get; set; }

    public long? CuentaPorCobrarId { get; set; }

    public int? ProveedorId { get; set; }

    public int? ClienteId { get; set; }

    public int SucursalId { get; set; }

    [Required, StringLength(7)]
    public string PeriodoTributario { get; set; } = string.Empty; // YYYY-MM

    public DateOnly FechaOperacion { get; set; }

    [Required, StringLength(3)]
    public string MonedaDocumento { get; set; } = "PEN";

    [Precision(18, 6)]
    public decimal TipoCambio { get; set; } = 1m;

    [Required, StringLength(20)]
    public string BaseCalculoTipo { get; set; } = "IMPORTE_TOTAL";

    [Precision(18, 2)]
    public decimal BaseCalculoSoles { get; set; }

    [Precision(5, 2)]
    public decimal PorcentajeAplicado { get; set; }

    [Precision(18, 2)]
    public decimal ImporteDetraccion { get; set; }

    [Precision(18, 2)]
    public decimal ImporteAplicado { get; set; }

    [Precision(18, 2)]
    public decimal SaldoPendienteAplicar { get; set; }

    [StringLength(40)]
    public string? NumeroConstancia { get; set; }

    [StringLength(50)]
    public string? NumeroOperacionBancaria { get; set; }

    public DateOnly? FechaDeposito { get; set; }

    public int? EntidadBancariaId { get; set; }

    public int? CuentaBancariaId { get; set; }

    [Required, StringLength(20)]
    public string Estado { get; set; } = "CALCULADA";

    public long? AsientoContableId { get; set; }

    public long? AsientoReversionId { get; set; }

    public DateTime? FechaReversionUtc { get; set; }

    [StringLength(300)]
    public string? MotivoReversion { get; set; }

    [StringLength(300)]
    public string? Observacion { get; set; }

    public ParametrizacionDetraccion ParametrizacionDetraccion { get; set; } = null!;
    public ComprobanteProveedor? ComprobanteProveedor { get; set; }
    public ComprobanteVenta? ComprobanteVenta { get; set; }
    public CuentaPorPagar? CuentaPorPagar { get; set; }
    public CuentaPorCobrar? CuentaPorCobrar { get; set; }
    public Proveedor? Proveedor { get; set; }
    public Cliente? Cliente { get; set; }
    public Sucursal Sucursal { get; set; } = null!;
    public EntidadBancaria? EntidadBancaria { get; set; }
    public CuentaBancaria? CuentaBancaria { get; set; }
    public AsientoContable? AsientoContable { get; set; }
    public AsientoContable? AsientoReversion { get; set; }

    public ICollection<AplicacionDetraccion> Aplicaciones { get; set; } = [];
}

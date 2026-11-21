using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Ventas;
using ERP_ONEMASS_BACKEND.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorCobrar;

public class CuentaPorCobrar : EntidadAuditable
{
    [Key]
    public long CuentaPorCobrarId { get; set; }

    [Required, StringLength(30)]
    public string Codigo { get; set; } = string.Empty;

    public int ClienteId { get; set; }

    public long ComprobanteVentaId { get; set; }

    public int SucursalId { get; set; }

    [Required, StringLength(3)]
    public string MonedaCodigo { get; set; } = "PEN";

    [Precision(18, 6)]
    public decimal TipoCambio { get; set; } = 1m;

    public DateOnly FechaRegistro { get; set; }

    public DateOnly FechaVencimiento { get; set; }

    [Precision(18, 2)]
    public decimal ImporteOriginal { get; set; }

    [Precision(18, 2)]
    public decimal ImporteMonedaBase { get; set; }

    [Precision(18, 2)]
    public decimal SaldoPendiente { get; set; }

    public EstadoCuentaPorCobrar Estado { get; set; } = EstadoCuentaPorCobrar.Pendiente;

    public bool Bloqueada { get; set; }

    [StringLength(250)]
    public string? MotivoBloqueo { get; set; }

    public long? AsientoReconocimientoId { get; set; }

    public Cliente Cliente { get; set; } = null!;

    public ComprobanteVenta ComprobanteVenta { get; set; } = null!;

    public Sucursal Sucursal { get; set; } = null!;

    public Moneda Moneda { get; set; } = null!;

    public AsientoContable? AsientoReconocimiento { get; set; }

    public ICollection<CuotaCuentaPorCobrar> Cuotas { get; set; } = [];

    public ICollection<MovimientoCuentaPorCobrar> Movimientos { get; set; } = [];
}

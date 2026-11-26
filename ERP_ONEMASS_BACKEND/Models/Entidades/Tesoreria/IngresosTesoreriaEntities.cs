using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Tesoreria;

public class CategoriaIngreso : EntidadAuditable
{
    [Key]
    public int CategoriaIngresoId { get; set; }

    [Required, StringLength(30)]
    public string Codigo { get; set; } = string.Empty;

    [Required, StringLength(150)]
    public string Nombre { get; set; } = string.Empty;

    public int CuentaContableId { get; set; }

    public bool EsAnticipo { get; set; }

    public CuentaContable CuentaContable { get; set; } = null!;
}

public class IngresoTesoreria : EntidadAuditable
{
    [Key]
    public long IngresoTesoreriaId { get; set; }

    [Required, StringLength(30)]
    public string Codigo { get; set; } = string.Empty;

    public int CategoriaIngresoId { get; set; }

    [Required, StringLength(20)]
    public string TerceroTipo { get; set; } = "OTRO";

    public int? TerceroId { get; set; }

    [StringLength(200)]
    public string? TerceroNombre { get; set; }

    public int SucursalId { get; set; }

    public int? CentroCostoId { get; set; }

    public DateOnly FechaIngreso { get; set; }

    [Required, StringLength(3)]
    public string MonedaCodigo { get; set; } = "PEN";

    [Precision(18, 6)]
    public decimal TipoCambio { get; set; } = 1m;

    [Precision(18, 2)]
    public decimal Importe { get; set; }

    [Required, StringLength(30)]
    public string MedioPagoCodigo { get; set; } = "TRANSFERENCIA";

    public int? CuentaBancariaId { get; set; }

    public int? CajaId { get; set; }

    public long? CajaSesionId { get; set; }

    [Required, StringLength(100)]
    public string Referencia { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string DocumentoTipo { get; set; } = "RECIBO";

    [Required, StringLength(40)]
    public string DocumentoNumero { get; set; } = string.Empty;

    [Required, StringLength(300)]
    public string Concepto { get; set; } = string.Empty;

    public EstadoIngresoTesoreria Estado { get; set; } = EstadoIngresoTesoreria.Registrado;

    public int? ConfirmadoPorUsuarioId { get; set; }

    public DateTime? FechaConfirmacion { get; set; }

    public long? MovimientoCajaId { get; set; }

    public long? MovimientoBancarioId { get; set; }

    public long? AsientoContableId { get; set; }

    public CategoriaIngreso CategoriaIngreso { get; set; } = null!;

    public Sucursal Sucursal { get; set; } = null!;

    public CentroCosto? CentroCosto { get; set; }

    public Moneda Moneda { get; set; } = null!;

    public CuentaBancaria? CuentaBancaria { get; set; }

    public Caja? Caja { get; set; }

    public CajaSesion? CajaSesion { get; set; }

    public AsientoContable? AsientoContable { get; set; }

    public ICollection<IngresoTesoreriaDetalle> Detalles { get; set; } = [];
}

public class IngresoTesoreriaDetalle : EntidadAuditable
{
    [Key]
    public long IngresoTesoreriaDetalleId { get; set; }

    public long IngresoTesoreriaId { get; set; }

    public int NumeroLinea { get; set; }

    [Required, StringLength(250)]
    public string Descripcion { get; set; } = string.Empty;

    [Precision(18, 2)]
    public decimal Importe { get; set; }

    public int? CentroCostoId { get; set; }

    public IngresoTesoreria IngresoTesoreria { get; set; } = null!;

    public CentroCosto? CentroCosto { get; set; }
}

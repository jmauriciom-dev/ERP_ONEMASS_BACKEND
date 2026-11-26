using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Tesoreria;

public class CategoriaEgreso : EntidadAuditable
{
    [Key]
    public int CategoriaEgresoId { get; set; }

    [Required, StringLength(30)]
    public string Codigo { get; set; } = string.Empty;

    [Required, StringLength(150)]
    public string Nombre { get; set; } = string.Empty;

    public int CuentaContableId { get; set; }

    public bool RequiereCentroCosto { get; set; }

    public bool EsAnticipo { get; set; }

    public CuentaContable CuentaContable { get; set; } = null!;
}

public class SolicitudEgreso : EntidadAuditable
{
    [Key]
    public long SolicitudEgresoId { get; set; }

    [Required, StringLength(30)]
    public string Codigo { get; set; } = string.Empty;

    public int SolicitanteUsuarioId { get; set; }

    public int SucursalId { get; set; }

    public int? CentroCostoId { get; set; }

    public int CategoriaEgresoId { get; set; }

    [Required, StringLength(20)]
    public string BeneficiarioTipo { get; set; } = "TERCERO";

    public int? BeneficiarioId { get; set; }

    [Required, StringLength(200)]
    public string BeneficiarioNombre { get; set; } = string.Empty;

    public DateOnly FechaSolicitud { get; set; }

    [Required, StringLength(3)]
    public string MonedaCodigo { get; set; } = "PEN";

    [Precision(18, 6)]
    public decimal TipoCambio { get; set; } = 1m;

    [Precision(18, 2)]
    public decimal ImporteSolicitado { get; set; }

    [Required, StringLength(300)]
    public string Concepto { get; set; } = string.Empty;

    [Required, StringLength(120)]
    public string DocumentoSustento { get; set; } = string.Empty;

    public EstadoSolicitudEgreso Estado { get; set; } = EstadoSolicitudEgreso.Borrador;

    public int? AprobadoPorUsuarioId { get; set; }

    public DateTime? FechaAprobacion { get; set; }

    [StringLength(300)]
    public string? ComentarioAprobacion { get; set; }

    public Sucursal Sucursal { get; set; } = null!;

    public CentroCosto? CentroCosto { get; set; }

    public CategoriaEgreso CategoriaEgreso { get; set; } = null!;

    public Moneda Moneda { get; set; } = null!;

    public ICollection<SolicitudEgresoDetalle> Detalles { get; set; } = [];

    public ICollection<AprobacionEgreso> Aprobaciones { get; set; } = [];
}

public class SolicitudEgresoDetalle : EntidadAuditable
{
    [Key]
    public long SolicitudEgresoDetalleId { get; set; }

    public long SolicitudEgresoId { get; set; }

    public int NumeroLinea { get; set; }

    [Required, StringLength(250)]
    public string Concepto { get; set; } = string.Empty;

    [Precision(18, 2)]
    public decimal Importe { get; set; }

    public int? CentroCostoId { get; set; }

    public SolicitudEgreso SolicitudEgreso { get; set; } = null!;

    public CentroCosto? CentroCosto { get; set; }
}

public class AprobacionEgreso : EntidadAuditable
{
    [Key]
    public long AprobacionEgresoId { get; set; }

    public long SolicitudEgresoId { get; set; }

    public short Nivel { get; set; } = 1;

    public int UsuarioAprobadorId { get; set; }

    public DecisionAprobacionEgreso Decision { get; set; }

    [StringLength(300)]
    public string? Comentario { get; set; }

    public DateTime FechaDecision { get; set; }

    public SolicitudEgreso SolicitudEgreso { get; set; } = null!;
}

public class EgresoTesoreria : EntidadAuditable
{
    [Key]
    public long EgresoTesoreriaId { get; set; }

    [Required, StringLength(30)]
    public string Codigo { get; set; } = string.Empty;

    public long SolicitudEgresoId { get; set; }

    public int SucursalId { get; set; }

    public int? CentroCostoId { get; set; }

    public int CategoriaEgresoId { get; set; }

    public DateOnly FechaEgreso { get; set; }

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

    public EstadoEgresoTesoreria Estado { get; set; } = EstadoEgresoTesoreria.Registrado;

    public int? EjecutadoPorUsuarioId { get; set; }

    public DateTime? FechaEjecucion { get; set; }

    public long? MovimientoCajaId { get; set; }

    public long? MovimientoBancarioId { get; set; }

    public long? AsientoContableId { get; set; }

    public SolicitudEgreso SolicitudEgreso { get; set; } = null!;

    public Sucursal Sucursal { get; set; } = null!;

    public CentroCosto? CentroCosto { get; set; }

    public CategoriaEgreso CategoriaEgreso { get; set; } = null!;

    public Moneda Moneda { get; set; } = null!;

    public CuentaBancaria? CuentaBancaria { get; set; }

    public Caja? Caja { get; set; }

    public CajaSesion? CajaSesion { get; set; }

    public AsientoContable? AsientoContable { get; set; }
}

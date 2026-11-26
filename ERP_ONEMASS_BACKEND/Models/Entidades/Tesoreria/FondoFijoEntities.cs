using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Tesoreria;

public class FondoFijo : EntidadAuditable
{
    [Key]
    public int FondoFijoId { get; set; }

    [Required, StringLength(30)]
    public string Codigo { get; set; } = string.Empty;

    [Required, StringLength(150)]
    public string Nombre { get; set; } = string.Empty;

    public int SucursalId { get; set; }

    public int ResponsableUsuarioId { get; set; }

    [Required, StringLength(3)]
    public string MonedaCodigo { get; set; } = "PEN";

    [Precision(18, 2)]
    public decimal ImporteAutorizado { get; set; }

    [Precision(18, 2)]
    public decimal SaldoDisponible { get; set; }

    public int CuentaContableId { get; set; }

    public EstadoFondoFijo Estado { get; set; } = EstadoFondoFijo.Activo;

    public DateOnly FechaVigenciaDesde { get; set; }

    public DateOnly? FechaVigenciaHasta { get; set; }

    public int? AprobadoPorUsuarioId { get; set; }

    public Sucursal Sucursal { get; set; } = null!;

    public Moneda Moneda { get; set; } = null!;

    public CuentaContable CuentaContable { get; set; } = null!;

    public ICollection<EntregaFondoFijo> Entregas { get; set; } = [];
}

public class EntregaFondoFijo : EntidadAuditable
{
    [Key]
    public long EntregaFondoFijoId { get; set; }

    [Required, StringLength(30)]
    public string Codigo { get; set; } = string.Empty;

    public int FondoFijoId { get; set; }

    public int SucursalId { get; set; }

    public DateOnly FechaEntrega { get; set; }

    [Precision(18, 2)]
    public decimal ImporteEntregado { get; set; }

    [Required, StringLength(30)]
    public string MedioPagoCodigo { get; set; } = "TRANSFERENCIA";

    public int? CuentaBancariaId { get; set; }

    public int? CajaId { get; set; }

    [Required, StringLength(100)]
    public string Referencia { get; set; } = string.Empty;

    public EstadoEntregaFondoFijo Estado { get; set; } = EstadoEntregaFondoFijo.Entregada;

    public int EntregadoPorUsuarioId { get; set; }

    public FondoFijo FondoFijo { get; set; } = null!;

    public Sucursal Sucursal { get; set; } = null!;

    public CuentaBancaria? CuentaBancaria { get; set; }

    public Caja? Caja { get; set; }
}

public class RendicionFondoFijo : EntidadAuditable
{
    [Key]
    public long RendicionFondoFijoId { get; set; }

    [Required, StringLength(30)]
    public string Codigo { get; set; } = string.Empty;

    public int FondoFijoId { get; set; }

    public long EntregaFondoFijoId { get; set; }

    public int SucursalId { get; set; }

    public int ResponsableUsuarioId { get; set; }

    public DateOnly FechaRendicion { get; set; }

    [Precision(18, 2)]
    public decimal ImporteEntregado { get; set; }

    [Precision(18, 2)]
    public decimal ImporteGastado { get; set; }

    [Precision(18, 2)]
    public decimal ImporteDevuelto { get; set; }

    [Precision(18, 2)]
    public decimal ImporteRendido { get; set; }

    public EstadoRendicionFondoFijo Estado { get; set; } = EstadoRendicionFondoFijo.Registrada;

    public int? AprobadoPorUsuarioId { get; set; }

    public DateTime? FechaAprobacion { get; set; }

    [StringLength(300)]
    public string? Observacion { get; set; }

    public long? AsientoContableId { get; set; }

    public FondoFijo FondoFijo { get; set; } = null!;

    public EntregaFondoFijo EntregaFondoFijo { get; set; } = null!;

    public Sucursal Sucursal { get; set; } = null!;

    public AsientoContable? AsientoContable { get; set; }

    public ICollection<RendicionFondoFijoDetalle> Detalles { get; set; } = [];
}

public class RendicionFondoFijoDetalle : EntidadAuditable
{
    [Key]
    public long RendicionFondoFijoDetalleId { get; set; }

    public long RendicionFondoFijoId { get; set; }

    public int NumeroLinea { get; set; }

    public DateOnly FechaGasto { get; set; }

    public int CategoriaEgresoId { get; set; }

    public int? CentroCostoId { get; set; }

    [Required, StringLength(20)]
    public string TipoDocumento { get; set; } = "BOLETA";

    [Required, StringLength(10)]
    public string SerieDocumento { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string NumeroDocumento { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string RucProveedor { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string NombreProveedor { get; set; } = string.Empty;

    [Required, StringLength(250)]
    public string Concepto { get; set; } = string.Empty;

    [Precision(18, 2)]
    public decimal Importe { get; set; }

    public RendicionFondoFijo RendicionFondoFijo { get; set; } = null!;

    public CategoriaEgreso CategoriaEgreso { get; set; } = null!;

    public CentroCosto? CentroCosto { get; set; }
}

public class ReposicionFondoFijo : EntidadAuditable
{
    [Key]
    public long ReposicionFondoFijoId { get; set; }

    [Required, StringLength(30)]
    public string Codigo { get; set; } = string.Empty;

    public int FondoFijoId { get; set; }

    public long RendicionFondoFijoId { get; set; }

    public int SucursalId { get; set; }

    public DateOnly FechaReposicion { get; set; }

    [Precision(18, 2)]
    public decimal ImporteRepuesto { get; set; }

    [Required, StringLength(30)]
    public string MedioPagoCodigo { get; set; } = "TRANSFERENCIA";

    public int? CuentaBancariaId { get; set; }

    public int? CajaId { get; set; }

    [Required, StringLength(100)]
    public string Referencia { get; set; } = string.Empty;

    public EstadoReposicionFondoFijo Estado { get; set; } = EstadoReposicionFondoFijo.Ejecutada;

    public int EjecutadoPorUsuarioId { get; set; }

    public long? MovimientoBancarioId { get; set; }

    public long? MovimientoCajaId { get; set; }

    public long? AsientoContableId { get; set; }

    public FondoFijo FondoFijo { get; set; } = null!;

    public RendicionFondoFijo RendicionFondoFijo { get; set; } = null!;

    public Sucursal Sucursal { get; set; } = null!;

    public CuentaBancaria? CuentaBancaria { get; set; }

    public Caja? Caja { get; set; }

    public AsientoContable? AsientoContable { get; set; }
}

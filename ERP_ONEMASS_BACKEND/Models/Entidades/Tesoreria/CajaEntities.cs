using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Tesoreria;

public class Caja : EntidadAuditable
{
    [Key]
    public int CajaId { get; set; }

    [Required, StringLength(30)]
    public string Codigo { get; set; } = string.Empty;

    [Required, StringLength(150)]
    public string Nombre { get; set; } = string.Empty;

    public int SucursalId { get; set; }

    [Required, StringLength(3)]
    public string MonedaCodigo { get; set; } = "PEN";

    public int CuentaContableId { get; set; }

    public int? ResponsableUsuarioId { get; set; }

    [Precision(18, 2)]
    public decimal ToleranciaDiferencia { get; set; } = 5.00m;

    public EstadoCaja Estado { get; set; } = EstadoCaja.Activa;

    public Sucursal Sucursal { get; set; } = null!;

    public Moneda Moneda { get; set; } = null!;

    public CuentaContable CuentaContable { get; set; } = null!;

    public ICollection<CajaSesion> Sesiones { get; set; } = [];
}

public class CajaSesion : EntidadAuditable
{
    [Key]
    public long CajaSesionId { get; set; }

    public int CajaId { get; set; }

    public int UsuarioAperturaId { get; set; }

    public DateTime FechaHoraApertura { get; set; }

    [Precision(18, 2)]
    public decimal SaldoInicial { get; set; }

    public DateTime? FechaHoraCierre { get; set; }

    [Precision(18, 2)]
    public decimal SaldoTeorico { get; set; }

    [Precision(18, 2)]
    public decimal? SaldoContado { get; set; }

    [Precision(18, 2)]
    public decimal? Diferencia { get; set; }

    [StringLength(300)]
    public string? MotivoDiferencia { get; set; }

    public int? UsuarioCierreId { get; set; }

    public int? AprobadoDiferenciaPorUsuarioId { get; set; }

    public EstadoCajaSesion Estado { get; set; } = EstadoCajaSesion.Abierta;

    [StringLength(300)]
    public string? Observacion { get; set; }

    public long? AsientoDiferenciaId { get; set; }

    public Caja Caja { get; set; } = null!;

    public AsientoContable? AsientoDiferencia { get; set; }

    public ICollection<MovimientoCaja> Movimientos { get; set; } = [];

    public ICollection<ArqueoCaja> Arqueos { get; set; } = [];
}

public class MovimientoCaja : EntidadAuditable
{
    [Key]
    public long MovimientoCajaId { get; set; }

    [Required, StringLength(30)]
    public string Codigo { get; set; } = string.Empty;

    public int CajaId { get; set; }

    public long CajaSesionId { get; set; }

    public int SucursalId { get; set; }

    public DateTime FechaHora { get; set; }

    public TipoMovimientoCaja TipoMovimiento { get; set; }

    [Required, StringLength(3)]
    public string MonedaCodigo { get; set; } = "PEN";

    [Precision(18, 2)]
    public decimal Importe { get; set; }

    public bool EsIngreso { get; set; }

    [Precision(18, 2)]
    public decimal SaldoAnterior { get; set; }

    [Precision(18, 2)]
    public decimal SaldoPosterior { get; set; }

    [Required, StringLength(100)]
    public string Referencia { get; set; } = string.Empty;

    [Required, StringLength(300)]
    public string Concepto { get; set; } = string.Empty;

    [StringLength(40)]
    public string? DocumentoOrigenTipo { get; set; }

    public long? DocumentoOrigenId { get; set; }

    public long? AsientoContableId { get; set; }

    public Caja Caja { get; set; } = null!;

    public CajaSesion CajaSesion { get; set; } = null!;

    public Sucursal Sucursal { get; set; } = null!;

    public Moneda Moneda { get; set; } = null!;

    public AsientoContable? AsientoContable { get; set; }
}

public class ArqueoCaja : EntidadAuditable
{
    [Key]
    public long ArqueoCajaId { get; set; }

    public int CajaId { get; set; }

    public long CajaSesionId { get; set; }

    public DateTime FechaHora { get; set; }

    [Precision(18, 2)]
    public decimal SaldoTeorico { get; set; }

    [Precision(18, 2)]
    public decimal EfectivoContado { get; set; }

    [Precision(18, 2)]
    public decimal OtrosMedios { get; set; }

    [Precision(18, 2)]
    public decimal TotalContado { get; set; }

    [Precision(18, 2)]
    public decimal Diferencia { get; set; }

    [StringLength(300)]
    public string? Observacion { get; set; }

    public EstadoArqueoCaja Estado { get; set; } = EstadoArqueoCaja.Registrado;

    public int UsuarioArqueoId { get; set; }

    public Caja Caja { get; set; } = null!;

    public CajaSesion CajaSesion { get; set; } = null!;

    public ICollection<ArqueoCajaDetalle> Detalles { get; set; } = [];
}

public class ArqueoCajaDetalle : EntidadAuditable
{
    [Key]
    public long ArqueoCajaDetalleId { get; set; }

    public long ArqueoCajaId { get; set; }

    [Precision(18, 2)]
    public decimal Denominacion { get; set; }

    public int Cantidad { get; set; }

    [Precision(18, 2)]
    public decimal Subtotal { get; set; }

    public ArqueoCaja ArqueoCaja { get; set; } = null!;
}

using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Tesoreria;

public class MovimientoBancario : EntidadAuditable
{
    [Key]
    public long MovimientoBancarioId { get; set; }

    [Required, StringLength(30)]
    public string Codigo { get; set; } = string.Empty;

    public int CuentaBancariaId { get; set; }

    public int SucursalId { get; set; }

    public DateOnly FechaOperacion { get; set; }

    public DateOnly? FechaValor { get; set; }

    public TipoMovimientoBancario TipoMovimiento { get; set; }

    [Required, StringLength(3)]
    public string MonedaCodigo { get; set; } = "PEN";

    [Precision(18, 6)]
    public decimal TipoCambio { get; set; } = 1m;

    [Precision(18, 2)]
    public decimal Importe { get; set; }

    [Precision(18, 2)]
    public decimal Cargo { get; set; }

    [Precision(18, 2)]
    public decimal Abono { get; set; }

    [Required, StringLength(100)]
    public string Referencia { get; set; } = string.Empty;

    [Required, StringLength(300)]
    public string Descripcion { get; set; } = string.Empty;

    [Required, StringLength(40)]
    public string DocumentoOrigenTipo { get; set; } = string.Empty;

    public long DocumentoOrigenId { get; set; }

    public EstadoMovimientoBancario Estado { get; set; } = EstadoMovimientoBancario.Confirmado;

    public long? AsientoContableId { get; set; }

    public bool Conciliado { get; set; }

    public CuentaBancaria CuentaBancaria { get; set; } = null!;

    public Sucursal Sucursal { get; set; } = null!;

    public Moneda Moneda { get; set; } = null!;

    public AsientoContable? AsientoContable { get; set; }
}

public class TransferenciaBancaria : EntidadAuditable
{
    [Key]
    public long TransferenciaBancariaId { get; set; }

    [Required, StringLength(30)]
    public string Codigo { get; set; } = string.Empty;

    public int CuentaOrigenId { get; set; }

    public int CuentaDestinoId { get; set; }

    public int SucursalOrigenId { get; set; }

    public int SucursalDestinoId { get; set; }

    public DateOnly Fecha { get; set; }

    [Required, StringLength(3)]
    public string MonedaOrigenCodigo { get; set; } = "PEN";

    [Required, StringLength(3)]
    public string MonedaDestinoCodigo { get; set; } = "PEN";

    [Precision(18, 6)]
    public decimal TipoCambio { get; set; } = 1m;

    [Precision(18, 2)]
    public decimal ImporteOrigen { get; set; }

    [Precision(18, 2)]
    public decimal ImporteDestino { get; set; }

    [Required, StringLength(100)]
    public string Referencia { get; set; } = string.Empty;

    [Required, StringLength(300)]
    public string Concepto { get; set; } = string.Empty;

    public EstadoTransferenciaBancaria Estado { get; set; } = EstadoTransferenciaBancaria.Registrada;

    public int? AutorizadoPorUsuarioId { get; set; }

    public DateTime? FechaAutorizacion { get; set; }

    public int? EjecutadoPorUsuarioId { get; set; }

    public DateTime? FechaEjecucion { get; set; }

    public long? MovimientoSalidaId { get; set; }

    public long? MovimientoEntradaId { get; set; }

    public long? AsientoContableId { get; set; }

    public CuentaBancaria CuentaOrigen { get; set; } = null!;

    public CuentaBancaria CuentaDestino { get; set; } = null!;

    public Sucursal SucursalOrigen { get; set; } = null!;

    public Sucursal SucursalDestino { get; set; } = null!;

    public Moneda MonedaOrigen { get; set; } = null!;

    public Moneda MonedaDestino { get; set; } = null!;

    public MovimientoBancario? MovimientoSalida { get; set; }

    public MovimientoBancario? MovimientoEntrada { get; set; }

    public AsientoContable? AsientoContable { get; set; }
}

public class ComisionBancaria : EntidadAuditable
{
    [Key]
    public long ComisionBancariaId { get; set; }

    [Required, StringLength(30)]
    public string Codigo { get; set; } = string.Empty;

    public int CuentaBancariaId { get; set; }

    public int SucursalId { get; set; }

    public int? CentroCostoId { get; set; }

    public int? CategoriaEgresoId { get; set; }

    public DateOnly Fecha { get; set; }

    [Required, StringLength(3)]
    public string MonedaCodigo { get; set; } = "PEN";

    [Precision(18, 6)]
    public decimal TipoCambio { get; set; } = 1m;

    [Precision(18, 2)]
    public decimal Importe { get; set; }

    [Required, StringLength(100)]
    public string Referencia { get; set; } = string.Empty;

    [Required, StringLength(300)]
    public string Concepto { get; set; } = string.Empty;

    public EstadoComisionBancaria Estado { get; set; } = EstadoComisionBancaria.Confirmada;

    public long? MovimientoBancarioId { get; set; }

    public long? AsientoContableId { get; set; }

    public CuentaBancaria CuentaBancaria { get; set; } = null!;

    public Sucursal Sucursal { get; set; } = null!;

    public CentroCosto? CentroCosto { get; set; }

    public CategoriaEgreso? CategoriaEgreso { get; set; }

    public Moneda Moneda { get; set; } = null!;

    public MovimientoBancario? MovimientoBancario { get; set; }

    public AsientoContable? AsientoContable { get; set; }
}

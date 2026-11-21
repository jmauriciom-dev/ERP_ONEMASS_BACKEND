using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Cobranzas;

public class CobranzaCliente : EntidadAuditable
{
    [Key]
    public long CobranzaClienteId { get; set; }

    [Required, StringLength(30)]
    public string Codigo { get; set; } = string.Empty;

    public int ClienteId { get; set; }

    /// <summary>Sucursal operativa donde se registra/recibe la cobranza.</summary>
    public int SucursalId { get; set; }

    /// <summary>Sucursal contable explícita (para cobranzas corporativas o depósito central; si es null coincide con SucursalId).</summary>
    public int? SucursalContableId { get; set; }

    [Required, StringLength(3)]
    public string MonedaCodigo { get; set; } = "PEN";

    [Precision(18, 6)]
    public decimal TipoCambio { get; set; } = 1m;

    public DateOnly FechaCobranza { get; set; }

    [Precision(18, 2)]
    public decimal ImporteRecibido { get; set; }

    [Precision(18, 2)]
    public decimal ImporteAplicado { get; set; }

    [Required, StringLength(30)]
    public string MedioPagoCodigo { get; set; } = "TRANSFERENCIA";

    public int? CuentaBancariaId { get; set; }

    /// <summary>Reservado para futura entidad funcional de Caja (Fase 3).</summary>
    public int? CajaId { get; set; }

    [Required, StringLength(100)]
    public string Referencia { get; set; } = string.Empty;

    public EstadoCobranzaCliente Estado { get; set; } = EstadoCobranzaCliente.Registrada;

    public long? AsientoContableId { get; set; }

    public int? ConfirmadoPorUsuarioId { get; set; }

    public DateTime? FechaConfirmacion { get; set; }

    public int? AplicadoPorUsuarioId { get; set; }

    public DateTime? FechaAplicacion { get; set; }

    [StringLength(300)]
    public string? Observacion { get; set; }

    public Cliente Cliente { get; set; } = null!;

    public Sucursal Sucursal { get; set; } = null!;

    public Sucursal? SucursalContable { get; set; }

    public Moneda Moneda { get; set; } = null!;

    public CuentaBancaria? CuentaBancaria { get; set; }

    public AsientoContable? AsientoContable { get; set; }

    public ICollection<AplicacionCobranza> Aplicaciones { get; set; } = [];
}

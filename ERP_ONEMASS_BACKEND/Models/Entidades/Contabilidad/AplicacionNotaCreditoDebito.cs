using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorCobrar;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;

public class AplicacionNotaCreditoDebito : EntidadAuditable
{
    [Key]
    public long AplicacionNotaCreditoDebitoId { get; set; }

    public long NotaCreditoDebitoId { get; set; }

    public long? CuentaPorCobrarId { get; set; }

    public long? CuotaCuentaPorCobrarId { get; set; }

    public long? CuentaPorPagarId { get; set; }

    public long? CuotaCuentaPorPagarId { get; set; }

    public DateOnly FechaAplicacion { get; set; }

    [Precision(18, 2)]
    public decimal ImporteAplicado { get; set; }

    [Precision(18, 2)]
    public decimal SaldoAnterior { get; set; }

    [Precision(18, 2)]
    public decimal SaldoPosterior { get; set; }

    [Required, StringLength(20)]
    public string Estado { get; set; } = "APLICADA";

    [StringLength(300)]
    public string? Observacion { get; set; }

    public NotaCreditoDebito NotaCreditoDebito { get; set; } = null!;
    public CuentaPorCobrar? CuentaPorCobrar { get; set; }
    public CuotaCuentaPorCobrar? CuotaCuentaPorCobrar { get; set; }
    public CuentaPorPagar? CuentaPorPagar { get; set; }
    public CuotaCuentaPorPagar? CuotaCuentaPorPagar { get; set; }
}

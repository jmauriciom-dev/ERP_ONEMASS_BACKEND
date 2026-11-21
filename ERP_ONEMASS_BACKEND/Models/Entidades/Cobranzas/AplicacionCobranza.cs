using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorCobrar;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Cobranzas;

public class AplicacionCobranza : EntidadAuditable
{
    [Key]
    public long AplicacionCobranzaId { get; set; }

    public long CobranzaClienteId { get; set; }

    public long CuentaPorCobrarId { get; set; }

    public long? CuotaCuentaPorCobrarId { get; set; }

    [Precision(18, 2)]
    public decimal ImporteAplicado { get; set; }

    [Precision(18, 2)]
    public decimal SaldoAnterior { get; set; }

    [Precision(18, 2)]
    public decimal SaldoPosterior { get; set; }

    public CobranzaCliente CobranzaCliente { get; set; } = null!;

    public CuentaPorCobrar CuentaPorCobrar { get; set; } = null!;

    public CuotaCuentaPorCobrar? CuotaCuentaPorCobrar { get; set; }
}

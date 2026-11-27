using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorCobrar;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;

public class AplicacionDetraccion : EntidadAuditable
{
    [Key]
    public long AplicacionDetraccionId { get; set; }

    public long OperacionDetraccionId { get; set; }

    public long? CuentaPorPagarId { get; set; }

    public long? CuotaCuentaPorPagarId { get; set; }

    public long? CuentaPorCobrarId { get; set; }

    public long? CuotaCuentaPorCobrarId { get; set; }

    public DateOnly FechaAplicacion { get; set; }

    [Precision(18, 2)]
    public decimal ImporteAplicadoSoles { get; set; }

    [Precision(18, 2)]
    public decimal ImporteAplicadoDocumento { get; set; }

    [Precision(18, 2)]
    public decimal SaldoAnterior { get; set; }

    [Precision(18, 2)]
    public decimal SaldoPosterior { get; set; }

    [Required, StringLength(20)]
    public string Estado { get; set; } = "APLICADA";

    [StringLength(300)]
    public string? Observacion { get; set; }

    public OperacionDetraccion OperacionDetraccion { get; set; } = null!;
    public CuentaPorPagar? CuentaPorPagar { get; set; }
    public CuotaCuentaPorPagar? CuotaCuentaPorPagar { get; set; }
    public CuentaPorCobrar? CuentaPorCobrar { get; set; }
    public CuotaCuentaPorCobrar? CuotaCuentaPorCobrar { get; set; }
}

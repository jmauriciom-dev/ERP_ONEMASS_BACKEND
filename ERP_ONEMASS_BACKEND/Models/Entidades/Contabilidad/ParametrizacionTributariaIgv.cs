using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;

public class ParametrizacionTributariaIgv : EntidadAuditable
{
    [Key]
    public int ParametrizacionTributariaIgvId { get; set; }

    [Precision(5, 2)]
    public decimal TasaIgvPorcentaje { get; set; }

    public int CuentaIgvDebitoFiscalId { get; set; }

    public int CuentaIgvCreditoFiscalId { get; set; }

    public int CuentaIgvPorPagarId { get; set; }

    public int CuentaSaldoFavorIgvId { get; set; }

    public DateOnly FechaInicioVigencia { get; set; }

    public DateOnly? FechaFinVigencia { get; set; }

    public bool Activo { get; set; } = true;

    [StringLength(300)]
    public string? Observacion { get; set; }

    public CuentaContable CuentaIgvDebitoFiscal { get; set; } = null!;
    public CuentaContable CuentaIgvCreditoFiscal { get; set; } = null!;
    public CuentaContable CuentaIgvPorPagar { get; set; } = null!;
    public CuentaContable CuentaSaldoFavorIgv { get; set; } = null!;
}

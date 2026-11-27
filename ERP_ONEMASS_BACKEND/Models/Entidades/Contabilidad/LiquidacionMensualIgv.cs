using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;

public class LiquidacionMensualIgv : EntidadAuditable
{
    [Key]
    public long LiquidacionMensualIgvId { get; set; }

    [Required, StringLength(30)]
    public string Codigo { get; set; } = string.Empty;

    public int Anio { get; set; }

    public int Mes { get; set; }

    [Required, StringLength(7)]
    public string Periodo { get; set; } = string.Empty;

    public int? SucursalId { get; set; }

    public int ParametrizacionTributariaIgvId { get; set; }

    [Precision(5, 2)]
    public decimal TasaIgvAplicada { get; set; }

    [Precision(18, 2)]
    public decimal BaseImponibleVentas { get; set; }

    [Precision(18, 2)]
    public decimal IgvDebitoFiscalVentas { get; set; }

    [Precision(18, 2)]
    public decimal AjusteIgvNotasCreditoVentas { get; set; }

    [Precision(18, 2)]
    public decimal AjusteIgvNotasDebitoVentas { get; set; }

    [Precision(18, 2)]
    public decimal TotalIgvDebitoFiscalNeto { get; set; }

    [Precision(18, 2)]
    public decimal BaseImponibleCompras { get; set; }

    [Precision(18, 2)]
    public decimal IgvCreditoFiscalCompras { get; set; }

    [Precision(18, 2)]
    public decimal AjusteIgvNotasCreditoCompras { get; set; }

    [Precision(18, 2)]
    public decimal AjusteIgvNotasDebitoCompras { get; set; }

    [Precision(18, 2)]
    public decimal TotalIgvCreditoFiscalNeto { get; set; }

    [Precision(18, 2)]
    public decimal SaldoFavorPeriodoAnterior { get; set; }

    [Precision(18, 2)]
    public decimal CreditoFiscalUtilizado { get; set; }

    [Precision(18, 2)]
    public decimal IgvPorPagarResultante { get; set; }

    [Precision(18, 2)]
    public decimal SaldoFavorResultante { get; set; }

    [Precision(18, 2)]
    public decimal IgvContableNeto { get; set; }

    [Precision(18, 2)]
    public decimal DiferenciaContabilidad { get; set; }

    public int CantidadDocumentosIncluidos { get; set; }

    public int CantidadDocumentosObservados { get; set; }

    [Required, StringLength(20)]
    public string Estado { get; set; } = "GENERADA";

    public long? AsientoContableId { get; set; }

    public long? AsientoReversionId { get; set; }

    public DateTime? FechaCierreUtc { get; set; }

    public int? CerradoPorUsuarioId { get; set; }

    public DateTime? FechaReaperturaUtc { get; set; }

    public int? ReabiertoPorUsuarioId { get; set; }

    [StringLength(300)]
    public string? MotivoReapertura { get; set; }

    public DateTime? FechaReversionUtc { get; set; }

    [StringLength(300)]
    public string? MotivoReversion { get; set; }

    [StringLength(300)]
    public string? Observacion { get; set; }

    public Sucursal? Sucursal { get; set; }
    public ParametrizacionTributariaIgv ParametrizacionTributariaIgv { get; set; } = null!;
    public AsientoContable? AsientoContable { get; set; }
    public AsientoContable? AsientoReversion { get; set; }

    public ICollection<LiquidacionMensualIgvDocumento> Documentos { get; set; } = [];
}

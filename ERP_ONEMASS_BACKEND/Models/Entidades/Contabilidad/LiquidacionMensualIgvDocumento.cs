using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;

public class LiquidacionMensualIgvDocumento : EntidadAuditable
{
    [Key]
    public long LiquidacionMensualIgvDocumentoId { get; set; }

    public long LiquidacionMensualIgvId { get; set; }

    [Required, StringLength(30)]
    public string TipoOrigen { get; set; } = string.Empty;

    public long DocumentoId { get; set; }

    [Required, StringLength(40)]
    public string SerieNumero { get; set; } = string.Empty;

    public DateOnly FechaEmision { get; set; }

    [Required, StringLength(3)]
    public string MonedaCodigo { get; set; } = "PEN";

    [Precision(18, 6)]
    public decimal TipoCambio { get; set; } = 1m;

    [Precision(18, 2)]
    public decimal BaseImponiblePen { get; set; }

    [Precision(18, 2)]
    public decimal IgvPen { get; set; }

    [Precision(18, 2)]
    public decimal ImporteTotalPen { get; set; }

    public int SignoTributario { get; set; } = 1; // +1 suma débito/crédito, -1 resta

    public bool Incluido { get; set; } = true;

    [StringLength(60)]
    public string? CodigoObservacion { get; set; }

    [StringLength(300)]
    public string? DetalleObservacion { get; set; }

    public long? AsientoContableId { get; set; }

    public LiquidacionMensualIgv LiquidacionMensualIgv { get; set; } = null!;
}

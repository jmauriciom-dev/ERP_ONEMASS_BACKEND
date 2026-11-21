using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorCobrar;

public class MovimientoCuentaPorCobrar : EntidadAuditable
{
    [Key]
    public long MovimientoCuentaPorCobrarId { get; set; }

    public long CuentaPorCobrarId { get; set; }

    public long? CuotaCuentaPorCobrarId { get; set; }

    public TipoMovimientoCuentaPorCobrar TipoMovimiento { get; set; }

    [Precision(18, 2)]
    public decimal Importe { get; set; }

    [Precision(18, 2)]
    public decimal SaldoAnterior { get; set; }

    [Precision(18, 2)]
    public decimal SaldoPosterior { get; set; }

    [StringLength(120)]
    public string? Referencia { get; set; }

    [StringLength(60)]
    public string? DocumentoOrigen { get; set; }

    public CuentaPorCobrar CuentaPorCobrar { get; set; } = null!;

    public CuotaCuentaPorCobrar? CuotaCuentaPorCobrar { get; set; }
}

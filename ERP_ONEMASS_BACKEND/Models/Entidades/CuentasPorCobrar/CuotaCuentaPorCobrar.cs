using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorCobrar;

public class CuotaCuentaPorCobrar : EntidadAuditable
{
    [Key]
    public long CuotaCuentaPorCobrarId { get; set; }

    public long CuentaPorCobrarId { get; set; }

    public short NumeroCuota { get; set; }

    public DateOnly FechaVencimiento { get; set; }

    [Precision(18, 2)]
    public decimal ImporteCuota { get; set; }

    [Precision(18, 2)]
    public decimal SaldoCuota { get; set; }

    public EstadoCuotaCuentaPorCobrar Estado { get; set; } = EstadoCuotaCuentaPorCobrar.Pendiente;

    public CuentaPorCobrar CuentaPorCobrar { get; set; } = null!;
}

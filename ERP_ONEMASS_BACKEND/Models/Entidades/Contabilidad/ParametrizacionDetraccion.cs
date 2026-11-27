using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;

public class ParametrizacionDetraccion : EntidadAuditable
{
    [Key]
    public int ParametrizacionDetraccionId { get; set; }

    [Required, StringLength(10)]
    public string CodigoBienServicioSunat { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string Descripcion { get; set; } = string.Empty;

    [Precision(5, 2)]
    public decimal Porcentaje { get; set; }

    [Precision(18, 2)]
    public decimal ImporteMinimoSoles { get; set; }

    [Required, StringLength(20)]
    public string BaseCalculo { get; set; } = "IMPORTE_TOTAL";

    public bool RedondearAEntero { get; set; } = true;

    public int CuentaDetraccionPorCobrarId { get; set; }

    public int CuentaDetraccionPorPagarId { get; set; }

    public int CuentaBancariaDetraccionesId { get; set; }

    public DateOnly FechaInicioVigencia { get; set; }

    public DateOnly? FechaFinVigencia { get; set; }

    public bool Activo { get; set; } = true;

    public CuentaContable CuentaDetraccionPorCobrar { get; set; } = null!;
    public CuentaContable CuentaDetraccionPorPagar { get; set; } = null!;
    public CuentaBancaria CuentaBancariaDetracciones { get; set; } = null!;
}

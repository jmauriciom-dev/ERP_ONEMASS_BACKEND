using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.ActivosFijos;

/// <summary>
/// Parametrización contable por categoría/clase de activo fijo para capitalización y depreciación automática.
/// </summary>
public class ParametrizacionContableActivoFijo : EntidadAuditable
{
    [Key]
    public int ParametrizacionContableActivoFijoId { get; set; }

    public int ClaseActivoId { get; set; }
    public ClaseActivo? ClaseActivo { get; set; }

    public int CuentaActivoId { get; set; }
    public CuentaContable? CuentaActivo { get; set; }

    public int CuentaDepreciacionAcumuladaId { get; set; }
    public CuentaContable? CuentaDepreciacionAcumulada { get; set; }

    public int CuentaGastoDepreciacionId { get; set; }
    public CuentaContable? CuentaGastoDepreciacion { get; set; }

    public int? CuentaOrigenCapitalizacionPorDefectoId { get; set; }
    public CuentaContable? CuentaOrigenCapitalizacionPorDefecto { get; set; }

    public int? CentroCostoId { get; set; }
    public CentroCosto? CentroCosto { get; set; }

    public int VidaUtilMeses { get; set; }

    [Required, MaxLength(30)]
    public string MetodoDepreciacion { get; set; } = ActivosFijosContabilidadConstantes.MetodoLineaRecta;

    [Required, MaxLength(30)]
    public string PoliticaInicioDepreciacion { get; set; } = ActivosFijosContabilidadConstantes.PoliticaMesCapitalizacion;

    [Precision(18, 2)]
    public decimal ValorResidualPorDefecto { get; set; }

    [Precision(5, 2)]
    public decimal? PorcentajeValorResidual { get; set; }

    public DateOnly FechaInicioVigencia { get; set; }

    public DateOnly? FechaFinVigencia { get; set; }

    public bool Activo { get; set; } = true;
}

using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Tesoreria;

public class ConciliacionBancaria : EntidadAuditable
{
    [Key]
    public long ConciliacionBancariaId { get; set; }

    [Required, StringLength(30)]
    public string Codigo { get; set; } = string.Empty;

    public int CuentaBancariaId { get; set; }

    public int Anio { get; set; }

    public int Mes { get; set; }

    [Precision(18, 2)]
    public decimal SaldoInicialBanco { get; set; }

    [Precision(18, 2)]
    public decimal SaldoFinalExtracto { get; set; }

    [Precision(18, 2)]
    public decimal SaldoSegunLibros { get; set; }

    [Precision(18, 2)]
    public decimal Diferencia { get; set; }

    public EstadoConciliacionBancaria Estado { get; set; } = EstadoConciliacionBancaria.Borrador;

    [StringLength(500)]
    public string? Observacion { get; set; }

    public int? CerradoPorUsuarioId { get; set; }

    public DateTime? FechaCierreUtc { get; set; }

    public CuentaBancaria CuentaBancaria { get; set; } = null!;

    public List<ExtractoBancarioLinea> Lineas { get; set; } = [];
}

public class ExtractoBancarioLinea : EntidadAuditable
{
    [Key]
    public long ExtractoBancarioLineaId { get; set; }

    public long ConciliacionBancariaId { get; set; }

    public int NumeroLinea { get; set; }

    public DateOnly Fecha { get; set; }

    [Required, StringLength(100)]
    public string Referencia { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string ReferenciaNormalizada { get; set; } = string.Empty;

    [Required, StringLength(300)]
    public string Descripcion { get; set; } = string.Empty;

    [Precision(18, 2)]
    public decimal Cargo { get; set; }

    [Precision(18, 2)]
    public decimal Abono { get; set; }

    public EstadoLineaExtractoBancario Estado { get; set; } = EstadoLineaExtractoBancario.Pendiente;

    public long? MovimientoBancarioId { get; set; }

    public bool EsEmparejamientoManual { get; set; }

    public DateTime? FechaEmparejamientoUtc { get; set; }

    public int? EmparejadoPorUsuarioId { get; set; }

    public ConciliacionBancaria ConciliacionBancaria { get; set; } = null!;

    public MovimientoBancario? MovimientoBancario { get; set; }
}

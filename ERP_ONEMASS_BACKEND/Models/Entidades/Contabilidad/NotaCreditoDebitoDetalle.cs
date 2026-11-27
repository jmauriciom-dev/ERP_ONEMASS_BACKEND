using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;

public class NotaCreditoDebitoDetalle : EntidadAuditable
{
    [Key]
    public long NotaCreditoDebitoDetalleId { get; set; }

    public long NotaCreditoDebitoId { get; set; }

    public int NumeroLinea { get; set; }

    public int? ProductoId { get; set; }

    public int? CuentaContableId { get; set; }

    public int? CentroCostoId { get; set; }

    [Required, StringLength(300)]
    public string Descripcion { get; set; } = string.Empty;

    [Precision(18, 4)]
    public decimal Cantidad { get; set; }

    [Precision(18, 6)]
    public decimal ValorUnitario { get; set; }

    [Precision(18, 2)]
    public decimal BaseImponible { get; set; }

    public bool AfectoIgv { get; set; } = true;

    [Precision(9, 4)]
    public decimal PorcentajeIgv { get; set; } = 18m;

    [Precision(18, 2)]
    public decimal Igv { get; set; }

    [Precision(18, 2)]
    public decimal ImporteTotal { get; set; }

    public NotaCreditoDebito NotaCreditoDebito { get; set; } = null!;
    public Producto? Producto { get; set; }
    public CuentaContable? CuentaContable { get; set; }
    public CentroCosto? CentroCosto { get; set; }
}

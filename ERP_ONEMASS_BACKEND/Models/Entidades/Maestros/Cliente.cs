using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;

public class Cliente : EntidadAuditable
{
    [Key]
    public int ClienteId { get; set; }

    [Required, StringLength(20)]
    public string TipoDocumento { get; set; } = "RUC";

    [Required, StringLength(20)]
    public string NumeroDocumento { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string RazonSocial { get; set; } = string.Empty;

    [StringLength(150)]
    public string? NombreComercial { get; set; }

    [StringLength(250)]
    public string? Direccion { get; set; }

    [StringLength(120)]
    public string? Correo { get; set; }

    [StringLength(30)]
    public string? Telefono { get; set; }

    [Required, StringLength(3)]
    public string MonedaCodigo { get; set; } = "PEN";

    public int? CondicionPagoId { get; set; }

    [Precision(18, 2)]
    public decimal LimiteCredito { get; set; }

    public Moneda Moneda { get; set; } = null!;

    public CondicionPago? CondicionPago { get; set; }
}

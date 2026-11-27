using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;

public class GeneracionLibroElectronicoObservacion : EntidadAuditable
{
    [Key]
    public long GeneracionLibroElectronicoObservacionId { get; set; }

    public long GeneracionLibroElectronicoId { get; set; }

    public int NumeroFila { get; set; }

    [Required, StringLength(60)]
    public string Campo { get; set; } = string.Empty;

    [StringLength(150)]
    public string? ValorActual { get; set; }

    [Required, StringLength(80)]
    public string CodigoRegla { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string Severidad { get; set; } = "ADVERTENCIA";

    [Required, StringLength(300)]
    public string Mensaje { get; set; } = string.Empty;

    public GeneracionLibroElectronico GeneracionLibroElectronico { get; set; } = null!;
}

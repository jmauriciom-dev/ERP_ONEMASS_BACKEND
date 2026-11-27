using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;

public class GeneracionLibroElectronico : EntidadAuditable
{
    [Key]
    public long GeneracionLibroElectronicoId { get; set; }

    [Required, StringLength(30)]
    public string Codigo { get; set; } = string.Empty;

    public int ConfiguracionLibroElectronicoId { get; set; }

    [Required, StringLength(10)]
    public string Sistema { get; set; } = "PLE";

    [Required, StringLength(6)]
    public string CodigoLibro { get; set; } = string.Empty;

    public int Anio { get; set; }

    public int Mes { get; set; }

    [Required, StringLength(7)]
    public string Periodo { get; set; } = string.Empty;

    public int NumeroVersion { get; set; } = 1;

    [Required, StringLength(80)]
    public string NombreArchivoOficial { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string Codificacion { get; set; } = "UTF-8";

    [Required, StringLength(5)]
    public string Delimitador { get; set; } = "|";

    public string ContenidoTxt { get; set; } = string.Empty;

    [Required, StringLength(64)]
    public string HashSha256 { get; set; } = string.Empty;

    public int NumeroRegistros { get; set; }

    [Precision(18, 2)]
    public decimal TotalBaseODebe { get; set; }

    [Precision(18, 2)]
    public decimal TotalIgvOHaber { get; set; }

    [Precision(18, 2)]
    public decimal TotalImporte { get; set; }

    public int CantidadErroresBloqueantes { get; set; }

    public int CantidadAdvertencias { get; set; }

    public bool Conciliado { get; set; }

    public string? ResumenConciliacionJson { get; set; }

    [Required, StringLength(30)]
    public string Estado { get; set; } = "GENERADO_PARA_REVISION";

    public int? ValidadoPorUsuarioId { get; set; }

    public DateTime? FechaValidacionUtc { get; set; }

    public ConfiguracionLibroElectronico ConfiguracionLibroElectronico { get; set; } = null!;
    public ICollection<GeneracionLibroElectronicoObservacion> Observaciones { get; set; } = [];
}

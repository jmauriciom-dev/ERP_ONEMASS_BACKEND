
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Maestros
{
    public class Conductor : EntidadAuditable
    {
        [Key]
        public int IdConductor { get; set; }

        [Required]
        [MaxLength(100)]
        public string Nombres { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string Apellidos { get; set; } = string.Empty;

        [Required]
        [MaxLength(20)]
        public string TipoDocumento { get; set; } = "DNI";

        [Required]
        [MaxLength(20)]
        public string NumeroDocumento { get; set; } = string.Empty;

        [Required]
        [MaxLength(30)]
        public string NumeroLicencia { get; set; } = string.Empty;

        [Required]
        [MaxLength(20)]
        public string CategoriaLicencia { get; set; } = string.Empty;

        [Column(TypeName = "date")]
        public DateTime FechaVencimientoLicencia { get; set; }

        [MaxLength(20)]
        [Phone]
        public string? Telefono { get; set; }

        [MaxLength(150)]
        [EmailAddress]
        public string? CorreoElectronico { get; set; }

        [Required]
        [MaxLength(20)]
        public string Estado { get; set; } = "Activo";
    }
}

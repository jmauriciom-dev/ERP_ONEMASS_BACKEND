
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Maestros
{
    public class CamaraFrio : EntidadAuditable
    {
        [Key]
        public int IdCamaraFrio { get; set; }

        [Required]
        [MaxLength(20)]
        public string CodigoCamara { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string NombreCamara { get; set; } = string.Empty;

        [Required]
        [MaxLength(200)]
        public string Ubicacion { get; set; } = string.Empty;

        [Required]
        [Range(typeof(decimal), "0.01", "9999999999.99")]
        [Column(TypeName = "decimal(12,2)")]
        public decimal CapacidadKg { get; set; }

        [Required]
        [Column(TypeName = "decimal(5,2)")]
        public decimal TemperaturaMinima { get; set; }

        [Required]
        [Column(TypeName = "decimal(5,2)")]
        public decimal TemperaturaMaxima { get; set; }

        [Required]
        [MaxLength(20)]
        public string Estado { get; set; } = "Operativa";

        [MaxLength(300)]
        public string? Observaciones { get; set; }
    }
}

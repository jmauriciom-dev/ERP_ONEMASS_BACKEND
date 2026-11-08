
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Maestros
{
    public class Ruta : EntidadAuditable
    {
        [Key]
        public int IdRuta { get; set; }

        [Required]
        [MaxLength(20)]
        public string CodigoRuta { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string NombreRuta { get; set; } = string.Empty;

        [Required]
        [MaxLength(200)]
        public string Origen { get; set; } = string.Empty;

        [Required]
        [MaxLength(200)]
        public string Destino { get; set; } = string.Empty;

        [Range(typeof(decimal), "0", "999999.99")]
        [Column(TypeName = "decimal(8,2)")]
        public decimal? DistanciaKm { get; set; }

        public int? TiempoEstimadoMinutos { get; set; }

        [Required]
        [MaxLength(20)]
        public string Estado { get; set; } = "Activa";

        [MaxLength(300)]
        public string? Observaciones { get; set; }
    }
}

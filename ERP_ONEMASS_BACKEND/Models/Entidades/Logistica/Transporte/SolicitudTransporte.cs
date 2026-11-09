
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Logistica.Transporte
{
    public class SolicitudTransporte : EntidadAuditable
    {
        [Key]
        public int IdSolicitudTransporte { get; set; }

        [Required]
        [MaxLength(20)]
        public string CodigoSolicitud { get; set; } = string.Empty;

        [Required]
        public DateTime FechaSolicitud { get; set; } = DateTime.UtcNow;

        [Required]
        public DateTime FechaRequerida { get; set; }

        [Required]
        [MaxLength(200)]
        public string Origen { get; set; } = string.Empty;

        [Required]
        [MaxLength(200)]
        public string Destino { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        public string TipoCarga { get; set; } = string.Empty;

        [Column(TypeName = "decimal(12,2)")]
        public decimal? PesoEstimadoKg { get; set; }

        public bool RequiereRefrigeracion { get; set; } = false;

        [Required]
        [MaxLength(20)]
        public string Estado { get; set; } = "Pendiente";

        [MaxLength(300)]
        public string? Observaciones { get; set; }
    }
}

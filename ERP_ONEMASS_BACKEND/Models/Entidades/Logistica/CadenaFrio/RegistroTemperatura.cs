
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Logistica.CadenaFrio
{
    public class RegistroTemperatura : EntidadAuditable
    {
        [Key]
        public int IdRegistroTemperatura { get; set; }

        [Required]
        public int IdCamaraFrio { get; set; }

        [Required]
        public DateTime FechaLecturaUtc { get; set; } = DateTime.UtcNow;

        [Required]
        [Column(TypeName = "decimal(5,2)")]
        public decimal TemperaturaRegistrada { get; set; }

        [Required]
        [MaxLength(30)]
        public string OrigenLectura { get; set; } = "Manual";

        [MaxLength(50)]
        public string? CodigoSensor { get; set; }

        [MaxLength(300)]
        public string? Observaciones { get; set; }

        // Relación con la cámara de frío
        public CamaraFrio CamaraFrio { get; set; } = null!;
    }
}

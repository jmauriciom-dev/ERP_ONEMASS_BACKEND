
using System;
using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Logistica.CadenaFrio
{
    public class AlertaTemperatura : EntidadAuditable
    {
        [Key]
        public int IdAlertaTemperatura { get; set; }

        // Registro de temperatura que generó la alerta
        [Required]
        public int IdRegistroTemperatura { get; set; }

        [Required]
        public DateTime FechaAlertaUtc { get; set; } = DateTime.UtcNow;

        [Required]
        [MaxLength(30)]
        public string TipoAlerta { get; set; } = string.Empty;

        [Required]
        [MaxLength(20)]
        public string NivelGravedad { get; set; } = "Media";

        [Required]
        [MaxLength(500)]
        public string Descripcion { get; set; } = string.Empty;

        [Required]
        [MaxLength(20)]
        public string Estado { get; set; } = "Pendiente";

        [MaxLength(500)]
        public string? AccionCorrectiva { get; set; }

        public DateTime? FechaAtencionUtc { get; set; }

        [MaxLength(300)]
        public string? Observaciones { get; set; }

        // Relación con el registro de temperatura
        public RegistroTemperatura RegistroTemperatura
        { get; set; } = null!;
    }
}

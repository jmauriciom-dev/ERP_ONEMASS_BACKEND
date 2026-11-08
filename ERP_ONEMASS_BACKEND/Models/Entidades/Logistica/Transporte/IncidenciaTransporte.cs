
using System;
using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Logistica.Transporte
{
    public class IncidenciaTransporte : EntidadAuditable
    {
        [Key]
        public int IdIncidenciaTransporte { get; set; }

        [Required]
        public int IdProgramacionTransporte { get; set; }

        [Required]
        public DateTime FechaIncidencia { get; set; } = DateTime.UtcNow;

        [Required]
        [MaxLength(50)]
        public string TipoIncidencia { get; set; } = string.Empty;

        [Required]
        [MaxLength(500)]
        public string Descripcion { get; set; } = string.Empty;

        [Required]
        [MaxLength(20)]
        public string NivelGravedad { get; set; } = "Baja";

        [Required]
        [MaxLength(20)]
        public string Estado { get; set; } = "Pendiente";

        [MaxLength(500)]
        public string? AccionCorrectiva { get; set; }

        public DateTime? FechaResolucion { get; set; }

        // Relación con la programación del transporte
        public ProgramacionTransporte ProgramacionTransporte
        { get; set; } = null!;
    }
}

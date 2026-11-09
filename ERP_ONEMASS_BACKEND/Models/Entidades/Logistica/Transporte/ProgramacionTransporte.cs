
using System;
using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Logistica.Transporte
{
    public class ProgramacionTransporte : EntidadAuditable
    {
        [Key]
        public int IdProgramacionTransporte { get; set; }

        // Solicitud de transporte
        [Required]
        public int IdSolicitudTransporte { get; set; }

        // Vehículo asignado
        [Required]
        public int IdVehiculo { get; set; }

        // Conductor asignado
        [Required]
        public int IdConductor { get; set; }

        // Ruta asignada
        [Required]
        public int IdRuta { get; set; }

        // Fechas programadas
        [Required]
        public DateTime FechaSalidaProgramada { get; set; }

        [Required]
        public DateTime FechaLlegadaEstimada { get; set; }

        // Fechas reales
        public DateTime? FechaSalidaReal { get; set; }

        public DateTime? FechaLlegadaReal { get; set; }

        [Required]
        [MaxLength(20)]
        public string Estado { get; set; } = "Programada";

        [MaxLength(300)]
        public string? Observaciones { get; set; }

        // Relaciones con otras entidades
        public SolicitudTransporte SolicitudTransporte { get; set; } = null!;

        public Vehiculo Vehiculo { get; set; } = null!;

        public Conductor Conductor { get; set; } = null!;

        public Ruta Ruta { get; set; } = null!;
    }
}

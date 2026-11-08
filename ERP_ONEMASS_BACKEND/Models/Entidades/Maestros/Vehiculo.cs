
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Maestros
{
    public class Vehiculo : EntidadAuditable
    {
        [Key]
        public int IdVehiculo { get; set; }

        [Required]
        [MaxLength(10)]
        public string Placa { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        public string Marca { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        public string Modelo { get; set; } = string.Empty;

        [Required]
        [MaxLength(30)]
        public string TipoVehiculo { get; set; } = string.Empty;

        public int? AnioFabricacion { get; set; }

        [Required]
        [Range(typeof(decimal), "0.01", "999999999.99")]
        [Column(TypeName = "decimal(12,2)")]
        public decimal CapacidadKg { get; set; }

        public bool EsRefrigerado { get; set; } = false;

        [Column(TypeName = "date")]
        public DateTime? FechaVencimientoSoat { get; set; }

        [Column(TypeName = "date")]
        public DateTime? FechaVencimientoRevisionTecnica { get; set; }

        [Required]
        [MaxLength(20)]
        public string Estado { get; set; } = "Disponible";

        [MaxLength(300)]
        public string? Observaciones { get; set; }
    }
}

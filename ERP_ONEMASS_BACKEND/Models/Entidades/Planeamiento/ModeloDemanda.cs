using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Planeamiento
{
    /// <summary>
    /// PE.01.02.01 y PE.01.02.02 - Un modelo entrenado (XGBoost o LightGBM),
    /// su selección como "modelo óptimo" y la aprobación de la
    /// Jefatura de Planeamiento.
    /// </summary>
    public class ModeloDemanda : EntidadAuditable
    {
        [Key]
        public int Id { get; set; }

        public int CicloPlaneamientoId { get; set; }
        public CicloPlaneamiento? CicloPlaneamiento { get; set; }

        public int DatasetLogisticoId { get; set; }
        public DatasetLogistico? DatasetLogistico { get; set; }

        public AlgoritmoDemanda Algoritmo { get; set; }

        /// <summary>Ej.: xgb-2026.11-v3</summary>
        [Required]
        [MaxLength(50)]
        public string VersionModelo { get; set; } = string.Empty;

        /// <summary>Hiperparámetros finales en formato JSON.</summary>
        public string HiperparametrosJson { get; set; } = "{}";

        // División temporal de datos (entrenamiento / validación)
        public DateTime EntrenamientoDesde { get; set; }
        public DateTime EntrenamientoHasta { get; set; }
        public DateTime ValidacionDesde { get; set; }
        public DateTime ValidacionHasta { get; set; }

        public EstadoEntrenamientoModelo EstadoEntrenamiento { get; set; } = EstadoEntrenamientoModelo.Entrenando;

        // Métricas globales de validación (en %)
        [Column(TypeName = "decimal(9,4)")] public decimal? Mape { get; set; }
        [Column(TypeName = "decimal(9,4)")] public decimal? Wape { get; set; }
        [Column(TypeName = "decimal(9,4)")] public decimal? Sesgo { get; set; }

        [MaxLength(300)]
        public string? RutaArtefacto { get; set; }

        public DateTime? FechaEntrenamiento { get; set; }

        // Selección y aprobación (flujo de PE.01.02.02)
        public bool EsModeloOptimo { get; set; }

        public EstadoAprobacionModelo EstadoAprobacion { get; set; } = EstadoAprobacionModelo.Propuesto;

        public int? SeleccionadoPorUsuarioId { get; set; }
        public Usuario? SeleccionadoPorUsuario { get; set; }

        public int? AprobadoPorUsuarioId { get; set; }
        public Usuario? AprobadoPorUsuario { get; set; }

        public DateTime? FechaAprobacion { get; set; }

        [MaxLength(500)]
        public string? ComentarioAprobacion { get; set; }

        public ICollection<ValidacionModelo> Validaciones { get; set; } = new List<ValidacionModelo>();
        public ICollection<PronosticoDemanda> Pronosticos { get; set; } = new List<PronosticoDemanda>();
    }
}

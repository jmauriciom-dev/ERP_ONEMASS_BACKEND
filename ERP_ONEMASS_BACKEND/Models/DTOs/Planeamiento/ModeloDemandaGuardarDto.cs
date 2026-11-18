using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Planeamiento
{
    // Lo que el frontend ENVÍA al backend para registrar una corrida de entrenamiento.
    public class ModeloDemandaGuardarDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "El ciclo de planeamiento es obligatorio.")]
        public int CicloPlaneamientoId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "El dataset logístico es obligatorio.")]
        public int DatasetLogisticoId { get; set; }

        [Range(1, short.MaxValue, ErrorMessage = "El algoritmo es obligatorio.")]
        public short AlgoritmoId { get; set; }

        [Required(ErrorMessage = "La versión del modelo es obligatoria.")]
        [StringLength(50, ErrorMessage = "La versión del modelo debe tener como máximo 50 caracteres.")]
        public string VersionModelo { get; set; } = string.Empty;

        // Hiperparámetros en formato JSON. Si viene vacío se guarda "{}".
        public string? HiperparametrosJson { get; set; }

        [Required(ErrorMessage = "La fecha de inicio del entrenamiento es obligatoria.")]
        public DateTime EntrenamientoDesde { get; set; }

        [Required(ErrorMessage = "La fecha de fin del entrenamiento es obligatoria.")]
        public DateTime EntrenamientoHasta { get; set; }

        [Required(ErrorMessage = "La fecha de inicio de la validación es obligatoria.")]
        public DateTime ValidacionDesde { get; set; }

        [Required(ErrorMessage = "La fecha de fin de la validación es obligatoria.")]
        public DateTime ValidacionHasta { get; set; }
    }
}
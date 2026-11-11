using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Planeamiento
{
    // Lo que el frontend ENVÍA al backend (registrar / actualizar).
    public class CicloPlaneamientoGuardarDto
    {
        [Required(ErrorMessage = "El código del ciclo es obligatorio.")]
        [StringLength(20, ErrorMessage = "El código debe tener como máximo 20 caracteres.")]
        public string Codigo { get; set; } = string.Empty;

        [StringLength(250, ErrorMessage = "La descripción debe tener como máximo 250 caracteres.")]
        public string? Descripcion { get; set; }

        [Required(ErrorMessage = "La fecha de inicio es obligatoria.")]
        public DateTime FechaInicio { get; set; }

        public DateTime? FechaFin { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "El responsable es obligatorio.")]
        public int ResponsableUsuarioId { get; set; }
    }
}

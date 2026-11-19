using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Planeamiento
{
    // Selección del modelo óptimo (PE.01.02.02).
    public class SeleccionarModeloDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "El usuario es obligatorio.")]
        public int UsuarioId { get; set; }
    }

    // Aprobación o rechazo del modelo óptimo por la Jefatura de Planeamiento.
    public class DecisionModeloDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "El usuario es obligatorio.")]
        public int UsuarioId { get; set; }

        [StringLength(500, ErrorMessage = "El comentario debe tener como máximo 500 caracteres.")]
        public string? Comentario { get; set; }
    }
}
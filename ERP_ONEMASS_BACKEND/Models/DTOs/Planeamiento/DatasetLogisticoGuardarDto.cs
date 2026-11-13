using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Planeamiento
{
    // Lo que el frontend ENVÍA al backend (registrar / actualizar).
    public class DatasetLogisticoGuardarDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "El ciclo de planeamiento es obligatorio.")]
        public int CicloPlaneamientoId { get; set; }

        [Required(ErrorMessage = "La fecha desde de la ventana histórica es obligatoria.")]
        public DateTime VentanaDesde { get; set; }

        [Required(ErrorMessage = "La fecha hasta de la ventana histórica es obligatoria.")]
        public DateTime VentanaHasta { get; set; }

        // null = todos los productos
        public int? AlcanceCategoriaProductoId { get; set; }
    }
}

using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Maestros
{
    public class Lote : EntidadAuditable
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string CodigoLote { get; set; } = string.Empty;

        [Required]
        public int ProductoId { get; set; }
        public Producto? Producto { get; set; }

        public DateTime? FechaFabricacion { get; set; }

        [Required]
        public DateTime FechaVencimiento { get; set; }

        [Required]
        [MaxLength(30)]
        public string EstadoCalidad { get; set; } = "Optimo"; 

        public bool Bloqueado { get; set; } = false;

        public bool Activo { get; set; } = true;
    }
}

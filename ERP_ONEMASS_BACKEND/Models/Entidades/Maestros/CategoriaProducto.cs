using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Maestros
{
    public class CategoriaProducto : EntidadAuditable
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(20)]
        public string Codigo { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string Nombre { get; set; } = string.Empty;

        [MaxLength(250)]
        public string Descripcion { get; set; } = string.Empty;

        [MaxLength(20)]
        public string CondicionAlmacenamientoDefault { get; set; } = "SECO";

        public bool EsPerecedero { get; set; } = true;

        public bool Activo { get; set; } = true;

        public ICollection<Producto> Productos { get; set; } = new List<Producto>();
    }
}

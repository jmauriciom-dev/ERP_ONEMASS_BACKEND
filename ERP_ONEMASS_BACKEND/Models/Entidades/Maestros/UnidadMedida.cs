using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Maestros
{
    public class UnidadMedida : EntidadAuditable
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(10)]
        public string CodigoSunat { get; set; } = string.Empty;

        [Required]
        [MaxLength(10)]
        public string Abreviatura { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        public string Nombre { get; set; } = string.Empty;

        public bool PermiteDecimales { get; set; } = false;

        [Column(TypeName = "decimal(18,4)")]
        public decimal FactorConversionUnidades { get; set; } = 1;

        public bool Activo { get; set; } = true;

        public ICollection<Producto> Productos { get; set; } = new List<Producto>();
    }
}

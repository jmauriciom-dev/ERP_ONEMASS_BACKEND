using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Maestros
{
    public class UbicacionAnaquel : EntidadAuditable
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int ZonaAlmacenId { get; set; }
        public ZonaAlmacen? ZonaAlmacen { get; set; }

        [Required]
        [MaxLength(30)]
        public string CodigoUbicacion { get; set; } = string.Empty;

        [MaxLength(10)]
        public string Pasillo { get; set; } = string.Empty;

        [MaxLength(10)]
        public string Rack { get; set; } = string.Empty;

        [MaxLength(10)]
        public string Nivel { get; set; } = string.Empty;

        [Column(TypeName = "decimal(18,2)")]
        public decimal PesoMaximoKg { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal VolumenMaximoM3 { get; set; }

        public bool BloqueadoParaConteo { get; set; } = false; 

        public bool Activo { get; set; } = true;
    }
}

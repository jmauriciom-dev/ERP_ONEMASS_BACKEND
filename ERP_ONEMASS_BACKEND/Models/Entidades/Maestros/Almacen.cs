using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Maestros
{
    public class Almacen : EntidadAuditable
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(20)]
        public string Codigo { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string Nombre { get; set; } = string.Empty;

        [MaxLength(50)]
        public string TipoAlmacen { get; set; } = string.Empty;

        [MaxLength(200)]
        public string Direccion { get; set; } = string.Empty;

        [MaxLength(10)]
        public string Ubigeo { get; set; } = string.Empty;

        public int? TiendaId { get; set; }

        public int? SucursalId { get; set; }
        public Sucursal? Sucursal { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal CapacidadTotalM3 { get; set; }

        public bool Activo { get; set; } = true;

        public ICollection<ZonaAlmacen> Zonas { get; set; } = new List<ZonaAlmacen>();
    }
}

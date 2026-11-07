using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Maestros
{
    public class ZonaAlmacen : EntidadAuditable
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int AlmacenId { get; set; }
        public Almacen? Almacen { get; set; }

        [Required]
        [MaxLength(20)]
        public string Codigo { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string Nombre { get; set; } = string.Empty;

        [Required]
        [MaxLength(20)]
        public string CondicionAmbiente { get; set; } = "SECO";

        [Column(TypeName = "decimal(5,2)")]
        public decimal? TemperaturaMinimaC { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal? TemperaturaMaximaC { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal CapacidadM3 { get; set; }

        public bool Activo { get; set; } = true;

        // Propiedad de navegación
        public ICollection<UbicacionAnaquel> Ubicaciones { get; set; } = new List<UbicacionAnaquel>();
    }
}

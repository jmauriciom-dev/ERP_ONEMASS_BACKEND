using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Maestros
{
    /// <summary>
    /// Establecimiento físico de la empresa (Tienda, CEDI u oficina administrativa).
    /// Agrupa uno o varios almacenes funcionales sin reemplazar la entidad Almacen.
    /// </summary>
    public class Sucursal : EntidadAuditable
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(20)]
        public string Codigo { get; set; } = string.Empty;

        [Required]
        [MaxLength(120)]
        public string Nombre { get; set; } = string.Empty;

        [Required]
        [MaxLength(30)]
        public string TipoSucursal { get; set; } = string.Empty;

        [MaxLength(10)]
        public string? CodigoEstablecimientoSunat { get; set; }

        [Required]
        [MaxLength(200)]
        public string Direccion { get; set; } = string.Empty;

        [Required]
        [MaxLength(10)]
        public string Ubigeo { get; set; } = string.Empty;

        [MaxLength(30)]
        public string? Telefono { get; set; }

        public int? CentroCostoId { get; set; }
        public CentroCosto? CentroCosto { get; set; }

        public bool Activo { get; set; } = true;

        public ICollection<Almacen> Almacenes { get; set; } = new List<Almacen>();
    }
}

using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Maestros
{
    public class CentroCosto
    {
        [Key]
        public int CentroCostoId { get; set; }

        [Required, StringLength(20)]
        public string Codigo { get; set; } = string.Empty;

        [Required, StringLength(150)]
        public string Nombre { get; set; } = string.Empty;

        [StringLength(250)]
        public string? Descripcion { get; set; }

        public int? CentroCostoPadreId { get; set; }

        public CentroCosto? CentroCostoPadre { get; set; }

        public ICollection<CentroCosto> CentrosHijos { get; set; } = [];
    }
}

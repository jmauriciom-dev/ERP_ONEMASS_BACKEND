using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.ActivosFijos
{
    public class ClaseActivo : EntidadAuditable
    {
        [Key]
        public int Id { get; set; }

        [Required, MaxLength(30)]
        public string Codigo { get; set; } = string.Empty;

        [Required, MaxLength(120)]
        public string Nombre { get; set; } = string.Empty;

        [MaxLength(250)]
        public string Descripcion { get; set; } = string.Empty;

        public int VidaUtilMeses { get; set; }
        public decimal PorcentajeDepreciacionAnual { get; set; }

        [MaxLength(20)]
        public string CuentaContableActivo { get; set; } = "33";

        [MaxLength(20)]
        public string CuentaContableDepreciacion { get; set; } = "39";

        public bool Activo { get; set; } = true;
    }
}
using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad
{
    public class CuentaContable: Base.EntidadAuditable
    {
        [Key]
        public int CuentaContableId { get; set; }

        [Required, StringLength(20)]
        public string Codigo { get; set; } = string.Empty;

        [Required, StringLength(200)]
        public string Nombre { get; set; } = string.Empty;

        [Required, StringLength(20)]
        public string NaturalezaCodigo { get; set; } = string.Empty;

        public bool PermiteMovimiento { get; set; }
    }
}

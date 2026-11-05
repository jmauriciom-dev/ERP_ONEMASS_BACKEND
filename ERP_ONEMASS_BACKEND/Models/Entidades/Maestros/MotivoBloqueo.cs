using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Maestros
{
    public class MotivoBloqueo
    {
        [Key]
        public int MotivoBloqueoId { get; set; }

        [Required, StringLength(20)]
        public string Codigo { get; set; } = string.Empty;

        [Required, StringLength(150)]
        public string Nombre { get; set; } = string.Empty;

        public bool Habilitado { get; set; } = true;
    }
}

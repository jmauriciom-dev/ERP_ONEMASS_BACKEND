using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Maestros
{
    public class MotivoRechazoPago
    {
        [Key]
        public int MotivoRechazoPagoId { get; set; }

        [Required, StringLength(20)]
        public string Codigo { get; set; } = string.Empty;

        [Required, StringLength(150)]
        public string Nombre { get; set; } = string.Empty;

        [Required, StringLength(20)]
        public string OrigenCodigo { get; set; } = string.Empty;

        public bool Habilitado { get; set; } = true;
    }
}


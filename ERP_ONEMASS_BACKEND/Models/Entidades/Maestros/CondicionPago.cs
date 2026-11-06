using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Maestros
{
    public class CondicionPago: Base.EntidadAuditable
    {
        [Key]
        public int CondicionPagoId { get; set; }

        [Required, StringLength(20)]
        public string Codigo { get; set; } = string.Empty;

        [Required, StringLength(100)]
        public string Nombre { get; set; } = string.Empty;

        public short DiasCredito { get; set; }

        public bool EsContado { get; set; }

        public bool PermiteCuotas { get; set; }

        public short? CantidadCuotas { get; set; }
    }
}

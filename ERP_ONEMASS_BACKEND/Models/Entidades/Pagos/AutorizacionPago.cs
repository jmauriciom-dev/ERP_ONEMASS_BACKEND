using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Pagos
{
    public class AutorizacionPago: Base.EntidadAuditable
    {
        [Key]
        public long AutorizacionPagoId { get; set; }

        public long ProgramacionPagoId { get; set; }

        public int UsuarioAutorizadorId { get; set; }

        public short NivelAutorizacion { get; set; }

        public DecisionAutorizacionPago Decision { get; set; }
       = DecisionAutorizacionPago.Pendiente;

        public DateTimeOffset? FechaDecision { get; set; }

        [StringLength(500)]
        public string? Comentario { get; set; }

        public ProgramacionPago ProgramacionPago { get; set; } = null!;
        public Usuario UsuarioAutorizador { get; set; } = null!;
    }
}

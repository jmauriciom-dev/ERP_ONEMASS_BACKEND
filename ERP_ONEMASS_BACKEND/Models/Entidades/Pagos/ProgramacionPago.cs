using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Enums;
namespace ERP_ONEMASS_BACKEND.Models.Entidades.Pagos
{
    public class ProgramacionPago: Base.EntidadAuditable
    {
        [Key]
        public long ProgramacionPagoId { get; set; }

        [Required, StringLength(30)]
        public string Codigo { get; set; } = string.Empty;

        public DateOnly FechaProgramacion { get; set; }

        public DateOnly FechaPropuestaPago { get; set; }

        [Required, StringLength(3)]
        public string MonedaCodigo { get; set; } = "PEN";

        [Precision(18, 2)]
        public decimal ImporteTotal { get; set; }

        [Required, StringLength(30)]
        public EstadoProgramacionPago EstadoCodigo { get; set; } = EstadoProgramacionPago.Borrador;

        public ICollection<ProgramacionPagoDetalle> Detalles { get; set; }
            = [];
    }
}

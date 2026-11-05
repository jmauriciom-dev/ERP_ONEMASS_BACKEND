using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Enums;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad
{
    public class AsientoContable: Base.EntidadAuditable
    {
        [Key]
        public long AsientoContableId { get; set; }

        [Required, StringLength(30)]
        public string NumeroAsiento { get; set; } = string.Empty;

        public DateOnly FechaContable { get; set; }

        [Required, StringLength(40)]
        public string TipoOperacionCodigo { get; set; } = string.Empty;

        [Required, StringLength(3)]
        public string MonedaCodigo { get; set; } = "PEN";

        [Required, StringLength(500)]
        public string Glosa { get; set; } = string.Empty;

        [Precision(18, 2)]
        public decimal TotalDebe { get; set; }

        [Precision(18, 2)]
        public decimal TotalHaber { get; set; }

        public EstadoAsientoContable Estado { get; set; }
            = EstadoAsientoContable.Propuesto;

        public ICollection<AsientoContableDetalle> Detalles { get; set; }
            = [];
    }
}

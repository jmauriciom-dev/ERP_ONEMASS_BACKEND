using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Costos
{
    public class CostoAdquisicion: Base.EntidadAuditable
    {
        [Key]
        public long CostoAdquisicionId { get; set; }

        public long RecepcionId { get; set; }

        public DateTimeOffset FechaCalculo { get; set; }
            = DateTimeOffset.UtcNow;

        [Required, StringLength(3)]
        public string MonedaCodigo { get; set; } = "PEN";

        [Precision(18, 2)]
        public decimal PrecioNetoCompra { get; set; }

        [Precision(18, 2)]
        public decimal Descuentos { get; set; }

        [Precision(18, 2)]
        public decimal CostosAtribuibles { get; set; }

        [Precision(18, 2)]
        public decimal ImpuestosNoRecuperables { get; set; }

        [Precision(18, 2)]
        public decimal CostoTotal { get; set; }

        [Required, StringLength(20)]
        public string EstadoCodigo { get; set; } = "CALCULADO";

        public ICollection<CostoAdquisicionDetalle> Detalles { get; set; }
            = [];
    }
}

using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Costos
{
    public class KardexValorizado: Base.EntidadAuditable
    {
        [Key]
        public long KardexValorizadoId { get; set; }

        public long MovimientoInventarioId { get; set; }

        public long ProductoId { get; set; }

        public int AlmacenId { get; set; }

        [StringLength(50)]
        public string? Lote { get; set; }

        public DateTimeOffset FechaMovimiento { get; set; }

        [Required, StringLength(30)]
        public string TipoMovimientoCodigo { get; set; } = string.Empty;

        [Precision(18, 4)]
        public decimal CantidadEntrada { get; set; }

        [Precision(18, 4)]
        public decimal CantidadSalida { get; set; }

        [Precision(18, 6)]
        public decimal CostoUnitario { get; set; }

        [Precision(18, 2)]
        public decimal ValorMovimiento { get; set; }

        [Precision(18, 4)]
        public decimal CantidadSaldo { get; set; }

        [Precision(18, 2)]
        public decimal ValorSaldo { get; set; }
    }
}

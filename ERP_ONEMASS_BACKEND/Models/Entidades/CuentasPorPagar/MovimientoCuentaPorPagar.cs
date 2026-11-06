using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Enums;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar
{
    public class MovimientoCuentaPorPagar: Base.EntidadAuditable
    {
        [Key]
        public long MovimientoCuentaPorPagarId { get; set; }

        public long CuentaPorPagarId { get; set; }

        public TipoMovimientoCuentaPorPagar TipoMovimiento { get; set; }

        public DateTimeOffset FechaMovimiento { get; set; }
            = DateTimeOffset.UtcNow;

        [Precision(18, 2)]
        public decimal Importe { get; set; }

        [Precision(18, 2)]
        public decimal SaldoAnterior { get; set; }

        [Precision(18, 2)]
        public decimal SaldoPosterior { get; set; }

        [StringLength(250)]
        public string? Descripcion { get; set; }

        [StringLength(50)]
        public string? DocumentoReferencia { get; set; }

        public CuentaPorPagar CuentaPorPagar { get; set; } = null!;
    }
}

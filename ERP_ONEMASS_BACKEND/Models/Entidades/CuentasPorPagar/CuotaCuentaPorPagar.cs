using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar
{
    public class CuotaCuentaPorPagar: Base.EntidadAuditable
    {
        [Key]
        public long CuotaCuentaPorPagarId { get; set; }

        public long CuentaPorPagarId { get; set; }

        public short NumeroCuota { get; set; }

        public DateOnly FechaVencimiento { get; set; }

        [Precision(18, 2)]
        public decimal ImporteCuota { get; set; }

        [Precision(18, 2)]
        public decimal SaldoCuota { get; set; }

        public CuentaPorPagar CuentaPorPagar { get; set; } = null!;
    }
}

using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Pagos
{
    public class ProgramacionPagoDetalle: Base.EntidadAuditable
    {
        [Key]
        public long ProgramacionPagoDetalleId { get; set; }

        public long ProgramacionPagoId { get; set; }

        public long CuentaPorPagarId { get; set; }

        public long CuotaCuentaPorPagarId { get; set; }

        [Precision(18, 2)]
        public decimal ImporteProgramado { get; set; }

        public short Prioridad { get; set; }

        [Precision(18, 2)]
        public decimal DescuentoProntoPago { get; set; }

        public ProgramacionPago ProgramacionPago { get; set; } = null!;

        public CuentaPorPagar CuentaPorPagar { get; set; } = null!;

        public CuotaCuentaPorPagar CuotaCuentaPorPagar { get; set; } = null!;
    }
}

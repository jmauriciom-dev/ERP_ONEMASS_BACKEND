using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Models.Enums;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Pagos
{
    public class AplicacionPago: Base.EntidadAuditable
    {
        [Key]
        public long AplicacionPagoId { get; set; }

        public long PagoProveedorId { get; set; }

        public long CuentaPorPagarId { get; set; }

        [Precision(18, 2)]
        public decimal ImporteAplicado { get; set; }

        [Precision(18, 2)]
        public decimal SaldoAnterior { get; set; }

        [Precision(18, 2)]
        public decimal SaldoPosterior { get; set; }

        public TipoAplicacionPago TipoAplicacion { get; set; }

        public PagoProveedor PagoProveedor { get; set; } = null!;

        public CuentaPorPagar CuentaPorPagar { get; set; } = null!;
    }
}

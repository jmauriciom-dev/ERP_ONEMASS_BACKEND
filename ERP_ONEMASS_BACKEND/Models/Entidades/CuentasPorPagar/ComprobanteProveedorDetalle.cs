using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar
{
    public class ComprobanteProveedorDetalle
    {

        [Key]
        public long ComprobanteProveedorDetalleId { get; set; }

        public long ComprobanteProveedorId { get; set; }

        public long ProductoId { get; set; }

        [Precision(18, 4)]
        public decimal Cantidad { get; set; }

        [Precision(18, 6)]
        public decimal PrecioUnitario { get; set; }

        [Precision(18, 2)]
        public decimal ImporteTotal { get; set; }

        public ComprobanteProveedor ComprobanteProveedor { get; set; }
            = null!;

    }

}

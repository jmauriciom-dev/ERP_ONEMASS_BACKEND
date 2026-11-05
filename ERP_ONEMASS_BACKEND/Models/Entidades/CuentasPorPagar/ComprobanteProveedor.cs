using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar
{
    [Table("ComprobantesProveedor")]
    public class ComprobanteProveedor: Base.EntidadAuditable
    {

        [Key]
        public long ComprobanteProveedorId { get; set; }

        public int ProveedorId { get; set; }

        [Required, StringLength(10)]
        public string TipoComprobanteCodigo { get; set; } = string.Empty;

        [Required, StringLength(10)]
        public string Serie { get; set; } = string.Empty;

        [Required, StringLength(20)]
        public string Numero { get; set; } = string.Empty;

        public DateOnly FechaEmision { get; set; }

        public DateOnly FechaRecepcion { get; set; }

        [Required, StringLength(3)]
        public string MonedaCodigo { get; set; } = "PEN";

        [Precision(18, 2)]
        public decimal Subtotal { get; set; }

        [Precision(18, 2)]
        public decimal Impuesto { get; set; }

        [Precision(18, 2)]
        public decimal ImporteTotal { get; set; }

        public long? OrdenCompraId { get; set; }

        public long? RecepcionId { get; set; }

        public Proveedor Proveedor { get; set; } = null!;

        public ICollection<ComprobanteProveedorDetalle> Detalles { get; set; }
            = [];
        public TipoComprobante TipoComprobante { get; set; } = null!;
        public Moneda Moneda { get; set; } = null!;
    }
}

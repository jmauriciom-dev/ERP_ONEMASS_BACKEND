using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar
{
    [Table("ComprobantesProveedor")]
    public class ComprobanteProveedor
        : Base.EntidadAuditable
    {
        [Key]
        public long ComprobanteProveedorId { get; set; }

        /* =========================
           Proveedor
           ========================= */

        public int ProveedorId { get; set; }

        public Proveedor Proveedor { get; set; } = null!;

        /* =========================
           Identificación tributaria
           ========================= */

        [Required]
        [StringLength(10)]
        public string TipoComprobanteCodigo { get; set; }
            = string.Empty;

        [Required]
        [StringLength(10)]
        public string Serie { get; set; }
            = string.Empty;

        [Required]
        [StringLength(20)]
        public string Numero { get; set; }
            = string.Empty;

        /*
         * Fecha que aparece en la factura,
         * nota de crédito o nota de débito.
         */
        public DateOnly FechaEmision { get; set; }

        /*
         * Momento en que el ERP recibió
         * o registró el XML/PDF.
         * Esta fecha la asigna el backend.
         */
        public DateTime FechaRecepcionDocumento { get; set; }
            = DateTime.UtcNow;

        /* =========================
           Moneda e importes
           ========================= */

        [Required]
        [StringLength(3)]
        public string MonedaCodigo { get; set; }
            = "PEN";

        [Precision(18, 2)]
        public decimal Subtotal { get; set; }

        [Precision(18, 2)]
        public decimal Impuesto { get; set; }

        [Precision(18, 2)]
        public decimal ImporteTotal { get; set; }

        /* =========================
           Documentos relacionados
           ========================= */

        public long? OrdenCompraId { get; set; }

        public OrdenCompra? OrdenCompra { get; set; }

        public long? RecepcionId { get; set; }

        public Recepcion? Recepcion { get; set; }

        /* =========================
           Navegaciones
           ========================= */

        public TipoComprobante TipoComprobante { get; set; }
            = null!;

        public Moneda Moneda { get; set; }
            = null!;

        public ICollection<ComprobanteProveedorDetalle>
            Detalles
        {
            get;
            set;
        } = new List<ComprobanteProveedorDetalle>();
    }
}
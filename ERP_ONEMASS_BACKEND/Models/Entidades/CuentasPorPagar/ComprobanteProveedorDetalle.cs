using ERP_ONEMASS_BACKEND.Models.Entidades.Inventario;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar
{
    public class ComprobanteProveedorDetalle
    {
        [Key]
        public long ComprobanteProveedorDetalleId { get; set; }

        public long ComprobanteProveedorId { get; set; }

        public int NumeroLinea { get; set; }

        public int ProductoId { get; set; }

        public long? OrdenCompraDetalleId { get; set; }

        public long? RecepcionDetalleId { get; set; }

        [StringLength(50)]
        public string? CodigoProductoProveedor { get; set; }

        [Required]
        [StringLength(300)]
        public string Descripcion { get; set; }
            = string.Empty;

        [Precision(18, 4)]
        public decimal Cantidad { get; set; }

        [Precision(18, 6)]
        public decimal PrecioUnitario { get; set; }

        [Precision(18, 2)]
        public decimal Subtotal { get; set; }

        [Precision(9, 4)]
        public decimal PorcentajeImpuesto { get; set; }
            = 18m;

        [Precision(18, 2)]
        public decimal ImporteImpuesto { get; set; }

        [Precision(18, 2)]
        public decimal ImporteTotal { get; set; }

        // Navegaciones

        public ComprobanteProveedor ComprobanteProveedor
        {
            get;
            set;
        } = null!;

        public Producto Producto
        {
            get;
            set;
        } = null!;

        public OrdenCompraDetalle? OrdenCompraDetalle
        {
            get;
            set;
        }

        public RecepcionDetalle? RecepcionDetalle
        {
            get;
            set;
        }
    }
}
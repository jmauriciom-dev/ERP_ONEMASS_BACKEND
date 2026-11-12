using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;

namespace ERP_ONEMASS_BACKEND.Models.Entidades
{
    public class OrdenCompraDetalle
    {
        public long Id { get; set; }

        public long OrdenCompraId { get; set; }

        public long? SolicitudCotizacionItemId { get; set; }

        public int? ProductoId { get; set; }

        [MaxLength(200)]
        public string? Descripcion { get; set; }

        [MaxLength(30)]
        public string? Unidad { get; set; }

        // Orden de la línea dentro del documento
        public int NumeroLinea { get; set; }

        // Cantidades
        public decimal CantidadOrdenada { get; set; }

        /*
         * Este valor puede mantenerse como acumulado para facilitar
         * consultas. Solo Recepción debería actualizarlo cuando se
         * confirme una recepción.
         */
        public decimal CantidadRecibida { get; set; }

        // Precio negociado en la orden
        public decimal PrecioUnitario { get; set; }

        // Descuento de la línea
        public decimal PorcentajeDescuento { get; set; }

        public decimal ImporteDescuento { get; set; }

        // Base imponible de la línea
        public decimal Subtotal { get; set; }

        // Impuesto
        public decimal PorcentajeImpuesto { get; set; } = 18m;

        public decimal ImporteImpuesto { get; set; }

        // Total final de la línea
        public decimal ImporteTotal { get; set; }

        [Required]
        [MaxLength(30)]
        public string Estado { get; set; } = "PENDIENTE";

        [MaxLength(300)]
        public string? Observacion { get; set; }

        // Navegaciones
        public OrdenCompra OrdenCompra { get; set; } = null!;

        public Producto? Producto { get; set; }
    }
}

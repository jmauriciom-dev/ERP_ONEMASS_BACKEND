using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Compras
{
    [Table("SolicitudPedidoDetalle")]
    [Index(nameof(SolicitudPedidoId), nameof(NumeroLinea), IsUnique = true)]
    public class SolicitudPedidoDetalle
    {
        [Key]
        public long Id { get; set; }

        public long SolicitudPedidoId { get; set; }

        public int NumeroLinea { get; set; }

        // Null cuando la línea es un servicio (no hay catálogo de servicios todavía).
        public int? ProductoId { get; set; }

        [Required, StringLength(200)]
        public string Descripcion { get; set; } = string.Empty;

        [Required, StringLength(30)]
        public string Unidad { get; set; } = string.Empty;

        [Precision(18, 4)]
        public decimal Cantidad { get; set; }

        public SolicitudPedido SolicitudPedido { get; set; } = null!;

        public Producto? Producto { get; set; }
    }
}

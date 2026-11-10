using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Compras
{
    /// <summary>Tabla puente: qué solicitudes de pedido se consolidaron en cada solicitud de cotización.</summary>
    [Table("SolicitudCotizacionSolicitud")]
    [Index(nameof(SolicitudCotizacionId), nameof(SolicitudPedidoId), IsUnique = true)]
    public class SolicitudCotizacionSolicitud
    {
        [Key]
        public long Id { get; set; }

        public long SolicitudCotizacionId { get; set; }

        public long SolicitudPedidoId { get; set; }

        public SolicitudCotizacion SolicitudCotizacion { get; set; } = null!;

        public SolicitudPedido SolicitudPedido { get; set; } = null!;
    }
}

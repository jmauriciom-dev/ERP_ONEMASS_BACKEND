using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Distribucion
{
    /// <summary>Recepción del pedido en la tienda: conteo físico contra la guía de remisión.</summary>
    [Table("RecepcionTienda")]
    [Index(nameof(PedidoReposicionId), IsUnique = true)]
    public class RecepcionTienda : EntidadAuditable
    {
        [Key]
        public long Id { get; set; }

        public long PedidoReposicionId { get; set; }

        public long GuiaRemisionId { get; set; }

        public DateTime FechaRecepcion { get; set; }

        [Required, StringLength(20)]
        public string Estado { get; set; } = "CONFORME";

        [StringLength(500)]
        public string? Observacion { get; set; }

        public PedidoReposicion PedidoReposicion { get; set; } = null!;

        public GuiaRemision GuiaRemision { get; set; } = null!;

        public ICollection<RecepcionTiendaDetalle> Detalles { get; set; } = [];
    }
}

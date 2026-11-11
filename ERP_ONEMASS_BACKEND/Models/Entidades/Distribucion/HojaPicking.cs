using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Distribucion
{
    /// <summary>Hoja de picking: ruta de recolección del pedido dentro del CEDI.</summary>
    [Table("HojaPicking")]
    [Index(nameof(Numero), IsUnique = true)]
    [Index(nameof(PedidoReposicionId), IsUnique = true)]
    public class HojaPicking : EntidadAuditable
    {
        [Key]
        public long Id { get; set; }

        [Required, StringLength(30)]
        public string Numero { get; set; } = string.Empty;          // PK-2026-0001

        public long PedidoReposicionId { get; set; }

        [Required, StringLength(100)]
        public string Operario { get; set; } = string.Empty;

        [Required, StringLength(20)]
        public string Estado { get; set; } = "GENERADA";

        public DateTime FechaGeneracion { get; set; }

        public DateTime? FechaConfirmacion { get; set; }

        public PedidoReposicion PedidoReposicion { get; set; } = null!;

        public ICollection<HojaPickingDetalle> Detalles { get; set; } = [];
    }
}

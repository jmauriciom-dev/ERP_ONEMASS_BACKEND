using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Distribucion
{
    [Table("PedidoReposicionDetalle")]
    [Index(nameof(PedidoReposicionId), nameof(ProductoId), IsUnique = true)]
    public class PedidoReposicionDetalle
    {
        [Key]
        public long Id { get; set; }

        public long PedidoReposicionId { get; set; }

        public int NumeroLinea { get; set; }

        public int ProductoId { get; set; }

        [Precision(18, 4)]
        public decimal CantidadSolicitada { get; set; }

        public PedidoReposicion PedidoReposicion { get; set; } = null!;

        public Producto Producto { get; set; } = null!;
    }
}

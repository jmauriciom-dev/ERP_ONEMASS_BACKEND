using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Distribucion
{
    [Table("RecepcionTiendaDetalle")]
    [Index(nameof(RecepcionTiendaId), nameof(ProductoId), IsUnique = true)]
    public class RecepcionTiendaDetalle
    {
        [Key]
        public long Id { get; set; }

        public long RecepcionTiendaId { get; set; }

        public int ProductoId { get; set; }

        [Precision(18, 4)]
        public decimal CantidadEnviada { get; set; }

        [Precision(18, 4)]
        public decimal CantidadRecibida { get; set; }

        public RecepcionTienda RecepcionTienda { get; set; } = null!;

        public Producto Producto { get; set; } = null!;
    }
}

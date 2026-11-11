using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Distribucion
{
    [Table("GuiaRemisionDetalle")]
    [Index(nameof(GuiaRemisionId), nameof(NumeroLinea), IsUnique = true)]
    public class GuiaRemisionDetalle
    {
        [Key]
        public long Id { get; set; }

        public long GuiaRemisionId { get; set; }

        public int NumeroLinea { get; set; }

        public int ProductoId { get; set; }

        [Required, StringLength(200)]
        public string Descripcion { get; set; } = string.Empty;

        [Required, StringLength(30)]
        public string Unidad { get; set; } = string.Empty;

        [Precision(18, 4)]
        public decimal Cantidad { get; set; }

        public GuiaRemision GuiaRemision { get; set; } = null!;

        public Producto Producto { get; set; } = null!;
    }
}

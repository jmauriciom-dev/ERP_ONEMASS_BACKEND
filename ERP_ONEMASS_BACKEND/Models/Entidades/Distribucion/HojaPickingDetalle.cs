using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Distribucion
{
    /// <summary>Línea de recolección: un producto en una ubicación de anaquel, en orden de ruta.</summary>
    [Table("HojaPickingDetalle")]
    [Index(nameof(HojaPickingId), nameof(NumeroLinea), IsUnique = true)]
    public class HojaPickingDetalle
    {
        [Key]
        public long Id { get; set; }

        public long HojaPickingId { get; set; }

        public int NumeroLinea { get; set; }                        // orden de recorrido

        public int ProductoId { get; set; }

        public int UbicacionAnaquelId { get; set; }

        [Required, StringLength(30)]
        public string CodigoUbicacion { get; set; } = string.Empty;

        [Precision(18, 4)]
        public decimal CantidadSolicitada { get; set; }

        [Precision(18, 4)]
        public decimal CantidadRecolectada { get; set; }

        public HojaPicking HojaPicking { get; set; } = null!;

        public Producto Producto { get; set; } = null!;

        public UbicacionAnaquel UbicacionAnaquel { get; set; } = null!;
    }
}

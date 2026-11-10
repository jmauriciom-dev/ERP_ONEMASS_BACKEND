using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Compras
{
    [Table("CotizacionDetalle")]
    [Index(nameof(CotizacionId), nameof(SolicitudCotizacionItemId), IsUnique = true)]
    public class CotizacionDetalle
    {
        [Key]
        public long Id { get; set; }

        public long CotizacionId { get; set; }

        public long SolicitudCotizacionItemId { get; set; }

        [Precision(18, 6)]
        public decimal PrecioUnitario { get; set; }

        [Precision(18, 2)]
        public decimal Importe { get; set; }

        public Cotizacion Cotizacion { get; set; } = null!;

        public SolicitudCotizacionItem SolicitudCotizacionItem { get; set; } = null!;
    }
}

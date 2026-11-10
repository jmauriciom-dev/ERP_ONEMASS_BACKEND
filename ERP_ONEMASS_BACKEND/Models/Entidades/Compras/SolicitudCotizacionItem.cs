using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Compras
{
    /// <summary>Ítem consolidado: suma de las cantidades de todas las solicitudes incluidas.</summary>
    [Table("SolicitudCotizacionItem")]
    [Index(nameof(SolicitudCotizacionId), nameof(NumeroLinea), IsUnique = true)]
    public class SolicitudCotizacionItem
    {
        [Key]
        public long Id { get; set; }

        public long SolicitudCotizacionId { get; set; }

        public int NumeroLinea { get; set; }

        public int? ProductoId { get; set; }

        [Required, StringLength(200)]
        public string Descripcion { get; set; } = string.Empty;

        [Required, StringLength(30)]
        public string Unidad { get; set; } = string.Empty;

        [Precision(18, 4)]
        public decimal CantidadTotal { get; set; }

        public SolicitudCotizacion SolicitudCotizacion { get; set; } = null!;

        public Producto? Producto { get; set; }
    }
}

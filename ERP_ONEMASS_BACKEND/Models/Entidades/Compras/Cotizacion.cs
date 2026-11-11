using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Compras
{
    /// <summary>Cotización que responde un proveedor a una solicitud de cotización.</summary>
    [Table("Cotizacion")]
    [Index(nameof(SolicitudCotizacionId), nameof(ProveedorId), IsUnique = true)]
    public class Cotizacion : EntidadAuditable
    {
        [Key]
        public long Id { get; set; }

        public long SolicitudCotizacionId { get; set; }

        public int ProveedorId { get; set; }

        public DateOnly FechaCotizacion { get; set; }

        public int PlazoEntregaDias { get; set; }

        [Required, StringLength(3)]
        public string MonedaCodigo { get; set; } = "PEN";

        [Precision(18, 2)]
        public decimal Total { get; set; }

        [Required, StringLength(20)]
        public string Estado { get; set; } = "REGISTRADA";

        public SolicitudCotizacion SolicitudCotizacion { get; set; } = null!;

        public Proveedor Proveedor { get; set; } = null!;

        public Moneda Moneda { get; set; } = null!;

        public ICollection<CotizacionDetalle> Detalles { get; set; } = [];
    }
}

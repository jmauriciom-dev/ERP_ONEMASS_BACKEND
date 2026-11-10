using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Compras
{
    /// <summary>Proveedores invitados a cotizar (mínimo 3).</summary>
    [Table("SolicitudCotizacionProveedor")]
    [Index(nameof(SolicitudCotizacionId), nameof(ProveedorId), IsUnique = true)]
    public class SolicitudCotizacionProveedor
    {
        [Key]
        public long Id { get; set; }

        public long SolicitudCotizacionId { get; set; }

        public int ProveedorId { get; set; }

        public SolicitudCotizacion SolicitudCotizacion { get; set; } = null!;

        public Proveedor Proveedor { get; set; } = null!;
    }
}

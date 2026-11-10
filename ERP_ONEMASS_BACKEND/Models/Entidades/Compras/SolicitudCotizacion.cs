using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Compras
{
    /// <summary>
    /// Consolida solicitudes de pedido aprobadas y las envía a cotizar a mínimo 3 proveedores.
    /// También guarda la selección del proveedor y la decisión del comité de compras.
    /// </summary>
    [Table("SolicitudCotizacion")]
    [Index(nameof(Numero), IsUnique = true)]
    public class SolicitudCotizacion : EntidadAuditable
    {
        [Key]
        public long Id { get; set; }

        [Required, StringLength(30)]
        public string Numero { get; set; } = string.Empty;          // SC-2026-0001

        public DateOnly FechaSolicitud { get; set; }

        public DateOnly FechaLimiteRespuesta { get; set; }

        [Required, StringLength(30)]
        public string Estado { get; set; } = "ABIERTA";

        [StringLength(500)]
        public string? Observacion { get; set; }

        // Selección del proveedor (la cotización elegida tiene Estado = SELECCIONADA)
        [StringLength(500)]
        public string? JustificacionSeleccion { get; set; }

        public DateTime? FechaSeleccion { get; set; }

        // Decisión del comité de compras
        public DateTime? FechaAprobacionComite { get; set; }

        [StringLength(500)]
        public string? MotivoRechazoComite { get; set; }

        // Orden de compra generada desde la cotización ganadora
        public long? OrdenCompraId { get; set; }

        public OrdenCompra? OrdenCompra { get; set; }

        public ICollection<SolicitudCotizacionItem> Items { get; set; } = [];

        public ICollection<SolicitudCotizacionSolicitud> Solicitudes { get; set; } = [];

        public ICollection<SolicitudCotizacionProveedor> Proveedores { get; set; } = [];

        public ICollection<Cotizacion> Cotizaciones { get; set; } = [];
    }
}

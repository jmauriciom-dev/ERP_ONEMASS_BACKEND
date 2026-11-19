using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Compras
{
    /// <summary>
    /// Solicitud de pedido (SolPed): documento interno con el que un área pide materiales o servicios.
    /// La decisión de la jefatura (aprobar / rechazar) queda en esta misma tabla.
    /// </summary>
    [Table("SolicitudPedido")]
    [Index(nameof(Numero), IsUnique = true)]
    public class SolicitudPedido : EntidadAuditable
    {
        [Key]
        public long Id { get; set; }

        [Required, StringLength(30)]
        public string Numero { get; set; } = string.Empty;          // SP-2026-0001

        [Required, StringLength(100)]
        public string AreaSolicitante { get; set; } = string.Empty;

        // AlmacenDestinoId se incorporará después para materiales con ingreso físico a inventario.
        public int? SucursalId { get; set; }

        public int? CentroCostoId { get; set; }

        [Required, StringLength(10)]
        public string Tipo { get; set; } = "MATERIAL";               // MATERIAL | SERVICIO

        public DateOnly FechaSolicitud { get; set; }

        [StringLength(500)]
        public string? Observacion { get; set; }

        [Required, StringLength(30)]
        public string Estado { get; set; } = "PENDIENTE_AUTORIZACION";

        public DateTime? FechaDecision { get; set; }

        [StringLength(500)]
        public string? MotivoRechazo { get; set; }

        public Sucursal? Sucursal { get; set; }

        public CentroCosto? CentroCosto { get; set; }

        public ICollection<SolicitudPedidoDetalle> Detalles { get; set; } = [];
    }
}

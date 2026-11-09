using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Enumeraciones;

namespace ERP_ONEMASS_BACKEND.Models.Entidades;

/// <summary>
/// Diferencia detectada durante la recepción (PO.02.05.01) y su gestión posterior.
/// Propietario: Jhonatan. Es distinta de ValidacionDocumentaria (control financiero).
/// </summary>
public class Discrepancia : EntidadAuditable
{
    public long Id { get; set; }

    public long RecepcionId { get; set; }
    public Recepcion Recepcion { get; set; } = null!;

    public long? RecepcionDetalleId { get; set; }
    public RecepcionDetalle? RecepcionDetalle { get; set; }

    public long? InspeccionLoteId { get; set; }
    public InspeccionLote? InspeccionLote { get; set; }

    public int? ProductoId { get; set; }
    public Producto? Producto { get; set; }

    /// <summary>Subproceso donde se detectó: PO.02.01 a PO.02.04.</summary>
    [Required, MaxLength(10)]
    public string Etapa { get; set; } = string.Empty;

    public TipoDiscrepancia Tipo { get; set; }
    public OrigenDiscrepancia Origen { get; set; } = OrigenDiscrepancia.Sistema;

    [Column(TypeName = "decimal(18,3)")]
    public decimal Cantidad { get; set; }

    [Required, MaxLength(300)]
    public string Detalle { get; set; } = string.Empty;

    // Gestión
    public EstadoDiscrepancia Estado { get; set; } = EstadoDiscrepancia.Abierta;
    public AccionDiscrepancia Accion { get; set; } = AccionDiscrepancia.Pendiente;

    // Resolución
    public DateTime? FechaResolucion { get; set; }
    public int? ResueltaPorUsuarioId { get; set; }
    public Usuario? ResueltaPor { get; set; }

    [MaxLength(300)]
    public string? ComentarioResolucion { get; set; }
}
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Enumeraciones;

namespace ERP_ONEMASS_BACKEND.Models.Entidades;

/// <summary>
/// Orden de ingreso al almacén (PO.02.05.02). La consume Inventario para
/// generar el movimiento de entrada. Propietario: Jhonatan.
/// </summary>
public class OrdenIngreso : EntidadAuditable
{
    public long Id { get; set; }

    /// <summary>Correlativo legible: OI-2026-000001.</summary>
    [Required, MaxLength(20)]
    public string Numero { get; set; } = string.Empty;

    public long RecepcionId { get; set; }
    public Recepcion Recepcion { get; set; } = null!;

    public int AlmacenId { get; set; }
    public Almacen Almacen { get; set; } = null!;

    public DateTime Fecha { get; set; }
    public EstadoOrdenIngreso Estado { get; set; } = EstadoOrdenIngreso.Emitida;

    [Column(TypeName = "decimal(18,3)")]
    public decimal TotalAceptado { get; set; }

    // Autorización del Jefe de Almacén
    // TODO: pasar a obligatorio cuando exista el login
    public int? AutorizadaPorUsuarioId { get; set; }
    public Usuario? AutorizadaPor { get; set; }

    /// <summary>Nombre tal como se imprime en el documento.</summary>
    [Required, MaxLength(100)]
    public string AutorizadoPorNombre { get; set; } = string.Empty;
    public DateTime? FechaAutorizacion { get; set; }

    // PO.02.05.03 Notificar recepción
    public DateTime? FechaNotificacion { get; set; }

    /// <summary>Cuando Inventario la atiende y genera el movimiento de entrada.</summary>
    public DateTime? FechaAtencion { get; set; }

    [MaxLength(300)]
    public string? Observaciones { get; set; }

    public List<OrdenIngresoDetalle> Detalles { get; set; } = new();
}
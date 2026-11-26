using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Enums;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;

public class PeriodoContableHistorial
{
    [Key]
    public long PeriodoContableHistorialId { get; set; }

    public int PeriodoContableId { get; set; }

    public EstadoPeriodoContable EstadoAnterior { get; set; }

    public EstadoPeriodoContable EstadoNuevo { get; set; }

    [Required, StringLength(30)]
    public string Accion { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Motivo { get; set; }

    public DateTimeOffset FechaEvento { get; set; }

    public int UsuarioId { get; set; }

    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;

    [Timestamp]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public PeriodoContable PeriodoContable { get; set; } = null!;

    public Usuario Usuario { get; set; } = null!;
}

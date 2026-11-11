using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Enumeraciones;

namespace ERP_ONEMASS_BACKEND.Models.Entidades;

public class BitacoraRecepcion
{
    public long Id { get; set; }

    public long RecepcionId { get; set; }
    public Recepcion Recepcion { get; set; } = null!;

    [Required, MaxLength(12)]
    public string ActividadCodigo { get; set; } = string.Empty;
    public ActividadRecepcion Actividad { get; set; } = null!;

    public DateTime FechaRegistro { get; set; } = DateTime.UtcNow;

    /// <summary>Nulo cuando la actividad la ejecutó el sistema (automática).</summary>
    public int? UsuarioId { get; set; }
    public Usuario? Usuario { get; set; }

    public ResultadoActividad Resultado { get; set; } = ResultadoActividad.Completada;

    [MaxLength(300)]
    public string? Detalle { get; set; }

    public int? DuracionSegundos { get; set; }

    /// <summary>Tabla del registro generado, p. ej. InspeccionLote.</summary>
    [MaxLength(50)]
    public string? ReferenciaTipo { get; set; }
    public long? ReferenciaId { get; set; }
}
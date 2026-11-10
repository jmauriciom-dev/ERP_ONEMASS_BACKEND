using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Enumeraciones;

namespace ERP_ONEMASS_BACKEND.Models.Entidades;

public class RecepcionEvidencia : EntidadAuditable
{
    public long Id { get; set; }

    public long RecepcionId { get; set; }
    public Recepcion Recepcion { get; set; } = null!;
    public long? RecepcionDetalleId { get; set; }
    public RecepcionDetalle? RecepcionDetalle { get; set; }

    public long? DiscrepanciaId { get; set; }
    public Discrepancia? Discrepancia { get; set; }

    [Required, MaxLength(12)]
    public string CodigoActividad { get; set; } = string.Empty;

    public TipoEvidencia Tipo { get; set; } = TipoEvidencia.Foto;

    [Required, MaxLength(200)]
    public string NombreArchivo { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? TipoContenido { get; set; }

    public long TamanoBytes { get; set; }

    [Required, MaxLength(500)]
    public string UrlArchivo { get; set; } = string.Empty;

    [MaxLength(64)]
    public string? HashSha256 { get; set; }

    [MaxLength(300)]
    public string? Descripcion { get; set; }

    public DateTime FechaCaptura { get; set; } = DateTime.UtcNow;

    public int? CapturadaPorUsuarioId { get; set; }
    public Usuario? CapturadaPor { get; set; }
}
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema; 
using ERP_ONEMASS_BACKEND.Models.Enumeraciones;
namespace ERP_ONEMASS_BACKEND.Models.Entidades;

public class Recepcion
{

    public long Id { get; set; }

    [Required, MaxLength(20)]
    public string Numero { get; set; } = string.Empty;

    public long OrdenCompraId { get; set; }
    public OrdenCompra OrdenCompra { get; set; } = null!;

    public int ProveedorId { get; set; }

    public int? AlmacenId { get; set; }
    public DateTime FechaLlegada { get; set; }

    [Required, MaxLength(15)]
    public string Placa { get; set; } = string.Empty;

    [Required, MaxLength(150)]
    public string Transportista { get; set; } = string.Empty;

    [Required, MaxLength(11)]
    public string RucTransportista { get; set; } = string.Empty; // Validar 11 dígitos en Perú

    [Required, MaxLength(150)]
    public string ConductorNombre { get; set; } = string.Empty;

    [Required, MaxLength(15)]
    public string ConductorDocumento { get; set; } = string.Empty;

    [Required, MaxLength(4)]
    public string SerieGuia { get; set; } = string.Empty;

    [Required, MaxLength(20)]
    public string NumeroGuia { get; set; } = string.Empty;

    public DateOnly FechaEmisionGuia { get; set; }
    public EstadoGuia EstadoGuia { get; set; } = EstadoGuia.Pendiente;
    public DateTime? FechaVerificacionGuia { get; set; }

    [MaxLength(20)]
    public string? Muelle { get; set; }
    public DateTime? InicioDescarga { get; set; }
    public DateTime? FinDescarga { get; set; }
    public int? Bultos { get; set; }

    [Column(TypeName = "decimal(5,2)")] // NUEVO
    public decimal? Temperatura { get; set; }
    public EstadoRecepcion Estado { get; set; } = EstadoRecepcion.EnProceso; // EnProceso, Conforme, Observada, Rechazada, Anulada

    [MaxLength(500)]
    public string? Observaciones { get; set; }
    public DateTime? FechaCierre { get; set; }
    public int? CerradaPorUsuarioId { get; set; }
    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow; // Estándar UTC para servidores cloud
    public int CreadoPorUsuarioId { get; set; }
    public DateTime? FechaModificacion { get; set; }
    public int? ModificadoPorUsuarioId { get; set; }

    [Timestamp]
    public byte[] RowVersion { get; set; } = null!; // Control de concurrencia optimista nativo de EF Core

    // RELACIONES
    public List<RecepcionDetalle> Detalles { get; set; } = new();
    // public List<RecepcionEvidencia> Evidencias { get; set; } = new(); // Tabla aparte para fotos
    //public List<Discrepancias> Discrepancias { get; set; } = new();
    public OrdenIngreso? OrdenIngreso { get; set; }
}
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar;

[Table("SimulacionesIngresoFacturaProveedor")]
public class SimulacionIngresoFacturaProveedor
{
    [Key]
    public Guid SimulacionId { get; set; }

    [Required]
    [StringLength(30)]
    public string CanalOrigen { get; set; } = "XML";

    public bool EsDocumentoSimulado { get; set; }

    public int UsuarioId { get; set; }

    public int? SucursalId { get; set; }

    public int? ProveedorId { get; set; }

    [Required]
    [StringLength(11)]
    public string RucEmisor { get; set; } = string.Empty;

    [Required]
    [StringLength(10)]
    public string TipoComprobanteCodigo { get; set; } = string.Empty;

    [Required]
    [StringLength(10)]
    public string Serie { get; set; } = string.Empty;

    [Required]
    [StringLength(20)]
    public string Numero { get; set; } = string.Empty;

    [Required]
    [StringLength(3)]
    public string MonedaCodigo { get; set; } = "PEN";

    [Precision(18, 6)]
    public decimal TipoCambio { get; set; } = 1m;

    [Precision(18, 2)]
    public decimal Subtotal { get; set; }

    [Precision(18, 2)]
    public decimal DescuentoTotal { get; set; }

    [Precision(18, 2)]
    public decimal Impuesto { get; set; }

    [Precision(18, 2)]
    public decimal ImporteTotal { get; set; }

    public long? OrdenCompraId { get; set; }

    [StringLength(500)]
    public string? RecepcionIdsCsv { get; set; }

    [Required]
    [Column(TypeName = "nvarchar(max)")]
    public string PayloadNormalizadoJson { get; set; } = string.Empty;

    [Required]
    [Column(TypeName = "nvarchar(max)")]
    public string ResultadoSimulacionJson { get; set; } = string.Empty;

    [Required]
    [StringLength(64)]
    public string HashIntegridad { get; set; } = string.Empty;

    public bool PuedeConfirmar { get; set; }

    public bool DuplicadoPorHash { get; set; }

    public bool DuplicadoPorSerieNumero { get; set; }

    [StringLength(255)]
    public string? NombreArchivoXml { get; set; }

    [Column(TypeName = "nvarchar(max)")]
    public string? ContenidoXmlOriginal { get; set; }

    public long? TamanoBytesXml { get; set; }

    [StringLength(64)]
    public string? HashSha256Xml { get; set; }

    public bool ContieneFirmaDigital { get; set; }

    [Required]
    [StringLength(40)]
    public string EstadoFirmaDigital { get; set; } = "NO_EVALUADA";

    [StringLength(255)]
    public string? NombreArchivoCdr { get; set; }

    [Column(TypeName = "nvarchar(max)")]
    public string? ContenidoCdrOriginal { get; set; }

    public long? TamanoBytesCdr { get; set; }

    [StringLength(64)]
    public string? HashSha256Cdr { get; set; }

    [StringLength(10)]
    public string? CodigoRespuestaCdr { get; set; }

    [StringLength(500)]
    public string? DescripcionRespuestaCdr { get; set; }

    [Required]
    [StringLength(60)]
    public string EstadoSunatCdr { get; set; } = "SIN_EVIDENCIA_CDR";

    [Required]
    [StringLength(30)]
    public string Estado { get; set; } = "VIGENTE";

    [StringLength(150)]
    public string? IdempotencyKeyConfirmacion { get; set; }

    public long? ComprobanteProveedorId { get; set; }

    public long? DocumentoProveedorRecibidoId { get; set; }

    public DateTime FechaCreacionUtc { get; set; } = DateTime.UtcNow;

    public DateTime ExpiraEnUtc { get; set; }

    public DateTime? FechaConfirmacionUtc { get; set; }

    [Timestamp]
    public byte[] RowVersion { get; set; } = [1, 0, 0, 0, 0, 0, 0, 1];
}

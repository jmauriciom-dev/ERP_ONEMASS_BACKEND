using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Enums;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar
{
    [Table("DocumentoProveedorRecibido")]
    public class DocumentoProveedorRecibido
    {
        [Key]
        public long DocumentoProveedorRecibidoId { get; set; }

        /*
         * Puede ser NULL inicialmente porque el XML puede llegar
         * antes de que OneMASS identifique correctamente al emisor.
         */
        public int? ProveedorId { get; set; }

        public Proveedor? Proveedor { get; set; }

        /*
         * Comprobante generado después de procesar correctamente
         * el XML. Permanece NULL mientras el documento está pendiente.
         */
        public long? ComprobanteProveedorId { get; set; }

        public ComprobanteProveedor? ComprobanteProveedor
        {
            get;
            set;
        }

        public DateTime FechaRecepcionUtc { get; set; }
            = DateTime.UtcNow;

        public CanalRecepcionDocumento CanalRecepcion
        {
            get;
            set;
        }

        [Required]
        [MaxLength(255)]
        public string NombreArchivoOriginal { get; set; }
            = string.Empty;

        /*
         * Se utilizará cuando el XML sea trasladado a un sistema
         * de almacenamiento externo, como Azure Blob Storage.
         */
        [MaxLength(255)]
        public string? NombreArchivoAlmacenado { get; set; }

        /*
         * Ruta privada o identificador del almacenamiento externo.
         * En la versión actual permanece NULL porque el XML se
         * almacena directamente en Azure SQL.
         */
        [MaxLength(1000)]
        public string? RutaAlmacenamientoXml { get; set; }

        /*
         * Propiedades reservadas para futuras ampliaciones.
         */
        [MaxLength(1000)]
        public string? RutaAlmacenamientoPdf { get; set; }

        [MaxLength(1000)]
        public string? RutaAlmacenamientoCdr { get; set; }

        /*
         * Contenido original recibido desde la API.
         * En esta primera versión se almacena en Azure SQL.
         */
        [Required]
        [Column(TypeName = "nvarchar(max)")]
        public string ContenidoXml { get; set; }
            = string.Empty;

        [Required]
        [MaxLength(100)]
        public string TipoContenido { get; set; }
            = "application/xml";

        public long TamanoBytes { get; set; }

        /*
         * SHA-256 expresado en hexadecimal:
         * 32 bytes equivalen a 64 caracteres.
         */
        [Required]
        [MaxLength(64)]
        public string HashSha256 { get; set; }
            = string.Empty;

        public EstadoProcesamientoDocumento EstadoProcesamiento
        {
            get;
            set;
        } = EstadoProcesamientoDocumento.Recibido;

        [MaxLength(2000)]
        public string? MensajeError { get; set; }

        /*
         * Evita duplicar una transmisión cuando el proveedor
         * reintenta la misma solicitud.
         */
        [Required]
        [MaxLength(150)]
        public string IdempotencyKey { get; set; }
            = string.Empty;

        /*
         * Identificador enviado por el sistema externo,
         * cuando el proveedor utiliza integración automática.
         */
        [MaxLength(150)]
        public string? IdentificadorExterno { get; set; }

        public DateTime? FechaInicioProcesamientoUtc
        {
            get;
            set;
        }

        public DateTime? FechaFinProcesamientoUtc
        {
            get;
            set;
        }

        public int NumeroIntentosProcesamiento { get; set; }

        /*
         * Usuario que realizó la importación manual.
         * Permanece NULL cuando el documento llega directamente
         * mediante la API de integración.
         */
        public int? RecibidoPorUsuarioId { get; set; }

        public int? SucursalPropuestaId { get; set; }

        public long? OrdenCompraPropuestaId { get; set; }

        public long? RecepcionPropuestaId { get; set; }

        public bool ContieneFirmaDigital { get; set; }

        [Required]
        [MaxLength(40)]
        public string EstadoFirmaDigital { get; set; } = "NO_EVALUADA";

        [MaxLength(255)]
        public string? NombreArchivoCdr { get; set; }

        [Column(TypeName = "nvarchar(max)")]
        public string? ContenidoCdr { get; set; }

        public long? TamanoBytesCdr { get; set; }

        [MaxLength(64)]
        public string? HashSha256Cdr { get; set; }

        public DateTime? FechaAdjuntoCdrUtc { get; set; }

        public int? AdjuntadoCdrPorUsuarioId { get; set; }

        [MaxLength(10)]
        public string? CodigoRespuestaCdr { get; set; }

        [MaxLength(500)]
        public string? DescripcionRespuestaCdr { get; set; }

        [Required]
        [MaxLength(60)]
        public string EstadoSunatCdr { get; set; } = "SIN_EVIDENCIA_CDR";

        public DateTime FechaCreacion { get; set; }
            = DateTime.UtcNow;

        public DateTime? FechaModificacion { get; set; }

        [Timestamp]
        public byte[] RowVersion { get; set; } = [1, 0, 0, 0, 0, 0, 0, 1];
    }
}
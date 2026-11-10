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

        public CanalRecepcionDocumento CanalRecepcion { get; set; }

        [Required]
        [MaxLength(255)]
        public string NombreArchivoOriginal { get; set; }
            = string.Empty;

        /*
         * Nombre físico generado por OneMASS.
         * No debe utilizarse directamente el nombre enviado
         * por el proveedor.
         */
        [Required]
        [MaxLength(255)]
        public string NombreArchivoAlmacenado { get; set; }
            = string.Empty;

        /*
         * Ruta interna, URL de Azure Blob Storage o identificador
         * dentro del repositorio documental.
         */
        [Required]
        [MaxLength(1000)]
        public string RutaAlmacenamientoXml { get; set; }
            = string.Empty;

        [MaxLength(1000)]
        public string? RutaAlmacenamientoPdf { get; set; }

        [MaxLength(1000)]
        public string? RutaAlmacenamientoCdr { get; set; }

        [Required]
        [MaxLength(100)]
        public string TipoContenido { get; set; }
            = "application/xml";

        public long TamanoBytes { get; set; }

        /*
         * SHA-256 en hexadecimal ocupa 64 caracteres.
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
         * Evita que el proveedor registre dos veces la misma
         * transmisión al reintentar la solicitud.
         */
        [Required]
        [MaxLength(150)]
        public string IdempotencyKey { get; set; }
            = string.Empty;

        /*
         * Identificador enviado por el sistema externo,
         * si el proveedor utiliza integración automática.
         */
        [MaxLength(150)]
        public string? IdentificadorExterno { get; set; }

        public DateTime? FechaInicioProcesamientoUtc { get; set; }

        public DateTime? FechaFinProcesamientoUtc { get; set; }

        public int NumeroIntentosProcesamiento { get; set; }

        /*
         * Usuario que realizó la carga manual o revisión.
         * Puede ser NULL cuando el documento llegó directamente
         * mediante API.
         */
        public int? RecibidoPorUsuarioId { get; set; }

        public DateTime FechaCreacion { get; set; }
            = DateTime.UtcNow;

        public DateTime? FechaModificacion { get; set; }

        [Timestamp]
        public byte[] RowVersion { get; set; } = null!;
    }
}
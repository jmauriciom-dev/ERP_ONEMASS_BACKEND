using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar
{
    public class ValidacionDocumentaria
        : Base.EntidadAuditable
    {
        [Key]
        public long ValidacionDocumentariaId { get; set; }

        public long ComprobanteProveedorId { get; set; }

        public DateTimeOffset FechaValidacion { get; set; }
            = DateTimeOffset.UtcNow;

        public bool ExpedienteCompleto { get; set; }

        public bool ProveedorValido { get; set; }

        public bool ComprobanteValido { get; set; }

        public bool ComprobanteDuplicado { get; set; }

        public bool DocumentosCoincidentes { get; set; }

        [Required]
        [StringLength(30)]
        public string ResultadoCodigo { get; set; }
            = "PENDIENTE";

        [StringLength(500)]
        public string? ObservacionGeneral { get; set; }

        public ComprobanteProveedor ComprobanteProveedor
        {
            get;
            set;
        } = null!;
    }
}
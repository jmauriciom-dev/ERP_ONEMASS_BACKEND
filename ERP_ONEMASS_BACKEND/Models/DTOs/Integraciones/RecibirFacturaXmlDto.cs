using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Integraciones
{
    public class RecibirFacturaXmlDto
    {
        [Required]
        [MaxLength(255)]
        public string NombreArchivo { get; set; }
            = string.Empty;

        [Required]
        [MaxLength(150)]
        public string IdempotencyKey { get; set; }
            = string.Empty;

        [Required]
        public string ContenidoXml { get; set; }
            = string.Empty;
    }
}
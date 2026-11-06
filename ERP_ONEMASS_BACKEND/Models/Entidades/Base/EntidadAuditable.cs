using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Base
{
    public class EntidadAuditable
    {
        [Required]
        public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;

        public int? CreadoPorUsuarioId { get; set; }

        public DateTime? FechaModificacion { get; set; }

        public int? ModificadoPorUsuarioId { get; set; }

        [Required]
        public bool Habilitado { get; set; } = true;

        [Timestamp]
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    }
}

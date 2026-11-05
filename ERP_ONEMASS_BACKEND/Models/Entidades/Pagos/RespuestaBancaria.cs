using ERP_ONEMASS_BACKEND.Models.Enums;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Pagos
{
    public class RespuestaBancaria: Base.EntidadAuditable
    {
        [Key]
        public long RespuestaBancariaId { get; set; }

        public long OrdenPagoId { get; set; }

        [Required, StringLength(100)]
        public string ReferenciaBancaria { get; set; } = string.Empty;

        public DateTimeOffset FechaRespuesta { get; set; }

        public ResultadoBancario Resultado { get; set; }
    = ResultadoBancario.Pendiente;

        [StringLength(30)]
        public string? CodigoRespuesta { get; set; }

        [StringLength(500)]
        public string? MensajeRespuesta { get; set; }

        [Precision(18, 2)]
        public decimal ImporteConfirmado { get; set; }

        public OrdenPago OrdenPago { get; set; } = null!;
    }
}

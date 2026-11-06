using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Maestros
{
    public class TipoCambio
    {

        [Key]
        public long TipoCambioId { get; set; }

        public DateOnly Fecha { get; set; }

        [Required, StringLength(3)]
        public string MonedaOrigenCodigo { get; set; } = string.Empty;

        [Required, StringLength(3)]
        public string MonedaDestinoCodigo { get; set; } = "PEN";

        [Precision(18, 6)]
        public decimal TasaCompra { get; set; }

        [Precision(18, 6)]
        public decimal TasaVenta { get; set; }

        [Required, StringLength(50)]
        public string Fuente { get; set; } = string.Empty;

        public Moneda MonedaOrigen { get; set; } = null!;

        public Moneda MonedaDestino { get; set; } = null!;
    }
}

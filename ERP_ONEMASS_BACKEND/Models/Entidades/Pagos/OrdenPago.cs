using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Enums;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Pagos
{
    public class OrdenPago:Base.EntidadAuditable
    {
        [Key]
        public long OrdenPagoId { get; set; }

        public long ProgramacionPagoId { get; set; }

        [Required, StringLength(40)]
        public string CodigoOrden { get; set; } = string.Empty;

        public int CuentaBancariaOrigenId { get; set; }

        [Required, StringLength(3)]
        public string MonedaCodigo { get; set; } = "PEN";
        public Moneda Moneda { get; set; } = null!;

        [Precision(18, 2)]
        public decimal Importe { get; set; }

        public DateTimeOffset? FechaEnvio { get; set; }

        [StringLength(100)]
        public string? ReferenciaEnvio { get; set; }

        public EstadoOrdenPago Estado { get; set; }
    = EstadoOrdenPago.Generada;

        public int? UsuarioEjecutorId { get; set; }

        public ICollection<RespuestaBancaria> Respuestas { get; set; }
            = [];

        public ProgramacionPago ProgramacionPago { get; set; } = null!;
        public CuentaBancaria CuentaBancariaOrigen { get; set; } = null!;
        public Usuario? UsuarioEjecutor { get; set; }
    }
}

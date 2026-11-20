using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Enums;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar
{
    public class CuentaPorPagar: Base.EntidadAuditable
    {
        [Key]
        public long CuentaPorPagarId { get; set; }

        [Required, StringLength(30)]
        public string Codigo { get; set; } = string.Empty;

        public int ProveedorId { get; set; }

        public long ComprobanteProveedorId { get; set; }

        public DateOnly FechaRegistro { get; set; }

        public DateOnly FechaVencimiento { get; set; }

        [Required, StringLength(3)]
        public string MonedaCodigo { get; set; } = "PEN";

        [Precision(18, 6)]
        public decimal TipoCambio { get; set; } = 1m;

        [Precision(18, 2)]
        public decimal ImporteOriginal { get; set; }

        [Precision(18, 2)]
        public decimal ImporteMonedaBase { get; set; }

        [Precision(18, 2)]
        public decimal SaldoPendiente { get; set; }

        public EstadoCuentaPorPagar Estado { get; set; }
            = EstadoCuentaPorPagar.Pendiente;

        public bool Bloqueada { get; set; }

        [StringLength(250)]
        public string? MotivoBloqueo { get; set; }

        public DateTimeOffset? FechaBloqueo { get; set; }

        public int? BloqueadaPorUsuarioId { get; set; }

        public long? AsientoReconocimientoId { get; set; }

        public Proveedor Proveedor { get; set; } = null!;

        public ComprobanteProveedor ComprobanteProveedor { get; set; }
            = null!;

        public Contabilidad.AsientoContable? AsientoReconocimiento { get; set; }

        public ICollection<MovimientoCuentaPorPagar> Movimientos { get; set; }
            = [];

        public ICollection<CuotaCuentaPorPagar> Cuotas { get; set; }
            = [];

        public Moneda Moneda { get; set; } = null!;
        public Usuario? BloqueadaPorUsuario { get; set; }
    }
}

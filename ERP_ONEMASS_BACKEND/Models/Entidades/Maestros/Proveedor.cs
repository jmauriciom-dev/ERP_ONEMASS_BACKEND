using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar;
using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Maestros
{
    public class Proveedor: Base.EntidadAuditable
    {
        [Key]
        public int ProveedorId { get; set; }

        [Required, StringLength(11)]
        public string Ruc { get; set; } = string.Empty;

        [Required, StringLength(200)]
        public string RazonSocial { get; set; } = string.Empty;

        [StringLength(200)]
        public string? NombreComercial { get; set; }

        [StringLength(100)]
        public string? Correo { get; set; }

        [StringLength(20)]
        public string? Telefono { get; set; }

        [StringLength(250)]
        public string? Direccion { get; set; }

        [Required, StringLength(3)]
        public string MonedaCodigo { get; set; } = "PEN";

        public int CondicionPagoDias { get; set; }

        [Required, StringLength(20)]
        public string Estado { get; set; } = "ACTIVO";

        public ICollection<ComprobanteProveedor> Comprobantes { get; set; }
            = new List<ComprobanteProveedor>();

        public ICollection<CuentaPorPagar> CuentasPorPagar { get; set; }
            = new List<CuentaPorPagar>();
        public Moneda Moneda { get; set; } = null!;
    }
}

using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Pagos
{
    public class PagoProveedor: Base.EntidadAuditable
    {

        [Key]
        public long PagoProveedorId { get; set; }

        public long OrdenPagoId { get; set; }

        public int ProveedorId { get; set; }

        public DateOnly FechaPago { get; set; }

        [Required, StringLength(3)]
        public string MonedaCodigo { get; set; } = "PEN";

        [Precision(18, 2)]
        public decimal ImporteConfirmado { get; set; }

        [Required, StringLength(100)]
        public string ReferenciaBancaria { get; set; } = string.Empty;

        public long? AsientoContableId { get; set; }

        public ICollection<AplicacionPago> Aplicaciones { get; set; }
            = [];

        public OrdenPago OrdenPago { get; set; } = null!;
        public Proveedor Proveedor { get; set; } = null!;
        public Moneda Moneda { get; set; } = null!;
        public AsientoContable? AsientoContable { get; set; }

    }
}

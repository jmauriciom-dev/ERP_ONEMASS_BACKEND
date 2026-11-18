using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Maestros
{
    public class CuentaBancaria: EntidadAuditable
    {
        [Key]
        public int CuentaBancariaId { get; set; }

        public int EntidadBancariaId { get; set; }

        [Required, StringLength(3)]
        public string MonedaCodigo { get; set; } = "PEN";

        [Required, StringLength(30)]
        public string NumeroCuenta { get; set; } = string.Empty;

        [StringLength(30)]
        public string? CodigoCuentaInterbancario { get; set; }

        [Required, StringLength(100)]
        public string Titular { get; set; } = string.Empty;

        [Required, StringLength(20)]
        public string TipoCuentaCodigo { get; set; } = string.Empty;

        [Precision(18, 2)]
        public decimal LimiteOperacion { get; set; }

        public bool PermitePagos { get; set; } = true;

        public int? CuentaContableId { get; set; }

        public EntidadBancaria EntidadBancaria { get; set; } = null!;

        public Moneda Moneda { get; set; } = null!;

        public CuentaContable? CuentaContable { get; set; }
    }
}

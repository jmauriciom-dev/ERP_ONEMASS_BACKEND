using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad
{
    public class ParametrizacionContableDetalle
    {
        [Key]
        public int ParametrizacionContableDetalleId { get; set; }

        public int ParametrizacionContableId { get; set; }

        public int Orden { get; set; }

        [Required, StringLength(10)]
        public string TipoLinea { get; set; } = string.Empty; // DEBE | HABER

        [Required, StringLength(30)]
        public string Concepto { get; set; } = string.Empty; // BASE | IMPUESTO | TOTAL | INVENTARIO | COSTO_VENTA | DESCUENTO | RETENCION | DETRACCION | DIFERENCIA_CAMBIO | COMISION

        public int CuentaContableId { get; set; }

        [StringLength(100)]
        public string? FormulaImporte { get; set; }

        public bool RequiereCentroCosto { get; set; }

        public bool RequiereTercero { get; set; }

        public bool Habilitado { get; set; } = true;

        public ParametrizacionContable ParametrizacionContable { get; set; } = null!;

        public CuentaContable CuentaContable { get; set; } = null!;
    }
}

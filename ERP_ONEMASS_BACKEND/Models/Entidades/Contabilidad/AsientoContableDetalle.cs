using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad
{
    public class AsientoContableDetalle
    {
        [Key]
        public long AsientoContableDetalleId { get; set; }

        public long AsientoContableId { get; set; }

        public int CuentaContableId { get; set; }

        public int? CentroCostoId { get; set; }

        public int? SucursalId { get; set; }

        [StringLength(20)]
        public string? TerceroTipo { get; set; }

        public int? TerceroId { get; set; }

        [StringLength(30)]
        public string? Concepto { get; set; }

        [Precision(18, 2)]
        public decimal Debe { get; set; }

        [Precision(18, 2)]
        public decimal Haber { get; set; }

        [StringLength(200)]
        public string? Referencia { get; set; }

        public AsientoContable AsientoContable { get; set; } = null!;

        public CuentaContable CuentaContable { get; set; } = null!;
        public CentroCosto? CentroCosto { get; set; }
        public Sucursal? Sucursal { get; set; }
    }
}

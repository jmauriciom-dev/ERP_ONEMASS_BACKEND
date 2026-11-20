using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad
{
    public class ParametrizacionContable: Base.EntidadAuditable
    {
        [Key]
        public int ParametrizacionContableId { get; set; }

        [Required, StringLength(40)]
        public string TipoOperacionCodigo { get; set; } = string.Empty;

        [StringLength(40)]
        public string? TipoMovimientoCodigo { get; set; }

        public int CuentaDebeId { get; set; }

        public int CuentaHaberId { get; set; }

        public int? CentroCostoId { get; set; }

        public int? SucursalId { get; set; }

        [StringLength(30)]
        public string? TipoDocumento { get; set; }

        [StringLength(3)]
        public string? MonedaCodigo { get; set; }

        public DateOnly FechaInicio { get; set; }

        public DateOnly? FechaFin { get; set; }

        public CuentaContable CuentaDebe { get; set; } = null!;

        public CuentaContable CuentaHaber { get; set; } = null!;

        public Sucursal? Sucursal { get; set; }

        public ICollection<ParametrizacionContableDetalle> Detalles { get; set; } = [];
    }
}

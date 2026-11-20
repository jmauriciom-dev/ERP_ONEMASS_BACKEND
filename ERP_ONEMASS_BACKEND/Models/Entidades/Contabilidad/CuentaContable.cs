using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad
{
    public class CuentaContable: Base.EntidadAuditable
    {
        [Key]
        public int CuentaContableId { get; set; }

        [Required, StringLength(20)]
        public string Codigo { get; set; } = string.Empty;

        [Required, StringLength(200)]
        public string Nombre { get; set; } = string.Empty;

        [Required, StringLength(20)]
        public string NaturalezaCodigo { get; set; } = string.Empty;

        public bool PermiteMovimiento { get; set; }

        // Política contable y soporte de versiones PCGE (2019 / 2026)
        [Required, StringLength(30)]
        public string VersionPlanContable { get; set; } = "PCGE_2019";

        public DateOnly? VigenciaDesde { get; set; }

        public DateOnly? VigenciaHasta { get; set; }

        [StringLength(30)]
        public string? TipoCuenta { get; set; }

        public byte Nivel { get; set; } = 1;

        public int? CuentaPadreId { get; set; }

        public bool RequiereTercero { get; set; }

        public bool RequiereCentroCosto { get; set; }

        public bool RequiereSucursal { get; set; }

        public bool RequiereDocumento { get; set; }

        [StringLength(3)]
        public string? MonedaPermitida { get; set; }

        [Required, StringLength(20)]
        public string Estado { get; set; } = "ACTIVA";

        public CuentaContable? CuentaPadre { get; set; }
    }
}

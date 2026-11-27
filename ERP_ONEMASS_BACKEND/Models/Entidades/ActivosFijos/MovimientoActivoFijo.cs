using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.ActivosFijos
{
    public class MovimientoActivoFijo : EntidadAuditable
    {
        [Key]
        public int Id { get; set; }

        public int ActivoFijoId { get; set; }
        public ActivoFijo? ActivoFijo { get; set; }

        [Required, MaxLength(30)]
        public string TipoMovimiento { get; set; } = string.Empty;
        public DateTime FechaMovimiento { get; set; } = DateTime.Now;

        public int? AlmacenOrigenId { get; set; }
        public int? AlmacenDestinoId { get; set; }

        [MaxLength(150)]
        public string CustodioOrigen { get; set; } = string.Empty;

        [MaxLength(150)]
        public string CustodioDestino { get; set; } = string.Empty;

        [MaxLength(300)]
        public string MotivoObservacion { get; set; } = string.Empty;

        [MaxLength(50)]
        public string DocumentoSustento { get; set; } = string.Empty;

        public long? AsientoContableId { get; set; }
        public AsientoContable? AsientoContable { get; set; }

        public int? CentroCostoOrigenId { get; set; }
        public CentroCosto? CentroCostoOrigen { get; set; }

        public int? CentroCostoDestinoId { get; set; }
        public CentroCosto? CentroCostoDestino { get; set; }

        [Precision(18, 2)]
        public decimal? Importe { get; set; }
    }
}
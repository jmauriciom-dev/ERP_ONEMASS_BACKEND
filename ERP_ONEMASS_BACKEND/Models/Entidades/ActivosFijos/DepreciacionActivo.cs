using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.ActivosFijos
{
    public class DepreciacionActivo : EntidadAuditable
    {
        [Key]
        public int Id { get; set; }

        public int ActivoFijoId { get; set; }
        public ActivoFijo? ActivoFijo { get; set; }

        public int Anio { get; set; }
        public int Mes { get; set; }

        [MaxLength(10)]
        public string Periodo { get; set; } = string.Empty;
        public DateTime FechaCalculo { get; set; } = DateTime.Now;

        public decimal ValorLibrosAnterior { get; set; }
        public decimal CuotaDepreciacionMes { get; set; }
        public decimal DepreciacionAcumuladaNueva { get; set; }
        public decimal ValorLibrosNuevo { get; set; }

        public bool Contabilizado { get; set; } = false;
        public long? AsientoContableId { get; set; }
        public AsientoContable? AsientoContable { get; set; }

        [Required, MaxLength(20)]
        public string Estado { get; set; } = ActivosFijosContabilidadConstantes.EstadoDepreciacionGenerada;

        [Precision(18, 2)]
        public decimal BaseDepreciableAplicada { get; set; }

        public int? DiasDepreciados { get; set; }

        [Required, MaxLength(30)]
        public string MetodoDepreciacion { get; set; } = ActivosFijosContabilidadConstantes.MetodoLineaRecta;

        public int? CentroCostoId { get; set; }
        public CentroCosto? CentroCosto { get; set; }

        public long? AsientoReversionId { get; set; }
        public AsientoContable? AsientoReversion { get; set; }

        public DateTime? FechaReversionUtc { get; set; }

        [MaxLength(300)]
        public string? MotivoReversion { get; set; }
    }
}
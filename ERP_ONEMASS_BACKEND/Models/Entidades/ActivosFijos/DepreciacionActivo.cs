using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;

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
        public int? AsientoContableId { get; set; }
    }
}
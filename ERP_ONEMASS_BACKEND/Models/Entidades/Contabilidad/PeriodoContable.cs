using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Enums;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad
{
    public class PeriodoContable : EntidadAuditable
    {
        [Key]
        public int PeriodoContableId { get; set; }

        public int Anio { get; set; }

        public int Mes { get; set; }

        public EstadoPeriodoContable Estado { get; set; } = EstadoPeriodoContable.Abierto;

        public DateTimeOffset? FechaCierre { get; set; }

        public int? CerradoPorUsuarioId { get; set; }

        public DateTimeOffset? FechaReapertura { get; set; }

        public int? ReabiertoPorUsuarioId { get; set; }

        public Usuario? CerradoPorUsuario { get; set; }

        public Usuario? ReabiertoPorUsuario { get; set; }
    }
}

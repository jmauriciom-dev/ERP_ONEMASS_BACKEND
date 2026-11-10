using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Planeamiento
{
    /// <summary>
    /// PE.01 - Un ciclo de planeamiento (de "Inicio del ciclo" hasta
    /// "Plan enviado a PO.01" o "Plan devuelto para ajuste").
    /// Es la tabla raíz: casi todas las demás de Planeamiento cuelgan de aquí.
    /// </summary>
    public class CicloPlaneamiento : EntidadAuditable
    {
        [Key]
        public int Id { get; set; }

        /// <summary>Ej.: CP-2026-11</summary>
        [Required]
        [MaxLength(20)]
        public string Codigo { get; set; } = string.Empty;

        [MaxLength(250)]
        public string Descripcion { get; set; } = string.Empty;

        public DateTime FechaInicio { get; set; } = DateTime.UtcNow.Date;

        public DateTime? FechaFin { get; set; }

        public EstadoCicloPlaneamiento Estado { get; set; } = EstadoCicloPlaneamiento.Iniciado;

        public int ResponsableUsuarioId { get; set; }
        public Usuario? ResponsableUsuario { get; set; }

        public ICollection<ObservacionCiclo> Observaciones { get; set; } = new List<ObservacionCiclo>();
        public ICollection<DatasetLogistico> Datasets { get; set; } = new List<DatasetLogistico>();
        public ICollection<ModeloDemanda> Modelos { get; set; } = new List<ModeloDemanda>();
        public ICollection<PoliticaStock> Politicas { get; set; } = new List<PoliticaStock>();
        public ICollection<PlanReabastecimiento> Planes { get; set; } = new List<PlanReabastecimiento>();
    }
}

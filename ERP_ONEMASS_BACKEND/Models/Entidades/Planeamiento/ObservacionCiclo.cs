using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Planeamiento
{
    /// <summary>
    /// Todas las tareas "Registrar observaciones / inconsistencias / desviación"
    /// de los flujos por la rama NO del BPMN (datos, modelo, política, plan).
    /// </summary>
    public class ObservacionCiclo : EntidadAuditable
    {
        [Key]
        public int Id { get; set; }

        public int CicloPlaneamientoId { get; set; }
        public CicloPlaneamiento? CicloPlaneamiento { get; set; }

        /// <summary>Proceso o subproceso donde ocurrió. Ej.: PE.01.02.02</summary>
        [Required]
        [MaxLength(15)]
        public string CodigoProceso { get; set; } = string.Empty;

        public TipoObservacionCiclo Tipo { get; set; }

        [Required]
        [MaxLength(1000)]
        public string Descripcion { get; set; } = string.Empty;

        public int RegistradaPorUsuarioId { get; set; }
        public Usuario? RegistradaPorUsuario { get; set; }

        public bool Resuelta { get; set; }

        public DateTime? FechaResolucion { get; set; }
    }
}

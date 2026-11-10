using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Planeamiento
{
    /// <summary>
    /// PE.01.04 - Plan de reabastecimiento de un ciclo: autorización de la
    /// Jefatura / Comité de Compras y envío a PO.01.
    /// </summary>
    public class PlanReabastecimiento : EntidadAuditable
    {
        [Key]
        public int Id { get; set; }

        public int CicloPlaneamientoId { get; set; }
        public CicloPlaneamiento? CicloPlaneamiento { get; set; }

        public int PoliticaStockId { get; set; }
        public PoliticaStock? PoliticaStock { get; set; }

        public int Version { get; set; } = 1;

        public EstadoPlanReabastecimiento Estado { get; set; } = EstadoPlanReabastecimiento.Borrador;

        public int ElaboradoPorUsuarioId { get; set; }
        public Usuario? ElaboradoPorUsuario { get; set; }

        public int? AutorizadoPorUsuarioId { get; set; }
        public Usuario? AutorizadoPorUsuario { get; set; }

        public DateTime? FechaAutorizacion { get; set; }

        [MaxLength(500)]
        public string? ComentarioAutorizacion { get; set; }

        public DateTime? FechaEnvioPO01 { get; set; }

        public ICollection<OrdenReposicion> Ordenes { get; set; } = new List<OrdenReposicion>();
    }
}

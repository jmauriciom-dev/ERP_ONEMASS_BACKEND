using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Planeamiento
{
    /// <summary>
    /// PE.01.03.02 - Cabecera de la política de stock: versión, estado y la
    /// aprobación de la Jefatura de Logística.
    /// </summary>
    public class PoliticaStock : EntidadAuditable
    {
        [Key]
        public int Id { get; set; }

        public int CicloPlaneamientoId { get; set; }
        public CicloPlaneamiento? CicloPlaneamiento { get; set; }

        /// <summary>Modelo óptimo aprobado que sirvió de base de demanda.</summary>
        public int ModeloDemandaId { get; set; }
        public ModeloDemanda? ModeloDemanda { get; set; }

        public int Version { get; set; } = 1;

        public EstadoPoliticaStock Estado { get; set; } = EstadoPoliticaStock.Borrador;

        public int ElaboradaPorUsuarioId { get; set; }
        public Usuario? ElaboradaPorUsuario { get; set; }

        public int? AprobadaPorUsuarioId { get; set; }
        public Usuario? AprobadaPorUsuario { get; set; }

        public DateTime? FechaAprobacion { get; set; }

        [MaxLength(500)]
        public string? ComentarioAprobacion { get; set; }

        public DateTime? VigenteDesde { get; set; }
        public DateTime? VigenteHasta { get; set; }

        public ICollection<PoliticaStockDetalle> Detalles { get; set; } = new List<PoliticaStockDetalle>();
    }
}

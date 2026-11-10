using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Planeamiento
{
    /// <summary>PE.01.04.02 - SKU y cantidades de cada orden de reposición.</summary>
    public class OrdenReposicionDetalle : EntidadAuditable
    {
        [Key]
        public long Id { get; set; }

        public int OrdenReposicionId { get; set; }
        public OrdenReposicion? OrdenReposicion { get; set; }

        public int ProductoId { get; set; }
        public Producto? Producto { get; set; }

        /// <summary>Necesidad que originó esta línea (trazabilidad).</summary>
        public long? NecesidadReposicionId { get; set; }
        public NecesidadReposicion? NecesidadReposicion { get; set; }

        public int CantidadSugerida { get; set; }

        /// <summary>Lo que finalmente autoriza el Comité de Compras.</summary>
        public int? CantidadAprobada { get; set; }

        [Column(TypeName = "decimal(18,4)")]
        public decimal? CostoUnitarioEstimado { get; set; }
    }
}

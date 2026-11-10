using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Planeamiento
{
    /// <summary>
    /// PE.01.02.02 - Demanda pronosticada por SKU, almacén/tienda y fecha,
    /// generada por el modelo óptimo aprobado.
    /// </summary>
    public class PronosticoDemanda
    {
        [Key]
        public long Id { get; set; }

        public int ModeloDemandaId { get; set; }
        public ModeloDemanda? ModeloDemanda { get; set; }

        public int ProductoId { get; set; }
        public Producto? Producto { get; set; }

        public int AlmacenId { get; set; }
        public Almacen? Almacen { get; set; }

        [Column(TypeName = "date")]
        public DateTime Fecha { get; set; }

        [Column(TypeName = "decimal(18,3)")]
        public decimal DemandaPronosticada { get; set; }

        [Column(TypeName = "decimal(18,3)")]
        public decimal? LimiteInferior { get; set; }

        [Column(TypeName = "decimal(18,3)")]
        public decimal? LimiteSuperior { get; set; }
    }
}

using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Planeamiento
{
    /// <summary>
    /// PE.01.02.02 - Resultado del backtesting: MAPE, WAPE y sesgo de un modelo
    /// por familia de SKU (categoría de producto), comparado con la meta.
    /// </summary>
    public class ValidacionModelo : EntidadAuditable
    {
        [Key]
        public int Id { get; set; }

        public int ModeloDemandaId { get; set; }
        public ModeloDemanda? ModeloDemanda { get; set; }

        public int CategoriaProductoId { get; set; }
        public CategoriaProducto? CategoriaProducto { get; set; }

        public DateTime PeriodoDesde { get; set; }
        public DateTime PeriodoHasta { get; set; }

        [Column(TypeName = "decimal(9,4)")] public decimal Mape { get; set; }
        [Column(TypeName = "decimal(9,4)")] public decimal Wape { get; set; }
        [Column(TypeName = "decimal(9,4)")] public decimal Sesgo { get; set; }

        // Meta vigente al momento de validar (para que el histórico no cambie)
        [Column(TypeName = "decimal(9,4)")] public decimal MetaMape { get; set; }
        [Column(TypeName = "decimal(9,4)")] public decimal MetaWape { get; set; }

        /// <summary>¿Error del modelo dentro de la meta (MAPE / WAPE)?</summary>
        public bool CumpleMeta { get; set; }
    }
}

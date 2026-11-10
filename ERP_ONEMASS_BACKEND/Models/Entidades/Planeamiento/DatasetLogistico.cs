using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Planeamiento
{
    /// <summary>
    /// PE.01.01 - Dataset logístico de un ciclo: ventana histórica y alcance de
    /// SKU (PE.01.01.01), cobertura de datos y publicación (PE.01.01.02).
    /// </summary>
    public class DatasetLogistico : EntidadAuditable
    {
        [Key]
        public int Id { get; set; }

        public int CicloPlaneamientoId { get; set; }
        public CicloPlaneamiento? CicloPlaneamiento { get; set; }

        /// <summary>Se incrementa cada vez que se reextrae (¿Cobertura completa? = NO).</summary>
        public int Version { get; set; } = 1;

        public DateTime VentanaDesde { get; set; }
        public DateTime VentanaHasta { get; set; }

        /// <summary>Alcance de SKU: null = todos los productos.</summary>
        public int? AlcanceCategoriaProductoId { get; set; }
        public CategoriaProducto? AlcanceCategoriaProducto { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal CoberturaPct { get; set; }

        public long FilasConsolidadas { get; set; }

        public EstadoDatasetLogistico Estado { get; set; } = EstadoDatasetLogistico.Borrador;

        public DateTime? FechaPublicacion { get; set; }
    }
}

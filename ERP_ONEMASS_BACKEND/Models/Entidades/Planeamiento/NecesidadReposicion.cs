using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Planeamiento
{
    /// <summary>
    /// PE.01.04.01 - Necesidad neta de reposición por SKU y almacén:
    /// demanda del horizonte - stock disponible - stock en tránsito.
    /// </summary>
    public class NecesidadReposicion
    {
        [Key]
        public long Id { get; set; }

        public int CicloPlaneamientoId { get; set; }
        public CicloPlaneamiento? CicloPlaneamiento { get; set; }

        public int PoliticaStockId { get; set; }
        public PoliticaStock? PoliticaStock { get; set; }

        public int ProductoId { get; set; }
        public Producto? Producto { get; set; }

        public int AlmacenId { get; set; }
        public Almacen? Almacen { get; set; }

        public DateTime FechaCalculo { get; set; } = DateTime.UtcNow;

        /// <summary>Días que cubre el cálculo (horizonte de reposición).</summary>
        public short HorizonteDias { get; set; }

        [Column(TypeName = "decimal(18,3)")] public decimal DemandaHorizonte { get; set; }
        [Column(TypeName = "decimal(18,3)")] public decimal StockDisponible { get; set; }
        [Column(TypeName = "decimal(18,3)")] public decimal StockEnTransito { get; set; }
        public int StockMinimo { get; set; }

        // Calculadas por la base (SQL Server): no se asignan desde C#
        [Column(TypeName = "decimal(18,3)")] public decimal StockProyectado { get; private set; }
        [Column(TypeName = "decimal(18,3)")] public decimal NecesidadNeta { get; private set; }

        /// <summary>¿Stock proyectado bajo el mínimo?</summary>
        public bool RequiereReposicion { get; private set; }
    }
}

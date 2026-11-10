using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Planeamiento
{
    /// <summary>
    /// PE.01.01.01 - Fotografía histórica diaria de stock y movimientos.
    /// No confundir con StockUbicacion (saldo operativo ACTUAL, de Deisler):
    /// esta tabla es solo para analítica.
    /// </summary>
    public class FactStockDiario
    {
        [Key]
        public long Id { get; set; }

        public int DatasetLogisticoId { get; set; }
        public DatasetLogistico? DatasetLogistico { get; set; }

        public int FechaId { get; set; }
        public DimFecha? Fecha { get; set; }

        public int AlmacenId { get; set; }
        public Almacen? Almacen { get; set; }

        public int ProductoId { get; set; }
        public Producto? Producto { get; set; }

        [Column(TypeName = "decimal(18,3)")]
        public decimal StockCierre { get; set; }

        [Column(TypeName = "decimal(18,3)")]
        public decimal UnidadesEntrada { get; set; }

        [Column(TypeName = "decimal(18,3)")]
        public decimal UnidadesSalida { get; set; }

        /// <summary>Se calcula en la base: StockCierre = 0.</summary>
        public bool HuboQuiebre { get; private set; }
    }
}

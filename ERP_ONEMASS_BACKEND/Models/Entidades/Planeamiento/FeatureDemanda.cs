using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Planeamiento
{
    /// <summary>
    /// PE.01.01.02 - Variables de modelado (rezagos, calendario y promoción) por
    /// día, almacén y SKU. Es la tabla que lee el pipeline de ML (Python).
    /// Está desnormalizada a propósito: un modelo necesita todas las columnas
    /// en una sola fila.
    /// </summary>
    public class FeatureDemanda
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

        /// <summary>Variable objetivo: lo que se quiere predecir.</summary>
        [Column(TypeName = "decimal(18,3)")]
        public decimal UnidadesVendidas { get; set; }

        // Rezagos
        [Column(TypeName = "decimal(18,3)")] public decimal? Rezago1 { get; set; }
        [Column(TypeName = "decimal(18,3)")] public decimal? Rezago7 { get; set; }
        [Column(TypeName = "decimal(18,3)")] public decimal? Rezago14 { get; set; }
        [Column(TypeName = "decimal(18,3)")] public decimal? Rezago28 { get; set; }
        [Column(TypeName = "decimal(18,3)")] public decimal? MediaMovil7 { get; set; }
        [Column(TypeName = "decimal(18,3)")] public decimal? MediaMovil28 { get; set; }

        // Calendario
        public byte DiaSemana { get; set; }
        public byte Mes { get; set; }
        public bool EsFeriado { get; set; }
        public bool EsFinDeSemana { get; set; }
        public bool EsQuincena { get; set; }

        // Promoción y precio
        public bool EnPromocion { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal DescuentoPct { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal PrecioUnitario { get; set; }

        [Column(TypeName = "decimal(18,3)")]
        public decimal StockInicial { get; set; }
    }
}

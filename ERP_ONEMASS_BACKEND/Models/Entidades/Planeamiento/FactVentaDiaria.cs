using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Planeamiento
{
    /// <summary>
    /// PE.01.01.01 - Ventas consolidadas por día, almacén/tienda y SKU.
    /// Se carga en bloque desde el pipeline de datos: por eso no hereda
    /// EntidadAuditable (no la edita ningún usuario y son millones de filas).
    /// </summary>
    public class FactVentaDiaria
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
        public decimal UnidadesVendidas { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal VentaNeta { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal DescuentoPromedioPct { get; set; }

        public bool TienePromocion { get; set; }
    }
}

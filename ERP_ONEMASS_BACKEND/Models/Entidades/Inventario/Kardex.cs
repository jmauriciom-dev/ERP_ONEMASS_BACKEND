using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Inventario
{
    public class Kardex : EntidadAuditable
    {
        [Key]
        public int Id { get; set; }

        public int ProductoId { get; set; }
        public Producto? Producto { get; set; }

        public int AlmacenId { get; set; }
        public Almacen? Almacen { get; set; }
        public int MovimientoInventarioId { get; set; }
        public MovimientoInventario? MovimientoInventario { get; set; }

        public DateTime FechaTransaccion { get; set; }

        [MaxLength(10)]
        public string TipoOperacionSunat { get; set; } = string.Empty;

        public int CantidadEntrada { get; set; }
        public int CantidadSalida { get; set; }
        public int SaldoFisico { get; set; }

        [Column(TypeName = "decimal(18,4)")]
        public decimal CostoUnitario { get; set; }

        [Column(TypeName = "decimal(18,4)")]
        public decimal CostoTotal { get; set; }
    }
}

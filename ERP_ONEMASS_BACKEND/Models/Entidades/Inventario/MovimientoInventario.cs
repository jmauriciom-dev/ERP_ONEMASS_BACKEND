using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Inventario
{
    public class MovimientoInventario : EntidadAuditable
    {
        [Key]
        public int Id { get; set; }

        public int ProductoId { get; set; }
        public Producto? Producto { get; set; }

        public int AlmacenId { get; set; }
        public Almacen? Almacen { get; set; }

        public int? LoteId { get; set; }
        public Lote? Lote { get; set; }

        [Required]
        [MaxLength(20)]
        public string TipoMovimiento { get; set; } = string.Empty;

        public int Cantidad { get; set; }

        [MaxLength(100)]
        public string DocumentoReferencia { get; set; } = string.Empty;

        public DateTime FechaMovimiento { get; set; }

        [MaxLength(255)]
        public string Observacion { get; set; } = string.Empty;
    }
}

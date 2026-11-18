using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Enums;
using System.ComponentModel.DataAnnotations.Schema;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Maestros
{
    public class Producto : EntidadAuditable
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string SKU { get; set; } = string.Empty;

        [MaxLength(100)]
        public string CodigoBarras { get; set; } = string.Empty;

        [Required]
        [MaxLength(200)]
        public string Nombre { get; set; } = string.Empty;

        [Required]
        [MaxLength(10)]
        public string TipoCatalogo { get; set; } = TipoSolicitudPedido.Material;

        public string Descripcion { get; set; } = string.Empty;

        public int CategoriaProductoId { get; set; }
        public CategoriaProducto? CategoriaProducto { get; set; }

        public int UnidadMedidaId { get; set; }
        public UnidadMedida? UnidadMedida { get; set; }

        [Column(TypeName = "decimal(18,4)")]
        public decimal PesoKg { get; set; }

        [Column(TypeName = "decimal(18,4)")]
        public decimal VolumenM3 { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal PrecioVentaBase { get; set; }

        public int StockMinimo { get; set; }
        public int StockMaximo { get; set; }
        public int PuntoReorden { get; set; }

        public bool Activo { get; set; } = true;

        public ICollection<Lote> Lotes { get; set; } = new List<Lote>();
    }
}

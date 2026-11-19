using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;

namespace ERP_ONEMASS_BACKEND.Models.Entidades
{
    public class OrdenCompra : EntidadAuditable
    {
        public long Id { get; set; }

        [Required]
        [MaxLength(30)]
        public string Numero { get; set; } = string.Empty;

        [Required, MaxLength(10)]
        public string TipoCompra { get; set; } = "MATERIAL";

        public long? SolicitudCotizacionId { get; set; }

        public DateTime? FechaConformidadServicio { get; set; }

        [MaxLength(500)]
        public string? ObservacionConformidadServicio { get; set; }

        // Relación con proveedor
        public int ProveedorId { get; set; }

        // Sucursal destino de la mercadería de esta orden.
        // Nullable para conservar órdenes históricas y órdenes sin destino de tienda.
        public int? SucursalId { get; set; }
        public Sucursal? Sucursal { get; set; }

        // Condición comercial acordada
        public int CondicionPagoId { get; set; }

        // Moneda de la operación: PEN, USD, etc.
        [Required]
        [MaxLength(3)]
        public string MonedaCodigo { get; set; } = "PEN";

        // Tipo de cambio usado como fotografía de la operación
        public decimal TipoCambio { get; set; } = 1m;

        // Fechas del documento
        public DateOnly FechaEmision { get; set; }

        public DateOnly? FechaEntregaEsperada { get; set; }

        // Totales monetarios
        public decimal Subtotal { get; set; }

        public decimal DescuentoTotal { get; set; }

        public decimal ImpuestoTotal { get; set; }

        public decimal ImporteTotal { get; set; }

        // Estado operativo de la orden
        [Required]
        [MaxLength(30)]
        public string Estado { get; set; } = "BORRADOR";

        [MaxLength(500)]
        public string? Observacion { get; set; }

        // Información organizacional
        public int? CentroCostoId { get; set; }

        // Aprobación
        public int? AprobadoPorUsuarioId { get; set; }

        public DateTime? FechaAprobacion { get; set; }

        // Emisión formal al proveedor
        public DateTime? FechaEnvioProveedor { get; set; }

        // Cierre o anulación
        public DateTime? FechaCierre { get; set; }

        [MaxLength(500)]
        public string? MotivoAnulacion { get; set; }

        // Navegaciones
        public Proveedor Proveedor { get; set; } = null!;

        public CondicionPago CondicionPago { get; set; } = null!;

        public Moneda Moneda { get; set; } = null!;

        public CentroCosto? CentroCosto { get; set; }

        public ICollection<OrdenCompraDetalle> Detalles
        {
            get;
            set;
        } = new List<OrdenCompraDetalle>();
    }
}
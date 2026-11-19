using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Compras
{
    public class OrdenCompraGuardarDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Selecciona un proveedor.")]
        public int ProveedorId { get; set; }

        public string TipoCompra { get; set; } = "MATERIAL";

        public long? SolicitudCotizacionId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Selecciona una condición de pago.")]
        public int CondicionPagoId { get; set; }

        [Required(ErrorMessage = "La moneda es obligatoria.")]
        [StringLength(3, MinimumLength = 3, ErrorMessage = "La moneda debe tener 3 letras.")]
        public string MonedaCodigo { get; set; } = "PEN";

        [Range(0.000001, 999999, ErrorMessage = "El tipo de cambio debe ser mayor que cero.")]
        public decimal TipoCambio { get; set; } = 1m;

        public DateOnly FechaEmision { get; set; }

        public DateOnly? FechaEntregaEsperada { get; set; }

        public int? CentroCostoId { get; set; }
        // Sucursal destino para las compras que requieren recepción física.
        [Range(1, int.MaxValue, ErrorMessage = "Selecciona una sucursal válida.")]
        public int? SucursalId { get; set; }

        [StringLength(500, ErrorMessage = "La observación admite como máximo 500 caracteres.")]
        public string? Observacion { get; set; }

        [Required(ErrorMessage = "La orden debe tener al menos un ítem.")]
        [MinLength(1, ErrorMessage = "La orden debe tener al menos un ítem.")]
        public List<OrdenCompraDetalleGuardarDto> Detalles { get; set; } = [];
    }

    public class OrdenCompraDetalleGuardarDto
    {
        public int? ProductoId { get; set; }

        public long? SolicitudCotizacionItemId { get; set; }

        [StringLength(200)]
        public string? Descripcion { get; set; }

        [StringLength(30)]
        public string? Unidad { get; set; }

        [Range(0.0001, 999999999, ErrorMessage = "La cantidad debe ser mayor que cero.")]
        public decimal CantidadOrdenada { get; set; }

        [Range(0, 999999999, ErrorMessage = "El precio unitario no puede ser negativo.")]
        public decimal PrecioUnitario { get; set; }

        [Range(0, 100, ErrorMessage = "El descuento debe estar entre 0 y 100.")]
        public decimal PorcentajeDescuento { get; set; }

        [Range(0, 100, ErrorMessage = "El impuesto debe estar entre 0 y 100.")]
        public decimal PorcentajeImpuesto { get; set; } = 18m;

        [StringLength(300)]
        public string? Observacion { get; set; }
    }

    public class AnularOrdenCompraDto
    {
        [Required(ErrorMessage = "El motivo es obligatorio.")]
        [StringLength(500, MinimumLength = 10,
            ErrorMessage = "El motivo debe tener entre 10 y 500 caracteres.")]
        public string Motivo { get; set; } = string.Empty;
    }

    public class ConformidadServicioDto
    {
        [Required, StringLength(500, MinimumLength = 10)]
        public string Observacion { get; set; } = string.Empty;
    }
}

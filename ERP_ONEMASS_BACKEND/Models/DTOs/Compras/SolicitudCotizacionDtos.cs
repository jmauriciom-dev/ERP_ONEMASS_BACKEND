using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Compras
{
    // ---------- Entrada ----------
    public class ConsolidarSolicitudesDto
    {
        [Required(ErrorMessage = "Selecciona al menos una solicitud aprobada.")]
        [MinLength(1, ErrorMessage = "Selecciona al menos una solicitud aprobada.")]
        public List<long> SolicitudPedidoIds { get; set; } = [];

        [Required(ErrorMessage = "Selecciona los proveedores a cotizar.")]
        [MinLength(3, ErrorMessage = "Selecciona mínimo 3 proveedores (control interno y auditoría).")]
        public List<int> ProveedorIds { get; set; } = [];

        // Si no se envía, se usa hoy + 3 días.
        public DateOnly? FechaLimiteRespuesta { get; set; }

        [StringLength(500)]
        public string? Observacion { get; set; }
    }

    public class RegistrarCotizacionDto
    {
        [Range(1, 365, ErrorMessage = "El plazo de entrega debe estar entre 1 y 365 días.")]
        public int PlazoEntregaDias { get; set; }

        [Required]
        [StringLength(3, MinimumLength = 3, ErrorMessage = "La moneda debe tener 3 letras.")]
        public string MonedaCodigo { get; set; } = "PEN";

        [Required(ErrorMessage = "Debes cotizar todos los ítems.")]
        [MinLength(1, ErrorMessage = "Debes cotizar todos los ítems.")]
        public List<CotizacionItemPrecioDto> Items { get; set; } = [];
    }

    public class CotizacionItemPrecioDto
    {
        [Range(1, long.MaxValue, ErrorMessage = "Ítem inválido.")]
        public long SolicitudCotizacionItemId { get; set; }

        [Range(0.000001, 999999999, ErrorMessage = "El precio unitario debe ser mayor que cero.")]
        public decimal PrecioUnitario { get; set; }
    }

    public class SeleccionarCotizacionDto
    {
        [Range(1, long.MaxValue, ErrorMessage = "Selecciona una cotización.")]
        public long CotizacionId { get; set; }

        // Obligatoria (mínimo 10 caracteres) si la cotización elegida no es la de menor total.
        [StringLength(500)]
        public string? Justificacion { get; set; }
    }

    public class GenerarOrdenCompraDto
    {
        // Si se omiten las líneas, se compra todo el saldo pendiente.
        public List<OrdenCompraCantidadDto>? Lineas { get; set; }
        [Range(1, int.MaxValue, ErrorMessage = "Selecciona una condición de pago.")]
        public int CondicionPagoId { get; set; }

        // Si no se envía: hoy + plazo de entrega de la cotización ganadora.
        public DateOnly? FechaEntregaEsperada { get; set; }

        // Obligatorio solo si la cotización no está en PEN.
        public decimal? TipoCambio { get; set; }

        [StringLength(500)]
        public string? Observacion { get; set; }
    }

    public class OrdenCompraCantidadDto
    {
        [Range(1, long.MaxValue)]
        public long SolicitudCotizacionItemId { get; set; }

        [Range(0.0001, 999999999)]
        public decimal Cantidad { get; set; }
    }

    // ---------- Salida ----------
    public record SolicitudCotizacionListaDto(
        long Id,
        string Numero,
        DateOnly FechaSolicitud,
        DateOnly FechaLimiteRespuesta,
        string Estado,
        int CantidadSolicitudes,
        int CantidadProveedores,
        int CantidadCotizaciones
    );

    public record SolicitudCotizacionItemDto(
        long Id,
        int NumeroLinea,
        int? ProductoId,
        string Descripcion,
        string Unidad,
        decimal CantidadTotal
    );

    public record SolicitudCotizacionProveedorDto(
        int ProveedorId,
        string RazonSocial,
        string Ruc,
        bool Cotizo
    );

    public record CotizacionResumenDto(
        long Id,
        int ProveedorId,
        string ProveedorRazonSocial,
        DateOnly FechaCotizacion,
        int PlazoEntregaDias,
        string MonedaCodigo,
        decimal Total,
        string Estado
    );

    public record SolicitudCotizacionDto(
        long Id,
        string Numero,
        DateOnly FechaSolicitud,
        DateOnly FechaLimiteRespuesta,
        string Estado,
        string? Observacion,
        string? JustificacionSeleccion,
        DateTime? FechaSeleccion,
        DateTime? FechaAprobacionComite,
        string? MotivoRechazoComite,
        long? OrdenCompraId,
        List<string> Solicitudes,
        List<SolicitudCotizacionItemDto> Items,
        List<SolicitudCotizacionProveedorDto> Proveedores,
        List<CotizacionResumenDto> Cotizaciones
    );

    // Cuadro comparativo
    public record ComparativoColumnaDto(
        long CotizacionId,
        int ProveedorId,
        string ProveedorRazonSocial,
        int PlazoEntregaDias,
        string MonedaCodigo,
        decimal Total,
        bool EsMenorPrecio,
        string Estado
    );

    public record ComparativoPrecioDto(
        long CotizacionId,
        decimal PrecioUnitario,
        decimal Importe
    );

    public record ComparativoFilaDto(
        long ItemId,
        string Descripcion,
        string Unidad,
        decimal CantidadTotal,
        List<ComparativoPrecioDto> Precios
    );

    public record ComparativoDto(
        long SolicitudCotizacionId,
        string Numero,
        string Estado,
        List<ComparativoColumnaDto> Columnas,
        List<ComparativoFilaDto> Filas
    );
}

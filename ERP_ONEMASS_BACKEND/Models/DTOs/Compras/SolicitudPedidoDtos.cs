using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Compras
{
    // ---------- Entrada ----------
    public class SolicitudPedidoGuardarDto
    {
        [Required(ErrorMessage = "El área solicitante es obligatoria.")]
        [StringLength(100, ErrorMessage = "El área admite como máximo 100 caracteres.")]
        public string AreaSolicitante { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "La sucursal es obligatoria y debe ser válida.")]
        public int SucursalId { get; set; }

        public int? CentroCostoId { get; set; }

        [Required(ErrorMessage = "El tipo es obligatorio (MATERIAL o SERVICIO).")]
        [StringLength(10)]
        public string Tipo { get; set; } = "MATERIAL";

        // Si no se envía, se usa la fecha de hoy.
        public DateOnly FechaSolicitud { get; set; }

        [StringLength(500, ErrorMessage = "La observación admite como máximo 500 caracteres.")]
        public string? Observacion { get; set; }

        [Required(ErrorMessage = "La solicitud debe tener al menos un ítem.")]
        [MinLength(1, ErrorMessage = "La solicitud debe tener al menos un ítem.")]
        public List<SolicitudPedidoDetalleGuardarDto> Detalles { get; set; } = [];
    }

    public class SolicitudPedidoDetalleGuardarDto
    {
        // Obligatorio cuando Tipo = MATERIAL. Para SERVICIO se deja en null.
        public int? ProductoId { get; set; }

        // Obligatoria cuando Tipo = SERVICIO. Para MATERIAL se toma del producto.
        [StringLength(200)]
        public string? Descripcion { get; set; }

        [Range(0.0001, 999999999, ErrorMessage = "La cantidad debe ser mayor que cero.")]
        public decimal Cantidad { get; set; }
    }

    public class MotivoRechazoDto
    {
        [Required(ErrorMessage = "El motivo es obligatorio.")]
        [StringLength(500, MinimumLength = 10,
            ErrorMessage = "El motivo debe tener entre 10 y 500 caracteres.")]
        public string Motivo { get; set; } = string.Empty;
    }

    // ---------- Salida ----------
    public record SolicitudPedidoListaDto(
        long Id,
        string Numero,
        string AreaSolicitante,
        string Tipo,
        DateOnly FechaSolicitud,
        int CantidadItems,
        string Estado,
        int? SucursalId,
        string? SucursalCodigo,
        string? SucursalNombre,
        string? TipoSucursal,
        long? SolicitudCotizacionId,
        long? OrdenCompraId,
        int? CreadoPorUsuarioId
    );

    public record SolicitudPedidoDetalleDto(
        long Id,
        int NumeroLinea,
        int? ProductoId,
        string? ProductoSku,
        string Descripcion,
        string Unidad,
        decimal Cantidad
    );

    public record SolicitudPedidoDto(
        long Id,
        string Numero,
        string AreaSolicitante,
        int? CentroCostoId,
        string Tipo,
        DateOnly FechaSolicitud,
        string? Observacion,
        string Estado,
        DateTime? FechaDecision,
        string? MotivoRechazo,
        int? SucursalId,
        string? SucursalCodigo,
        string? SucursalNombre,
        string? TipoSucursal,
        List<SolicitudPedidoDetalleDto> Detalles,
        int? CreadoPorUsuarioId
    );
}

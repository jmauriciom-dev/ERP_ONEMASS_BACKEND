using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Distribucion
{
    // =====================================================================
    // ENTRADA
    // =====================================================================

    public class PedidoReposicionGuardarDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Selecciona el almacén de origen (CEDI).")]
        public int AlmacenOrigenId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Selecciona la tienda de destino.")]
        public int AlmacenDestinoId { get; set; }

        [Required, StringLength(10)]
        public string Prioridad { get; set; } = "NORMAL";

        // Si no se envía, se usa la fecha de hoy.
        public DateOnly FechaPedido { get; set; }

        [StringLength(500, ErrorMessage = "La observación admite como máximo 500 caracteres.")]
        public string? Observacion { get; set; }

        [Required(ErrorMessage = "El pedido debe tener al menos un producto.")]
        [MinLength(1, ErrorMessage = "El pedido debe tener al menos un producto.")]
        public List<PedidoReposicionDetalleGuardarDto> Detalles { get; set; } = [];
    }

    public class PedidoReposicionDetalleGuardarDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Selecciona un producto.")]
        public int ProductoId { get; set; }

        [Range(0.0001, 999999999, ErrorMessage = "La cantidad debe ser mayor que cero.")]
        public decimal Cantidad { get; set; }
    }

    public class GenerarHojaPickingDto
    {
        [Required(ErrorMessage = "Indica el operario asignado.")]
        [StringLength(100)]
        public string Operario { get; set; } = string.Empty;
    }

    public class RecoleccionGuardarDto
    {
        [Required, MinLength(1, ErrorMessage = "Indica al menos una línea.")]
        public List<RecoleccionLineaDto> Lineas { get; set; } = [];
    }

    public class RecoleccionLineaDto
    {
        [Range(1, long.MaxValue)]
        public long HojaPickingDetalleId { get; set; }

        [Range(0, 999999999, ErrorMessage = "La cantidad recolectada no puede ser negativa.")]
        public decimal CantidadRecolectada { get; set; }
    }

    public class EmpaqueGuardarDto
    {
        [Required(ErrorMessage = "Indica el tipo de embalaje.")]
        [StringLength(50)]
        public string TipoEmbalaje { get; set; } = string.Empty;

        [Range(1, 10000, ErrorMessage = "El número de bultos debe ser al menos 1.")]
        public int CantidadBultos { get; set; }

        // Si no se envía, se calcula con el peso de cada producto.
        [Range(0, 999999999)]
        public decimal? PesoTotalKg { get; set; }
    }

    public class EmitirGuiaDto
    {
        [StringLength(100)]
        public string? MotivoTraslado { get; set; }
    }

    public class AsignarTransporteDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Selecciona un vehículo.")]
        public int VehiculoId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Selecciona un conductor.")]
        public int ConductorId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Selecciona una ruta.")]
        public int RutaId { get; set; }

        // Si no se envían: salida ahora y llegada según el tiempo estimado de la ruta.
        public DateTime? FechaSalidaProgramada { get; set; }

        public DateTime? FechaLlegadaEstimada { get; set; }
    }

    public class RecepcionTiendaGuardarDto
    {
        [Required, MinLength(1, ErrorMessage = "Registra el conteo de cada producto.")]
        public List<RecepcionLineaDto> Lineas { get; set; } = [];

        [StringLength(500)]
        public string? Observacion { get; set; }
    }

    public class RecepcionLineaDto
    {
        [Range(1, int.MaxValue)]
        public int ProductoId { get; set; }

        [Range(0, 999999999, ErrorMessage = "La cantidad recibida no puede ser negativa.")]
        public decimal CantidadRecibida { get; set; }
    }

    // =====================================================================
    // SALIDA
    // =====================================================================

    public record PedidoReposicionListaDto(
        long Id,
        string Numero,
        string AlmacenOrigen,
        string AlmacenDestino,
        DateOnly FechaPedido,
        string Prioridad,
        int CantidadItems,
        string Estado
    );

    public record PedidoReposicionDetalleDto(
        long Id,
        int NumeroLinea,
        int ProductoId,
        string ProductoSku,
        string ProductoNombre,
        decimal CantidadSolicitada
    );

    public record PedidoReposicionDto(
        long Id,
        string Numero,
        int AlmacenOrigenId,
        string AlmacenOrigenNombre,
        int AlmacenDestinoId,
        string AlmacenDestinoNombre,
        string Prioridad,
        DateOnly FechaPedido,
        string? Observacion,
        string Estado,
        int? ProgramacionTransporteId,
        List<PedidoReposicionDetalleDto> Detalles
    );

    public record StockLineaDto(
        int ProductoId,
        string ProductoNombre,
        decimal Solicitado,
        decimal Disponible,
        decimal Faltante,
        bool TieneStock
    );

    public record ValidacionStockDto(
        long PedidoReposicionId,
        string Numero,
        string Estado,
        bool HayStock,
        List<StockLineaDto> Lineas
    );

    public record HojaPickingDetalleDto(
        long Id,
        int NumeroLinea,
        int ProductoId,
        string ProductoNombre,
        string CodigoBarras,
        string CodigoUbicacion,
        decimal CantidadSolicitada,
        decimal CantidadRecolectada
    );

    public record HojaPickingDto(
        long Id,
        string Numero,
        long PedidoReposicionId,
        string Operario,
        string Estado,
        DateTime FechaGeneracion,
        DateTime? FechaConfirmacion,
        decimal PorcentajeAvance,
        List<HojaPickingDetalleDto> Detalles
    );

    public record EmpaquePedidoDto(
        long Id,
        long PedidoReposicionId,
        string TipoEmbalaje,
        int CantidadBultos,
        decimal PesoTotalKg,
        DateTime FechaEmpaque,
        bool Verificado,
        DateTime? FechaVerificacion
    );

    public record GuiaRemisionDetalleDto(
        int NumeroLinea,
        int ProductoId,
        string Descripcion,
        string Unidad,
        decimal Cantidad
    );

    public record GuiaRemisionDto(
        long Id,
        string Serie,
        string Numero,
        string NumeroCompleto,
        long PedidoReposicionId,
        DateOnly FechaEmision,
        DateOnly FechaInicioTraslado,
        string MotivoTraslado,
        string ModalidadTransporte,
        string PuntoPartida,
        string PuntoLlegada,
        int CantidadBultos,
        decimal PesoBrutoTotalKg,
        string EstadoSunat,
        string? Placa,
        string? ConductorNombre,
        string? ConductorLicencia,
        List<GuiaRemisionDetalleDto> Detalles
    );

    public record TransporteDto(
        long PedidoReposicionId,
        int ProgramacionTransporteId,
        string Placa,
        string Conductor,
        string Ruta,
        DateTime FechaSalidaProgramada,
        DateTime FechaLlegadaEstimada,
        DateTime? FechaSalidaReal,
        DateTime? FechaLlegadaReal,
        string Estado
    );

    public record RecepcionTiendaDetalleDto(
        int ProductoId,
        string ProductoNombre,
        decimal CantidadEnviada,
        decimal CantidadRecibida,
        decimal Diferencia
    );

    public record RecepcionTiendaDto(
        long Id,
        long PedidoReposicionId,
        long GuiaRemisionId,
        DateTime FechaRecepcion,
        string Estado,
        string? Observacion,
        List<RecepcionTiendaDetalleDto> Detalles
    );
}

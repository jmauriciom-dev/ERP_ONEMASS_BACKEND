using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Planeamiento
{
    // PE.01.04.02 - Parámetros para generar el plan de reabastecimiento de un ciclo
    public class GenerarPlanReabastecimientoDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "El ciclo es obligatorio.")]
        public int CicloPlaneamientoId { get; set; }

        // Si no se envía, se usa la fecha de hoy
        public DateTime? FechaEmisionProgramada { get; set; }

        // Días que demora una transferencia entre almacenes
        [Range(0, 30, ErrorMessage = "Los días de transferencia deben estar entre 0 y 30.")]
        public short DiasTransferencia { get; set; } = 2;

        // Si es true, primero se cubre con el excedente de los CEDI antes de comprar
        public bool UsarTransferencias { get; set; } = true;
    }

    // Autorización o devolución del plan por la Jefatura / Comité de Compras
    public class DecisionPlanReabastecimientoDto
    {
        [StringLength(500, ErrorMessage = "El comentario debe tener como máximo 500 caracteres.")]
        public string? Comentario { get; set; }
    }

    public class ProgramarOrdenReposicionDto
    {
        [Required(ErrorMessage = "La fecha de emisión es obligatoria.")]
        public DateTime FechaEmisionProgramada { get; set; }

        [Required(ErrorMessage = "La fecha de entrega estimada es obligatoria.")]
        public DateTime FechaEntregaEstimada { get; set; }
    }

    public class CantidadAprobadaDto
    {
        [Range(0, int.MaxValue, ErrorMessage = "La cantidad aprobada no puede ser negativa.")]
        public int CantidadAprobada { get; set; }
    }

    public record PlanReabastecimientoDto
    (
        int Id,
        int CicloPlaneamientoId,
        string CicloCodigo,
        int PoliticaStockId,
        int PoliticaVersion,
        int Version,
        short EstadoId,
        string Estado,
        int ElaboradoPorUsuarioId,
        string ElaboradoPorNombre,
        int? AutorizadoPorUsuarioId,
        string? AutorizadoPorNombre,
        DateTime? FechaAutorizacion,
        string? ComentarioAutorizacion,
        DateTime? FechaEnvioPO01,
        int TotalOrdenes,
        int TotalLineas,
        DateTime FechaCreacion
    );

    public record OrdenReposicionDto
    (
        int Id,
        int PlanReabastecimientoId,
        short TipoId,
        string Tipo,
        int? ProveedorId,
        string? Proveedor,
        int? AlmacenOrigenId,
        string? AlmacenOrigen,
        int AlmacenDestinoId,
        string AlmacenDestino,
        DateTime FechaEmisionProgramada,
        DateTime FechaEntregaEstimada,
        short EstadoId,
        string Estado,
        int TotalLineas,
        int UnidadesSugeridas,
        int UnidadesAprobadas,
        decimal MontoEstimado
    );

    public record OrdenReposicionDetalleDto
    (
        long Id,
        int ProductoId,
        string ProductoSku,
        string Producto,
        long? NecesidadReposicionId,
        int CantidadSugerida,
        int? CantidadAprobada,
        decimal? CostoUnitarioEstimado,
        decimal? Subtotal
    );

    // SKU que no pudo asignarse a ninguna orden (sin proveedor con precio vigente ni excedente en CEDI)
    public record LineaSinOrigenDto
    (
        string ProductoSku,
        string Producto,
        string Almacen,
        int CantidadRequerida,
        string Motivo
    );

    public record PlanGeneradoDto
    (
        PlanReabastecimientoDto Plan,
        List<LineaSinOrigenDto> SinOrigen
    );
}
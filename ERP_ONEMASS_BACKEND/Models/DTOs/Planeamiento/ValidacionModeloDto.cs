namespace ERP_ONEMASS_BACKEND.Models.DTOs.Planeamiento
{
    // Resultado del backtesting de un modelo por categoría de producto (solo lectura).
    public record ValidacionModeloDto
    (
        int Id,
        int CategoriaProductoId,
        string Categoria,
        DateTime PeriodoDesde,
        DateTime PeriodoHasta,
        decimal Mape,
        decimal Wape,
        decimal Sesgo,
        decimal MetaMape,
        decimal MetaWape,
        bool CumpleMeta
    );

    // Quién seleccionó y quién aprobó o rechazó el modelo, y cuándo.
    public record AprobacionModeloDto
    (
        int? SeleccionadoPorUsuarioId,
        string? SeleccionadoPorNombre,
        int? AprobadoPorUsuarioId,
        string? AprobadoPorNombre,
        DateTime? FechaAprobacion,
        string? ComentarioAprobacion
    );
}
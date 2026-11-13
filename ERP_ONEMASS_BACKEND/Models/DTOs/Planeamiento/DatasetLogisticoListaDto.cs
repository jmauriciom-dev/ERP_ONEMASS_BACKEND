namespace ERP_ONEMASS_BACKEND.Models.DTOs.Planeamiento
{
    // Lo que el backend DEVUELVE al frontend (listar / obtener).
    public record DatasetLogisticoListaDto
    (
        int Id,
        int CicloPlaneamientoId,
        string CicloCodigo,
        int Version,
        DateTime VentanaDesde,
        DateTime VentanaHasta,
        int? AlcanceCategoriaProductoId,
        string AlcanceCategoria,
        decimal CoberturaPct,
        long FilasConsolidadas,
        short EstadoId,
        string Estado,
        DateTime? FechaPublicacion,
        bool Habilitado
    );
}

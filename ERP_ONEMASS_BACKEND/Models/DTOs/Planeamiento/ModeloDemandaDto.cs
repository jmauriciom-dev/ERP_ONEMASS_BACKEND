namespace ERP_ONEMASS_BACKEND.Models.DTOs.Planeamiento
{
    // Lo que el backend DEVUELVE al frontend (listar / obtener).
    public record ModeloDemandaDto
    (
        int Id,
        int CicloPlaneamientoId,
        string CicloCodigo,
        int DatasetLogisticoId,
        int DatasetVersion,
        short AlgoritmoId,
        string Algoritmo,
        string VersionModelo,
        string HiperparametrosJson,
        DateTime EntrenamientoDesde,
        DateTime EntrenamientoHasta,
        DateTime ValidacionDesde,
        DateTime ValidacionHasta,
        short EstadoEntrenamientoId,
        string EstadoEntrenamiento,
        decimal? Mape,
        decimal? Wape,
        decimal? Sesgo,
        string? RutaArtefacto,
        DateTime? FechaEntrenamiento,
        bool EsModeloOptimo,
        short EstadoAprobacionId,
        string EstadoAprobacion,
        bool Habilitado
    );
}
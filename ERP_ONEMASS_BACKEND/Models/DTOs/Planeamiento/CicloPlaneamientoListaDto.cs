namespace ERP_ONEMASS_BACKEND.Models.DTOs.Planeamiento
{
    // Lo que el backend DEVUELVE al frontend (listar / obtener).
    public record CicloPlaneamientoListaDto
    (
        int Id,
        string Codigo,
        string Descripcion,
        DateTime FechaInicio,
        DateTime? FechaFin,
        short EstadoId,
        string Estado,
        int ResponsableUsuarioId,
        string ResponsableNombre,
        bool Habilitado
    );
}

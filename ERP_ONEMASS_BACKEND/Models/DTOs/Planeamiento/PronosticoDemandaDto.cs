namespace ERP_ONEMASS_BACKEND.Models.DTOs.Planeamiento
{
    // PronosticoDemanda (solo lectura)
    public record PronosticoDemandaDto
    (
        long Id,
        DateTime Fecha,
        string Almacen,
        string ProductoSku,
        string Producto,
        decimal DemandaPronosticada,
        decimal? LimiteInferior,
        decimal? LimiteSuperior
    );

    // Opciones del desplegable de algoritmos
    public record AlgoritmoOpcionDto
    (
        short Id,
        string Nombre
    );
}
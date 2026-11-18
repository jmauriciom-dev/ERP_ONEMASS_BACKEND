namespace ERP_ONEMASS_BACKEND.Models.DTOs.Maestros
{
    // Opciones de solo lectura para formularios que consumen maestros de otro módulo.
    public record ProductoCatalogoDto(
        int Id,
        string Sku,
        string Nombre,
        string TipoCatalogo,
        string? Unidad,
        decimal PesoKg
    );

    public record AlmacenCatalogoDto(
        int Id,
        string Codigo,
        string Nombre,
        string TipoAlmacen,
        string Direccion,
        int? SucursalId = null,
        string? SucursalCodigo = null,
        string? SucursalNombre = null,
        string? TipoSucursal = null
    );

    public record SucursalCatalogoDto(
        int Id,
        string Codigo,
        string Nombre,
        string TipoSucursal,
        bool Activo
    );

    public record VehiculoCatalogoDto(
        int Id,
        string Placa,
        string Marca,
        string Modelo,
        string TipoVehiculo,
        decimal CapacidadKg,
        bool EsRefrigerado,
        string Estado
    );

    public record ConductorCatalogoDto(
        int Id,
        string NombreCompleto,
        string NumeroLicencia,
        string CategoriaLicencia,
        DateTime FechaVencimientoLicencia,
        string Estado
    );

    public record RutaCatalogoDto(
        int Id,
        string Codigo,
        string Nombre,
        string Origen,
        string Destino,
        int? TiempoEstimadoMinutos,
        string Estado
    );
}

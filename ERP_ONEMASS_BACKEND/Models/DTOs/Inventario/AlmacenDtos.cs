using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Inventario
{
    // ---------- Almacén ----------
    public record AlmacenDto(
        int Id,
        string Codigo,
        string Nombre,
        string TipoAlmacen,
        string Direccion,
        string Ubigeo,
        int? TiendaId,
        decimal CapacidadTotalM3,
        bool Activo,
        int TotalZonas,
        int TotalUbicaciones,
        int? SucursalId = null,
        string? SucursalCodigo = null,
        string? SucursalNombre = null,
        string? TipoSucursal = null);

    public class AlmacenGuardarDto
    {
        [Required, MaxLength(20)] public string Codigo { get; set; } = string.Empty;
        [Required, MaxLength(100)] public string Nombre { get; set; } = string.Empty;
        [MaxLength(50)] public string TipoAlmacen { get; set; } = string.Empty;
        [MaxLength(200)] public string Direccion { get; set; } = string.Empty;
        [MaxLength(10)] public string Ubigeo { get; set; } = string.Empty;
        public int? TiendaId { get; set; }
        public int? SucursalId { get; set; }
        [Range(0, 999999999)] public decimal CapacidadTotalM3 { get; set; }
        public bool Activo { get; set; } = true;
    }

    // ---------- Zona ----------
    public record ZonaDto(
        int Id,
        int AlmacenId,
        string Codigo,
        string Nombre,
        string CondicionAmbiente,
        decimal? TemperaturaMinimaC,
        decimal? TemperaturaMaximaC,
        decimal CapacidadM3,
        bool Activo,
        int TotalUbicaciones);

    public class ZonaGuardarDto
    {
        [Required, MaxLength(20)] public string Codigo { get; set; } = string.Empty;
        [Required, MaxLength(100)] public string Nombre { get; set; } = string.Empty;

        /// <summary>SECO, FRIO, CONGELADO… Debe coincidir con CategoriaProducto.CondicionAlmacenamientoDefault.</summary>
        [Required, MaxLength(20)] public string CondicionAmbiente { get; set; } = "SECO";

        public decimal? TemperaturaMinimaC { get; set; }
        public decimal? TemperaturaMaximaC { get; set; }
        [Range(0, 999999999)] public decimal CapacidadM3 { get; set; }
        public bool Activo { get; set; } = true;
    }

    // ---------- Ubicación de anaquel ----------
    public record UbicacionDto(
        int Id,
        int ZonaAlmacenId,
        int AlmacenId,
        string Zona,
        string CondicionAmbiente,
        string CodigoUbicacion,
        string Pasillo,
        string Rack,
        string Nivel,
        decimal PesoMaximoKg,
        decimal VolumenMaximoM3,
        bool BloqueadoParaConteo,
        bool Activo,
        int StockFisico);

    public class UbicacionGuardarDto
    {
        [Required] public int ZonaAlmacenId { get; set; }
        [Required, MaxLength(30)] public string CodigoUbicacion { get; set; } = string.Empty;
        [MaxLength(10)] public string Pasillo { get; set; } = string.Empty;
        [MaxLength(10)] public string Rack { get; set; } = string.Empty;
        [MaxLength(10)] public string Nivel { get; set; } = string.Empty;
        [Range(0, 999999999)] public decimal PesoMaximoKg { get; set; }
        [Range(0, 999999999)] public decimal VolumenMaximoM3 { get; set; }
        public bool BloqueadoParaConteo { get; set; }
        public bool Activo { get; set; } = true;
    }
}

using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Maestros
{
    public record CategoriaProductoResumenDto(
        int Id, string Codigo, string Nombre, string CondicionAlmacenamientoDefault, bool EsPerecedero);

    public record UnidadMedidaResumenDto(
        int Id, string CodigoSunat, string Abreviatura, string Nombre, bool PermiteDecimales);

    public record LoteResumenDto(
        int Id, string CodigoLote, DateTime FechaVencimiento, string EstadoCalidad, bool Bloqueado);

    /// <summary>
    /// Respuesta de la API de productos. Los nombres coinciden con los de la entidad
    /// (sku, categoriaProducto, unidadMedida…) pero sin las colecciones de regreso
    /// (CategoriaProducto.Productos, Producto.Lotes[].Producto) que causaban el ciclo JSON.
    /// </summary>
    public record ProductoDto(
        int Id,
        string SKU,
        string CodigoBarras,
        string Nombre,
        string TipoCatalogo,
        string Descripcion,
        int CategoriaProductoId,
        CategoriaProductoResumenDto? CategoriaProducto,
        int UnidadMedidaId,
        UnidadMedidaResumenDto? UnidadMedida,
        decimal PesoKg,
        decimal VolumenM3,
        decimal PrecioVentaBase,
        int StockMinimo,
        int StockMaximo,
        int PuntoReorden,
        bool Activo,
        List<LoteResumenDto>? Lotes = null);

    public class ProductoGuardarDto
    {
        [Required, MaxLength(50)] public string SKU { get; set; } = string.Empty;
        [MaxLength(100)] public string? CodigoBarras { get; set; }
        [Required, MaxLength(200)] public string Nombre { get; set; } = string.Empty;
        [RegularExpression("^(MATERIAL|ACTIVO)$")]
        public string? TipoCatalogo { get; set; }
        public string? Descripcion { get; set; }
        [Range(1, int.MaxValue)] public int CategoriaProductoId { get; set; }
        [Range(1, int.MaxValue)] public int UnidadMedidaId { get; set; }
        [Range(0, 999999999)] public decimal PesoKg { get; set; }
        [Range(0, 999999999)] public decimal VolumenM3 { get; set; }
        [Range(0, 999999999)] public decimal PrecioVentaBase { get; set; }
        [Range(0, int.MaxValue)] public int StockMinimo { get; set; }
        [Range(0, int.MaxValue)] public int StockMaximo { get; set; }
        [Range(0, int.MaxValue)] public int PuntoReorden { get; set; }
        public bool Activo { get; set; } = true;
    }
}

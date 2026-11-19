using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Maestros;

public sealed class PrecioProveedorProductoGuardarDto
{
    [Range(0.01, 999999999)]
    public decimal PrecioUnitario { get; set; }
    [Required, StringLength(3, MinimumLength = 3)]
    public string MonedaCodigo { get; set; } = "PEN";
    [Range(1, 365)]
    public int PlazoEntregaDias { get; set; }
    [Required]
    public string Fuente { get; set; } = "REFERENCIAL_DEMO";
    public DateOnly? VigenteHasta { get; set; }
    public bool Habilitado { get; set; } = true;
}

public sealed record PrecioProveedorProductoDto(
    int Id, int ProveedorId, int ProductoId, string ProductoSku, string ProductoNombre,
    decimal PrecioUnitario, string MonedaCodigo, int PlazoEntregaDias,
    string Fuente, DateOnly? VigenteHasta, bool Habilitado);

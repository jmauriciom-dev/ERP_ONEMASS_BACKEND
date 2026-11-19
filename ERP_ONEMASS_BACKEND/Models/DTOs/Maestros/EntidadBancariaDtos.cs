using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Maestros;

public sealed class EntidadBancariaCrearDto
{
    [Required, StringLength(10, MinimumLength = 1)]
    public string Codigo { get; init; } = string.Empty;

    [Required, StringLength(150, MinimumLength = 1)]
    public string Nombre { get; init; } = string.Empty;

    [StringLength(20)]
    public string? CodigoSbs { get; init; }
}

public sealed class EntidadBancariaEditarDto
{
    [Required, StringLength(10, MinimumLength = 1)]
    public string Codigo { get; init; } = string.Empty;

    [Required, StringLength(150, MinimumLength = 1)]
    public string Nombre { get; init; } = string.Empty;

    [StringLength(20)]
    public string? CodigoSbs { get; init; }

    [Required]
    public string RowVersion { get; init; } = string.Empty;
}

public sealed class EntidadBancariaEstadoDto
{
    public bool Habilitado { get; init; }

    [Required]
    public string RowVersion { get; init; } = string.Empty;
}

public sealed record EntidadBancariaDto(
    int EntidadBancariaId,
    string Codigo,
    string Nombre,
    string? CodigoSbs,
    bool Habilitado,
    string RowVersion);

using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Maestros
{
    public sealed class CentroCostoCrearDto
    {
        [Required, StringLength(20, MinimumLength = 2)]
        public string Codigo { get; init; } = string.Empty;

        [Required, StringLength(150, MinimumLength = 2)]
        public string Nombre { get; init; } = string.Empty;

        [StringLength(250)]
        public string? Descripcion { get; init; }

        [Range(1, int.MaxValue)]
        public int? CentroCostoPadreId { get; init; }
    }

    public record CentroCostoListaDto(
        int CentroCostoId,
        string Codigo,
        string Nombre,
        string? Descripcion,
        int? CentroCostoPadreId
    );
}
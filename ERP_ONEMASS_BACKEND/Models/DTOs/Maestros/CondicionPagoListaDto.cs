using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Maestros
{
    public record CondicionPagoListaDto(
        int CondicionPagoId,
        string Codigo,
        string Nombre,
        short DiasCredito,
        bool EsContado,
        bool PermiteCuotas,
        short? CantidadCuotas,
        bool Habilitado
    );

    public sealed class CondicionPagoCrearDto
    {
        [Required, StringLength(20, MinimumLength = 2)]
        public string Codigo { get; init; } = string.Empty;

        [Required, StringLength(100, MinimumLength = 2)]
        public string Nombre { get; init; } = string.Empty;

        [Range(0, 3650)]
        public short DiasCredito { get; init; }

        public bool EsContado { get; init; }

        public bool PermiteCuotas { get; init; }

        [Range(1, 120)]
        public short? CantidadCuotas { get; init; }
    }
}
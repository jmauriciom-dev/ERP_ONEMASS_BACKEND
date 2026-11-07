using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Maestros
{
    public class ProveedorGuardarDto
    {

        [Required(ErrorMessage = "El RUC es obligatorio.")]
        [RegularExpression(
           @"^\d{11}$",
           ErrorMessage = "El RUC debe contener exactamente 11 dígitos."
       )]
        public string Ruc { get; set; } = string.Empty;

        [Required(ErrorMessage = "La razón social es obligatoria.")]
        [StringLength(
            200,
            ErrorMessage = "La razón social debe tener como máximo 200 caracteres."
        )]
        public string RazonSocial { get; set; } = string.Empty;

        [StringLength(200)]
        public string? NombreComercial { get; set; }

        [EmailAddress(ErrorMessage = "El correo no tiene un formato válido.")]
        [StringLength(100)]
        public string? Correo { get; set; }

        [StringLength(20)]
        public string? Telefono { get; set; }

        [StringLength(250)]
        public string? Direccion { get; set; }

        [Required(ErrorMessage = "La moneda es obligatoria.")]
        [StringLength(3, MinimumLength = 3)]
        public string MonedaCodigo { get; set; } = "PEN";

        [Range(
            0,
            3650,
            ErrorMessage = "Los días de pago deben estar entre 0 y 3650."
        )]
        public int CondicionPagoDias { get; set; }
    }
}

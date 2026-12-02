using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad
{
   
    public class Usuario : EntidadAuditable
    {
        [Key]
        public int UsuarioId { get; set; }

        [Required(ErrorMessage = "El nombre de usuario es obligatorio")]
        [StringLength(
            150,
            ErrorMessage = "El nombre de usuario debe tener como máximo 150 caracteres"
        )]
        public string UsuarioName { get; set; } = string.Empty;

        [Required(ErrorMessage = "La contraseña es obligatoria")]
        [StringLength(
            255,
            ErrorMessage = "El hash de la contraseña debe tener como máximo 255 caracteres"
        )]
        public string PasswordHash { get; set; } = string.Empty;

        [Required(ErrorMessage = "El nombre es obligatorio")]
        [StringLength(
            150,
            ErrorMessage = "El nombre debe tener como máximo 150 caracteres"
        )]
        public string Nombre { get; set; } = string.Empty;

        [Required(ErrorMessage = "Los apellidos son obligatorios")]
        [StringLength(
            150,
            ErrorMessage = "Los apellidos deben tener como máximo 150 caracteres"
        )]
        public string Apellidos { get; set; } = string.Empty;

        public DateOnly? FechaNacimiento { get; set; }

        [Required(ErrorMessage = "El correo es obligatorio")]
        [EmailAddress(ErrorMessage = "El formato del correo no es válido")]
        [StringLength(
            100,
            ErrorMessage = "El correo debe tener como máximo 100 caracteres"
        )]
        public string Correo { get; set; } = string.Empty;

        [Phone(ErrorMessage = "El formato del celular no es válido")]
        [StringLength(
            15,
            ErrorMessage = "El celular debe tener como máximo 15 caracteres"
        )]
        public string? Celular { get; set; }

        [Required(ErrorMessage = "El tipo de documento es obligatorio")]
        [StringLength(
            40,
            ErrorMessage = "El tipo de documento debe tener como máximo 40 caracteres"
        )]
        public string TipoDocumento { get; set; } = string.Empty;

        [Required(ErrorMessage = "El número de documento es obligatorio")]
        [StringLength(
            20,
            ErrorMessage = "El número de documento debe tener como máximo 20 caracteres"
        )]
        public string NumeroDocumento { get; set; } = string.Empty;

        [Required(ErrorMessage = "El estado del usuario es obligatorio")]
        [StringLength(
            40,
            ErrorMessage = "El código del estado debe tener como máximo 40 caracteres"
        )]
        public string EstadoCodigo { get; set; } = "ACTIVO";

        public bool DebeCambiarPassword { get; set; }

        public DateTime? PasswordActualizadaEn { get; set; }
    }
}
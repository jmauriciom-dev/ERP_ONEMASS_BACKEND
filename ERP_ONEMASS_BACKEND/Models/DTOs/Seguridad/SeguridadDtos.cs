using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Seguridad;

public record LoginDto([Required, EmailAddress] string Correo, [Required] string Contrasena);

public class CrearUsuarioDto
{
    [Required, EmailAddress, MaxLength(100)] public string Correo { get; set; } = string.Empty;
    [Required, MinLength(10)] public string Contrasena { get; set; } = string.Empty;
    [Required, MaxLength(150)] public string Nombre { get; set; } = string.Empty;
    [Required, MaxLength(150)] public string Apellidos { get; set; } = string.Empty;
    [Required, MaxLength(40)] public string TipoDocumento { get; set; } = string.Empty;
    [Required, MaxLength(20)] public string NumeroDocumento { get; set; } = string.Empty;
    public string[] Roles { get; set; } = [];
}

public record AsignarRolesDto([Required] string[] Roles);
public record CambiarEstadoUsuarioDto(bool Activar);
public record RolDto(string Codigo, string Nombre);
public record UsuarioDto(
    int UsuarioId,
    string Correo,
    string Nombre,
    string Apellidos,
    string Estado,
    string[] Roles,
    bool RequiereCambioContrasena = false,
    DateTime? PasswordActualizadaEnUtc = null,
    string? RowVersion = null);

public record SesionDto(
    string Token,
    DateTime ExpiraUtc,
    UsuarioDto Usuario,
    bool RequiereCambioContrasena = false);

public class RestablecerPasswordAdminDto
{
    public string NuevaContrasena { get; set; } = string.Empty;
    public string ConfirmarContrasena { get; set; } = string.Empty;
    public string Motivo { get; set; } = string.Empty;
    public string RowVersionUsuario { get; set; } = string.Empty;
}

public record RestablecerPasswordResultadoDto(
    int UsuarioId,
    string Correo,
    DateTime FechaRestablecimientoUtc,
    int SesionesRevocadas,
    string RowVersionUsuario,
    string Mensaje);

public class RestablecerContrasenaAdminRequestDto
{
    public string NuevaContrasena { get; set; } = string.Empty;
    public string ConfirmarContrasena { get; set; } = string.Empty;
    public bool DebeCambiarContrasena { get; set; } = true;
    public bool CerrarSesiones { get; set; } = true;
    public string? Motivo { get; set; }
    public string? RowVersionUsuario { get; set; }
}

public record RestablecerContrasenaAdminResponseDto(
    int UsuarioId,
    string UsuarioName,
    string Correo,
    bool DebeCambiarPassword,
    bool RequiereCambioContrasena,
    DateTime PasswordActualizadaEnUtc,
    DateTime FechaModificacionUtc,
    int ModificadoPorUsuarioId,
    bool CerrarSesionesSolicitado,
    int SesionesRevocadas,
    string RowVersionUsuario,
    string Mensaje);

public class CambiarContrasenaObligatorioDto
{
    public string NuevaContrasena { get; set; } = string.Empty;
    public string ConfirmarContrasena { get; set; } = string.Empty;
}

public record CambiarContrasenaObligatorioResultadoDto(
    int UsuarioId,
    string Correo,
    bool DebeCambiarPassword,
    bool RequiereCambioContrasena,
    DateTime PasswordActualizadaEnUtc,
    DateTime FechaModificacionUtc,
    int OtrasSesionesRevocadas,
    string Mensaje);

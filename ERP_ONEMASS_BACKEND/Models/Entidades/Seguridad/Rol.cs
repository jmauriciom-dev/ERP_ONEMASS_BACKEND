using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;

public class Rol
{
    public int RolId { get; set; }
    [MaxLength(60)] public string Codigo { get; set; } = string.Empty;
    [MaxLength(120)] public string Nombre { get; set; } = string.Empty;
    public bool Activo { get; set; } = true;
}

public class UsuarioRol
{
    public int UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;
    public int RolId { get; set; }
    public Rol Rol { get; set; } = null!;
}

public class SesionUsuario
{
    public long SesionUsuarioId { get; set; }
    [MaxLength(64)] public string TokenHash { get; set; } = string.Empty;
    public int UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;
    public DateTime CreadaUtc { get; set; }
    public DateTime ExpiraUtc { get; set; }
    public DateTime? RevocadaUtc { get; set; }
}

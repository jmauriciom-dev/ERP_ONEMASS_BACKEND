using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Seguridad
{
    public class SucursalAutorizadaDto
    {
        public int SucursalId { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string TipoSucursal { get; set; } = string.Empty;
        public bool EsPrincipal { get; set; }
        public bool PuedeConsultar { get; set; }
        public bool PuedeOperar { get; set; }
    }

    public class AlcanceSucursalUsuarioDto
    {
        public int UsuarioId { get; set; }
        public bool AlcanceGlobalConsulta { get; set; }
        public bool AlcanceGlobalOperacion { get; set; }
        public bool PuedeCambiarSucursal { get; set; }
        public int? SucursalPrincipalId { get; set; }
        public List<SucursalAutorizadaDto> Sucursales { get; set; } = new();
    }

    public class UsuarioSucursalAsignacionDto
    {
        public int Id { get; set; }
        public int UsuarioId { get; set; }
        public int SucursalId { get; set; }
        public string SucursalCodigo { get; set; } = string.Empty;
        public string SucursalNombre { get; set; } = string.Empty;
        public string TipoSucursal { get; set; } = string.Empty;
        public bool EsPrincipal { get; set; }
        public bool PuedeConsultar { get; set; }
        public bool PuedeOperar { get; set; }
        public DateTime FechaInicio { get; set; }
        public DateTime? FechaFin { get; set; }
        public bool Habilitado { get; set; }
        public string RowVersion { get; set; } = string.Empty;
    }

    public class UsuarioSucursalesAdminDto
    {
        public int UsuarioId { get; set; }
        public string Correo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Apellidos { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
        public bool Habilitado { get; set; }
        public string[] Roles { get; set; } = [];
        public string RowVersionUsuario { get; set; } = string.Empty;
        public List<UsuarioSucursalAsignacionDto> Asignaciones { get; set; } = new();
    }

    public class ActualizarUsuarioSucursalItemDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "El identificador de la sucursal debe ser mayor que cero.")]
        public int SucursalId { get; set; }

        public bool EsPrincipal { get; set; }

        public bool PuedeConsultar { get; set; } = true;

        public bool PuedeOperar { get; set; }

        [Required(ErrorMessage = "La fecha de inicio de la asignación es obligatoria.")]
        public DateTime? FechaInicio { get; set; }

        public DateTime? FechaFin { get; set; }

        public bool Habilitado { get; set; } = true;
    }

    public class ActualizarUsuarioSucursalesDto
    {
        [Required(ErrorMessage = "El token RowVersionUsuario es obligatorio.")]
        public string RowVersionUsuario { get; set; } = string.Empty;

        [Required(ErrorMessage = "La lista de asignaciones es obligatoria.")]
        public List<ActualizarUsuarioSucursalItemDto> Asignaciones { get; set; } = new();
    }
}

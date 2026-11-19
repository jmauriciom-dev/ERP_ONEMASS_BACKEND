using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad
{
    /// <summary>
    /// Asignación territorial entre un Usuario y una Sucursal autorizada,
    /// con permisos diferenciados de consulta y operación, sucursal principal
    /// y vigencia temporal en UTC.
    /// </summary>
    public class UsuarioSucursal : EntidadAuditable
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int UsuarioId { get; set; }

        public Usuario Usuario { get; set; } = null!;

        [Required]
        public int SucursalId { get; set; }

        public Sucursal Sucursal { get; set; } = null!;

        public bool EsPrincipal { get; set; } = false;

        public bool PuedeConsultar { get; set; } = true;

        public bool PuedeOperar { get; set; } = false;

        [Required]
        public DateTime FechaInicio { get; set; } = DateTime.UtcNow;

        public DateTime? FechaFin { get; set; }
    }
}

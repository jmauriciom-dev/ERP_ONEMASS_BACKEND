using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Maestros
{
    public class SucursalListaDto
    {
        public int Id { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string TipoSucursal { get; set; } = string.Empty;
        public string? CodigoEstablecimientoSunat { get; set; }
        public string Direccion { get; set; } = string.Empty;
        public string Ubigeo { get; set; } = string.Empty;
        public string? Telefono { get; set; }
        public int? CentroCostoId { get; set; }
        public string? CentroCostoCodigo { get; set; }
        public string? CentroCostoNombre { get; set; }
        public int CantidadAlmacenes { get; set; }
        public bool Activo { get; set; }
        public bool Habilitado { get; set; }
        public string RowVersion { get; set; } = string.Empty;
    }

    public class SucursalAlmacenDto
    {
        public int AlmacenId { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string TipoAlmacen { get; set; } = string.Empty;
        public string Direccion { get; set; } = string.Empty;
        public string Ubigeo { get; set; } = string.Empty;
        public decimal CapacidadTotalM3 { get; set; }
        public bool Activo { get; set; }
        public bool Habilitado { get; set; }
        public string RowVersion { get; set; } = string.Empty;
    }

    public class SucursalDetalleDto
    {
        public int Id { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string TipoSucursal { get; set; } = string.Empty;
        public string? CodigoEstablecimientoSunat { get; set; }
        public string Direccion { get; set; } = string.Empty;
        public string Ubigeo { get; set; } = string.Empty;
        public string? Telefono { get; set; }
        public int? CentroCostoId { get; set; }
        public string? CentroCostoCodigo { get; set; }
        public string? CentroCostoNombre { get; set; }
        public bool Activo { get; set; }
        public bool Habilitado { get; set; }
        public DateTime FechaCreacion { get; set; }
        public int? CreadoPorUsuarioId { get; set; }
        public DateTime? FechaModificacion { get; set; }
        public int? ModificadoPorUsuarioId { get; set; }
        public string RowVersion { get; set; } = string.Empty;
        public List<SucursalAlmacenDto> Almacenes { get; set; } = new();
    }

    public class CrearSucursalDto
    {
        [Required(ErrorMessage = "El código de la sucursal es obligatorio.")]
        [MaxLength(20, ErrorMessage = "El código no puede superar 20 caracteres.")]
        public string Codigo { get; set; } = string.Empty;

        [Required(ErrorMessage = "El nombre de la sucursal es obligatorio.")]
        [MaxLength(120, ErrorMessage = "El nombre no puede superar 120 caracteres.")]
        public string Nombre { get; set; } = string.Empty;

        [Required(ErrorMessage = "El tipo de sucursal es obligatorio.")]
        [MaxLength(30, ErrorMessage = "El tipo de sucursal no puede superar 30 caracteres.")]
        public string TipoSucursal { get; set; } = string.Empty;

        [MaxLength(10, ErrorMessage = "El código de establecimiento SUNAT no puede superar 10 caracteres.")]
        public string? CodigoEstablecimientoSunat { get; set; }

        [Required(ErrorMessage = "La dirección de la sucursal es obligatoria.")]
        [MaxLength(200, ErrorMessage = "La dirección no puede superar 200 caracteres.")]
        public string Direccion { get; set; } = string.Empty;

        [Required(ErrorMessage = "El ubigeo es obligatorio.")]
        [MaxLength(10, ErrorMessage = "El ubigeo no puede superar 10 caracteres.")]
        public string Ubigeo { get; set; } = string.Empty;

        [MaxLength(30, ErrorMessage = "El teléfono no puede superar 30 caracteres.")]
        public string? Telefono { get; set; }

        public int? CentroCostoId { get; set; }

        public bool Activo { get; set; } = true;
    }

    public class ActualizarSucursalDto
    {
        [MaxLength(20, ErrorMessage = "El código no puede superar 20 caracteres.")]
        public string? Codigo { get; set; }

        [Required(ErrorMessage = "El nombre de la sucursal es obligatorio.")]
        [MaxLength(120, ErrorMessage = "El nombre no puede superar 120 caracteres.")]
        public string Nombre { get; set; } = string.Empty;

        [Required(ErrorMessage = "El tipo de sucursal es obligatorio.")]
        [MaxLength(30, ErrorMessage = "El tipo de sucursal no puede superar 30 caracteres.")]
        public string TipoSucursal { get; set; } = string.Empty;

        [MaxLength(10, ErrorMessage = "El código de establecimiento SUNAT no puede superar 10 caracteres.")]
        public string? CodigoEstablecimientoSunat { get; set; }

        [Required(ErrorMessage = "La dirección de la sucursal es obligatoria.")]
        [MaxLength(200, ErrorMessage = "La dirección no puede superar 200 caracteres.")]
        public string Direccion { get; set; } = string.Empty;

        [Required(ErrorMessage = "El ubigeo es obligatorio.")]
        [MaxLength(10, ErrorMessage = "El ubigeo no puede superar 10 caracteres.")]
        public string Ubigeo { get; set; } = string.Empty;

        [MaxLength(30, ErrorMessage = "El teléfono no puede superar 30 caracteres.")]
        public string? Telefono { get; set; }

        public int? CentroCostoId { get; set; }

        public bool Activo { get; set; } = true;

        [Required(ErrorMessage = "El token RowVersion es obligatorio para actualizar.")]
        public string RowVersion { get; set; } = string.Empty;
    }
}

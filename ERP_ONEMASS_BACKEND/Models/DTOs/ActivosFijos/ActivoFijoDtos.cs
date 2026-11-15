using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.ActivosFijos
{
    public class ActivoFijoVistaDto
    {
        public int Id { get; set; }
        public string CodigoPatrimonial { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Marca { get; set; } = string.Empty;
        public string Modelo { get; set; } = string.Empty;
        public string NumeroSerie { get; set; } = string.Empty;
        public int ClaseActivoId { get; set; }
        public string ClaseActivo { get; set; } = string.Empty;
        public int VidaUtilMeses { get; set; }
        public decimal TasaAnual { get; set; }
        public string DocumentoOrigen { get; set; } = string.Empty;
        public long? OrdenCompraId { get; set; }
        public string? NumeroOrdenCompra { get; set; }
        public int AlmacenId { get; set; }
        public string Almacen { get; set; } = string.Empty;
        public string AreaUbicacion { get; set; } = string.Empty;
        public string Custodio { get; set; } = string.Empty;
        public string FechaAdquisicion { get; set; } = string.Empty;
        public decimal ValorAdquisicion { get; set; }
        public decimal ValorResidual { get; set; }
        public decimal DepreciacionAcumulada { get; set; }
        public decimal ValorNetoLibros { get; set; }
        public string Estado { get; set; } = "PENDIENTE_CAPITALIZAR";
    }

    // ---------------- Clases de activo ----------------
    public record ClaseActivoDto(
        int Id, string Codigo, string Nombre, string Descripcion,
        int VidaUtilMeses, decimal PorcentajeDepreciacionAnual,
        string CuentaContableActivo, string CuentaContableDepreciacion, bool Activo);

    public class ClaseActivoGuardarDto
    {
        [Required, MaxLength(30)] public string Codigo { get; set; } = string.Empty;
        [Required, MaxLength(120)] public string Nombre { get; set; } = string.Empty;
        [MaxLength(250)] public string Descripcion { get; set; } = string.Empty;
        [Range(1, 1200)] public int VidaUtilMeses { get; set; } = 60;
        public decimal? PorcentajeDepreciacionAnual { get; set; }
        [MaxLength(20)] public string CuentaContableActivo { get; set; } = "33";
        [MaxLength(20)] public string CuentaContableDepreciacion { get; set; } = "39";
    }

    // ---------------- Bandeja: activos recibidos pendientes de ficha ----------------
    public record ActivoPendienteLineaDto(
        long OrdenIngresoDetalleId, int NumeroLinea, int ProductoId, string Sku, string Descripcion,
        int UnidadesRecibidas, int UnidadesRegistradas, int UnidadesPendientes, decimal CostoUnitario);

    public record ActivoPendienteDto(
        long OrdenIngresoId, string NumeroOrdenIngreso,
        long OrdenCompraId, string NumeroOrdenCompra, string Proveedor,
        int AlmacenId, string Almacen, DateTime Fecha,
        List<ActivoPendienteLineaDto> Lineas);

    public class UnidadActivoDto
    {
        [MaxLength(80)] public string NumeroSerie { get; set; } = string.Empty;
        [MaxLength(80)] public string Marca { get; set; } = string.Empty;
        [MaxLength(80)] public string Modelo { get; set; } = string.Empty;
    }

    public class AltaLineaActivoDto
    {
        [Required] public long OrdenIngresoDetalleId { get; set; }
        [Range(1, int.MaxValue)] public int ClaseActivoId { get; set; }
        [MaxLength(150)] public string CustodioResponsable { get; set; } = string.Empty;
        [MaxLength(120)] public string AreaUbicacion { get; set; } = string.Empty;

        /// <summary>Una entrada por unidad física. Si va vacío se crean todas las pendientes sin serie.</summary>
        public List<UnidadActivoDto> Unidades { get; set; } = new();
    }

    public class AltaDesdeOrdenDto
    {
        [Required] public long OrdenIngresoId { get; set; }
        [Required] public List<AltaLineaActivoDto> Lineas { get; set; } = new();
    }

    // ---------------- Operaciones sobre un activo ----------------
    /// <summary>Ficha manual (activo que no viene de una OC).</summary>
    public class AltaActivoFijoDto
    {
        [Required, MaxLength(150)] public string Nombre { get; set; } = string.Empty;
        [Range(1, int.MaxValue)] public int ClaseActivoId { get; set; }
        [Range(1, int.MaxValue)] public int AlmacenId { get; set; }
        [MaxLength(80)] public string Marca { get; set; } = string.Empty;
        [MaxLength(80)] public string Modelo { get; set; } = string.Empty;
        [MaxLength(80)] public string NumeroSerie { get; set; } = string.Empty;
        [MaxLength(50)] public string DocumentoOrigen { get; set; } = string.Empty;
        [MaxLength(150)] public string CustodioResponsable { get; set; } = string.Empty;
        [MaxLength(120)] public string AreaUbicacion { get; set; } = string.Empty;
        [Range(0.01, 999999999)] public decimal ValorAdquisicion { get; set; }
        [Range(0, 999999999)] public decimal ValorResidual { get; set; }
    }

    public class CapitalizarActivoDto
    {
        [Range(0, 999999999)] public decimal CostosAdicionalesCapitalizables { get; set; }
    }

    public class TransferirActivoDto
    {
        [Required, MaxLength(150)] public string NuevoCustodio { get; set; } = string.Empty;
        [MaxLength(120)] public string NuevaAreaUbicacion { get; set; } = string.Empty;
        public int? NuevoAlmacenId { get; set; }
        [MaxLength(300)] public string Motivo { get; set; } = string.Empty;
    }

    public class CalcularDepreciacionDto
    {
        [Range(2000, 2100)] public int Anio { get; set; }
        [Range(1, 12)] public int Mes { get; set; }
    }

    public class BajaActivoDto
    {
        [Required, MaxLength(300)] public string MotivoBaja { get; set; } = string.Empty;
    }

    public record ResultadoDepreciacionDto(string Periodo, decimal TotalDepreciado, int Procesados, int YaDepreciados);
}

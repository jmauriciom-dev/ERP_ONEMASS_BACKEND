using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;

// =========================================================
// FASE 5E — LIBROS ELECTRÓNICOS PLE Y SIRE (REQUESTS)
// =========================================================

public class GuardarConfiguracionLibroElectronicoDto
{
    [Required, StringLength(11, MinimumLength = 11), RegularExpression(@"^\d{11}$")]
    public string RucEmpresa { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string RazonSocialEmpresa { get; set; } = string.Empty;

    [Required, StringLength(10)]
    public string Sistema { get; set; } = "PLE"; // PLE | SIRE

    [Required, StringLength(6)]
    public string CodigoLibro { get; set; } = string.Empty; // 140100 | 080100 | 050100 | 060100 | 140400 | 080400

    [StringLength(120)]
    public string? NombreLibro { get; set; }

    [StringLength(50)]
    public string? VersionEstructura { get; set; }

    [StringLength(200)]
    public string? CatalogosSunatUtilizados { get; set; }

    [StringLength(2)]
    public string? CodigoOportunidad { get; set; }

    [StringLength(1)]
    public string IndicadorOperaciones { get; set; } = "1";

    [StringLength(1)]
    public string IndicadorMoneda { get; set; } = "1";

    [StringLength(2)]
    public string CodigoPlanContable { get; set; } = "01";

    [StringLength(200)]
    public string? RutaOficialReferencia { get; set; }

    public bool Activo { get; set; } = true;
}

public sealed class ActualizarConfiguracionLibroElectronicoDto : GuardarConfiguracionLibroElectronicoDto
{
    [Required]
    public string RowVersion { get; set; } = string.Empty;
}

public sealed class GenerarLibroElectronicoDto
{
    [Required, StringLength(6)]
    public string CodigoLibro { get; set; } = string.Empty;

    public int? SucursalId { get; set; }

    [Range(2000, 2100)]
    public int Anio { get; set; }

    [Range(1, 12)]
    public int Mes { get; set; }
}

public sealed class CambiarEstadoLibroElectronicoDto
{
    [Required]
    public string RowVersion { get; set; } = string.Empty;

    [Required, StringLength(30)]
    public string NuevoEstado { get; set; } = string.Empty;
}

// =========================================================
// FASE 5E — RESPONSES
// =========================================================

public sealed record ConfiguracionLibroElectronicoDto(
    int ConfiguracionLibroElectronicoId,
    string RucEmpresa,
    string RazonSocialEmpresa,
    string Sistema,
    string CodigoLibro,
    string NombreLibro,
    string VersionEstructura,
    string CatalogosSunatUtilizados,
    string CodigoOportunidad,
    string IndicadorOperaciones,
    string IndicadorMoneda,
    string CodigoPlanContable,
    string? RutaOficialReferencia,
    bool Activo,
    string RowVersion);

public sealed record ObservacionLibroElectronicoDto(
    int NumeroFila,
    string Campo,
    string? ValorActual,
    string CodigoRegla,
    string Severidad,
    string Mensaje);

public sealed record ConciliacionLibroElectronicoDto(
    string Periodo,
    bool Conciliado,
    decimal TotalVentasRegistro,
    decimal TotalVentasCxc,
    decimal TotalVentasContabilidad,
    decimal DiferenciaVentas,
    decimal TotalComprasRegistro,
    decimal TotalComprasCxp,
    decimal TotalComprasContabilidad,
    decimal DiferenciaCompras,
    decimal IgvNetoRegistros,
    decimal IgvNetoLiquidacion,
    decimal DiferenciaIgv,
    decimal DiarioDebe,
    decimal DiarioHaber,
    decimal BalanceDebe,
    decimal BalanceHaber,
    decimal MayorDebe,
    decimal MayorHaber,
    bool DiarioMayorCuadraConBalance,
    List<string> DiferenciasDetectadas);

public sealed record PrevalidacionLibroElectronicoDto(
    string CodigoLibro,
    string Sistema,
    int Anio,
    int Mes,
    string Periodo,
    string NombreArchivoSugerido,
    int TotalFilasEvaluadas,
    int ErroresBloqueantes,
    int Advertencias,
    bool PuedeDeclararListo,
    ConciliacionLibroElectronicoDto Conciliacion,
    List<ObservacionLibroElectronicoDto> Errores,
    List<ObservacionLibroElectronicoDto> ListadoAdvertencias);

public sealed record GeneracionLibroElectronicoDto(
    long GeneracionLibroElectronicoId,
    string Codigo,
    int ConfiguracionLibroElectronicoId,
    string Sistema,
    string CodigoLibro,
    int Anio,
    int Mes,
    string Periodo,
    int NumeroVersion,
    string NombreArchivoOficial,
    string Codificacion,
    string Delimitador,
    string HashSha256,
    int NumeroRegistros,
    decimal TotalBaseODebe,
    decimal TotalIgvOHaber,
    decimal TotalImporte,
    int CantidadErroresBloqueantes,
    int CantidadAdvertencias,
    bool Conciliado,
    string? ResumenConciliacionJson,
    string Estado,
    DateTime FechaCreacion,
    DateTime? FechaValidacionUtc,
    string RowVersion,
    List<ObservacionLibroElectronicoDto> Observaciones);

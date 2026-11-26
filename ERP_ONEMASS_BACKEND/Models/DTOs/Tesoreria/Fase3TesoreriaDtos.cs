using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Tesoreria;

// =========================================================
// CATEGORÍAS DE INGRESO Y EGRESO
// =========================================================

public sealed class CrearCategoriaIngresoDto
{
    [Required, StringLength(30, MinimumLength = 2)]
    public string Codigo { get; init; } = string.Empty;

    [Required, StringLength(150, MinimumLength = 2)]
    public string Nombre { get; init; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int CuentaContableId { get; init; }

    public bool EsAnticipo { get; init; }
}

public sealed record CategoriaIngresoDto(
    int CategoriaIngresoId,
    string Codigo,
    string Nombre,
    int CuentaContableId,
    string? CodigoCuenta,
    bool EsAnticipo,
    bool Habilitado);

public sealed class CrearCategoriaEgresoDto
{
    [Required, StringLength(30, MinimumLength = 2)]
    public string Codigo { get; init; } = string.Empty;

    [Required, StringLength(150, MinimumLength = 2)]
    public string Nombre { get; init; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int CuentaContableId { get; init; }

    public bool RequiereCentroCosto { get; init; }

    public bool EsAnticipo { get; init; }
}

public sealed record CategoriaEgresoDto(
    int CategoriaEgresoId,
    string Codigo,
    string Nombre,
    int CuentaContableId,
    string? CodigoCuenta,
    bool RequiereCentroCosto,
    bool EsAnticipo,
    bool Habilitado);

// =========================================================
// INGRESOS DE TESORERÍA
// =========================================================

public sealed class IngresoTesoreriaDetalleCrearDto
{
    [Required, StringLength(250, MinimumLength = 2)]
    public string Descripcion { get; init; } = string.Empty;

    [Range(0.01, 999999999.99)]
    public decimal Importe { get; init; }

    [Range(1, int.MaxValue)]
    public int? CentroCostoId { get; init; }
}

public sealed class RegistrarIngresoTesoreriaDto
{
    [Range(1, int.MaxValue)]
    public int CategoriaIngresoId { get; init; }

    [Required, StringLength(20)]
    public string TerceroTipo { get; init; } = "TERCERO";

    [Range(1, int.MaxValue)]
    public int? TerceroId { get; init; }

    [StringLength(200)]
    public string? TerceroNombre { get; init; }

    [Range(1, int.MaxValue)]
    public int SucursalId { get; init; }

    [Range(1, int.MaxValue)]
    public int? CentroCostoId { get; init; }

    public DateOnly? FechaIngreso { get; init; }

    [Required, RegularExpression("^[A-Z]{3}$")]
    public string MonedaCodigo { get; init; } = "PEN";

    [Range(0.000001, 1000)]
    public decimal? TipoCambio { get; init; }

    [Range(0.01, 999999999.99)]
    public decimal Importe { get; init; }

    [Required, StringLength(30)]
    public string MedioPagoCodigo { get; init; } = "TRANSFERENCIA";

    [Range(1, int.MaxValue)]
    public int? CuentaBancariaId { get; init; }

    [Range(1, int.MaxValue)]
    public int? CajaId { get; init; }

    [Required, StringLength(100, MinimumLength = 2)]
    public string Referencia { get; init; } = string.Empty;

    [Required, StringLength(20)]
    public string DocumentoTipo { get; init; } = "RECIBO";

    [Required, StringLength(40)]
    public string DocumentoNumero { get; init; } = string.Empty;

    [Required, StringLength(300, MinimumLength = 2)]
    public string Concepto { get; init; } = string.Empty;

    public List<IngresoTesoreriaDetalleCrearDto>? Detalles { get; init; }
}

public sealed class ConfirmarIngresoTesoreriaDto
{
    [Required]
    public string RowVersion { get; init; } = string.Empty;
}

public sealed record IngresoTesoreriaDetalleDto(
    long IngresoTesoreriaDetalleId,
    int NumeroLinea,
    string Descripcion,
    decimal Importe,
    int? CentroCostoId);

public sealed record IngresoTesoreriaDto(
    long IngresoTesoreriaId,
    string Codigo,
    int CategoriaIngresoId,
    string CategoriaNombre,
    string TerceroTipo,
    int? TerceroId,
    string? TerceroNombre,
    int SucursalId,
    int? CentroCostoId,
    DateOnly FechaIngreso,
    string MonedaCodigo,
    decimal TipoCambio,
    decimal Importe,
    string MedioPagoCodigo,
    int? CuentaBancariaId,
    int? CajaId,
    long? CajaSesionId,
    string Referencia,
    string DocumentoTipo,
    string DocumentoNumero,
    string Concepto,
    string Estado,
    int? ConfirmadoPorUsuarioId,
    long? MovimientoCajaId,
    long? MovimientoBancarioId,
    long? AsientoContableId,
    int? CreadoPorUsuarioId,
    DateTime FechaCreacion,
    string RowVersion,
    List<IngresoTesoreriaDetalleDto> Detalles);

// =========================================================
// SOLICITUDES, APROBACIONES Y EGRESOS DE TESORERÍA
// =========================================================

public sealed class SolicitudEgresoDetalleCrearDto
{
    [Required, StringLength(250, MinimumLength = 2)]
    public string Concepto { get; init; } = string.Empty;

    [Range(0.01, 999999999.99)]
    public decimal Importe { get; init; }

    [Range(1, int.MaxValue)]
    public int? CentroCostoId { get; init; }
}

public sealed class CrearSolicitudEgresoDto
{
    [Range(1, int.MaxValue)]
    public int SucursalId { get; init; }

    [Range(1, int.MaxValue)]
    public int? CentroCostoId { get; init; }

    [Range(1, int.MaxValue)]
    public int CategoriaEgresoId { get; init; }

    [Required, StringLength(20)]
    public string BeneficiarioTipo { get; init; } = "TERCERO";

    [Range(1, int.MaxValue)]
    public int? BeneficiarioId { get; init; }

    [Required, StringLength(200, MinimumLength = 2)]
    public string BeneficiarioNombre { get; init; } = string.Empty;

    public DateOnly? FechaSolicitud { get; init; }

    [Required, RegularExpression("^[A-Z]{3}$")]
    public string MonedaCodigo { get; init; } = "PEN";

    [Range(0.000001, 1000)]
    public decimal? TipoCambio { get; init; }

    [Range(0.01, 999999999.99)]
    public decimal ImporteSolicitado { get; init; }

    [Required, StringLength(300, MinimumLength = 2)]
    public string Concepto { get; init; } = string.Empty;

    [Required, StringLength(120, MinimumLength = 2)]
    public string DocumentoSustento { get; init; } = string.Empty;

    public List<SolicitudEgresoDetalleCrearDto>? Detalles { get; init; }
}

public sealed class EnviarSolicitudEgresoDto
{
    [Required]
    public string RowVersion { get; init; } = string.Empty;
}

public sealed class DecidirSolicitudEgresoDto
{
    [Required]
    public string RowVersion { get; init; } = string.Empty;

    [Required, StringLength(20)]
    public string Decision { get; init; } = string.Empty; // APROBAR | OBSERVAR | RECHAZAR

    [StringLength(300)]
    public string? Comentario { get; init; }
}

public sealed record AprobacionEgresoDto(
    long AprobacionEgresoId,
    short Nivel,
    int UsuarioAprobadorId,
    string Decision,
    string? Comentario,
    DateTime FechaDecision);

public sealed record SolicitudEgresoDto(
    long SolicitudEgresoId,
    string Codigo,
    int SolicitanteUsuarioId,
    int SucursalId,
    int? CentroCostoId,
    int CategoriaEgresoId,
    string CategoriaNombre,
    string BeneficiarioTipo,
    int? BeneficiarioId,
    string BeneficiarioNombre,
    DateOnly FechaSolicitud,
    string MonedaCodigo,
    decimal TipoCambio,
    decimal ImporteSolicitado,
    string Concepto,
    string DocumentoSustento,
    string Estado,
    int? AprobadoPorUsuarioId,
    DateTime? FechaAprobacion,
    string? ComentarioAprobacion,
    string RowVersion,
    List<AprobacionEgresoDto> Aprobaciones);

public sealed class RegistrarEgresoTesoreriaDto
{
    [Range(1, long.MaxValue)]
    public long SolicitudEgresoId { get; init; }

    public DateOnly? FechaEgreso { get; init; }

    [Required, StringLength(30)]
    public string MedioPagoCodigo { get; init; } = "TRANSFERENCIA";

    [Range(1, int.MaxValue)]
    public int? CuentaBancariaId { get; init; }

    [Range(1, int.MaxValue)]
    public int? CajaId { get; init; }

    [Required, StringLength(100, MinimumLength = 2)]
    public string Referencia { get; init; } = string.Empty;
}

public sealed class EjecutarEgresoTesoreriaDto
{
    [Required]
    public string RowVersion { get; init; } = string.Empty;
}

public sealed record EgresoTesoreriaDto(
    long EgresoTesoreriaId,
    string Codigo,
    long SolicitudEgresoId,
    int SucursalId,
    int? CentroCostoId,
    int CategoriaEgresoId,
    DateOnly FechaEgreso,
    string MonedaCodigo,
    decimal TipoCambio,
    decimal Importe,
    string MedioPagoCodigo,
    int? CuentaBancariaId,
    int? CajaId,
    long? CajaSesionId,
    string Referencia,
    string Estado,
    int? CreadoPorUsuarioId,
    int? EjecutadoPorUsuarioId,
    DateTime? FechaEjecucion,
    long? MovimientoCajaId,
    long? MovimientoBancarioId,
    long? AsientoContableId,
    string RowVersion);

// =========================================================
// CAJA, SESIONES, MOVIMIENTOS Y ARQUEOS
// =========================================================

public sealed class CrearCajaDto
{
    [Required, StringLength(30, MinimumLength = 2)]
    public string Codigo { get; init; } = string.Empty;

    [Required, StringLength(150, MinimumLength = 2)]
    public string Nombre { get; init; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int SucursalId { get; init; }

    [Required, RegularExpression("^[A-Z]{3}$")]
    public string MonedaCodigo { get; init; } = "PEN";

    [Range(1, int.MaxValue)]
    public int CuentaContableId { get; init; }

    [Range(1, int.MaxValue)]
    public int? ResponsableUsuarioId { get; init; }

    [Range(0, 1000)]
    public decimal ToleranciaDiferencia { get; init; } = 5.00m;
}

public sealed record CajaDto(
    int CajaId,
    string Codigo,
    string Nombre,
    int SucursalId,
    string MonedaCodigo,
    int CuentaContableId,
    int? ResponsableUsuarioId,
    decimal ToleranciaDiferencia,
    string Estado,
    long? SesionAbiertaId,
    decimal? SaldoTeoricoActual,
    string RowVersion);

public sealed class AbrirCajaDto
{
    [Range(0, 999999999.99)]
    public decimal SaldoInicial { get; init; }

    [StringLength(300)]
    public string? Observacion { get; init; }
}

public sealed class RegistrarMovimientoCajaDto
{
    [Required, StringLength(25)]
    public string TipoMovimiento { get; init; } = "INGRESO"; // INGRESO | EGRESO | REPOSICION | RENDICION | AJUSTE

    [Range(0.01, 999999999.99)]
    public decimal Importe { get; init; }

    public bool EsIngreso { get; init; } = true;

    [Required, StringLength(100, MinimumLength = 2)]
    public string Referencia { get; init; } = string.Empty;

    [Required, StringLength(300, MinimumLength = 2)]
    public string Concepto { get; init; } = string.Empty;
}

public sealed class ArqueoDenominacionDto
{
    [Range(0.01, 1000)]
    public decimal Denominacion { get; init; }

    [Range(0, 100000)]
    public int Cantidad { get; init; }
}

public sealed class RegistrarArqueoCajaDto
{
    [Range(0, 999999999.99)]
    public decimal EfectivoContado { get; init; }

    [Range(0, 999999999.99)]
    public decimal OtrosMedios { get; init; }

    [StringLength(300)]
    public string? Observacion { get; init; }

    public List<ArqueoDenominacionDto>? Detalles { get; init; }
}

public sealed class CerrarCajaDto
{
    [Required]
    public string RowVersion { get; init; } = string.Empty;

    [Range(0, 999999999.99)]
    public decimal SaldoContado { get; init; }

    [StringLength(300)]
    public string? MotivoDiferencia { get; init; }

    [StringLength(300)]
    public string? Observacion { get; init; }
}

public sealed record MovimientoCajaDto(
    long MovimientoCajaId,
    string Codigo,
    int CajaId,
    long CajaSesionId,
    DateTime FechaHora,
    string TipoMovimiento,
    string MonedaCodigo,
    decimal Importe,
    bool EsIngreso,
    decimal SaldoAnterior,
    decimal SaldoPosterior,
    string Referencia,
    string Concepto,
    string? DocumentoOrigenTipo,
    long? DocumentoOrigenId,
    int? CreadoPorUsuarioId);

public sealed record ArqueoCajaDto(
    long ArqueoCajaId,
    int CajaId,
    long CajaSesionId,
    DateTime FechaHora,
    decimal SaldoTeorico,
    decimal EfectivoContado,
    decimal OtrosMedios,
    decimal TotalContado,
    decimal Diferencia,
    string Estado,
    int UsuarioArqueoId,
    string? Observacion,
    string RowVersion);

public sealed record CajaSesionDto(
    long CajaSesionId,
    int CajaId,
    int UsuarioAperturaId,
    DateTime FechaHoraApertura,
    decimal SaldoInicial,
    DateTime? FechaHoraCierre,
    decimal SaldoTeorico,
    decimal? SaldoContado,
    decimal? Diferencia,
    string? MotivoDiferencia,
    int? UsuarioCierreId,
    string Estado,
    string? Observacion,
    string RowVersion,
    List<MovimientoCajaDto> Movimientos,
    List<ArqueoCajaDto> Arqueos);

// =========================================================
// FONDO FIJO / CAJA CHICA
// =========================================================

public sealed class CrearFondoFijoDto
{
    [Required, StringLength(30, MinimumLength = 2)]
    public string Codigo { get; init; } = string.Empty;

    [Required, StringLength(150, MinimumLength = 2)]
    public string Nombre { get; init; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int SucursalId { get; init; }

    [Range(1, int.MaxValue)]
    public int ResponsableUsuarioId { get; init; }

    [Required, RegularExpression("^[A-Z]{3}$")]
    public string MonedaCodigo { get; init; } = "PEN";

    [Range(0.01, 999999999.99)]
    public decimal ImporteAutorizado { get; init; }

    [Range(1, int.MaxValue)]
    public int CuentaContableId { get; init; }

    public DateOnly? FechaVigenciaDesde { get; init; }

    public DateOnly? FechaVigenciaHasta { get; init; }
}

public sealed record FondoFijoDto(
    int FondoFijoId,
    string Codigo,
    string Nombre,
    int SucursalId,
    int ResponsableUsuarioId,
    string MonedaCodigo,
    decimal ImporteAutorizado,
    decimal SaldoDisponible,
    int CuentaContableId,
    string Estado,
    DateOnly FechaVigenciaDesde,
    DateOnly? FechaVigenciaHasta,
    string RowVersion);

public sealed class EntregarFondoFijoDto
{
    [Range(0.01, 999999999.99)]
    public decimal ImporteEntregado { get; init; }

    public DateOnly? FechaEntrega { get; init; }

    [Required, StringLength(30)]
    public string MedioPagoCodigo { get; init; } = "TRANSFERENCIA";

    [Range(1, int.MaxValue)]
    public int? CuentaBancariaId { get; init; }

    [Range(1, int.MaxValue)]
    public int? CajaId { get; init; }

    [Required, StringLength(100, MinimumLength = 2)]
    public string Referencia { get; init; } = string.Empty;
}

public sealed record EntregaFondoFijoDto(
    long EntregaFondoFijoId,
    string Codigo,
    int FondoFijoId,
    int SucursalId,
    DateOnly FechaEntrega,
    decimal ImporteEntregado,
    string MedioPagoCodigo,
    int? CuentaBancariaId,
    int? CajaId,
    string Referencia,
    string Estado,
    int EntregadoPorUsuarioId,
    string RowVersion);

public sealed class RendicionFondoDetalleCrearDto
{
    public DateOnly FechaGasto { get; init; }

    [Range(1, int.MaxValue)]
    public int CategoriaEgresoId { get; init; }

    [Range(1, int.MaxValue)]
    public int? CentroCostoId { get; init; }

    [Required, StringLength(20)]
    public string TipoDocumento { get; init; } = "BOLETA";

    [Required, StringLength(10)]
    public string SerieDocumento { get; init; } = string.Empty;

    [Required, StringLength(20)]
    public string NumeroDocumento { get; init; } = string.Empty;

    [Required, StringLength(20)]
    public string RucProveedor { get; init; } = string.Empty;

    [Required, StringLength(200)]
    public string NombreProveedor { get; init; } = string.Empty;

    [Required, StringLength(250)]
    public string Concepto { get; init; } = string.Empty;

    [Range(0.01, 999999999.99)]
    public decimal Importe { get; init; }
}

public sealed class RegistrarRendicionFondoDto
{
    [Range(1, int.MaxValue)]
    public int FondoFijoId { get; init; }

    [Range(1, long.MaxValue)]
    public long EntregaFondoFijoId { get; init; }

    public DateOnly? FechaRendicion { get; init; }

    [Range(0, 999999999.99)]
    public decimal ImporteDevuelto { get; init; }

    [StringLength(300)]
    public string? Observacion { get; init; }

    [Required, MinLength(1)]
    public List<RendicionFondoDetalleCrearDto> Detalles { get; init; } = [];
}

public sealed class DecidirRendicionFondoDto
{
    [Required]
    public string RowVersion { get; init; } = string.Empty;

    [Required, StringLength(20)]
    public string Decision { get; init; } = string.Empty; // APROBAR | OBSERVAR | RECHAZAR

    [StringLength(300)]
    public string? Observacion { get; init; }
}

public sealed class ReponerFondoFijoDto
{
    [Required]
    public string RowVersionRendicion { get; init; } = string.Empty;

    [Range(0.01, 999999999.99)]
    public decimal ImporteRepuesto { get; init; }

    public DateOnly? FechaReposicion { get; init; }

    [Required, StringLength(30)]
    public string MedioPagoCodigo { get; init; } = "TRANSFERENCIA";

    [Range(1, int.MaxValue)]
    public int? CuentaBancariaId { get; init; }

    [Range(1, int.MaxValue)]
    public int? CajaId { get; init; }

    [Required, StringLength(100, MinimumLength = 2)]
    public string Referencia { get; init; } = string.Empty;
}

public sealed record RendicionFondoDetalleDto(
    long RendicionFondoFijoDetalleId,
    int NumeroLinea,
    DateOnly FechaGasto,
    int CategoriaEgresoId,
    string TipoDocumento,
    string SerieDocumento,
    string NumeroDocumento,
    string RucProveedor,
    string NombreProveedor,
    string Concepto,
    decimal Importe);

public sealed record RendicionFondoFijoDto(
    long RendicionFondoFijoId,
    string Codigo,
    int FondoFijoId,
    long EntregaFondoFijoId,
    int SucursalId,
    int ResponsableUsuarioId,
    DateOnly FechaRendicion,
    decimal ImporteEntregado,
    decimal ImporteGastado,
    decimal ImporteDevuelto,
    decimal ImporteRendido,
    string Estado,
    int? AprobadoPorUsuarioId,
    long? AsientoContableId,
    string RowVersion,
    List<RendicionFondoDetalleDto> Detalles);

public sealed record ReposicionFondoFijoDto(
    long ReposicionFondoFijoId,
    string Codigo,
    int FondoFijoId,
    long RendicionFondoFijoId,
    DateOnly FechaReposicion,
    decimal ImporteRepuesto,
    string MedioPagoCodigo,
    int? CuentaBancariaId,
    int? CajaId,
    string Referencia,
    string Estado,
    int EjecutadoPorUsuarioId,
    long? MovimientoBancarioId,
    long? MovimientoCajaId,
    long? AsientoContableId,
    string RowVersion);

// =========================================================
// BANCOS, TRANSFERENCIAS, DEPÓSITOS, RETIROS Y COMISIONES
// =========================================================

public sealed record MovimientoBancarioDto(
    long MovimientoBancarioId,
    string Codigo,
    int CuentaBancariaId,
    int SucursalId,
    DateOnly FechaOperacion,
    DateOnly? FechaValor,
    string TipoMovimiento,
    string MonedaCodigo,
    decimal TipoCambio,
    decimal Importe,
    decimal Cargo,
    decimal Abono,
    string Referencia,
    string Descripcion,
    string DocumentoOrigenTipo,
    long DocumentoOrigenId,
    string Estado,
    long? AsientoContableId,
    bool Conciliado,
    int? CreadoPorUsuarioId,
    string RowVersion);

public sealed class CrearTransferenciaBancariaDto
{
    [Range(1, int.MaxValue)]
    public int CuentaOrigenId { get; init; }

    [Range(1, int.MaxValue)]
    public int CuentaDestinoId { get; init; }

    [Range(1, int.MaxValue)]
    public int SucursalOrigenId { get; init; }

    [Range(1, int.MaxValue)]
    public int SucursalDestinoId { get; init; }

    public DateOnly? Fecha { get; init; }

    [Range(0.000001, 1000)]
    public decimal? TipoCambio { get; init; }

    [Range(0.01, 999999999.99)]
    public decimal ImporteOrigen { get; init; }

    [Range(0.01, 999999999.99)]
    public decimal? ImporteDestino { get; init; }

    [Required, StringLength(100, MinimumLength = 2)]
    public string Referencia { get; init; } = string.Empty;

    [Required, StringLength(300, MinimumLength = 2)]
    public string Concepto { get; init; } = string.Empty;
}

public sealed class AutorizarTransferenciaBancariaDto
{
    [Required]
    public string RowVersion { get; init; } = string.Empty;
}

public sealed class EjecutarTransferenciaBancariaDto
{
    [Required]
    public string RowVersion { get; init; } = string.Empty;
}

public sealed record TransferenciaBancariaDto(
    long TransferenciaBancariaId,
    string Codigo,
    int CuentaOrigenId,
    int CuentaDestinoId,
    int SucursalOrigenId,
    int SucursalDestinoId,
    DateOnly Fecha,
    string MonedaOrigenCodigo,
    string MonedaDestinoCodigo,
    decimal TipoCambio,
    decimal ImporteOrigen,
    decimal ImporteDestino,
    string Referencia,
    string Concepto,
    string Estado,
    int? CreadoPorUsuarioId,
    int? AutorizadoPorUsuarioId,
    int? EjecutadoPorUsuarioId,
    long? MovimientoSalidaId,
    long? MovimientoEntradaId,
    long? AsientoContableId,
    string RowVersion);

public sealed class OperacionCajaBancoDto
{
    [Range(1, int.MaxValue)]
    public int CajaId { get; init; }

    [Range(1, int.MaxValue)]
    public int CuentaBancariaId { get; init; }

    public DateOnly? Fecha { get; init; }

    [Range(0.01, 999999999.99)]
    public decimal Importe { get; init; }

    [Required, StringLength(100, MinimumLength = 2)]
    public string Referencia { get; init; } = string.Empty;

    [Required, StringLength(300, MinimumLength = 2)]
    public string Concepto { get; init; } = string.Empty;
}

public sealed record OperacionCajaBancoRespuestaDto(
    string Operacion,
    int CajaId,
    long CajaSesionId,
    int CuentaBancariaId,
    long MovimientoCajaId,
    long MovimientoBancarioId,
    decimal Importe,
    decimal SaldoCajaPosterior,
    string Referencia,
    long AsientoContableId,
    string NumeroAsiento,
    string EstadoAsiento);

public sealed class RegistrarComisionBancariaDto
{
    [Range(1, int.MaxValue)]
    public int CuentaBancariaId { get; init; }

    [Range(1, int.MaxValue)]
    public int SucursalId { get; init; }

    [Range(1, int.MaxValue)]
    public int? CentroCostoId { get; init; }

    [Range(1, int.MaxValue)]
    public int? CategoriaEgresoId { get; init; }

    public DateOnly? Fecha { get; init; }

    [Range(0.000001, 1000)]
    public decimal? TipoCambio { get; init; }

    [Range(0.01, 999999999.99)]
    public decimal Importe { get; init; }

    [Required, StringLength(100, MinimumLength = 2)]
    public string Referencia { get; init; } = string.Empty;

    [Required, StringLength(300, MinimumLength = 2)]
    public string Concepto { get; init; } = string.Empty;
}

public sealed record ComisionBancariaDto(
    long ComisionBancariaId,
    string Codigo,
    int CuentaBancariaId,
    int SucursalId,
    int? CentroCostoId,
    int? CategoriaEgresoId,
    DateOnly Fecha,
    string MonedaCodigo,
    decimal TipoCambio,
    decimal Importe,
    string Referencia,
    string Concepto,
    string Estado,
    long? MovimientoBancarioId,
    long? AsientoContableId,
    int? CreadoPorUsuarioId,
    string RowVersion);

public sealed record AsientoTesoreriaRespuestaDto(
    long AsientoContableId,
    string NumeroAsiento,
    string DocumentoTipo,
    long DocumentoId,
    int SucursalId,
    DateOnly FechaContable,
    string TipoOperacionCodigo,
    string MonedaCodigo,
    decimal TipoCambio,
    string Glosa,
    decimal TotalDebe,
    decimal TotalHaber,
    string Estado,
    string TipoResultado,
    string Mensaje,
    string RowVersionAsiento,
    List<AsientoContableDetalleDto> Detalles);

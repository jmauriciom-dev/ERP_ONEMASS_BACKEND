using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Servicios.Contabilidad;

/// <summary>
/// Motor contable central de OneMASS.
/// Garantiza idempotencia por (TipoOperacionCodigo, TipoDocumentoOrigen, DocumentoOrigenId),
/// alcance territorial por sucursal, transacción resiliente con CreateExecutionStrategy y auditoría JWT.
/// </summary>
public sealed class MotorContableService : IContabilizacionService
{
    private readonly ApplicationDbContext _context;
    private readonly GeneradorAsientoService _generador;
    private readonly ISucursalScopeService _sucursalScope;
    private readonly ILogger<MotorContableService> _logger;

    public MotorContableService(
        ApplicationDbContext context,
        GeneradorAsientoService generador,
        ISucursalScopeService sucursalScope,
        ILogger<MotorContableService> logger)
    {
        _context = context;
        _generador = generador;
        _sucursalScope = sucursalScope;
        _logger = logger;
    }

    public async Task<ResultadoMotorContableDto> GenerarAsientoAsync(
        ComandoContabilizacion comando,
        CancellationToken cancellationToken = default)
    {
        if (comando is null)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El comando de contabilización es obligatorio.");

        if (comando.SucursalId.HasValue)
        {
            await _sucursalScope.ValidarOperacionSucursalAsync(comando.SucursalId.Value, cancellationToken);
        }

        var tipoOperacion = (comando.TipoOperacionCodigo ?? string.Empty).Trim().ToUpperInvariant();
        var docTipo = (comando.DocumentoTipo ?? string.Empty).Trim().ToUpperInvariant();

        var strategy = _context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            var usaTransaccion = !(_context.Database.ProviderName?.Contains("InMemory", StringComparison.OrdinalIgnoreCase) ?? false);
            Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? tx = null;
            if (usaTransaccion)
                tx = await _context.Database.BeginTransactionAsync(cancellationToken);

            try
            {
                // 1. Verificar idempotencia antes de generar
                var existente = await _context.AsientoContable
                    .AsNoTracking()
                    .Include(a => a.Detalles)
                        .ThenInclude(d => d.CuentaContable)
                    .FirstOrDefaultAsync(a =>
                        a.Habilitado &&
                        a.TipoOperacionCodigo == tipoOperacion &&
                        a.TipoDocumentoOrigen == docTipo &&
                        a.DocumentoOrigenId == comando.DocumentoId,
                        cancellationToken);

                if (existente is not null)
                {
                    if (tx is not null)
                        await tx.RollbackAsync(cancellationToken);

                    return MapearResultado(existente, "EXISTENTE", "El asiento contable para este documento y operación ya fue generado previamente.");
                }

                // 2. Construir y validar reglas contables
                var preparado = await _generador.ConstruirAsync(comando, cancellationToken);

                _context.AsientoContable.Add(preparado.Asiento);
                await _context.SaveChangesAsync(cancellationToken);

                // Numeración única por ejercicio y operación
                var prefijo = ResolverPrefijoOperacion(tipoOperacion);
                preparado.Asiento.NumeroAsiento = $"{prefijo}-{comando.FechaContable.Year}-{preparado.Asiento.AsientoContableId:D8}";

                foreach (var (detalle, _) in preparado.Lineas)
                {
                    detalle.AsientoContableId = preparado.Asiento.AsientoContableId;
                    _context.AsientoContableDetalle.Add(detalle);
                }

                await _context.SaveChangesAsync(cancellationToken);

                if (tx is not null)
                    await tx.CommitAsync(cancellationToken);

                _logger.LogInformation(
                    "MotorContable generó asiento {AsientoContableId} ({NumeroAsiento}) para {TipoOperacion}/{DocTipo}:{DocId} por Usuario {UsuarioId}.",
                    preparado.Asiento.AsientoContableId,
                    preparado.Asiento.NumeroAsiento,
                    tipoOperacion,
                    docTipo,
                    comando.DocumentoId,
                    comando.ActorUsuarioId);

                return new ResultadoMotorContableDto(
                    preparado.Asiento.AsientoContableId,
                    preparado.Asiento.NumeroAsiento,
                    preparado.Asiento.FechaContable,
                    preparado.Asiento.TipoOperacionCodigo,
                    preparado.Asiento.TipoDocumentoOrigen,
                    preparado.Asiento.DocumentoOrigenId,
                    preparado.Asiento.SucursalId,
                    preparado.Asiento.MonedaCodigo,
                    preparado.Asiento.TipoCambio,
                    preparado.Asiento.Glosa,
                    preparado.Asiento.TotalDebe,
                    preparado.Asiento.TotalHaber,
                    preparado.Asiento.Estado.ToString(),
                    "CREADO",
                    "Asiento contable generado correctamente.",
                    Convert.ToBase64String(preparado.Asiento.RowVersion),
                    preparado.Lineas.Select(x => new AsientoContableDetalleDto(
                        x.Detalle.AsientoContableDetalleId,
                        x.Cuenta.CuentaContableId,
                        x.Cuenta.Codigo,
                        x.Cuenta.Nombre,
                        x.Detalle.CentroCostoId,
                        x.Detalle.Debe,
                        x.Detalle.Haber,
                        x.Detalle.Referencia)).ToList());
            }
            catch (DbUpdateException ex)
            {
                if (tx is not null)
                {
                    try { await tx.RollbackAsync(cancellationToken); } catch { /* ignorar */ }
                }
                _logger.LogWarning(ex, "Conflicto de integridad en MotorContable para {TipoOperacion}/{DocTipo}:{DocId}.", tipoOperacion, docTipo, comando.DocumentoId);
                throw new AsientoContableException(
                    TipoErrorAsientoContable.Conflicto,
                    "Ya existe un asiento contable activo para este documento y operación o se produjo un conflicto de concurrencia.");
            }
            catch
            {
                if (tx is not null)
                {
                    try { await tx.RollbackAsync(cancellationToken); } catch { /* ignorar */ }
                }
                throw;
            }
            finally
            {
                if (tx is not null)
                    await tx.DisposeAsync();
            }
        });
    }

    private static string ResolverPrefijoOperacion(string tipoOperacion) => tipoOperacion switch
    {
        "RECONOCIMIENTO_FACTURA_PROVEEDOR" => "COM",
        "DESTINO_COMPRA_MERCADERIA" => "DES",
        "PAGO_PROVEEDOR" => "PAG",
        "VENTA_MERCADERIA" => "VTA",
        "COSTO_VENTA" => "CVT",
        "COBRANZA_CLIENTE" => "COB",
        "INGRESO_TESORERIA" => "ING",
        "EGRESO_TESORERIA" => "EGR",
        "CIERRE_CAJA_DIFERENCIA" => "CAJ",
        "RENDICION_FONDO_FIJO" => "REN",
        "REPOSICION_FONDO_FIJO" => "REP",
        "TRANSFERENCIA_BANCARIA" => "TRF",
        "DEPOSITO_CAJA_BANCO" => "DEP",
        "RETIRO_BANCO_CAJA" => "RET",
        "COMISION_BANCARIA" => "COMI",
        _ => "ASI"
    };

    private static ResultadoMotorContableDto MapearResultado(AsientoContable a, string tipoResultado, string mensaje) => new(
        a.AsientoContableId,
        a.NumeroAsiento,
        a.FechaContable,
        a.TipoOperacionCodigo,
        a.TipoDocumentoOrigen,
        a.DocumentoOrigenId,
        a.SucursalId,
        a.MonedaCodigo,
        a.TipoCambio,
        a.Glosa,
        a.TotalDebe,
        a.TotalHaber,
        a.Estado.ToString(),
        tipoResultado,
        mensaje,
        Convert.ToBase64String(a.RowVersion),
        a.Detalles
            .OrderByDescending(d => d.Debe)
            .ThenBy(d => d.AsientoContableDetalleId)
            .Select(d => new AsientoContableDetalleDto(
                d.AsientoContableDetalleId,
                d.CuentaContableId,
                d.CuentaContable?.Codigo ?? string.Empty,
                d.CuentaContable?.Nombre ?? string.Empty,
                d.CentroCostoId,
                d.Debe,
                d.Haber,
                d.Referencia))
            .ToList());
}

using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Models.DTOs.Pagos;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Models.Entidades.Pagos;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Pagos
{
    // =========================================================
    // Tipos de error para AplicacionPago
    // =========================================================

    public enum TipoErrorAplicacionPago
    {
        DatosInvalidos,
        NoEncontrado,
        Conflicto,
        NoProcesable
    }

    public sealed class AplicacionPagoException : Exception
    {
        public AplicacionPagoException(TipoErrorAplicacionPago tipo, string mensaje)
            : base(mensaje)
        {
            Tipo = tipo;
        }

        public TipoErrorAplicacionPago Tipo { get; }
    }

    // =========================================================
    // DA Principal: DAAplicacionPago
    // =========================================================

    /// <summary>
    /// Acceso a datos para la aplicación transaccional de un PagoProveedor confirmado.
    /// Localiza CuentaPorPagar y CuotaCuentaPorPagar a través de:
    /// PagoProveedor -> OrdenPago -> ProgramacionPago -> ProgramacionPagoDetalle.
    /// No genera asientos contables ni modifica OrdenPago ni RespuestaBancaria.
    /// </summary>
    public class DAAplicacionPago
    {
        private const decimal ToleranciaMonetaria = 0.01m;

        private readonly ApplicationDbContext _context;
        private readonly ILogger<DAAplicacionPago> _logger;
        private readonly ISucursalScopeService _sucursalScope;

        public DAAplicacionPago(
            ApplicationDbContext context,
            ILogger<DAAplicacionPago> logger,
            ISucursalScopeService sucursalScope)
        {
            _context = context;
            _logger = logger;
            _sucursalScope = sucursalScope;
        }

        /// <summary>
        /// Aplica un PagoProveedor confirmado sobre las cuotas y cuentas por pagar
        /// programadas, generando AplicacionPago y MovimientoCuentaPorPagar de forma atómica.
        /// </summary>
        public async Task<AplicacionPagoRespuestaDto> AplicarAsync(
            long pagoProveedorId,
            int usuarioId,
            AplicarPagoProveedorDto? solicitud,
            CancellationToken cancellationToken = default)
        {
            if (pagoProveedorId <= 0)
            {
                throw new AplicacionPagoException(
                    TipoErrorAplicacionPago.DatosInvalidos,
                    "El identificador del pago a proveedor debe ser mayor que cero.");
            }

            if (usuarioId <= 0)
            {
                throw new AplicacionPagoException(
                    TipoErrorAplicacionPago.DatosInvalidos,
                    "El usuario autenticado no posee un identificador válido.");
            }

            var rowVersionPagoSolicitado = DecodificarRowVersion(
                solicitud?.RowVersionPagoProveedor,
                nameof(AplicarPagoProveedorDto.RowVersionPagoProveedor));

            var rowVersionProgSolicitado = DecodificarRowVersion(
                solicitud?.RowVersionProgramacionPago,
                nameof(AplicarPagoProveedorDto.RowVersionProgramacionPago));

            var strategy = _context.Database.CreateExecutionStrategy();

            return await strategy.ExecuteAsync(async () =>
            {
                _context.ChangeTracker.Clear();

                await using var transaction =
                    await _context.Database.BeginTransactionAsync(cancellationToken);

                try
                {
                    // ── 1. Cargar y validar PagoProveedor y OrdenPago ─────
                    var pago = await _context.PagoProveedor
                        .Include(p => p.OrdenPago)
                        .FirstOrDefaultAsync(p => p.PagoProveedorId == pagoProveedorId, cancellationToken);

                    if (pago is null || !pago.Habilitado)
                    {
                        throw new AplicacionPagoException(
                            TipoErrorAplicacionPago.NoEncontrado,
                            "Pago a proveedor no encontrado o inactivo.");
                    }

                    ValidarRowVersion(
                        pago.RowVersion,
                        rowVersionPagoSolicitado,
                        "El pago a proveedor fue modificado por otro proceso. Recargue los datos e intente de nuevo.");

                    var orden = pago.OrdenPago;
                    if (orden is null || !orden.Habilitado)
                    {
                        throw new AplicacionPagoException(
                            TipoErrorAplicacionPago.NoEncontrado,
                            "La orden de pago asociada no existe o está inactiva.");
                    }

                    if (orden.Estado != EstadoOrdenPago.Confirmada)
                    {
                        throw new AplicacionPagoException(
                            TipoErrorAplicacionPago.Conflicto,
                            $"La orden de pago asociada debe estar en estado Confirmada. Estado actual: {orden.Estado}.");
                    }

                    // ── 2. Validar RespuestaBancaria Confirmada ───────────
                    var respuestaBancaria = await _context.RespuestaBancaria
                        .AsNoTracking()
                        .Where(r => r.OrdenPagoId == orden.OrdenPagoId && r.Habilitado)
                        .OrderByDescending(r => r.FechaRespuesta)
                        .ThenByDescending(r => r.RespuestaBancariaId)
                        .FirstOrDefaultAsync(cancellationToken);

                    if (respuestaBancaria is null)
                    {
                        throw new AplicacionPagoException(
                            TipoErrorAplicacionPago.NoEncontrado,
                            "No existe una respuesta bancaria habilitada para la orden de pago asociada.");
                    }

                    if (respuestaBancaria.Resultado != ResultadoBancario.Confirmado)
                    {
                        throw new AplicacionPagoException(
                            TipoErrorAplicacionPago.Conflicto,
                            $"No se puede aplicar el pago porque la respuesta bancaria tiene resultado {respuestaBancaria.Resultado}.");
                    }

                    if (!string.Equals(
                            respuestaBancaria.ReferenciaBancaria.Trim(),
                            pago.ReferenciaBancaria.Trim(),
                            StringComparison.OrdinalIgnoreCase))
                    {
                        throw new AplicacionPagoException(
                            TipoErrorAplicacionPago.Conflicto,
                            "La referencia bancaria del pago no coincide con la respuesta bancaria confirmada.");
                    }

                    // ── 3. Cargar ProgramacionPago y sus detalles ─────────
                    var programacion = await _context.ProgramacionPago
                        .FirstOrDefaultAsync(
                            p => p.ProgramacionPagoId == orden.ProgramacionPagoId && p.Habilitado,
                            cancellationToken);

                    if (programacion is null)
                    {
                        throw new AplicacionPagoException(
                            TipoErrorAplicacionPago.NoEncontrado,
                            "La programación de pago asociada no existe o está inactiva.");
                    }

                    ValidarRowVersion(
                        programacion.RowVersion,
                        rowVersionProgSolicitado,
                        "La programación de pago fue modificada por otro proceso. Recargue los datos e intente de nuevo.");

                    var todosDetallesProgramacion = await _context.ProgramacionPagoDetalle
                        .Include(d => d.CuentaPorPagar)
                        .Include(d => d.CuotaCuentaPorPagar)
                        .Where(d => d.ProgramacionPagoId == programacion.ProgramacionPagoId && d.Habilitado)
                        .ToListAsync(cancellationToken);

                    if (todosDetallesProgramacion.Count == 0)
                    {
                        throw new AplicacionPagoException(
                            TipoErrorAplicacionPago.NoEncontrado,
                            "La programación de pago no tiene detalles habilitados.");
                    }
                    var sucursales = await _context.ProgramacionPagoDetalle
                        .Where(x => x.ProgramacionPagoId == programacion.ProgramacionPagoId)
                        .Select(x => x.CuentaPorPagar.ComprobanteProveedor.Recepcion == null ? (int?)null : x.CuentaPorPagar.ComprobanteProveedor.Recepcion.SucursalId)
                        .Distinct().ToListAsync(cancellationToken);
                    if (sucursales.Count != 1 || !sucursales[0].HasValue)
                        throw new AplicacionPagoException(TipoErrorAplicacionPago.Conflicto, "La programación debe corresponder a una sola sucursal habilitada.");
                    try { await _sucursalScope.ValidarOperacionSucursalAsync(sucursales[0].GetValueOrDefault(), cancellationToken); }
                    catch (AlcanceSucursalException) { throw new AplicacionPagoException(TipoErrorAplicacionPago.NoEncontrado, "Pago a proveedor no encontrado."); }

                    var detallesProveedor = todosDetallesProgramacion
                        .Where(d => d.CuentaPorPagar != null && d.CuentaPorPagar.ProveedorId == pago.ProveedorId)
                        .OrderBy(d => d.Prioridad)
                        .ThenBy(d => d.CuotaCuentaPorPagar?.FechaVencimiento ?? DateOnly.MaxValue)
                        .ThenBy(d => d.ProgramacionPagoDetalleId)
                        .ToList();

                    if (detallesProveedor.Count == 0)
                    {
                        throw new AplicacionPagoException(
                            TipoErrorAplicacionPago.NoEncontrado,
                            "No existen detalles en la programación de pago correspondientes al proveedor del pago.");
                    }

                    // ── 4. Verificar idempotencia ─────────────────────────
                    // NOTA DE RIESGO: La tabla AplicacionPago no posee índice único
                    // sobre (PagoProveedorId, CuentaPorPagarId) en SQL Server.
                    // La verificación transaccional protege contra duplicados concurrentes.
                    var aplicacionesExistentes = await _context.AplicacionPago
                        .AsNoTracking()
                        .Where(a => a.PagoProveedorId == pago.PagoProveedorId && a.Habilitado)
                        .OrderBy(a => a.AplicacionPagoId)
                        .ToListAsync(cancellationToken);

                    if (aplicacionesExistentes.Count > 0)
                    {
                        return await ResolverIdempotenciaAsync(
                            pago,
                            orden,
                            programacion,
                            detallesProveedor,
                            todosDetallesProgramacion,
                            aplicacionesExistentes,
                            transaction,
                            cancellationToken);
                    }

                    // ── 5. Validaciones de precondición para aplicación nueva
                    ValidarPrecondicionesNuevaAplicacion(
                        pago,
                        orden,
                        respuestaBancaria,
                        programacion,
                        detallesProveedor);

                    // ── 6. Distribuir importe y actualizar cuotas/cuentas ─
                    var resultadoDistribucion = DistribuirYAplicar(
                        pago,
                        orden,
                        detallesProveedor,
                        usuarioId);

                    // ── 7. Actualizar ProgramacionPago a Ejecutada si aplica
                    await IntentarMarcarProgramacionEjecutadaAsync(
                        pago,
                        orden,
                        programacion,
                        todosDetallesProgramacion,
                        resultadoDistribucion.TotalAplicado,
                        usuarioId,
                        resultadoDistribucion.AhoraUtc,
                        cancellationToken);

                    // ── 8. Persistir y confirmar transacción ──────────────
                    await _context.SaveChangesAsync(cancellationToken);
                    await transaction.CommitAsync(cancellationToken);

                    _logger.LogInformation(
                        "PagoProveedor {PagoProveedorId} aplicado exitosamente por Usuario {UsuarioId}. " +
                        "Total aplicado: {TotalAplicado}. Estado ProgramacionPago {ProgramacionPagoId}: {EstadoProgramacion}.",
                        pago.PagoProveedorId,
                        usuarioId,
                        resultadoDistribucion.TotalAplicado,
                        programacion.ProgramacionPagoId,
                        programacion.Estado);

                    return ConstruirRespuestaAplicada(
                        pago,
                        orden,
                        programacion,
                        resultadoDistribucion);
                }
                catch (DbUpdateConcurrencyException ex)
                {
                    try { await transaction.RollbackAsync(cancellationToken); }
                    catch { /* ignorar si ya fue revertida */ }

                    _logger.LogWarning(
                        ex,
                        "Conflicto de concurrencia al aplicar PagoProveedor {PagoProveedorId}.",
                        pagoProveedorId);

                    throw new AplicacionPagoException(
                        TipoErrorAplicacionPago.Conflicto,
                        "Los registros financieros fueron modificados concurrentemente por otro proceso. " +
                        "Recargue los datos e intente de nuevo.");
                }
                catch (AplicacionPagoException)
                {
                    try { await transaction.RollbackAsync(cancellationToken); }
                    catch { /* ignorar si ya fue revertida */ }

                    throw;
                }
                catch
                {
                    try { await transaction.RollbackAsync(cancellationToken); }
                    catch { /* ignorar */ }

                    throw;
                }
            });
        }

        // ---------------------------------------------------------
        // Helpers privados de validación y negocio
        // ---------------------------------------------------------

        private static byte[]? DecodificarRowVersion(string? rowVersionBase64, string nombreCampo)
        {
            if (rowVersionBase64 is null)
            {
                return null;
            }

            if (string.IsNullOrWhiteSpace(rowVersionBase64))
            {
                throw new AplicacionPagoException(
                    TipoErrorAplicacionPago.DatosInvalidos,
                    $"{nombreCampo} debe ser un token Base64 válido.");
            }

            try
            {
                return Convert.FromBase64String(rowVersionBase64);
            }
            catch (FormatException)
            {
                throw new AplicacionPagoException(
                    TipoErrorAplicacionPago.DatosInvalidos,
                    $"{nombreCampo} no tiene formato Base64 válido.");
            }
        }

        private static void ValidarRowVersion(
            byte[] actual,
            byte[]? solicitado,
            string mensajeConflicto)
        {
            if (solicitado is not null &&
                !CryptographicOperations.FixedTimeEquals(actual, solicitado))
            {
                throw new AplicacionPagoException(
                    TipoErrorAplicacionPago.Conflicto,
                    mensajeConflicto);
            }
        }

        private async Task<AplicacionPagoRespuestaDto> ResolverIdempotenciaAsync(
            PagoProveedor pago,
            OrdenPago orden,
            ProgramacionPago programacion,
            List<ProgramacionPagoDetalle> detallesProveedor,
            List<ProgramacionPagoDetalle> todosDetallesProgramacion,
            List<AplicacionPago> aplicacionesExistentes,
            Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction,
            CancellationToken cancellationToken)
        {
            // Verificar ausencia de duplicados por (PagoProveedorId, CuentaPorPagarId)
            var cuentasDuplicadas = aplicacionesExistentes
                .GroupBy(a => a.CuentaPorPagarId)
                .Any(g => g.Count() > 1);

            var totalAplicadoExistente = aplicacionesExistentes.Sum(a => a.ImporteAplicado);
            var diferencia = Math.Abs(totalAplicadoExistente - pago.ImporteConfirmado);

            if (cuentasDuplicadas || diferencia > ToleranciaMonetaria)
            {
                throw new AplicacionPagoException(
                    TipoErrorAplicacionPago.Conflicto,
                    $"El pago a proveedor {pago.PagoProveedorId} presenta una aplicación previa parcial o inconsistente " +
                    $"(aplicado: {totalAplicadoExistente:F2}, confirmado: {pago.ImporteConfirmado:F2}).");
            }

            // Verificar consistencia de movimientos asociados
            var cuentaIds = aplicacionesExistentes.Select(a => a.CuentaPorPagarId).Distinct().ToList();
            var movimientos = await _context.MovimientoCuentaPorPagar
                .AsNoTracking()
                .Where(m => cuentaIds.Contains(m.CuentaPorPagarId) &&
                            m.Habilitado &&
                            (m.TipoMovimiento == TipoMovimientoCuentaPorPagar.PagoParcial ||
                             m.TipoMovimiento == TipoMovimientoCuentaPorPagar.PagoTotal))
                .OrderByDescending(m => m.MovimientoCuentaPorPagarId)
                .ToListAsync(cancellationToken);

            var detallesRespuesta = new List<AplicacionPagoDetalleRespuestaDto>();
            var movimientosPorCuenta = new Dictionary<long, MovimientoCuentaPorPagar>();

            foreach (var app in aplicacionesExistentes)
            {
                var mov = movimientos.FirstOrDefault(m =>
                    m.CuentaPorPagarId == app.CuentaPorPagarId &&
                    m.Importe == app.ImporteAplicado &&
                    m.SaldoAnterior == app.SaldoAnterior &&
                    m.SaldoPosterior == app.SaldoPosterior);

                if (mov is null)
                {
                    throw new AplicacionPagoException(
                        TipoErrorAplicacionPago.Conflicto,
                        $"Inconsistencia en aplicación previa: falta el movimiento de cuenta por pagar para la cuenta {app.CuentaPorPagarId}.");
                }

                movimientosPorCuenta[app.CuentaPorPagarId] = mov;
            }

            // Verificar que si toda la programación pertenece a este proveedor, ya esté Ejecutada
            var esProveedorUnico = todosDetallesProgramacion.Count == detallesProveedor.Count;
            if (esProveedorUnico && programacion.Estado != EstadoProgramacionPago.Ejecutada)
            {
                throw new AplicacionPagoException(
                    TipoErrorAplicacionPago.Conflicto,
                    $"El pago ya tiene aplicaciones registradas pero la programación {programacion.ProgramacionPagoId} " +
                    $"se encuentra en estado inconsistente ({programacion.Estado}).");
            }

            var detallesPorCuentaCount = detallesProveedor
                .GroupBy(d => d.CuentaPorPagarId)
                .ToDictionary(g => g.Key, g => g.Count());

            foreach (var detalle in detallesProveedor)
            {
                var app = aplicacionesExistentes.FirstOrDefault(a => a.CuentaPorPagarId == detalle.CuentaPorPagarId);
                if (app is null)
                {
                    throw new AplicacionPagoException(
                        TipoErrorAplicacionPago.Conflicto,
                        $"Aplicación previa incompleta: no cubre la cuenta por pagar {detalle.CuentaPorPagarId} de la programación.");
                }

                var mov = movimientosPorCuenta[app.CuentaPorPagarId];
                var cuenta = detalle.CuentaPorPagar;
                var cuota = detalle.CuotaCuentaPorPagar;

                var importeDetalle = detallesPorCuentaCount[cuenta.CuentaPorPagarId] == 1
                    ? app.ImporteAplicado
                    : detalle.ImporteProgramado;

                detallesRespuesta.Add(new AplicacionPagoDetalleRespuestaDto(
                    AplicacionPagoId:           app.AplicacionPagoId,
                    CuentaPorPagarId:           cuenta.CuentaPorPagarId,
                    CuotaCuentaPorPagarId:      cuota.CuotaCuentaPorPagarId,
                    ImporteAplicado:            importeDetalle,
                    SaldoCuotaAnterior:         cuota.SaldoCuota + importeDetalle,
                    SaldoCuotaPosterior:        cuota.SaldoCuota,
                    SaldoCuentaAnterior:        app.SaldoAnterior,
                    SaldoCuentaPosterior:       app.SaldoPosterior,
                    EstadoCuentaPorPagar:       cuenta.Estado.ToString(),
                    MovimientoCuentaPorPagarId: mov.MovimientoCuentaPorPagarId,
                    RowVersionCuentaPorPagar:   Convert.ToBase64String(cuenta.RowVersion),
                    RowVersionCuota:            Convert.ToBase64String(cuota.RowVersion)
                ));
            }

            await transaction.RollbackAsync(cancellationToken);

            return new AplicacionPagoRespuestaDto(
                PagoProveedorId:            pago.PagoProveedorId,
                OrdenPagoId:                orden.OrdenPagoId,
                ProgramacionPagoId:         programacion.ProgramacionPagoId,
                EstadoProgramacion:         programacion.Estado.ToString(),
                MonedaCodigo:               pago.MonedaCodigo,
                ImporteConfirmado:          pago.ImporteConfirmado,
                ImporteAplicadoTotal:       totalAplicadoExistente,
                ImporteRestante:            0m,
                RowVersionPagoProveedor:    Convert.ToBase64String(pago.RowVersion),
                RowVersionProgramacionPago: Convert.ToBase64String(programacion.RowVersion),
                TipoResultado:              "EXISTENTE",
                Mensaje:                    "El pago a proveedor ya había sido aplicado completamente.",
                Aplicaciones:               detallesRespuesta
            );
        }

        private static void ValidarPrecondicionesNuevaAplicacion(
            PagoProveedor pago,
            OrdenPago orden,
            RespuestaBancaria respuestaBancaria,
            ProgramacionPago programacion,
            List<ProgramacionPagoDetalle> detallesProveedor)
        {
            if (pago.ImporteConfirmado <= 0m)
            {
                throw new AplicacionPagoException(
                    TipoErrorAplicacionPago.NoProcesable,
                    "El importe confirmado del pago debe ser mayor que cero.");
            }

            if (pago.ImporteConfirmado > respuestaBancaria.ImporteConfirmado + ToleranciaMonetaria)
            {
                throw new AplicacionPagoException(
                    TipoErrorAplicacionPago.NoProcesable,
                    "El importe confirmado del pago supera el importe confirmado por el banco.");
            }

            if (programacion.Estado != EstadoProgramacionPago.Autorizada)
            {
                throw new AplicacionPagoException(
                    TipoErrorAplicacionPago.Conflicto,
                    $"La programación de pago debe estar en estado Autorizada para aplicar pagos. Estado actual: {programacion.Estado}.");
            }

            if (!string.Equals(pago.MonedaCodigo, orden.MonedaCodigo, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(pago.MonedaCodigo, programacion.MonedaCodigo, StringComparison.OrdinalIgnoreCase))
            {
                throw new AplicacionPagoException(
                    TipoErrorAplicacionPago.NoProcesable,
                    $"Incompatibilidad de monedas entre PagoProveedor ({pago.MonedaCodigo}), OrdenPago ({orden.MonedaCodigo}) y ProgramacionPago ({programacion.MonedaCodigo}).");
            }

            foreach (var detalle in detallesProveedor)
            {
                if (detalle.ImporteProgramado <= 0m)
                {
                    throw new AplicacionPagoException(
                        TipoErrorAplicacionPago.NoProcesable,
                        $"El detalle {detalle.ProgramacionPagoDetalleId} tiene un importe programado inválido ({detalle.ImporteProgramado:F2}).");
                }

                var cuenta = detalle.CuentaPorPagar;
                if (cuenta is null || !cuenta.Habilitado)
                {
                    throw new AplicacionPagoException(
                        TipoErrorAplicacionPago.NoEncontrado,
                        $"La cuenta por pagar {detalle.CuentaPorPagarId} del detalle no existe o está inactiva.");
                }

                var cuota = detalle.CuotaCuentaPorPagar;
                if (cuota is null || !cuota.Habilitado)
                {
                    throw new AplicacionPagoException(
                        TipoErrorAplicacionPago.NoEncontrado,
                        $"La cuota {detalle.CuotaCuentaPorPagarId} del detalle no existe o está inactiva.");
                }

                if (cuota.CuentaPorPagarId != cuenta.CuentaPorPagarId)
                {
                    throw new AplicacionPagoException(
                        TipoErrorAplicacionPago.NoProcesable,
                        $"La cuota {cuota.CuotaCuentaPorPagarId} no pertenece a la cuenta por pagar {cuenta.CuentaPorPagarId}.");
                }

                if (!string.Equals(cuenta.MonedaCodigo, pago.MonedaCodigo, StringComparison.OrdinalIgnoreCase))
                {
                    throw new AplicacionPagoException(
                        TipoErrorAplicacionPago.NoProcesable,
                        $"La moneda de la cuenta por pagar {cuenta.Codigo} ({cuenta.MonedaCodigo}) no coincide con la moneda del pago ({pago.MonedaCodigo}).");
                }

                if (cuenta.Bloqueada)
                {
                    throw new AplicacionPagoException(
                        TipoErrorAplicacionPago.NoProcesable,
                        $"La cuenta por pagar {cuenta.Codigo} se encuentra bloqueada y no admite aplicación de pagos.");
                }

                if (cuenta.Estado != EstadoCuentaPorPagar.Pendiente &&
                    cuenta.Estado != EstadoCuentaPorPagar.ParcialmentePagada)
                {
                    throw new AplicacionPagoException(
                        TipoErrorAplicacionPago.Conflicto,
                        $"La cuenta por pagar {cuenta.Codigo} debe estar en estado Pendiente o ParcialmentePagada. Estado actual: {cuenta.Estado}.");
                }

                if (cuenta.SaldoPendiente <= 0m)
                {
                    throw new AplicacionPagoException(
                        TipoErrorAplicacionPago.Conflicto,
                        $"La cuenta por pagar {cuenta.Codigo} no tiene saldo pendiente disponible.");
                }

                if (cuota.SaldoCuota <= 0m)
                {
                    throw new AplicacionPagoException(
                        TipoErrorAplicacionPago.Conflicto,
                        $"La cuota {cuota.CuotaCuentaPorPagarId} (N° {cuota.NumeroCuota}) de la cuenta {cuenta.Codigo} no tiene saldo disponible.");
                }
            }
        }

        private sealed class ResultadoDistribucionInterna
        {
            public DateTime AhoraUtc { get; init; }
            public decimal TotalAplicado { get; set; }
            public decimal ImporteRestante { get; set; }
            public List<DetalleCuotaAplicada> DetallesCuota { get; } = [];
            public Dictionary<long, AplicacionPago> AplicacionesPorCuenta { get; } = new();
            public Dictionary<long, MovimientoCuentaPorPagar> MovimientosPorCuenta { get; } = new();
        }

        private sealed record DetalleCuotaAplicada(
            ProgramacionPagoDetalle Detalle,
            CuentaPorPagar Cuenta,
            CuotaCuentaPorPagar Cuota,
            decimal ImporteAplicado,
            decimal SaldoCuotaAnterior,
            decimal SaldoCuotaPosterior,
            decimal SaldoCuentaAnterior,
            decimal SaldoCuentaPosterior
        );

        private ResultadoDistribucionInterna DistribuirYAplicar(
            PagoProveedor pago,
            OrdenPago orden,
            List<ProgramacionPagoDetalle> detallesProveedor,
            int usuarioId)
        {
            var ahoraUtc = DateTime.UtcNow;
            var ahoraOffset = DateTimeOffset.UtcNow;

            var resultado = new ResultadoDistribucionInterna { AhoraUtc = ahoraUtc };

            // Saldos en memoria para manejar múltiples cuotas de una misma cuenta
            var saldoCuentaDisponible = detallesProveedor
                .Select(d => d.CuentaPorPagar)
                .DistinctBy(c => c.CuentaPorPagarId)
                .ToDictionary(c => c.CuentaPorPagarId, c => c.SaldoPendiente);

            var saldoCuotaDisponible = detallesProveedor
                .Select(d => d.CuotaCuentaPorPagar)
                .DistinctBy(q => q.CuotaCuentaPorPagarId)
                .ToDictionary(q => q.CuotaCuentaPorPagarId, q => q.SaldoCuota);

            var cuentasOrdenadas = new List<CuentaPorPagar>();
            var saldoCuentaOriginal = new Dictionary<long, decimal>();
            var totalAplicadoPorCuenta = new Dictionary<long, decimal>();

            var importeConfirmadoRestante = pago.ImporteConfirmado;
            decimal totalAplicado = 0m;

            var cuotasProcesadas = new List<(
                ProgramacionPagoDetalle Detalle,
                CuentaPorPagar Cuenta,
                CuotaCuentaPorPagar Cuota,
                decimal ImporteAplicado,
                decimal SaldoCuotaAnterior,
                decimal SaldoCuotaPosterior)>();

            foreach (var detalle in detallesProveedor)
            {
                var cuenta = detalle.CuentaPorPagar;
                var cuota = detalle.CuotaCuentaPorPagar;

                var saldoCuotaActual = saldoCuotaDisponible[cuota.CuotaCuentaPorPagarId];
                var saldoCuentaActual = saldoCuentaDisponible[cuenta.CuentaPorPagarId];

                var importeAplicable = Math.Min(
                    Math.Min(detalle.ImporteProgramado, saldoCuotaActual),
                    Math.Min(saldoCuentaActual, importeConfirmadoRestante));

                if (importeAplicable <= 0m)
                {
                    throw new AplicacionPagoException(
                        TipoErrorAplicacionPago.Conflicto,
                        $"No existe saldo o importe aplicable para el detalle {detalle.ProgramacionPagoDetalleId} (cuota {cuota.CuotaCuentaPorPagarId}).");
                }

                var saldoCuotaAnterior = cuota.SaldoCuota;
                var saldoCuotaPosterior = saldoCuotaActual - importeAplicable;
                if (saldoCuotaPosterior < 0m)
                {
                    throw new AplicacionPagoException(
                        TipoErrorAplicacionPago.NoProcesable,
                        $"La aplicación generaría un saldo negativo en la cuota {cuota.CuotaCuentaPorPagarId}.");
                }

                if (saldoCuotaPosterior > 0m && saldoCuotaPosterior <= ToleranciaMonetaria)
                {
                    saldoCuotaPosterior = 0m;
                }

                cuota.SaldoCuota = saldoCuotaPosterior;
                cuota.FechaModificacion = ahoraUtc;
                cuota.ModificadoPorUsuarioId = usuarioId;

                saldoCuotaDisponible[cuota.CuotaCuentaPorPagarId] = saldoCuotaPosterior;
                saldoCuentaDisponible[cuenta.CuentaPorPagarId] = saldoCuentaActual - importeAplicable;

                if (!saldoCuentaOriginal.ContainsKey(cuenta.CuentaPorPagarId))
                {
                    cuentasOrdenadas.Add(cuenta);
                    saldoCuentaOriginal[cuenta.CuentaPorPagarId] = cuenta.SaldoPendiente;
                    totalAplicadoPorCuenta[cuenta.CuentaPorPagarId] = 0m;
                }

                totalAplicadoPorCuenta[cuenta.CuentaPorPagarId] += importeAplicable;
                importeConfirmadoRestante -= importeAplicable;
                totalAplicado += importeAplicable;

                cuotasProcesadas.Add((
                    detalle,
                    cuenta,
                    cuota,
                    importeAplicable,
                    saldoCuotaAnterior,
                    saldoCuotaPosterior));
            }

            if (importeConfirmadoRestante > ToleranciaMonetaria)
            {
                throw new AplicacionPagoException(
                    TipoErrorAplicacionPago.Conflicto,
                    $"El importe confirmado ({pago.ImporteConfirmado:F2}) no coincide con el importe aplicable en los detalles ({totalAplicado:F2}). Remanente sin aplicación: {importeConfirmadoRestante:F2}.");
            }

            var totalProgramadoProveedor = detallesProveedor.Sum(d => d.ImporteProgramado);
            if (Math.Abs(totalAplicado - totalProgramadoProveedor) > ToleranciaMonetaria)
            {
                throw new AplicacionPagoException(
                    TipoErrorAplicacionPago.Conflicto,
                    $"El importe aplicado ({totalAplicado:F2}) no coincide con el total programado para el proveedor ({totalProgramadoProveedor:F2}).");
            }

            var documentoReferencia = DeterminarDocumentoReferencia(pago, orden);

            foreach (var cuenta in cuentasOrdenadas)
            {
                var saldoAnteriorCuenta = saldoCuentaOriginal[cuenta.CuentaPorPagarId];
                var aplicadoACuenta = totalAplicadoPorCuenta[cuenta.CuentaPorPagarId];
                var saldoPosteriorCuenta = saldoAnteriorCuenta - aplicadoACuenta;

                if (saldoPosteriorCuenta < 0m)
                {
                    throw new AplicacionPagoException(
                        TipoErrorAplicacionPago.NoProcesable,
                        $"La aplicación generaría un saldo negativo en la cuenta por pagar {cuenta.Codigo}.");
                }

                if (saldoPosteriorCuenta > 0m && saldoPosteriorCuenta <= ToleranciaMonetaria)
                {
                    saldoPosteriorCuenta = 0m;
                }

                var nuevoEstadoCuenta = saldoPosteriorCuenta == 0m
                    ? EstadoCuentaPorPagar.Pagada
                    : EstadoCuentaPorPagar.ParcialmentePagada;

                if ((nuevoEstadoCuenta == EstadoCuentaPorPagar.Pagada && saldoPosteriorCuenta > 0m) ||
                    (nuevoEstadoCuenta == EstadoCuentaPorPagar.Pendiente && saldoPosteriorCuenta == 0m))
                {
                    throw new AplicacionPagoException(
                        TipoErrorAplicacionPago.NoProcesable,
                        $"Estado y saldo incoherentes al actualizar la cuenta por pagar {cuenta.Codigo}.");
                }

                cuenta.SaldoPendiente = saldoPosteriorCuenta;
                cuenta.Estado = nuevoEstadoCuenta;
                cuenta.FechaModificacion = ahoraUtc;
                cuenta.ModificadoPorUsuarioId = usuarioId;

                var aplicacion = new AplicacionPago
                {
                    PagoProveedorId    = pago.PagoProveedorId,
                    CuentaPorPagarId   = cuenta.CuentaPorPagarId,
                    ImporteAplicado    = aplicadoACuenta,
                    SaldoAnterior      = saldoAnteriorCuenta,
                    SaldoPosterior     = saldoPosteriorCuenta,
                    TipoAplicacion     = saldoPosteriorCuenta == 0m
                                            ? TipoAplicacionPago.Total
                                            : TipoAplicacionPago.Parcial,
                    FechaCreacion      = ahoraUtc,
                    CreadoPorUsuarioId = usuarioId,
                    Habilitado         = true
                };

                var movimiento = new MovimientoCuentaPorPagar
                {
                    CuentaPorPagarId    = cuenta.CuentaPorPagarId,
                    TipoMovimiento      = saldoPosteriorCuenta == 0m
                                            ? TipoMovimientoCuentaPorPagar.PagoTotal
                                            : TipoMovimientoCuentaPorPagar.PagoParcial,
                    FechaMovimiento     = ahoraOffset,
                    Importe             = aplicadoACuenta,
                    SaldoAnterior       = saldoAnteriorCuenta,
                    SaldoPosterior      = saldoPosteriorCuenta,
                    Descripcion         = "Aplicación de pago confirmado al proveedor.",
                    DocumentoReferencia = documentoReferencia,
                    FechaCreacion       = ahoraUtc,
                    CreadoPorUsuarioId  = usuarioId,
                    Habilitado          = true
                };

                _context.AplicacionPago.Add(aplicacion);
                _context.MovimientoCuentaPorPagar.Add(movimiento);

                resultado.AplicacionesPorCuenta[cuenta.CuentaPorPagarId] = aplicacion;
                resultado.MovimientosPorCuenta[cuenta.CuentaPorPagarId] = movimiento;
            }

            foreach (var item in cuotasProcesadas)
            {
                resultado.DetallesCuota.Add(new DetalleCuotaAplicada(
                    Detalle:              item.Detalle,
                    Cuenta:               item.Cuenta,
                    Cuota:                item.Cuota,
                    ImporteAplicado:      item.ImporteAplicado,
                    SaldoCuotaAnterior:   item.SaldoCuotaAnterior,
                    SaldoCuotaPosterior:  item.SaldoCuotaPosterior,
                    SaldoCuentaAnterior:  saldoCuentaOriginal[item.Cuenta.CuentaPorPagarId],
                    SaldoCuentaPosterior: item.Cuenta.SaldoPendiente));
            }

            resultado.TotalAplicado = totalAplicado;
            resultado.ImporteRestante = importeConfirmadoRestante <= ToleranciaMonetaria
                ? 0m
                : importeConfirmadoRestante;

            return resultado;
        }

        private async Task IntentarMarcarProgramacionEjecutadaAsync(
            PagoProveedor pagoActual,
            OrdenPago orden,
            ProgramacionPago programacion,
            List<ProgramacionPagoDetalle> todosDetallesProgramacion,
            decimal totalAplicadoActual,
            int usuarioId,
            DateTime ahoraUtc,
            CancellationToken cancellationToken)
        {
            var otrosPagosOrden = await _context.PagoProveedor
                .Where(p => p.OrdenPagoId == orden.OrdenPagoId &&
                            p.PagoProveedorId != pagoActual.PagoProveedorId &&
                            p.Habilitado)
                .Select(p => new
                {
                    p.PagoProveedorId,
                    Aplicado = _context.AplicacionPago
                        .Where(a => a.PagoProveedorId == p.PagoProveedorId && a.Habilitado)
                        .Sum(a => (decimal?)a.ImporteAplicado) ?? 0m,
                    TieneAplicacion = _context.AplicacionPago
                        .Any(a => a.PagoProveedorId == p.PagoProveedorId && a.Habilitado)
                })
                .ToListAsync(cancellationToken);

            var todosPagosAplicados = otrosPagosOrden.All(x => x.TieneAplicacion);
            var totalAplicadoEnProgramacion = totalAplicadoActual + otrosPagosOrden.Sum(x => x.Aplicado);
            var totalProgramado = todosDetallesProgramacion.Sum(d => d.ImporteProgramado);

            if (todosPagosAplicados &&
                Math.Abs(totalAplicadoEnProgramacion - totalProgramado) <= ToleranciaMonetaria)
            {
                programacion.Estado = EstadoProgramacionPago.Ejecutada;
                programacion.FechaModificacion = ahoraUtc;
                programacion.ModificadoPorUsuarioId = usuarioId;
            }
        }

        private static string DeterminarDocumentoReferencia(PagoProveedor pago, OrdenPago orden)
        {
            var referencia = pago.ReferenciaBancaria?.Trim();
            if (!string.IsNullOrWhiteSpace(referencia) && referencia.Length <= 50)
            {
                return referencia;
            }

            var codigoOrden = orden.CodigoOrden.Trim();
            return codigoOrden.Length <= 50 ? codigoOrden : codigoOrden[..50];
        }

        private static AplicacionPagoRespuestaDto ConstruirRespuestaAplicada(
            PagoProveedor pago,
            OrdenPago orden,
            ProgramacionPago programacion,
            ResultadoDistribucionInterna dist)
        {
            var items = dist.DetallesCuota.Select(d =>
            {
                var app = dist.AplicacionesPorCuenta[d.Cuenta.CuentaPorPagarId];
                var mov = dist.MovimientosPorCuenta[d.Cuenta.CuentaPorPagarId];

                return new AplicacionPagoDetalleRespuestaDto(
                    AplicacionPagoId:           app.AplicacionPagoId,
                    CuentaPorPagarId:           d.Cuenta.CuentaPorPagarId,
                    CuotaCuentaPorPagarId:      d.Cuota.CuotaCuentaPorPagarId,
                    ImporteAplicado:            d.ImporteAplicado,
                    SaldoCuotaAnterior:         d.SaldoCuotaAnterior,
                    SaldoCuotaPosterior:        d.SaldoCuotaPosterior,
                    SaldoCuentaAnterior:        d.SaldoCuentaAnterior,
                    SaldoCuentaPosterior:       d.SaldoCuentaPosterior,
                    EstadoCuentaPorPagar:       d.Cuenta.Estado.ToString(),
                    MovimientoCuentaPorPagarId: mov.MovimientoCuentaPorPagarId,
                    RowVersionCuentaPorPagar:   Convert.ToBase64String(d.Cuenta.RowVersion),
                    RowVersionCuota:            Convert.ToBase64String(d.Cuota.RowVersion)
                );
            }).ToList();

            return new AplicacionPagoRespuestaDto(
                PagoProveedorId:            pago.PagoProveedorId,
                OrdenPagoId:                orden.OrdenPagoId,
                ProgramacionPagoId:         programacion.ProgramacionPagoId,
                EstadoProgramacion:         programacion.Estado.ToString(),
                MonedaCodigo:               pago.MonedaCodigo,
                ImporteConfirmado:          pago.ImporteConfirmado,
                ImporteAplicadoTotal:       dist.TotalAplicado,
                ImporteRestante:            dist.ImporteRestante,
                RowVersionPagoProveedor:    Convert.ToBase64String(pago.RowVersion),
                RowVersionProgramacionPago: Convert.ToBase64String(programacion.RowVersion),
                TipoResultado:              "APLICADO",
                Mensaje:                    "Pago a proveedor aplicado exitosamente sobre las cuotas y cuentas por pagar.",
                Aplicaciones:               items
            );
        }
    }
}

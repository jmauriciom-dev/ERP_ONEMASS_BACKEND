using System.Security.Cryptography;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Pagos;
using ERP_ONEMASS_BACKEND.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad
{
    // =========================================================
    // Tipos de error para AsientoContable
    // =========================================================

    public enum TipoErrorAsientoContable
    {
        DatosInvalidos,
        NoEncontrado,
        Conflicto,
        NoProcesable
    }

    public sealed class AsientoContableException : Exception
    {
        public AsientoContableException(TipoErrorAsientoContable tipo, string mensaje)
            : base(mensaje)
        {
            Tipo = tipo;
        }

        public TipoErrorAsientoContable Tipo { get; }
    }

    // =========================================================
    // DA Principal: DAAsientoContable
    // =========================================================

    /// <summary>
    /// Acceso a datos para la generación del asiento contable propuesto
    /// a partir de un PagoProveedor completamente aplicado.
    /// No implementa contabilización, anulación ni reversión.
    /// </summary>
    public class DAAsientoContable
    {
        private const string TipoOperacionPagoProveedor = "PAGO_PROVEEDOR";
        private const decimal ToleranciaMonetaria = 0.01m;

        private readonly ApplicationDbContext _context;
        private readonly ILogger<DAAsientoContable> _logger;

        public DAAsientoContable(
            ApplicationDbContext context,
            ILogger<DAAsientoContable> logger)
        {
            _context = context;
            _logger = logger;
        }

        /// <summary>
        /// Genera (o devuelve de forma idempotente) el AsientoContable en estado Propuesto
        /// para un PagoProveedor ya aplicado y lo vincula mediante PagoProveedor.AsientoContableId.
        /// </summary>
        public async Task<GenerarAsientoPagoRespuestaDto> GenerarDesdePagoProveedorAsync(
            long pagoProveedorId,
            int usuarioId,
            GenerarAsientoPagoProveedorDto? solicitud,
            CancellationToken cancellationToken = default)
        {
            if (pagoProveedorId <= 0)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.DatosInvalidos,
                    "El identificador del pago a proveedor debe ser mayor que cero.");
            }

            if (usuarioId <= 0)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.DatosInvalidos,
                    "El usuario autenticado no posee un identificador válido.");
            }

            var rowVersionPagoSolicitado = DecodificarRowVersion(solicitud?.RowVersionPagoProveedor);

            var strategy = _context.Database.CreateExecutionStrategy();

            return await strategy.ExecuteAsync(async () =>
            {
                _context.ChangeTracker.Clear();

                await using var transaction =
                    await _context.Database.BeginTransactionAsync(cancellationToken);

                try
                {
                    // ── 1. Cargar PagoProveedor y cadena operativa ────────
                    var pago = await _context.PagoProveedor
                        .Include(p => p.OrdenPago)
                            .ThenInclude(o => o.ProgramacionPago)
                        .Include(p => p.OrdenPago)
                            .ThenInclude(o => o.CuentaBancariaOrigen)
                        .FirstOrDefaultAsync(p => p.PagoProveedorId == pagoProveedorId, cancellationToken);

                    if (pago is null || !pago.Habilitado)
                    {
                        throw new AsientoContableException(
                            TipoErrorAsientoContable.NoEncontrado,
                            "Pago a proveedor no encontrado o inactivo.");
                    }

                    ValidarRowVersion(pago.RowVersion, rowVersionPagoSolicitado);

                    // ── 2. Verificar idempotencia si ya tiene asiento ──────
                    if (pago.AsientoContableId.HasValue)
                    {
                        return await ResolverIdempotenciaAsync(pago, transaction, cancellationToken);
                    }

                    // ── 3. Validar precondiciones operativas del pago ──────
                    var aplicaciones = await ValidarYListarEvidenciaPagoAsync(pago, cancellationToken);

                    // ── 4. Validar periodo contable abierto ────────────────
                    var fechaContable = pago.FechaPago;
                    await ValidarPeriodoAbiertoAsync(fechaContable, cancellationToken);

                    // ── 5. Resolver parametrización y cuentas contables ───
                    var (cuentaDebe, cuentaHaber) = await ResolverCuentasAsync(
                        pago,
                        pago.OrdenPago.CuentaBancariaOrigen,
                        fechaContable,
                        cancellationToken);

                    // ── 6. Construir cabecera y exactamente dos detalles ──
                    var ahoraUtc = DateTime.UtcNow;
                    var importe = pago.ImporteConfirmado;
                    var centroCostoId = ResolverCentroCostoInequivoco(aplicaciones);

                    var asiento = new AsientoContable
                    {
                        NumeroAsiento       = GenerarNumeroTemporal(),
                        FechaContable       = fechaContable,
                        TipoOperacionCodigo = TipoOperacionPagoProveedor,
                        MonedaCodigo        = pago.MonedaCodigo,
                        Glosa               = ConstruirGlosa(pago.OrdenPago, pago),
                        TotalDebe           = importe,
                        TotalHaber          = importe,
                        Estado              = EstadoAsientoContable.Propuesto,
                        FechaCreacion       = ahoraUtc,
                        CreadoPorUsuarioId  = usuarioId,
                        Habilitado          = true
                    };

                    _context.AsientoContable.Add(asiento);
                    await _context.SaveChangesAsync(cancellationToken);

                    asiento.NumeroAsiento = $"ASI-{fechaContable.Year}-{asiento.AsientoContableId:D8}";

                    var detalleDebe = new AsientoContableDetalle
                    {
                        AsientoContableId = asiento.AsientoContableId,
                        CuentaContableId  = cuentaDebe.CuentaContableId,
                        CentroCostoId     = centroCostoId,
                        Debe              = importe,
                        Haber             = 0m,
                        Referencia        = ConstruirReferenciaDebe(aplicaciones)
                    };

                    var detalleHaber = new AsientoContableDetalle
                    {
                        AsientoContableId = asiento.AsientoContableId,
                        CuentaContableId  = cuentaHaber.CuentaContableId,
                        CentroCostoId     = null,
                        Debe              = 0m,
                        Haber             = importe,
                        Referencia        = TruncarSiExcede(pago.ReferenciaBancaria.Trim(), 200)
                    };

                    ValidarCuadraturaEstricta(asiento, [detalleDebe, detalleHaber]);

                    _context.AsientoContableDetalle.AddRange(detalleDebe, detalleHaber);

                    // ── 7. Vincular PagoProveedor.AsientoContableId ────────
                    pago.AsientoContableId = asiento.AsientoContableId;
                    pago.FechaModificacion = ahoraUtc;
                    pago.ModificadoPorUsuarioId = usuarioId;

                    await _context.SaveChangesAsync(cancellationToken);
                    await transaction.CommitAsync(cancellationToken);

                    _logger.LogInformation(
                        "AsientoContable {AsientoContableId} ({NumeroAsiento}) generado en estado Propuesto " +
                        "para PagoProveedor {PagoProveedorId} por Usuario {UsuarioId}.",
                        asiento.AsientoContableId,
                        asiento.NumeroAsiento,
                        pago.PagoProveedorId,
                        usuarioId);

                    var detallesDto = new List<AsientoContableDetalleDto>
                    {
                        MapearDetalle(detalleDebe, cuentaDebe),
                        MapearDetalle(detalleHaber, cuentaHaber)
                    };

                    return MapearRespuesta(
                        asiento,
                        pago,
                        detallesDto,
                        tipoResultado: "CREADO",
                        mensaje: "Asiento contable generado en estado Propuesto y vinculado al pago.");
                }
                catch (DbUpdateConcurrencyException ex)
                {
                    try { await transaction.RollbackAsync(cancellationToken); }
                    catch { /* ignorar */ }

                    _logger.LogWarning(
                        ex,
                        "Conflicto de concurrencia al generar asiento contable para PagoProveedor {PagoProveedorId}.",
                        pagoProveedorId);

                    throw new AsientoContableException(
                        TipoErrorAsientoContable.Conflicto,
                        "El pago a proveedor fue modificado concurrentemente por otro proceso. Recargue los datos e intente de nuevo.");
                }
                catch (AsientoContableException)
                {
                    try { await transaction.RollbackAsync(cancellationToken); }
                    catch { /* ignorar */ }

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
        // Validación e idempotencia
        // ---------------------------------------------------------

        private async Task<GenerarAsientoPagoRespuestaDto> ResolverIdempotenciaAsync(
            PagoProveedor pago,
            Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction,
            CancellationToken cancellationToken)
        {
            var asientoId = pago.AsientoContableId!.Value;

            var asiento = await _context.AsientoContable
                .AsNoTracking()
                .Include(a => a.Detalles)
                    .ThenInclude(d => d.CuentaContable)
                .FirstOrDefaultAsync(a => a.AsientoContableId == asientoId, cancellationToken);

            if (asiento is null)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.Conflicto,
                    $"El pago a proveedor {pago.PagoProveedorId} apunta a un asiento contable inexistente ({asientoId}).");
            }

            var otroPagoVinculado = await _context.PagoProveedor
                .AsNoTracking()
                .AnyAsync(p => p.AsientoContableId == asientoId && p.PagoProveedorId != pago.PagoProveedorId, cancellationToken);

            if (otroPagoVinculado)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.Conflicto,
                    $"El asiento contable {asientoId} se encuentra vinculado a otro pago distinto.");
            }

            var detallesOrdenados = asiento.Detalles
                .OrderByDescending(d => d.Debe)
                .ThenBy(d => d.AsientoContableDetalleId)
                .ToList();

            var lineaDebe = detallesOrdenados.Where(d => d.Debe > 0m && d.Haber == 0m).ToList();
            var lineaHaber = detallesOrdenados.Where(d => d.Haber > 0m && d.Debe == 0m).ToList();

            var esConsistente =
                asiento.Habilitado &&
                string.Equals(asiento.TipoOperacionCodigo, TipoOperacionPagoProveedor, StringComparison.Ordinal) &&
                string.Equals(asiento.MonedaCodigo, pago.MonedaCodigo, StringComparison.OrdinalIgnoreCase) &&
                asiento.TotalDebe == asiento.TotalHaber &&
                Math.Abs(asiento.TotalDebe - pago.ImporteConfirmado) <= ToleranciaMonetaria &&
                detallesOrdenados.Count == 2 &&
                lineaDebe.Count == 1 &&
                lineaHaber.Count == 1 &&
                Math.Abs(lineaDebe[0].Debe - pago.ImporteConfirmado) <= ToleranciaMonetaria &&
                Math.Abs(lineaHaber[0].Haber - pago.ImporteConfirmado) <= ToleranciaMonetaria &&
                lineaDebe[0].CuentaContableId != lineaHaber[0].CuentaContableId;

            if (!esConsistente)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.Conflicto,
                    $"El pago a proveedor {pago.PagoProveedorId} ya tiene vinculado el asiento {asiento.NumeroAsiento}, pero su estructura o importes son inconsistentes.");
            }

            await transaction.RollbackAsync(cancellationToken);

            var detallesDto = detallesOrdenados
                .Select(d => MapearDetalle(d, d.CuentaContable))
                .ToList();

            return MapearRespuesta(
                asiento,
                pago,
                detallesDto,
                tipoResultado: "EXISTENTE",
                mensaje: "El pago a proveedor ya posee un asiento contable generado.");
        }

        private async Task<List<AplicacionPago>> ValidarYListarEvidenciaPagoAsync(
            PagoProveedor pago,
            CancellationToken cancellationToken)
        {
            if (pago.ImporteConfirmado <= 0m)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.NoProcesable,
                    "El importe confirmado del pago debe ser mayor que cero.");
            }

            var orden = pago.OrdenPago;
            if (orden is null || !orden.Habilitado)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.NoEncontrado,
                    "La orden de pago asociada no existe o está inactiva.");
            }

            if (orden.Estado != EstadoOrdenPago.Confirmada)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.Conflicto,
                    $"La orden de pago asociada debe estar en estado Confirmada. Estado actual: {orden.Estado}.");
            }

            var respuesta = await _context.RespuestaBancaria
                .AsNoTracking()
                .Where(r => r.OrdenPagoId == orden.OrdenPagoId && r.Habilitado)
                .OrderByDescending(r => r.FechaRespuesta)
                .ThenByDescending(r => r.RespuestaBancariaId)
                .FirstOrDefaultAsync(cancellationToken);

            if (respuesta is null)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.NoEncontrado,
                    "No existe una respuesta bancaria habilitada para la orden de pago.");
            }

            if (respuesta.Resultado != ResultadoBancario.Confirmado)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.Conflicto,
                    $"La respuesta bancaria no está Confirmada (resultado actual: {respuesta.Resultado}).");
            }

            var programacion = orden.ProgramacionPago;
            if (programacion is null || !programacion.Habilitado)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.NoEncontrado,
                    "La programación de pago asociada no existe o está inactiva.");
            }

            if (programacion.Estado != EstadoProgramacionPago.Ejecutada)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.Conflicto,
                    $"La programación de pago asociada debe estar en estado Ejecutada. Estado actual: {programacion.Estado}.");
            }

            var cuentaBancaria = orden.CuentaBancariaOrigen;
            if (cuentaBancaria is null)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.NoEncontrado,
                    "La cuenta bancaria de origen asociada a la orden de pago no existe.");
            }

            if (!cuentaBancaria.Habilitado || !cuentaBancaria.PermitePagos)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.NoProcesable,
                    "La cuenta bancaria de origen no está habilitada o no permite pagos.");
            }

            if (!cuentaBancaria.CuentaContableId.HasValue)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.NoProcesable,
                    "La cuenta bancaria de origen no tiene una cuenta contable asociada.");
            }

            if (!string.Equals(pago.MonedaCodigo, orden.MonedaCodigo, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(pago.MonedaCodigo, programacion.MonedaCodigo, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(pago.MonedaCodigo, cuentaBancaria.MonedaCodigo, StringComparison.OrdinalIgnoreCase))
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.NoProcesable,
                    $"Incompatibilidad de moneda entre pago ({pago.MonedaCodigo}), orden ({orden.MonedaCodigo}), programación ({programacion.MonedaCodigo}) y cuenta bancaria ({cuentaBancaria.MonedaCodigo}).");
            }

            var aplicaciones = await _context.AplicacionPago
                .AsNoTracking()
                .Include(a => a.CuentaPorPagar)
                    .ThenInclude(c => c.ComprobanteProveedor)
                        .ThenInclude(cp => cp.OrdenCompra)
                .Where(a => a.PagoProveedorId == pago.PagoProveedorId && a.Habilitado)
                .OrderBy(a => a.AplicacionPagoId)
                .ToListAsync(cancellationToken);

            if (aplicaciones.Count == 0)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.NoEncontrado,
                    "No existen aplicaciones de pago registradas para el pago a proveedor.");
            }

            var totalAplicado = aplicaciones.Sum(a => a.ImporteAplicado);
            if (Math.Abs(totalAplicado - pago.ImporteConfirmado) > ToleranciaMonetaria)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.Conflicto,
                    $"El importe aplicado ({totalAplicado:F2}) no coincide con el importe confirmado del pago ({pago.ImporteConfirmado:F2}).");
            }

            foreach (var app in aplicaciones)
            {
                var cuenta = app.CuentaPorPagar;
                if (cuenta is null || !cuenta.Habilitado)
                {
                    throw new AsientoContableException(
                        TipoErrorAsientoContable.NoEncontrado,
                        $"La cuenta por pagar {app.CuentaPorPagarId} asociada a la aplicación no existe o está inactiva.");
                }

                if (!string.Equals(cuenta.MonedaCodigo, pago.MonedaCodigo, StringComparison.OrdinalIgnoreCase))
                {
                    throw new AsientoContableException(
                        TipoErrorAsientoContable.NoProcesable,
                        $"La moneda de la cuenta por pagar {cuenta.Codigo} ({cuenta.MonedaCodigo}) no coincide con la moneda del pago ({pago.MonedaCodigo}).");
                }

                if (cuenta.Estado != EstadoCuentaPorPagar.Pagada || cuenta.SaldoPendiente != 0m)
                {
                    throw new AsientoContableException(
                        TipoErrorAsientoContable.Conflicto,
                        $"La cuenta por pagar {cuenta.Codigo} debe estar Pagada y con SaldoPendiente igual a cero (estado: {cuenta.Estado}, saldo: {cuenta.SaldoPendiente:F2}).");
                }
            }

            return aplicaciones;
        }

        private async Task ValidarPeriodoAbiertoAsync(
            DateOnly fechaContable,
            CancellationToken cancellationToken)
        {
            var periodo = await _context.PeriodoContable
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    p => p.Anio == fechaContable.Year &&
                         p.Mes == fechaContable.Month &&
                         p.Habilitado,
                    cancellationToken);

            if (periodo is null)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.NoEncontrado,
                    $"No existe un periodo contable habilitado para {fechaContable.Year}-{fechaContable.Month:D2}.");
            }

            if (periodo.Estado != EstadoPeriodoContable.Abierto)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.Conflicto,
                    $"El periodo contable {periodo.Anio}-{periodo.Mes:D2} se encuentra en estado {periodo.Estado}. No se permiten nuevos asientos.");
            }
        }

        private async Task<(CuentaContable CuentaDebe, CuentaContable CuentaHaber)> ResolverCuentasAsync(
            PagoProveedor pago,
            CuentaBancaria cuentaBancaria,
            DateOnly fechaContable,
            CancellationToken cancellationToken)
        {
            var parametrizaciones = await _context.ParametrizacionContable
                .AsNoTracking()
                .Include(p => p.CuentaDebe)
                .Include(p => p.CuentaHaber)
                .Where(p => p.TipoOperacionCodigo == TipoOperacionPagoProveedor &&
                            p.TipoMovimientoCodigo == null &&
                            p.MonedaCodigo == pago.MonedaCodigo &&
                            p.Habilitado &&
                            p.FechaInicio <= fechaContable &&
                            (p.FechaFin == null || p.FechaFin >= fechaContable))
                .ToListAsync(cancellationToken);

            if (parametrizaciones.Count == 0)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.NoEncontrado,
                    $"No existe una parametrización contable vigente para {TipoOperacionPagoProveedor} en moneda {pago.MonedaCodigo}.");
            }

            if (parametrizaciones.Count > 1)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.Conflicto,
                    $"Existen múltiples parametrizaciones contables vigentes para {TipoOperacionPagoProveedor} en moneda {pago.MonedaCodigo}.");
            }

            var param = parametrizaciones[0];

            var cuentaDebe = param.CuentaDebe;
            ValidarCuentaContable(cuentaDebe, "Debe (Cuentas por Pagar)", esAcreedora: true);

            var cuentaHaberIdBancaria = cuentaBancaria.CuentaContableId!.Value;
            var cuentaHaber = await _context.CuentaContable
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.CuentaContableId == cuentaHaberIdBancaria, cancellationToken);

            ValidarCuentaContable(cuentaHaber, "Haber (Banco)", esAcreedora: false);

            if (cuentaHaberIdBancaria != param.CuentaHaberId)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.Conflicto,
                    $"La cuenta contable de la cuenta bancaria ({cuentaHaberIdBancaria}) no coincide con la CuentaHaberId ({param.CuentaHaberId}) configurada en la parametrización.");
            }

            if (cuentaDebe!.CuentaContableId == cuentaHaber!.CuentaContableId)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.NoProcesable,
                    "La cuenta contable Debe y la cuenta contable Haber deben ser distintas.");
            }

            return (cuentaDebe, cuentaHaber);
        }

        private static void ValidarCuentaContable(
            CuentaContable? cuenta,
            string etiquetaRol,
            bool esAcreedora)
        {
            if (cuenta is null)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.NoEncontrado,
                    $"La cuenta contable {etiquetaRol} no existe.");
            }

            if (!cuenta.Habilitado)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.NoProcesable,
                    $"La cuenta contable {cuenta.Codigo} ({etiquetaRol}) se encuentra deshabilitada.");
            }

            if (!cuenta.PermiteMovimiento)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.NoProcesable,
                    $"La cuenta contable {cuenta.Codigo} ({etiquetaRol}) no permite movimiento.");
            }

            var nat = cuenta.NaturalezaCodigo.Trim().ToUpperInvariant();
            var naturalezaValida = esAcreedora
                ? nat.StartsWith("ACREED", StringComparison.Ordinal) || nat == "A" || nat == "PASIVO"
                : nat.StartsWith("DEUD", StringComparison.Ordinal) || nat == "D" || nat == "ACTIVO";

            if (!naturalezaValida)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.NoProcesable,
                    $"La naturaleza '{cuenta.NaturalezaCodigo}' de la cuenta {cuenta.Codigo} no es coherente con {etiquetaRol}.");
            }
        }

        // ---------------------------------------------------------
        // Helpers privados
        // ---------------------------------------------------------

        private static byte[]? DecodificarRowVersion(string? rowVersionBase64)
        {
            if (rowVersionBase64 is null)
            {
                return null;
            }

            if (string.IsNullOrWhiteSpace(rowVersionBase64))
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.DatosInvalidos,
                    "RowVersionPagoProveedor debe ser un token Base64 válido.");
            }

            try
            {
                return Convert.FromBase64String(rowVersionBase64);
            }
            catch (FormatException)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.DatosInvalidos,
                    "RowVersionPagoProveedor no tiene formato Base64 válido.");
            }
        }

        private static void ValidarRowVersion(byte[] actual, byte[]? solicitado)
        {
            if (solicitado is not null &&
                !CryptographicOperations.FixedTimeEquals(actual, solicitado))
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.Conflicto,
                    "El pago a proveedor fue modificado por otro proceso. Recargue los datos e intente de nuevo.");
            }
        }

        private static int? ResolverCentroCostoInequivoco(List<AplicacionPago> aplicaciones)
        {
            var centros = aplicaciones
                .Select(a => a.CuentaPorPagar?.ComprobanteProveedor?.OrdenCompra?.CentroCostoId)
                .Where(id => id.HasValue)
                .Select(id => id!.Value)
                .Distinct()
                .ToList();

            return centros.Count == 1 ? centros[0] : null;
        }

        private static string GenerarNumeroTemporal()
        {
            // "TMP-" (4) + 24 caracteres hexadecimales = 28 chars (<= MaxLength 30).
            var sufijo = Guid.NewGuid().ToString("N")[..24];
            return $"TMP-{sufijo}";
        }

        private static string ConstruirGlosa(OrdenPago orden, PagoProveedor pago)
        {
            var texto = $"Pago a proveedor - {orden.CodigoOrden} - {pago.ReferenciaBancaria.Trim()}";
            return TruncarSiExcede(texto, 500);
        }

        private static string ConstruirReferenciaDebe(List<AplicacionPago> aplicaciones)
        {
            if (aplicaciones.Count == 1)
            {
                var cxp = aplicaciones[0].CuentaPorPagar;
                var comp = cxp.ComprobanteProveedor;
                var texto = comp is not null
                    ? $"{cxp.Codigo} ({comp.Serie}-{comp.Numero})"
                    : cxp.Codigo;

                return TruncarSiExcede(texto, 200);
            }

            var codigos = string.Join(", ", aplicaciones.Select(a => a.CuentaPorPagar.Codigo).Distinct());
            return TruncarSiExcede(codigos, 200);
        }

        private static string TruncarSiExcede(string valor, int maxLength)
            => valor.Length <= maxLength ? valor : valor[..maxLength];

        private static void ValidarCuadraturaEstricta(
            AsientoContable asiento,
            List<AsientoContableDetalle> detalles)
        {
            if (detalles.Count != 2)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.NoProcesable,
                    "El asiento contable del pago debe contener exactamente dos líneas de detalle.");
            }

            foreach (var d in detalles)
            {
                if (d.Debe < 0m || d.Haber < 0m ||
                    (d.Debe > 0m && d.Haber > 0m) ||
                    (d.Debe == 0m && d.Haber == 0m))
                {
                    throw new AsientoContableException(
                        TipoErrorAsientoContable.NoProcesable,
                        "Cada línea del asiento debe tener exactamente un importe positivo en Debe o en Haber.");
                }
            }

            var sumaDebe = detalles.Sum(d => d.Debe);
            var sumaHaber = detalles.Sum(d => d.Haber);

            if (asiento.TotalDebe <= 0m ||
                asiento.TotalHaber <= 0m ||
                asiento.TotalDebe != asiento.TotalHaber ||
                sumaDebe != asiento.TotalDebe ||
                sumaHaber != asiento.TotalHaber)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.NoProcesable,
                    $"Asiento descuadrado: TotalDebe ({asiento.TotalDebe:F2}) y TotalHaber ({asiento.TotalHaber:F2}) deben coincidir con las líneas.");
            }
        }

        private static AsientoContableDetalleDto MapearDetalle(
            AsientoContableDetalle detalle,
            CuentaContable? cuenta)
        {
            return new AsientoContableDetalleDto(
                AsientoContableDetalleId: detalle.AsientoContableDetalleId,
                CuentaContableId:         detalle.CuentaContableId,
                CodigoCuenta:             cuenta?.Codigo ?? string.Empty,
                NombreCuenta:             cuenta?.Nombre ?? string.Empty,
                CentroCostoId:            detalle.CentroCostoId,
                Debe:                     detalle.Debe,
                Haber:                    detalle.Haber,
                Referencia:               detalle.Referencia
            );
        }

        private static GenerarAsientoPagoRespuestaDto MapearRespuesta(
            AsientoContable asiento,
            PagoProveedor pago,
            List<AsientoContableDetalleDto> detalles,
            string tipoResultado,
            string mensaje)
        {
            return new GenerarAsientoPagoRespuestaDto(
                AsientoContableId:       asiento.AsientoContableId,
                NumeroAsiento:           asiento.NumeroAsiento,
                PagoProveedorId:         pago.PagoProveedorId,
                FechaContable:           asiento.FechaContable,
                TipoOperacionCodigo:     asiento.TipoOperacionCodigo,
                MonedaCodigo:            asiento.MonedaCodigo,
                Glosa:                   asiento.Glosa,
                TotalDebe:               asiento.TotalDebe,
                TotalHaber:              asiento.TotalHaber,
                Estado:                  asiento.Estado.ToString(),
                TipoResultado:           tipoResultado,
                Mensaje:                 mensaje,
                RowVersionAsiento:       Convert.ToBase64String(asiento.RowVersion),
                RowVersionPagoProveedor: Convert.ToBase64String(pago.RowVersion),
                Detalles:                detalles
            );
        }
    }
}

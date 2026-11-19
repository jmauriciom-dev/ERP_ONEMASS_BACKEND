using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Models.DTOs.Pagos;
using ERP_ONEMASS_BACKEND.Models.Entidades.Pagos;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Pagos
{
    // =========================================================
    // Tipos de error para OrdenPago
    // =========================================================

    public enum TipoErrorOrdenPago
    {
        DatosInvalidos,
        NoEncontrado,
        Conflicto,
        EntidadInactiva
    }

    public sealed class OrdenPagoException : Exception
    {
        public OrdenPagoException(TipoErrorOrdenPago tipo, string mensaje)
            : base(mensaje)
        {
            Tipo = tipo;
        }

        public TipoErrorOrdenPago Tipo { get; }
    }

    // =========================================================
    // DA principal
    // =========================================================

    /// <summary>
    /// Acceso a datos para las operaciones sobre OrdenPago.
    /// Cubre únicamente la generación de la orden a partir de
    /// una ProgramacionPago Autorizada.
    /// No implementa ejecución bancaria, PagoProveedor,
    /// AplicacionPago, RespuestaBancaria, actualización de
    /// saldos, MovimientoCuentaPorPagar ni asientos contables.
    /// </summary>
    public class DAOrdenPago
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<DAOrdenPago> _logger;
        private readonly ISucursalScopeService? _sucursalScope;

        public DAOrdenPago(
            ApplicationDbContext context,
            ILogger<DAOrdenPago> logger,
            ISucursalScopeService sucursalScope)
        {
            _context = context;
            _logger = logger;
            _sucursalScope = sucursalScope;
        }

        public DAOrdenPago(ApplicationDbContext context, ILogger<DAOrdenPago> logger)
        {
            _context = context;
            _logger = logger;
        }

        // ---------------------------------------------------------
        // GenerarAsync
        // ---------------------------------------------------------

        /// <summary>
        /// Genera (o devuelve la existente) una OrdenPago para la
        /// ProgramacionPago indicada.
        /// </summary>
        /// <returns>
        /// DTO con TipoResultado = "CREADO" o "EXISTENTE".
        /// </returns>
        /// <exception cref="OrdenPagoException">
        /// Se lanza para cualquier violación de regla de negocio.
        /// </exception>
        public async Task<OrdenPagoGeneradaDto> GenerarAsync(
            long programacionPagoId,
            int usuarioId,
            GenerarOrdenPagoDto solicitud,
            CancellationToken cancellationToken = default)
        {
            // ── 1. Validaciones básicas de entrada ──────────────
            if (programacionPagoId <= 0 || usuarioId <= 0)
            {
                throw new OrdenPagoException(
                    TipoErrorOrdenPago.DatosInvalidos,
                    "El identificador de programación de pago debe ser mayor que cero.");
            }

            if (solicitud.CuentaBancariaOrigenId <= 0)
            {
                throw new OrdenPagoException(
                    TipoErrorOrdenPago.DatosInvalidos,
                    "El identificador de cuenta bancaria debe ser mayor que cero.");
            }

            // ── 2. Decodificar RowVersion si se proporcionó ─────
            byte[] rowVersionSolicitado;
            try
            {
                rowVersionSolicitado = Convert.FromBase64String(solicitud.RowVersion);
            }
            catch (FormatException)
            {
                throw new OrdenPagoException(
                    TipoErrorOrdenPago.DatosInvalidos,
                    "RowVersion debe ser un valor Base64 válido.");
            }

            // ── 3. ExecutionStrategy para resiliencia de conexión ─
            var strategy = _context.Database.CreateExecutionStrategy();

            return await strategy.ExecuteAsync(async () =>
            {
                _context.ChangeTracker.Clear();

                await using var transaction =
                    await _context.Database.BeginTransactionAsync(cancellationToken);

                try
                {
                    // ── 4. Cargar ProgramacionPago con tracking ──
                    var programacion = await _context.ProgramacionPago
                        .FirstOrDefaultAsync(
                            x => x.ProgramacionPagoId == programacionPagoId
                                 && x.Habilitado,
                            cancellationToken);

                    if (programacion is null)
                    {
                        throw new OrdenPagoException(
                            TipoErrorOrdenPago.NoEncontrado,
                            "Programación de pago no encontrada.");
                    }
                    if (_sucursalScope is not null)
                    {
                        var sucursales = await _context.ProgramacionPagoDetalle
                            .Where(x => x.ProgramacionPagoId == programacionPagoId)
                            .Select(x => x.CuentaPorPagar.ComprobanteProveedor.Recepcion == null ? (int?)null : x.CuentaPorPagar.ComprobanteProveedor.Recepcion.SucursalId)
                            .Distinct().ToListAsync(cancellationToken);
                        if (sucursales.Count != 1 || !sucursales[0].HasValue)
                            throw new OrdenPagoException(TipoErrorOrdenPago.Conflicto, "La programación debe corresponder a una sola sucursal habilitada.");
                        try { await _sucursalScope.ValidarOperacionSucursalAsync(sucursales[0].GetValueOrDefault(), cancellationToken); }
                        catch (AlcanceSucursalException) { throw new OrdenPagoException(TipoErrorOrdenPago.NoEncontrado, "Programación de pago no encontrada."); }
                    }

                    // ── 5. Validar estado Autorizada ─────────────
                    if (programacion.Estado != EstadoProgramacionPago.Autorizada)
                    {
                        throw new OrdenPagoException(
                            TipoErrorOrdenPago.Conflicto,
                            $"La programación de pago debe estar en estado Autorizada " +
                            $"para generar una orden de pago. Estado actual: {programacion.Estado}.");
                    }

                    // ── 6. Validar RowVersion si fue enviado ─────
                    if (!CryptographicOperations.FixedTimeEquals(
                            programacion.RowVersion,
                            rowVersionSolicitado))
                    {
                        throw new OrdenPagoException(
                            TipoErrorOrdenPago.Conflicto,
                            "La programación de pago fue modificada por otro proceso. " +
                            "Recargue los datos e intente de nuevo.");
                    }

                    // ── 7. Validar importe positivo ──────────────
                    if (programacion.ImporteTotal <= 0m)
                    {
                        throw new OrdenPagoException(
                            TipoErrorOrdenPago.DatosInvalidos,
                            "El importe de la programación de pago debe ser mayor que cero.");
                    }

                    // ── 8. Idempotencia: buscar orden activa ─────
                    //
                    // NOTA DE RIESGO: No existe índice único sobre
                    // (ProgramacionPagoId) en la tabla OrdenPago.
                    // La validación transaccional es la única
                    // barrera contra duplicados concurrentes.
                    // Se recomienda crear dicho índice en una
                    // migración posterior.
                    //
                    var estadosInactivos = new[]
                    {
                        EstadoOrdenPago.Rechazada,
                        EstadoOrdenPago.Anulada
                    };

                    var ordenExistente = await _context.OrdenPago
                        .FirstOrDefaultAsync(
                            x => x.ProgramacionPagoId == programacionPagoId
                                 && x.Habilitado
                                 && !estadosInactivos.Contains(x.Estado),
                            cancellationToken);

                    if (ordenExistente is not null)
                    {
                        // Si ya está en Generada → idempotencia, devolver EXISTENTE
                        if (ordenExistente.Estado == EstadoOrdenPago.Generada)
                        {
                            if (ordenExistente.CuentaBancariaOrigenId != solicitud.CuentaBancariaOrigenId)
                                throw new OrdenPagoException(TipoErrorOrdenPago.Conflicto, "La orden existente se generó con otra cuenta bancaria de origen.");
                            await transaction.RollbackAsync(cancellationToken);

                            return MapearDto(
                                ordenExistente,
                                tipoResultado: "EXISTENTE",
                                mensaje: "Ya existe una orden de pago en estado Generada " +
                                         "para esta programación.");
                        }

                        // Cualquier otro estado activo es conflicto
                        throw new OrdenPagoException(
                            TipoErrorOrdenPago.Conflicto,
                            $"Ya existe una orden de pago activa en estado " +
                            $"{ordenExistente.Estado} para esta programación. " +
                            $"No se puede generar otra orden.");
                    }

                    // ── 9. Validar CuentaBancaria ────────────────
                    var cuentaBancaria = await _context.CuentaBancaria
                        .AsNoTracking()
                        .Include(x => x.EntidadBancaria)
                        .FirstOrDefaultAsync(
                            x => x.CuentaBancariaId == solicitud.CuentaBancariaOrigenId,
                            cancellationToken);

                    if (cuentaBancaria is null)
                    {
                        throw new OrdenPagoException(
                            TipoErrorOrdenPago.NoEncontrado,
                            "La cuenta bancaria de origen no existe.");
                    }

                    if (!cuentaBancaria.Habilitado)
                    {
                        throw new OrdenPagoException(
                            TipoErrorOrdenPago.EntidadInactiva,
                            "La cuenta bancaria de origen está inactiva.");
                    }

                    if (!cuentaBancaria.PermitePagos)
                    {
                        throw new OrdenPagoException(
                            TipoErrorOrdenPago.EntidadInactiva,
                            "La cuenta bancaria de origen no tiene habilitados los pagos.");
                    }

                    if (!cuentaBancaria.EntidadBancaria.Habilitado)
                    {
                        throw new OrdenPagoException(
                            TipoErrorOrdenPago.EntidadInactiva,
                            "La entidad bancaria de origen está inactiva.");
                    }

                    if (cuentaBancaria.LimiteOperacion < programacion.ImporteTotal)
                    {
                        throw new OrdenPagoException(
                            TipoErrorOrdenPago.EntidadInactiva,
                            "El límite de operación de la cuenta bancaria es inferior al importe programado.");
                    }

                    // ── 10. Validar moneda compatible ────────────
                    if (!string.Equals(
                            cuentaBancaria.MonedaCodigo,
                            programacion.MonedaCodigo,
                            StringComparison.OrdinalIgnoreCase))
                    {
                        throw new OrdenPagoException(
                            TipoErrorOrdenPago.EntidadInactiva,
                            $"La moneda de la cuenta bancaria ({cuentaBancaria.MonedaCodigo}) " +
                            $"no coincide con la moneda de la programación " +
                            $"({programacion.MonedaCodigo}).");
                    }

                    // ── 11. Crear OrdenPago con código temporal ──
                    // El código definitivo requiere el OrdenPagoId,
                    // que solo se obtiene después del primer
                    // SaveChanges. Se asigna un temporal único que
                    // respeta los 40 caracteres máximos del campo.
                    var codigoTemporal =
                        $"TMP-{Guid.NewGuid():N}";

                    var ahora = DateTime.UtcNow;

                    var nuevaOrden = new OrdenPago
                    {
                        ProgramacionPagoId    = programacionPagoId,
                        CodigoOrden           = codigoTemporal,
                        CuentaBancariaOrigenId = solicitud.CuentaBancariaOrigenId,
                        MonedaCodigo          = programacion.MonedaCodigo,
                        Importe               = programacion.ImporteTotal,
                        Estado                = EstadoOrdenPago.Generada,
                        FechaCreacion         = ahora,
                        CreadoPorUsuarioId    = usuarioId,
                        ModificadoPorUsuarioId = usuarioId,
                        Habilitado            = true
                    };

                    _context.OrdenPago.Add(nuevaOrden);
                    await _context.SaveChangesAsync(cancellationToken);

                    // ── 12. Código definitivo ────────────────────
                    // Formato: OP-{año}-{OrdenPagoId con 8 dígitos}
                    // Ejemplo: OP-2026-00000001
                    nuevaOrden.CodigoOrden =
                        $"OP-{ahora.Year}-{nuevaOrden.OrdenPagoId:D8}";

                    await _context.SaveChangesAsync(cancellationToken);

                    await transaction.CommitAsync(cancellationToken);

                    _logger.LogInformation(
                        "OrdenPago {OrdenPagoId} ({CodigoOrden}) generada para " +
                        "ProgramacionPago {ProgramacionPagoId}.",
                        nuevaOrden.OrdenPagoId,
                        nuevaOrden.CodigoOrden,
                        programacionPagoId);

                    return MapearDto(
                        nuevaOrden,
                        tipoResultado: "CREADO",
                        mensaje: "Orden de pago generada correctamente.");
                }
                catch (DbUpdateConcurrencyException ex)
                {
                    await transaction.RollbackAsync(cancellationToken);

                    _logger.LogWarning(
                        ex,
                        "Conflicto de concurrencia al generar OrdenPago " +
                        "para ProgramacionPago {ProgramacionPagoId}.",
                        programacionPagoId);

                    throw new OrdenPagoException(
                        TipoErrorOrdenPago.Conflicto,
                        "La programación de pago fue modificada concurrentemente. " +
                        "Recargue los datos e intente de nuevo.");
                }
                catch (OrdenPagoException)
                {
                    // Ya se hizo RollbackAsync en el caso EXISTENTE;
                    // para los demás casos la transacción aún está abierta.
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
        // Helpers privados
        // ---------------------------------------------------------

        private static OrdenPagoGeneradaDto MapearDto(
            OrdenPago orden,
            string tipoResultado,
            string mensaje)
        {
            return new OrdenPagoGeneradaDto(
                OrdenPagoId:            orden.OrdenPagoId,
                ProgramacionPagoId:     orden.ProgramacionPagoId,
                CodigoOrden:            orden.CodigoOrden,
                CuentaBancariaOrigenId: orden.CuentaBancariaOrigenId,
                MonedaCodigo:           orden.MonedaCodigo,
                Importe:                orden.Importe,
                Estado:                 orden.Estado.ToString(),
                FechaCreacion:          orden.FechaCreacion,
                RowVersion:             Convert.ToBase64String(orden.RowVersion),
                TipoResultado:          tipoResultado,
                Mensaje:                mensaje
            );
        }
    }
}

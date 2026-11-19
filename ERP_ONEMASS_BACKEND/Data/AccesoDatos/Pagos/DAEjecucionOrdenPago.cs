using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Models.DTOs.Pagos;
using ERP_ONEMASS_BACKEND.Models.Entidades.Pagos;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Pagos
{
    // =========================================================
    // Tipos de error para EjecucionOrdenPago
    // =========================================================

    public enum TipoErrorEjecucionOrdenPago
    {
        DatosInvalidos,
        NoEncontrado,
        Conflicto,
        NoAutorizado,
        EntidadInactiva
    }

    public sealed class EjecucionOrdenPagoException : Exception
    {
        public EjecucionOrdenPagoException(TipoErrorEjecucionOrdenPago tipo, string mensaje)
            : base(mensaje)
        {
            Tipo = tipo;
        }

        public TipoErrorEjecucionOrdenPago Tipo { get; }
    }

    // =========================================================
    // DA Principal: DAEjecucionOrdenPago
    // =========================================================

    /// <summary>
    /// Acceso a datos para la ejecución bancaria simulada de una OrdenPago (Fase 1).
    /// Registra la RespuestaBancaria y crea PagoProveedor únicamente cuando el resultado es Confirmado.
    /// No crea AplicacionPago, no modifica saldos de cuotas o CxP, no genera MovimientoCuentaPorPagar
    /// ni cambia el estado de ProgramacionPago a Ejecutada.
    /// </summary>
    public class DAEjecucionOrdenPago
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<DAEjecucionOrdenPago> _logger;
        private readonly ISucursalScopeService _sucursalScope;

        public DAEjecucionOrdenPago(
            ApplicationDbContext context,
            ILogger<DAEjecucionOrdenPago> logger,
            ISucursalScopeService sucursalScope)
        {
            _context = context;
            _logger = logger;
            _sucursalScope = sucursalScope;
        }

        // ---------------------------------------------------------
        // EjecutarAsync
        // ---------------------------------------------------------

        /// <summary>
        /// Ejecuta de forma simulada y determinística una OrdenPago en estado Generada.
        /// </summary>
        public async Task<EjecucionOrdenPagoRespuestaDto> EjecutarAsync(
            long ordenPagoId,
            int usuarioId,
            EjecutarOrdenPagoDto solicitud,
            CancellationToken cancellationToken = default)
        {
            // ── 1. Validaciones básicas de entrada ──────────────
            if (ordenPagoId <= 0)
            {
                throw new EjecucionOrdenPagoException(
                    TipoErrorEjecucionOrdenPago.DatosInvalidos,
                    "El identificador de la orden de pago debe ser mayor que cero.");
            }

            if (solicitud is null)
            {
                throw new EjecucionOrdenPagoException(
                    TipoErrorEjecucionOrdenPago.DatosInvalidos,
                    "Los datos de la ejecución bancaria son obligatorios.");
            }

            if (string.IsNullOrWhiteSpace(solicitud.Resultado))
            {
                throw new EjecucionOrdenPagoException(
                    TipoErrorEjecucionOrdenPago.DatosInvalidos,
                    "El resultado de la ejecución es obligatorio.");
            }

            if (!Enum.TryParse<ResultadoBancario>(solicitud.Resultado.Trim(), ignoreCase: true, out var resultadoEnum) ||
                resultadoEnum == ResultadoBancario.Pendiente)
            {
                throw new EjecucionOrdenPagoException(
                    TipoErrorEjecucionOrdenPago.DatosInvalidos,
                    "El resultado de la ejecución simulada debe ser 'Confirmado', 'Rechazado' o 'Error'. No se admite 'Pendiente'.");
            }

            if (string.IsNullOrWhiteSpace(solicitud.ReferenciaBancaria))
            {
                throw new EjecucionOrdenPagoException(
                    TipoErrorEjecucionOrdenPago.DatosInvalidos,
                    "La referencia bancaria es obligatoria.");
            }

            if (usuarioId <= 0)
                throw new EjecucionOrdenPagoException(TipoErrorEjecucionOrdenPago.DatosInvalidos, "La sesión no contiene una identidad válida.");

            var referenciaBancaria = solicitud.ReferenciaBancaria.Trim().ToUpperInvariant();
            if (referenciaBancaria.Length > 100)
            {
                throw new EjecucionOrdenPagoException(
                    TipoErrorEjecucionOrdenPago.DatosInvalidos,
                    "La referencia bancaria no puede exceder 100 caracteres.");
            }

            if (solicitud.CodigoRespuesta?.Length > 30)
            {
                throw new EjecucionOrdenPagoException(
                    TipoErrorEjecucionOrdenPago.DatosInvalidos,
                    "El código de respuesta no puede exceder 30 caracteres.");
            }

            if (solicitud.MensajeRespuesta?.Length > 500)
            {
                throw new EjecucionOrdenPagoException(
                    TipoErrorEjecucionOrdenPago.DatosInvalidos,
                    "El mensaje de respuesta no puede exceder 500 caracteres.");
            }

            // ── 2. Decodificar RowVersion ───────────────────────
            byte[] rowVersionSolicitado;
            try
            {
                rowVersionSolicitado = Convert.FromBase64String(solicitud.RowVersion);
            }
            catch (FormatException)
            {
                throw new EjecucionOrdenPagoException(
                    TipoErrorEjecucionOrdenPago.DatosInvalidos,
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
                    // ── 4. Cargar OrdenPago con tracking y relaciones ──
                    var orden = await _context.OrdenPago
                        .Include(o => o.ProgramacionPago)
                            .ThenInclude(p => p.Detalles)
                                .ThenInclude(d => d.CuentaPorPagar)
                        .FirstOrDefaultAsync(
                            x => x.OrdenPagoId == ordenPagoId,
                            cancellationToken);

                    if (orden is null)
                    {
                        throw new EjecucionOrdenPagoException(
                            TipoErrorEjecucionOrdenPago.NoEncontrado,
                            "Orden de pago no encontrada.");
                    }

                    if (!orden.Habilitado)
                    {
                        throw new EjecucionOrdenPagoException(
                            TipoErrorEjecucionOrdenPago.EntidadInactiva,
                            "La orden de pago se encuentra inactiva o deshabilitada.");
                    }
                    var sucursalesOrden = await _context.ProgramacionPagoDetalle
                        .Where(x => x.ProgramacionPagoId == orden.ProgramacionPagoId)
                        .Select(x => x.CuentaPorPagar.ComprobanteProveedor.Recepcion == null ? (int?)null : x.CuentaPorPagar.ComprobanteProveedor.Recepcion.SucursalId)
                        .Distinct().ToListAsync(cancellationToken);
                    if (sucursalesOrden.Count != 1 || !sucursalesOrden[0].HasValue)
                        throw new EjecucionOrdenPagoException(TipoErrorEjecucionOrdenPago.Conflicto, "La programación debe corresponder a una sola sucursal habilitada.");
                    try { await _sucursalScope.ValidarOperacionSucursalAsync(sucursalesOrden[0].GetValueOrDefault(), cancellationToken); }
                    catch (AlcanceSucursalException) { throw new EjecucionOrdenPagoException(TipoErrorEjecucionOrdenPago.NoEncontrado, "Orden de pago no encontrada."); }
                    var autorizadoresAsignados = await _context.AutorizacionPago
                        .Where(x => x.ProgramacionPagoId == orden.ProgramacionPagoId && x.Habilitado)
                        .Select(x => x.UsuarioAutorizadorId).ToListAsync(cancellationToken);
                    if (autorizadoresAsignados.Contains(usuarioId))
                        throw new EjecucionOrdenPagoException(TipoErrorEjecucionOrdenPago.NoAutorizado, "El autorizador asignado no puede ejecutar la orden de pago.");

                    // ── 5. Validar RowVersion de OrdenPago si se envió ──
                    if (!CryptographicOperations.FixedTimeEquals(orden.RowVersion, rowVersionSolicitado))
                    {
                        throw new EjecucionOrdenPagoException(
                            TipoErrorEjecucionOrdenPago.Conflicto,
                            "La orden de pago fue modificada por otro proceso. " +
                            "Recargue los datos e intente de nuevo.");
                    }

                    if (await _context.OrdenPago.AnyAsync(
                        x => x.OrdenPagoId != ordenPagoId && x.ReferenciaEnvio != null && x.ReferenciaEnvio.Trim().ToUpper() == referenciaBancaria,
                        cancellationToken) ||
                        await _context.RespuestaBancaria.AnyAsync(
                            x => x.ReferenciaBancaria.Trim().ToUpper() == referenciaBancaria && x.OrdenPagoId != ordenPagoId,
                            cancellationToken))
                        throw new EjecucionOrdenPagoException(TipoErrorEjecucionOrdenPago.Conflicto, "La referencia bancaria ya está registrada para otra orden.");

                    // ── 6. Idempotencia y validación de estado ─────────
                    if (orden.Estado == EstadoOrdenPago.Confirmada)
                    {
                        var respuestaExistente = await _context.RespuestaBancaria
                            .Where(r => r.OrdenPagoId == orden.OrdenPagoId &&
                                        r.Habilitado &&
                                        r.Resultado == ResultadoBancario.Confirmado)
                            .OrderByDescending(r => r.FechaRespuesta)
                            .FirstOrDefaultAsync(cancellationToken);

                        // Si es la misma ejecución confirmada repetida con igual referencia
                        if (resultadoEnum == ResultadoBancario.Confirmado &&
                            respuestaExistente is not null &&
                            string.Equals(respuestaExistente.ReferenciaBancaria, referenciaBancaria, StringComparison.OrdinalIgnoreCase))
                        {
                            await transaction.RollbackAsync(cancellationToken);

                            var pagosExistentes = await _context.PagoProveedor
                                .Where(p => p.OrdenPagoId == orden.OrdenPagoId && p.Habilitado)
                                .ToListAsync(cancellationToken);

                            return MapearDto(
                                orden,
                                respuestaExistente,
                                pagosExistentes,
                                tipoResultado: "EXISTENTE",
                                mensaje: "La orden de pago ya fue ejecutada y confirmada previamente con esta referencia bancaria.");
                        }

                        // Cualquier otra ejecución sobre orden ya confirmada es conflicto (409)
                        throw new EjecucionOrdenPagoException(
                            TipoErrorEjecucionOrdenPago.Conflicto,
                            "La orden de pago ya se encuentra finalizada en estado Confirmada. " +
                            "No es posible aplicar una ejecución diferente ni registrar una referencia distinta.");
                    }

                    // No permitir ejecutar si ya está finalizada en otro estado
                    if (orden.Estado != EstadoOrdenPago.Generada)
                    {
                        throw new EjecucionOrdenPagoException(
                            TipoErrorEjecucionOrdenPago.Conflicto,
                            $"La orden de pago se encuentra en estado {orden.Estado}. " +
                            $"Solo se pueden ejecutar órdenes de pago en estado Generada.");
                    }

                    // Validar que no exista ya un pago registrado con la misma referencia
                    var existePagoConMismaReferencia = await _context.PagoProveedor
                        .AnyAsync(p => p.OrdenPagoId == orden.OrdenPagoId &&
                                       p.ReferenciaBancaria == referenciaBancaria &&
                                       p.Habilitado,
                                  cancellationToken);

                    if (existePagoConMismaReferencia)
                    {
                        throw new EjecucionOrdenPagoException(
                            TipoErrorEjecucionOrdenPago.Conflicto,
                            "Ya existe un pago a proveedor registrado para esta orden con la misma referencia bancaria.");
                    }

                    // ── 7. Validar ProgramacionPago asociada ───────────
                    var programacion = orden.ProgramacionPago;
                    if (programacion is null)
                    {
                        programacion = await _context.ProgramacionPago
                            .Include(p => p.Detalles)
                                .ThenInclude(d => d.CuentaPorPagar)
                            .FirstOrDefaultAsync(
                                p => p.ProgramacionPagoId == orden.ProgramacionPagoId,
                                cancellationToken);
                    }

                    if (programacion is null)
                    {
                        throw new EjecucionOrdenPagoException(
                            TipoErrorEjecucionOrdenPago.NoEncontrado,
                            "La programación de pago asociada no existe.");
                    }

                    if (!programacion.Habilitado)
                    {
                        throw new EjecucionOrdenPagoException(
                            TipoErrorEjecucionOrdenPago.EntidadInactiva,
                            "La programación de pago asociada está deshabilitada.");
                    }

                    if (programacion.Estado != EstadoProgramacionPago.Autorizada)
                    {
                        throw new EjecucionOrdenPagoException(
                            TipoErrorEjecucionOrdenPago.Conflicto,
                            $"La programación de pago asociada debe continuar en estado Autorizada. Estado actual: {programacion.Estado}.");
                    }

                    // ── 9. Validar importes según resultado ────────────
                    decimal importeConfirmadoFinal;

                    if (resultadoEnum == ResultadoBancario.Confirmado)
                    {
                        if (solicitud.ImporteConfirmado.HasValue &&
                            solicitud.ImporteConfirmado.Value != orden.Importe)
                        {
                            throw new EjecucionOrdenPagoException(
                                TipoErrorEjecucionOrdenPago.DatosInvalidos,
                                $"Para un resultado Confirmado, el importe confirmado ({solicitud.ImporteConfirmado.Value:F2}) " +
                                $"debe ser igual al importe de la orden de pago ({orden.Importe:F2}).");
                        }

                        importeConfirmadoFinal = orden.Importe;
                    }
                    else
                    {
                        // Rechazado o Error: el importe confirmado debe ser 0
                        if (solicitud.ImporteConfirmado.HasValue &&
                            solicitud.ImporteConfirmado.Value != 0m)
                        {
                            throw new EjecucionOrdenPagoException(
                                TipoErrorEjecucionOrdenPago.DatosInvalidos,
                                $"Para un resultado {resultadoEnum}, el importe confirmado debe ser 0.");
                        }

                        importeConfirmadoFinal = 0m;
                    }

                    // ── 10. Actualizar OrdenPago ───────────────────────
                    var ahoraUtc = DateTime.UtcNow;
                    var ahoraOffset = DateTimeOffset.UtcNow;

                    orden.FechaEnvio = ahoraOffset;
                    orden.ReferenciaEnvio = referenciaBancaria;

                    orden.UsuarioEjecutorId = usuarioId;
                    orden.ModificadoPorUsuarioId = usuarioId;
                    orden.FechaModificacion = ahoraUtc;

                    switch (resultadoEnum)
                    {
                        case ResultadoBancario.Confirmado:
                            orden.Estado = EstadoOrdenPago.Confirmada;
                            break;

                        case ResultadoBancario.Rechazado:
                            orden.Estado = EstadoOrdenPago.Rechazada;
                            break;

                        case ResultadoBancario.Error:
                            orden.Estado = EstadoOrdenPago.Error;
                            break;
                    }

                    // ── 11. Crear RespuestaBancaria ────────────────────
                    var respuestaBancaria = new RespuestaBancaria
                    {
                        OrdenPagoId        = orden.OrdenPagoId,
                        ReferenciaBancaria = referenciaBancaria,
                        FechaRespuesta     = ahoraOffset,
                        Resultado          = resultadoEnum,
                        CodigoRespuesta    = string.IsNullOrWhiteSpace(solicitud.CodigoRespuesta)
                                                ? null
                                                : solicitud.CodigoRespuesta.Trim(),
                        MensajeRespuesta   = string.IsNullOrWhiteSpace(solicitud.MensajeRespuesta)
                                                ? null
                                                : solicitud.MensajeRespuesta.Trim(),
                        ImporteConfirmado  = importeConfirmadoFinal,
                        FechaCreacion      = ahoraUtc,
                        Habilitado         = true,
                        CreadoPorUsuarioId = usuarioId
                    };

                    _context.RespuestaBancaria.Add(respuestaBancaria);

                    // ── 12. Crear PagoProveedor SOLO si Confirmado ──────
                    var pagosCreados = new List<PagoProveedor>();

                    if (resultadoEnum == ResultadoBancario.Confirmado)
                    {
                        if (programacion.Detalles == null || !programacion.Detalles.Any())
                        {
                            throw new EjecucionOrdenPagoException(
                                TipoErrorEjecucionOrdenPago.Conflicto,
                                "La programación de pago no cuenta con detalles para registrar el pago a proveedores.");
                        }

                        var gruposProveedor = programacion.Detalles
                            .GroupBy(d => d.CuentaPorPagar.ProveedorId)
                            .ToList();

                        foreach (var grupo in gruposProveedor)
                        {
                            var totalGrupo = grupo.Sum(d => d.ImporteProgramado);

                            var nuevoPago = new PagoProveedor
                            {
                                OrdenPagoId        = orden.OrdenPagoId,
                                ProveedorId        = grupo.Key,
                                FechaPago          = DateOnly.FromDateTime(ahoraUtc),
                                MonedaCodigo       = orden.MonedaCodigo,
                                ImporteConfirmado  = totalGrupo,
                                ReferenciaBancaria = referenciaBancaria,
                                FechaCreacion      = ahoraUtc,
                                Habilitado         = true,
                                CreadoPorUsuarioId = usuarioId
                            };

                            _context.PagoProveedor.Add(nuevoPago);
                            pagosCreados.Add(nuevoPago);
                        }
                    }

                    // ── 13. Persistir cambios y confirmar transacción ──
                    await _context.SaveChangesAsync(cancellationToken);
                    await transaction.CommitAsync(cancellationToken);

                    _logger.LogInformation(
                        "OrdenPago {OrdenPagoId} ejecutada con resultado {Resultado}. " +
                        "Estado final: {EstadoOrden}. Pagos creados: {CantidadPagos}.",
                        orden.OrdenPagoId,
                        resultadoEnum,
                        orden.Estado,
                        pagosCreados.Count);

                    return MapearDto(
                        orden,
                        respuestaBancaria,
                        pagosCreados,
                        tipoResultado: "EJECUTADO",
                        mensaje: resultadoEnum switch
                        {
                            ResultadoBancario.Confirmado =>
                                "Orden de pago ejecutada y confirmada exitosamente. Se generó el pago a proveedor.",
                            ResultadoBancario.Rechazado =>
                                "Orden de pago ejecutada con rechazo bancario. La orden quedó en estado Rechazada.",
                            ResultadoBancario.Error =>
                                "Orden de pago ejecutada con error bancario. La orden quedó en estado Error.",
                            _ => "Ejecución bancaria procesada."
                        });
                }
                catch (DbUpdateException ex) when (ex.GetBaseException() is SqlException { Number: 2601 or 2627 })
                {
                    await transaction.RollbackAsync(cancellationToken);
                    throw new EjecucionOrdenPagoException(TipoErrorEjecucionOrdenPago.Conflicto, "La referencia bancaria ya está registrada para otra orden.");
                }
                catch (DbUpdateConcurrencyException ex)
                {
                    await transaction.RollbackAsync(cancellationToken);

                    _logger.LogWarning(
                        ex,
                        "Conflicto de concurrencia al ejecutar OrdenPago {OrdenPagoId}.",
                        ordenPagoId);

                    throw new EjecucionOrdenPagoException(
                        TipoErrorEjecucionOrdenPago.Conflicto,
                        "La orden de pago fue modificada concurrentemente. " +
                        "Recargue los datos e intente de nuevo.");
                }
                catch (EjecucionOrdenPagoException)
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
        // Helpers privados
        // ---------------------------------------------------------

        private static EjecucionOrdenPagoRespuestaDto MapearDto(
            OrdenPago orden,
            RespuestaBancaria respuesta,
            List<PagoProveedor> pagos,
            string tipoResultado,
            string mensaje)
        {
            return new EjecucionOrdenPagoRespuestaDto(
                OrdenPagoId:       orden.OrdenPagoId,
                CodigoOrden:       orden.CodigoOrden,
                EstadoOrden:       orden.Estado.ToString(),
                FechaEnvio:        orden.FechaEnvio,
                ReferenciaEnvio:   orden.ReferenciaEnvio,
                RespuestaBancaria: new RespuestaBancariaDto(
                    RespuestaBancariaId: respuesta.RespuestaBancariaId,
                    ReferenciaBancaria:  respuesta.ReferenciaBancaria,
                    FechaRespuesta:      respuesta.FechaRespuesta,
                    Resultado:           respuesta.Resultado.ToString(),
                    CodigoRespuesta:     respuesta.CodigoRespuesta,
                    MensajeRespuesta:    respuesta.MensajeRespuesta,
                    ImporteConfirmado:   respuesta.ImporteConfirmado
                ),
                PagosProveedor: pagos.Select(p => new PagoProveedorDto(
                    PagoProveedorId:    p.PagoProveedorId,
                    OrdenPagoId:        p.OrdenPagoId,
                    ProveedorId:        p.ProveedorId,
                    FechaPago:          p.FechaPago,
                    MonedaCodigo:       p.MonedaCodigo,
                    ImporteConfirmado:  p.ImporteConfirmado,
                    ReferenciaBancaria: p.ReferenciaBancaria
                )).ToList(),
                RowVersion:    Convert.ToBase64String(orden.RowVersion),
                TipoResultado: tipoResultado,
                Mensaje:       mensaje
            );
        }
    }
}

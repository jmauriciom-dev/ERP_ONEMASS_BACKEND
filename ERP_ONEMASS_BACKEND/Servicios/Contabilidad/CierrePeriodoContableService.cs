using System.Security.Cryptography;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Enums;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace ERP_ONEMASS_BACKEND.Servicios.Contabilidad;

public sealed class CierrePeriodoContableService
{
    public const string TipoOperacionCierreEjercicio = "CIERRE_EJERCICIO";

    private readonly ApplicationDbContext _context;
    private readonly DAAsientoContable _daAsientoContable;
    private readonly ILogger<CierrePeriodoContableService> _logger;

    public CierrePeriodoContableService(
        ApplicationDbContext context,
        DAAsientoContable daAsientoContable,
        ILogger<CierrePeriodoContableService> logger)
    {
        _context = context;
        _daAsientoContable = daAsientoContable;
        _logger = logger;
    }

    // =========================================================
    // 1. PREVALIDACIÓN DEL CIERRE MENSUAL
    // =========================================================

    public async Task<PrevalidacionCierrePeriodoDto> PrevalidarCierreAsync(
        int periodoContableId,
        CancellationToken cancellationToken = default)
    {
        if (periodoContableId <= 0)
            throw Error(TipoErrorContabilidadMantenimiento.DatosInvalidos, "El identificador de período contable no es válido.");

        var periodo = await _context.PeriodoContable.AsNoTracking()
            .FirstOrDefaultAsync(p => p.PeriodoContableId == periodoContableId, cancellationToken)
            ?? throw Error(TipoErrorContabilidadMantenimiento.NoEncontrado, $"El período contable {periodoContableId} no existe.");

        return await EvaluarPrevalidacionAsync(periodo, cancellationToken);
    }

    // =========================================================
    // 2. CIERRE MENSUAL CONTROLADO E IDEMPOTENTE
    // =========================================================

    public async Task<OperacionPeriodoContableRespuestaDto> CerrarPeriodoAsync(
        int periodoContableId,
        CerrarPeriodoContableDto dto,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (periodoContableId <= 0)
            throw Error(TipoErrorContabilidadMantenimiento.DatosInvalidos, "El identificador de período contable no es válido.");
        if (usuarioId <= 0)
            throw Error(TipoErrorContabilidadMantenimiento.DatosInvalidos, "El usuario autenticado no posee un identificador válido.");

        var rvSolicitado = RowVersionContabilidad.Decodificar(dto.RowVersion);

        var strategy = _context.Database.CreateExecutionStrategy();
        try
        {
            return await strategy.ExecuteAsync(async () =>
            {
                _context.ChangeTracker.Clear();
                await using var tx = await IniciarTransaccionSiRelacionalAsync(cancellationToken);

                var periodo = await _context.PeriodoContable
                    .FirstOrDefaultAsync(p => p.PeriodoContableId == periodoContableId, cancellationToken)
                    ?? throw Error(TipoErrorContabilidadMantenimiento.NoEncontrado, $"El período contable {periodoContableId} no existe.");

                if (!periodo.Habilitado)
                    throw Error(TipoErrorContabilidadMantenimiento.Inactivo, "El período contable está deshabilitado.");

                RowVersionContabilidad.Validar(
                    periodo.RowVersion,
                    rvSolicitado,
                    "El período contable fue modificado concurrentemente. Recargue los datos.");

                if (dto.FechaCierre.HasValue)
                {
                    var inicio = new DateOnly(periodo.Anio, periodo.Mes, 1);
                    var fin = inicio.AddMonths(1).AddDays(-1);
                    if (dto.FechaCierre.Value < inicio || dto.FechaCierre.Value > fin)
                    {
                        throw Error(
                            TipoErrorContabilidadMantenimiento.DatosInvalidos,
                            $"La fecha de cierre ({dto.FechaCierre.Value:yyyy-MM-dd}) no pertenece al período contable {periodo.Anio}-{periodo.Mes:D2}.");
                    }
                }

                // Idempotencia si el período ya está cerrado
                if (periodo.Estado == EstadoPeriodoContable.Cerrado)
                {
                    if (tx is not null) await tx.RollbackAsync(cancellationToken);
                    var ultimoHist = await _context.PeriodoContableHistorial.AsNoTracking()
                        .Where(h => h.PeriodoContableId == periodo.PeriodoContableId)
                        .OrderByDescending(h => h.PeriodoContableHistorialId)
                        .Select(h => new PeriodoContableHistorialDto(
                            h.PeriodoContableHistorialId, h.Accion, h.EstadoAnterior.ToString(), h.EstadoNuevo.ToString(), h.Motivo, h.FechaEvento, h.UsuarioId))
                        .FirstOrDefaultAsync(cancellationToken);

                    return new OperacionPeriodoContableRespuestaDto(
                        TipoResultado: "EXISTENTE",
                        Mensaje: "El período contable ya se encontraba cerrado.",
                        Periodo: MapearPeriodo(periodo),
                        Prevalidacion: null,
                        UltimoEvento: ultimoHist);
                }

                // Re-ejecutar prevalidación dentro de la misma transacción
                var preval = await EvaluarPrevalidacionAsync(periodo, cancellationToken);
                if (!preval.PuedeCerrar)
                {
                    var resumenBloqueos = string.Join(" | ", preval.Bloqueos.Select(b => b.Descripcion));
                    throw Error(
                        TipoErrorContabilidadMantenimiento.Conflicto,
                        $"No es posible cerrar el período {periodo.Anio}-{periodo.Mes:D2}: {resumenBloqueos}");
                }

                var ahora = DateTimeOffset.UtcNow;
                var fechaCierre = dto.FechaCierre.HasValue
                    ? new DateTimeOffset(dto.FechaCierre.Value.ToDateTime(new TimeOnly(23, 59, 59)), TimeSpan.Zero)
                    : ahora;

                var estadoAnterior = periodo.Estado;
                periodo.Estado = EstadoPeriodoContable.Cerrado;
                periodo.FechaCierre = fechaCierre;
                periodo.CerradoPorUsuarioId = usuarioId;
                periodo.FechaModificacion = ahora.UtcDateTime;
                periodo.ModificadoPorUsuarioId = usuarioId;
                AvanzarRowVersionSiEnMemoria(periodo);

                var historial = new PeriodoContableHistorial
                {
                    PeriodoContableId = periodo.PeriodoContableId,
                    EstadoAnterior = estadoAnterior,
                    EstadoNuevo = EstadoPeriodoContable.Cerrado,
                    Accion = "CIERRE",
                    Motivo = null,
                    FechaEvento = ahora,
                    UsuarioId = usuarioId,
                    FechaCreacion = ahora.UtcDateTime,
                    RowVersion = NuevoRowVersionSiEnMemoria()
                };
                _context.PeriodoContableHistorial.Add(historial);

                await _context.SaveChangesAsync(cancellationToken);
                if (tx is not null) await tx.CommitAsync(cancellationToken);

                _logger.LogInformation("PeriodoContable {PeriodoId} ({Anio}-{Mes}) cerrado por Usuario {UsuarioId}.",
                    periodo.PeriodoContableId, periodo.Anio, periodo.Mes, usuarioId);

                return new OperacionPeriodoContableRespuestaDto(
                    TipoResultado: "CERRADO",
                    Mensaje: $"Período contable {periodo.Anio}-{periodo.Mes:D2} cerrado correctamente.",
                    Periodo: MapearPeriodo(periodo),
                    Prevalidacion: preval,
                    UltimoEvento: MapearHistorial(historial));
            });
        }
        catch (DbUpdateConcurrencyException)
        {
            throw Error(TipoErrorContabilidadMantenimiento.Conflicto, "El período contable cambió concurrentemente. Recargue los datos.");
        }
    }

    // =========================================================
    // 3. REAPERTURA CONTROLADA CON AUDITORÍA PERSISTENTE
    // =========================================================

    public async Task<OperacionPeriodoContableRespuestaDto> ReabrirPeriodoAsync(
        int periodoContableId,
        ReabrirPeriodoContableDto dto,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (periodoContableId <= 0)
            throw Error(TipoErrorContabilidadMantenimiento.DatosInvalidos, "El identificador de período contable no es válido.");
        if (usuarioId <= 0)
            throw Error(TipoErrorContabilidadMantenimiento.DatosInvalidos, "El usuario autenticado no posee un identificador válido.");

        var motivoLimpio = string.Join(" ", (dto.Motivo ?? string.Empty).Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (motivoLimpio.Length < 10)
            throw Error(TipoErrorContabilidadMantenimiento.DatosInvalidos, "El motivo de reapertura es obligatorio y debe tener al menos 10 caracteres.");
        if (motivoLimpio.Length > 500)
            throw Error(TipoErrorContabilidadMantenimiento.DatosInvalidos, "El motivo de reapertura no puede exceder los 500 caracteres.");

        var rvSolicitado = RowVersionContabilidad.Decodificar(dto.RowVersion);

        var strategy = _context.Database.CreateExecutionStrategy();
        try
        {
            return await strategy.ExecuteAsync(async () =>
            {
                _context.ChangeTracker.Clear();
                await using var tx = await IniciarTransaccionSiRelacionalAsync(cancellationToken);

                var periodo = await _context.PeriodoContable
                    .FirstOrDefaultAsync(p => p.PeriodoContableId == periodoContableId, cancellationToken)
                    ?? throw Error(TipoErrorContabilidadMantenimiento.NoEncontrado, $"El período contable {periodoContableId} no existe.");

                if (!periodo.Habilitado)
                    throw Error(TipoErrorContabilidadMantenimiento.Inactivo, "El período contable está deshabilitado.");

                RowVersionContabilidad.Validar(
                    periodo.RowVersion,
                    rvSolicitado,
                    "El período contable fue modificado concurrentemente. Recargue los datos.");

                if (periodo.Estado != EstadoPeriodoContable.Cerrado)
                    throw Error(TipoErrorContabilidadMantenimiento.Conflicto, "Solo se puede reabrir un período contable en estado Cerrado.");

                var ahora = DateTimeOffset.UtcNow;
                periodo.Estado = EstadoPeriodoContable.Abierto;
                periodo.FechaReapertura = ahora;
                periodo.ReabiertoPorUsuarioId = usuarioId;
                periodo.FechaModificacion = ahora.UtcDateTime;
                periodo.ModificadoPorUsuarioId = usuarioId;
                AvanzarRowVersionSiEnMemoria(periodo);

                var historial = new PeriodoContableHistorial
                {
                    PeriodoContableId = periodo.PeriodoContableId,
                    EstadoAnterior = EstadoPeriodoContable.Cerrado,
                    EstadoNuevo = EstadoPeriodoContable.Abierto,
                    Accion = "REAPERTURA",
                    Motivo = motivoLimpio,
                    FechaEvento = ahora,
                    UsuarioId = usuarioId,
                    FechaCreacion = ahora.UtcDateTime,
                    RowVersion = NuevoRowVersionSiEnMemoria()
                };
                _context.PeriodoContableHistorial.Add(historial);

                await _context.SaveChangesAsync(cancellationToken);
                if (tx is not null) await tx.CommitAsync(cancellationToken);

                _logger.LogInformation("PeriodoContable {PeriodoId} ({Anio}-{Mes}) reabierto por Usuario {UsuarioId}. Motivo: {Motivo}",
                    periodo.PeriodoContableId, periodo.Anio, periodo.Mes, usuarioId, motivoLimpio);

                return new OperacionPeriodoContableRespuestaDto(
                    TipoResultado: "REABIERTO",
                    Mensaje: $"Período contable {periodo.Anio}-{periodo.Mes:D2} reabierto correctamente.",
                    Periodo: MapearPeriodo(periodo),
                    Prevalidacion: null,
                    UltimoEvento: MapearHistorial(historial));
            });
        }
        catch (DbUpdateConcurrencyException)
        {
            throw Error(TipoErrorContabilidadMantenimiento.Conflicto, "El período contable cambió concurrentemente. Recargue los datos.");
        }
    }

    // =========================================================
    // 4. ASIENTO DE CIERRE DEL EJERCICIO ANUAL (CLASES 6 y 7 -> 891 -> 591)
    // =========================================================

    public async Task<AsientoCierreEjercicioRespuestaDto> GenerarAsientoCierreEjercicioAsync(
        int anio,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (anio < 2000 || anio > 2100)
            throw Error(TipoErrorContabilidadMantenimiento.DatosInvalidos, "El ejercicio debe estar comprendido entre 2000 y 2100.");
        if (usuarioId <= 0)
            throw Error(TipoErrorContabilidadMantenimiento.DatosInvalidos, "El usuario autenticado no posee un identificador válido.");

        var strategy = _context.Database.CreateExecutionStrategy();
        try
        {
            var resultado = await strategy.ExecuteAsync(async () =>
            {
                _context.ChangeTracker.Clear();
                await using var tx = await IniciarTransaccionSiRelacionalAsync(cancellationToken);

                // Idempotencia: evitar duplicado de cierre para el mismo ejercicio
                var existente = await _context.AsientoContable.AsNoTracking()
                    .Include(a => a.Detalles)
                        .ThenInclude(d => d.CuentaContable)
                    .FirstOrDefaultAsync(a => a.Habilitado
                        && a.TipoOperacionCodigo == TipoOperacionCierreEjercicio
                        && a.TipoDocumentoOrigen == TipoOperacionCierreEjercicio
                        && a.DocumentoOrigenId == anio, cancellationToken);

                if (existente is not null)
                {
                    if (tx is not null) await tx.RollbackAsync(cancellationToken);
                    return (
                        EsExistente: true,
                        AsientoId: existente.AsientoContableId,
                        TotalIngresos: 0m,
                        TotalGastos: 0m,
                        Resultado: 0m,
                        CtaResCodigo: "891",
                        CtaAcumCodigo: "591"
                    );
                }

                // 1. Validar que existan períodos del ejercicio y ninguno esté abierto
                var periodosEjercicio = await _context.PeriodoContable.AsNoTracking()
                    .Where(p => p.Habilitado && p.Anio == anio)
                    .OrderBy(p => p.Mes)
                    .ToListAsync(cancellationToken);

                if (periodosEjercicio.Count == 0)
                {
                    throw Error(TipoErrorContabilidadMantenimiento.Incompatible,
                        $"No existen períodos contables registrados para el ejercicio {anio}.");
                }

                var periodosAbiertos = periodosEjercicio
                    .Where(p => p.Estado == EstadoPeriodoContable.Abierto)
                    .Select(p => $"{p.Anio}-{p.Mes:D2}")
                    .ToList();

                if (periodosAbiertos.Count > 0)
                {
                    throw Error(TipoErrorContabilidadMantenimiento.Conflicto,
                        $"No se puede generar el asiento de cierre del ejercicio {anio} porque existen períodos mensuales abiertos: {string.Join(", ", periodosAbiertos)}.");
                }

                // 2. Validar que no existan asientos Propuesto pendientes en el ejercicio
                var iniEj = new DateOnly(anio, 1, 1);
                var finEj = new DateOnly(anio, 12, 31);
                var asientosPendientes = await _context.AsientoContable.AsNoTracking()
                    .Where(a => a.Habilitado && a.FechaContable >= iniEj && a.FechaContable <= finEj && a.Estado == EstadoAsientoContable.Propuesto)
                    .Select(a => a.NumeroAsiento)
                    .ToListAsync(cancellationToken);

                if (asientosPendientes.Count > 0)
                {
                    throw Error(TipoErrorContabilidadMantenimiento.Conflicto,
                        $"No se puede generar el asiento de cierre del ejercicio {anio} porque existen {asientosPendientes.Count} asientos en estado Propuesto ({string.Join(", ", asientosPendientes.Take(5))}).");
                }

                // 3. Resolver cuentas configuradas de resultado (891) y resultados acumulados (591)
                var (ctaResultado, ctaAcumulada) = await ResolverCuentasCierreAsync(cancellationToken);

                // 4. Obtener saldos contabilizados de clases 6 y 7 en el ejercicio
                var movimientosResultados = await _context.AsientoContableDetalle.AsNoTracking()
                    .Where(d => d.AsientoContable.Habilitado
                        && d.AsientoContable.Estado == EstadoAsientoContable.Contabilizado
                        && d.AsientoContable.FechaContable >= iniEj
                        && d.AsientoContable.FechaContable <= finEj
                        && d.AsientoContable.TipoOperacionCodigo != TipoOperacionCierreEjercicio
                        && (d.CuentaContable.Codigo.StartsWith("6") || d.CuentaContable.Codigo.StartsWith("7")))
                    .GroupBy(d => new
                    {
                        d.CuentaContableId,
                        d.CuentaContable.Codigo,
                        d.CuentaContable.Nombre,
                        d.CuentaContable.Habilitado,
                        d.CuentaContable.Estado,
                        d.CuentaContable.PermiteMovimiento,
                        d.CuentaContable.RequiereCentroCosto,
                        CentroCostoId = d.CuentaContable.RequiereCentroCosto ? d.CentroCostoId : null
                    })
                    .Select(g => new
                    {
                        g.Key.CuentaContableId,
                        g.Key.Codigo,
                        g.Key.Habilitado,
                        g.Key.Estado,
                        g.Key.PermiteMovimiento,
                        g.Key.CentroCostoId,
                        Debe = g.Sum(x => x.Debe),
                        Haber = g.Sum(x => x.Haber)
                    })
                    .OrderBy(g => g.Codigo)
                    .ToListAsync(cancellationToken);

                var saldosACerrar = movimientosResultados
                    .Select(m => new
                    {
                        m.CuentaContableId,
                        m.Codigo,
                        m.Habilitado,
                        m.Estado,
                        m.PermiteMovimiento,
                        m.CentroCostoId,
                        SaldoNeto = decimal.Round(m.Debe - m.Haber, 2)
                    })
                    .Where(m => m.SaldoNeto != 0m)
                    .ToList();

                if (saldosACerrar.Count == 0)
                {
                    throw Error(TipoErrorContabilidadMantenimiento.Incompatible,
                        $"No existen saldos contabilizados en cuentas de clases 6 o 7 para cerrar en el ejercicio {anio}.");
                }

                var detalleLineas = new List<AsientoContableDetalle>();
                decimal totalIngresos = 0m;
                decimal totalGastos = 0m;

                foreach (var s in saldosACerrar)
                {
                    if (!s.Habilitado || !string.Equals(s.Estado, "ACTIVA", StringComparison.OrdinalIgnoreCase) || !s.PermiteMovimiento)
                    {
                        throw Error(TipoErrorContabilidadMantenimiento.Incompatible,
                            $"La cuenta de resultado '{s.Codigo}' no está habilitada o no permite movimiento para registrar el asiento de cierre.");
                    }

                    if (s.SaldoNeto > 0m)
                    {
                        // Saldo deudor -> se acredita (Haber)
                        totalGastos += s.SaldoNeto;
                        detalleLineas.Add(new AsientoContableDetalle
                        {
                            CuentaContableId = s.CuentaContableId,
                            CentroCostoId = s.CentroCostoId,
                            Debe = 0m,
                            Haber = s.SaldoNeto,
                            Referencia = $"CIERRE-{anio}-{s.Codigo}"
                        });
                    }
                    else
                    {
                        // Saldo acreedor -> se debita (Debe)
                        var abs = Math.Abs(s.SaldoNeto);
                        totalIngresos += abs;
                        detalleLineas.Add(new AsientoContableDetalle
                        {
                            CuentaContableId = s.CuentaContableId,
                            CentroCostoId = s.CentroCostoId,
                            Debe = abs,
                            Haber = 0m,
                            Referencia = $"CIERRE-{anio}-{s.Codigo}"
                        });
                    }
                }

                // Resultado neto del ejercicio = Ingresos - Gastos
                var resultadoEjercicio = decimal.Round(totalIngresos - totalGastos, 2);

                if (resultadoEjercicio > 0m)
                {
                    // Utilidad: 891 al Haber cierra clases 6 y 7; luego 891 Debe -> 591 Haber traslada utilidad
                    detalleLineas.Add(new AsientoContableDetalle
                    {
                        CuentaContableId = ctaResultado.CuentaContableId,
                        Debe = 0m,
                        Haber = resultadoEjercicio,
                        Referencia = $"RESULTADO-{anio}"
                    });
                    detalleLineas.Add(new AsientoContableDetalle
                    {
                        CuentaContableId = ctaResultado.CuentaContableId,
                        Debe = resultadoEjercicio,
                        Haber = 0m,
                        Referencia = $"TRASLADO-{anio}"
                    });
                    detalleLineas.Add(new AsientoContableDetalle
                    {
                        CuentaContableId = ctaAcumulada.CuentaContableId,
                        Debe = 0m,
                        Haber = resultadoEjercicio,
                        Referencia = $"UTILIDAD-{anio}"
                    });
                }
                else if (resultadoEjercicio < 0m)
                {
                    // Pérdida: 891 al Debe cierra clases 6 y 7; luego 591 Debe -> 891 Haber traslada pérdida
                    var perdida = Math.Abs(resultadoEjercicio);
                    detalleLineas.Add(new AsientoContableDetalle
                    {
                        CuentaContableId = ctaResultado.CuentaContableId,
                        Debe = perdida,
                        Haber = 0m,
                        Referencia = $"RESULTADO-{anio}"
                    });
                    detalleLineas.Add(new AsientoContableDetalle
                    {
                        CuentaContableId = ctaResultado.CuentaContableId,
                        Debe = 0m,
                        Haber = perdida,
                        Referencia = $"TRASLADO-{anio}"
                    });
                    detalleLineas.Add(new AsientoContableDetalle
                    {
                        CuentaContableId = ctaAcumulada.CuentaContableId,
                        Debe = perdida,
                        Haber = 0m,
                        Referencia = $"PERDIDA-{anio}"
                    });
                }

                var totalDebe = decimal.Round(detalleLineas.Sum(d => d.Debe), 2);
                var totalHaber = decimal.Round(detalleLineas.Sum(d => d.Haber), 2);
                if (totalDebe <= 0m || totalDebe != totalHaber)
                    throw Error(TipoErrorContabilidadMantenimiento.Conflicto, "El asiento de cierre generado no cumple partida doble exacta.");

                var periodoDiciembreId = periodosEjercicio
                    .OrderByDescending(p => p.Mes)
                    .Select(p => (int?)p.PeriodoContableId)
                    .FirstOrDefault();

                var ahora = DateTime.UtcNow;
                var asientoCierre = new AsientoContable
                {
                    NumeroAsiento = $"TMP-{Guid.NewGuid():N}"[..24],
                    FechaContable = finEj,
                    TipoOperacionCodigo = TipoOperacionCierreEjercicio,
                    MonedaCodigo = "PEN",
                    TipoCambio = 1m,
                    PeriodoContableId = periodoDiciembreId,
                    TipoDocumentoOrigen = TipoOperacionCierreEjercicio,
                    DocumentoOrigenId = anio,
                    Glosa = $"Asiento de cierre del ejercicio {anio} (clases 6 y 7 hacia {ctaResultado.Codigo} / {ctaAcumulada.Codigo})",
                    TotalDebe = totalDebe,
                    TotalHaber = totalHaber,
                    Estado = EstadoAsientoContable.Propuesto,
                    FechaCreacion = ahora,
                    CreadoPorUsuarioId = usuarioId,
                    Habilitado = true,
                    RowVersion = NuevoRowVersionSiEnMemoria()
                };

                _context.AsientoContable.Add(asientoCierre);
                await _context.SaveChangesAsync(cancellationToken);

                asientoCierre.NumeroAsiento = $"CIE-{anio}-{asientoCierre.AsientoContableId:D8}";
                foreach (var l in detalleLineas)
                {
                    l.AsientoContableId = asientoCierre.AsientoContableId;
                    _context.AsientoContableDetalle.Add(l);
                }

                await _context.SaveChangesAsync(cancellationToken);
                if (tx is not null) await tx.CommitAsync(cancellationToken);

                return (
                    EsExistente: false,
                    AsientoId: asientoCierre.AsientoContableId,
                    TotalIngresos: decimal.Round(totalIngresos, 2),
                    TotalGastos: decimal.Round(totalGastos, 2),
                    Resultado: resultadoEjercicio,
                    CtaResCodigo: ctaResultado.Codigo,
                    CtaAcumCodigo: ctaAcumulada.Codigo
                );
            });

            var asientoDto = (await _daAsientoContable.ObtenerPorIdAsync(resultado.AsientoId, cancellationToken))!;
            if (resultado.EsExistente)
            {
                var resumen = CalcularResumenDesdeAsientoCierre(asientoDto, anio);
                return new AsientoCierreEjercicioRespuestaDto(
                    TipoResultado: "EXISTENTE",
                    Mensaje: $"Ya existe un asiento de cierre registrado para el ejercicio {anio}.",
                    Anio: anio,
                    TotalIngresos: resumen.TotalIngresos,
                    TotalGastos: resumen.TotalGastos,
                    ResultadoEjercicio: resumen.ResultadoEjercicio,
                    CuentaResultadoCodigo: resumen.CuentaResultadoCodigo,
                    CuentaAcumuladaCodigo: resumen.CuentaAcumuladaCodigo,
                    Asiento: asientoDto);
            }

            _logger.LogInformation("Asiento de cierre anual {AsientoId} ({Numero}) del ejercicio {Anio} generado en estado Propuesto por Usuario {UsuarioId}.",
                asientoDto.AsientoContableId, asientoDto.NumeroAsiento, anio, usuarioId);

            return new AsientoCierreEjercicioRespuestaDto(
                TipoResultado: "CREADO",
                Mensaje: $"Asiento de cierre del ejercicio {anio} generado en estado Propuesto.",
                Anio: anio,
                TotalIngresos: resultado.TotalIngresos,
                TotalGastos: resultado.TotalGastos,
                ResultadoEjercicio: resultado.Resultado,
                CuentaResultadoCodigo: resultado.CtaResCodigo,
                CuentaAcumuladaCodigo: resultado.CtaAcumCodigo,
                Asiento: asientoDto);
        }
        catch (DbUpdateException ex) when (EsErrorDuplicadoUnico(ex))
        {
            var existente = await _context.AsientoContable.AsNoTracking()
                .FirstOrDefaultAsync(a => a.Habilitado
                    && a.TipoOperacionCodigo == TipoOperacionCierreEjercicio
                    && a.TipoDocumentoOrigen == TipoOperacionCierreEjercicio
                    && a.DocumentoOrigenId == anio, cancellationToken);

            if (existente is not null)
            {
                var asientoDto = (await _daAsientoContable.ObtenerPorIdAsync(existente.AsientoContableId, cancellationToken))!;
                var resumen = CalcularResumenDesdeAsientoCierre(asientoDto, anio);
                return new AsientoCierreEjercicioRespuestaDto(
                    "EXISTENTE",
                    $"Ya existe un asiento de cierre registrado para el ejercicio {anio}.",
                    anio,
                    resumen.TotalIngresos,
                    resumen.TotalGastos,
                    resumen.ResultadoEjercicio,
                    resumen.CuentaResultadoCodigo,
                    resumen.CuentaAcumuladaCodigo,
                    asientoDto);
            }
            throw;
        }
    }

    // =========================================================
    // HELPERS INTERNOS
    // =========================================================

    private async Task<PrevalidacionCierrePeriodoDto> EvaluarPrevalidacionAsync(
        PeriodoContable periodo,
        CancellationToken cancellationToken)
    {
        var inicioMes = new DateOnly(periodo.Anio, periodo.Mes, 1);
        var finMes = inicioMes.AddMonths(1).AddDays(-1);
        var iniDateTime = inicioMes.ToDateTime(TimeOnly.MinValue);
        var finExclusivoDateTime = inicioMes.AddMonths(1).ToDateTime(TimeOnly.MinValue);

        var bloqueos = new List<PrevalidacionCierreItemDto>();
        var advertencias = new List<string>();

        if (!periodo.Habilitado)
        {
            bloqueos.Add(new PrevalidacionCierreItemDto("PERIODO_INACTIVO", "El período contable se encuentra deshabilitado.", 1, [$"{periodo.Anio}-{periodo.Mes:D2}"]));
        }

        if (periodo.Estado != EstadoPeriodoContable.Abierto)
        {
            bloqueos.Add(new PrevalidacionCierreItemDto("PERIODO_NO_ABIERTO", $"El período ya se encuentra en estado {periodo.Estado}.", 1, [$"{periodo.Anio}-{periodo.Mes:D2}"]));
        }

        // 1. Asientos Propuesto pendientes en el período
        var asientosPropuestos = await _context.AsientoContable.AsNoTracking()
            .Where(a => a.Habilitado
                && a.FechaContable >= inicioMes
                && a.FechaContable <= finMes
                && a.Estado == EstadoAsientoContable.Propuesto)
            .OrderBy(a => a.AsientoContableId)
            .Select(a => a.NumeroAsiento)
            .ToListAsync(cancellationToken);

        if (asientosPropuestos.Count > 0)
        {
            bloqueos.Add(new PrevalidacionCierreItemDto(
                "ASIENTOS_PROPUESTOS_PENDIENTES",
                $"Existen {asientosPropuestos.Count} asiento(s) en estado Propuesto dentro del período.",
                asientosPropuestos.Count,
                asientosPropuestos.Take(20).ToList()));
        }

        // 2. Sesiones de caja no cerradas del período
        var sesionesAbiertas = await _context.CajaSesion.AsNoTracking()
            .Where(s => s.Habilitado
                && s.Estado != EstadoCajaSesion.Cerrada
                && s.FechaHoraApertura >= iniDateTime
                && s.FechaHoraApertura < finExclusivoDateTime)
            .Select(s => new { s.CajaSesionId, s.CajaId, s.Estado })
            .ToListAsync(cancellationToken);

        if (sesionesAbiertas.Count > 0)
        {
            bloqueos.Add(new PrevalidacionCierreItemDto(
                "SESIONES_CAJA_ABIERTAS",
                $"Existen {sesionesAbiertas.Count} sesión(es) de caja sin cerrar correspondientes al período.",
                sesionesAbiertas.Count,
                sesionesAbiertas.Select(s => $"SesionId={s.CajaSesionId} (CajaId={s.CajaId}, Estado={s.Estado})").Take(20).ToList()));
        }

        // 3. Conciliaciones bancarias del período no cerradas
        var conciliacionesPendientes = await _context.ConciliacionBancaria.AsNoTracking()
            .Where(c => c.Habilitado
                && c.Anio == periodo.Anio
                && c.Mes == periodo.Mes
                && c.Estado != EstadoConciliacionBancaria.Cerrada)
            .Select(c => new { c.Codigo, c.Estado })
            .ToListAsync(cancellationToken);

        if (conciliacionesPendientes.Count > 0)
        {
            bloqueos.Add(new PrevalidacionCierreItemDto(
                "CONCILIACIONES_BANCARIAS_PENDIENTES",
                $"Existen {conciliacionesPendientes.Count} conciliación(es) bancaria(s) del período sin cerrar.",
                conciliacionesPendientes.Count,
                conciliacionesPendientes.Select(c => $"{c.Codigo} ({c.Estado})").Take(20).ToList()));
        }

        // 4. Balance de comprobación del período (movimientos y saldos finales)
        var balance = await CalcularBalanceResumenAsync(inicioMes, finMes, cancellationToken);
        if (!balance.CuadraMovimientos || !balance.CuadraSaldos)
        {
            var desc = $"El Balance de Comprobación no cuadra (MovDebe={balance.TotalMovimientoDebe:F2}, MovHaber={balance.TotalMovimientoHaber:F2}, SaldoDebe={balance.TotalSaldoFinalDebe:F2}, SaldoHaber={balance.TotalSaldoFinalHaber:F2}).";
            bloqueos.Add(new PrevalidacionCierreItemDto("BALANCE_DESCUADRADO", desc, 1, [desc]));
        }

        // Advertencias no bloqueantes
        var bancosConMovimientos = await _context.MovimientoBancario.AsNoTracking()
            .Where(m => m.Habilitado
                && m.Estado != EstadoMovimientoBancario.Anulado
                && m.FechaOperacion >= inicioMes
                && m.FechaOperacion <= finMes)
            .Select(m => m.CuentaBancariaId)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (bancosConMovimientos.Count > 0)
        {
            var bancosConciliados = (await _context.ConciliacionBancaria.AsNoTracking()
                .Where(c => c.Habilitado && c.Anio == periodo.Anio && c.Mes == periodo.Mes)
                .Select(c => c.CuentaBancariaId)
                .ToListAsync(cancellationToken))
                .ToHashSet();

            var sinConciliacion = bancosConMovimientos.Where(id => !bancosConciliados.Contains(id)).ToList();
            if (sinConciliacion.Count > 0)
            {
                advertencias.Add($"Hay {sinConciliacion.Count} cuenta(s) bancaria(s) con movimientos en el período que aún no registran conciliación bancaria mensual.");
            }
        }

        var tieneContabilizadosEnPeriodo = await _context.AsientoContable.AsNoTracking()
            .AnyAsync(a => a.Habilitado
                && a.Estado == EstadoAsientoContable.Contabilizado
                && a.FechaContable >= inicioMes
                && a.FechaContable <= finMes, cancellationToken);
        if (!tieneContabilizadosEnPeriodo)
        {
            advertencias.Add($"El período {periodo.Anio}-{periodo.Mes:D2} no registra asientos contabilizados.");
        }

        return new PrevalidacionCierrePeriodoDto(
            PeriodoContableId: periodo.PeriodoContableId,
            Anio: periodo.Anio,
            Mes: periodo.Mes,
            EstadoActual: periodo.Estado.ToString(),
            AsientosPropuestosPendientes: asientosPropuestos.Count,
            SesionesCajaAbiertas: sesionesAbiertas.Count,
            ConciliacionesBancariasNoCerradas: conciliacionesPendientes.Count,
            BalanceComprobacion: balance,
            CuadraMovimientos: balance.CuadraMovimientos,
            CuadraSaldos: balance.CuadraSaldos,
            Bloqueos: bloqueos,
            Advertencias: advertencias,
            PuedeCerrar: bloqueos.Count == 0);
    }

    private async Task<BalanceResumenPrevalidacionDto> CalcularBalanceResumenAsync(
        DateOnly inicioMes,
        DateOnly finMes,
        CancellationToken cancellationToken)
    {
        var lineasPeriodo = await _context.AsientoContableDetalle.AsNoTracking()
            .Where(d => d.AsientoContable.Habilitado
                && d.AsientoContable.Estado == EstadoAsientoContable.Contabilizado
                && d.AsientoContable.FechaContable >= inicioMes
                && d.AsientoContable.FechaContable <= finMes)
            .Select(d => new { d.CuentaContableId, d.Debe, d.Haber })
            .ToListAsync(cancellationToken);

        var lineasIniciales = await _context.AsientoContableDetalle.AsNoTracking()
            .Where(d => d.AsientoContable.Habilitado
                && d.AsientoContable.Estado == EstadoAsientoContable.Contabilizado
                && d.AsientoContable.FechaContable < inicioMes)
            .Select(d => new { d.CuentaContableId, d.Debe, d.Haber })
            .ToListAsync(cancellationToken);

        var movPorCuenta = lineasPeriodo
            .GroupBy(x => x.CuentaContableId)
            .ToDictionary(g => g.Key, g => (Debe: g.Sum(x => x.Debe), Haber: g.Sum(x => x.Haber)));

        var iniPorCuenta = lineasIniciales
            .GroupBy(x => x.CuentaContableId)
            .ToDictionary(g => g.Key, g => (Debe: g.Sum(x => x.Debe), Haber: g.Sum(x => x.Haber)));

        var todasCuentas = movPorCuenta.Keys.Union(iniPorCuenta.Keys).Distinct();
        decimal totalMovDebe = 0m;
        decimal totalMovHaber = 0m;
        decimal totalFinDebe = 0m;
        decimal totalFinHaber = 0m;

        foreach (var cid in todasCuentas)
        {
            iniPorCuenta.TryGetValue(cid, out var ini);
            movPorCuenta.TryGetValue(cid, out var mov);
            totalMovDebe += mov.Debe;
            totalMovHaber += mov.Haber;

            var saldoFinal = (ini.Debe + mov.Debe) - (ini.Haber + mov.Haber);
            if (saldoFinal > 0m) totalFinDebe += saldoFinal;
            else if (saldoFinal < 0m) totalFinHaber += Math.Abs(saldoFinal);
        }

        totalMovDebe = decimal.Round(totalMovDebe, 2);
        totalMovHaber = decimal.Round(totalMovHaber, 2);
        totalFinDebe = decimal.Round(totalFinDebe, 2);
        totalFinHaber = decimal.Round(totalFinHaber, 2);

        return new BalanceResumenPrevalidacionDto(
            TotalMovimientoDebe: totalMovDebe,
            TotalMovimientoHaber: totalMovHaber,
            TotalSaldoFinalDebe: totalFinDebe,
            TotalSaldoFinalHaber: totalFinHaber,
            CuadraMovimientos: totalMovDebe == totalMovHaber,
            CuadraSaldos: totalFinDebe == totalFinHaber);
    }

    private async Task<(CuentaContable CuentaResultado, CuentaContable CuentaAcumulada)> ResolverCuentasCierreAsync(
        CancellationToken cancellationToken)
    {
        var param = await _context.ParametrizacionContable.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Habilitado && p.TipoOperacionCodigo == TipoOperacionCierreEjercicio, cancellationToken);

        CuentaContable? ctaResultado = null;
        CuentaContable? ctaAcumulada = null;

        if (param is not null)
        {
            ctaResultado = await _context.CuentaContable.AsNoTracking()
                .FirstOrDefaultAsync(c => c.CuentaContableId == param.CuentaDebeId, cancellationToken);
            ctaAcumulada = await _context.CuentaContable.AsNoTracking()
                .FirstOrDefaultAsync(c => c.CuentaContableId == param.CuentaHaberId, cancellationToken);
        }
        else
        {
            ctaResultado = await _context.CuentaContable.AsNoTracking()
                .FirstOrDefaultAsync(c => c.Codigo == "891", cancellationToken);
            ctaAcumulada = await _context.CuentaContable.AsNoTracking()
                .FirstOrDefaultAsync(c => c.Codigo == "591", cancellationToken);
        }

        ValidarCuentaCierre(ctaResultado, param is not null ? $"Id={param.CuentaDebeId}" : "891");
        ValidarCuentaCierre(ctaAcumulada, param is not null ? $"Id={param.CuentaHaberId}" : "591");

        return (ctaResultado!, ctaAcumulada!);
    }

    private static void ValidarCuentaCierre(CuentaContable? cuenta, string identificador)
    {
        if (cuenta is null)
            throw Error(TipoErrorContabilidadMantenimiento.Incompatible, $"La cuenta contable '{identificador}' requerida para el cierre del ejercicio no existe.");
        if (!cuenta.Habilitado || !string.Equals(cuenta.Estado, "ACTIVA", StringComparison.OrdinalIgnoreCase))
            throw Error(TipoErrorContabilidadMantenimiento.Incompatible, $"La cuenta contable '{cuenta.Codigo}' requerida para el cierre del ejercicio no está habilitada.");
        if (!cuenta.PermiteMovimiento)
            throw Error(TipoErrorContabilidadMantenimiento.Incompatible, $"La cuenta contable '{cuenta.Codigo}' requerida para el cierre del ejercicio no permite movimientos.");
    }

    private async Task<IDbContextTransaction?> IniciarTransaccionSiRelacionalAsync(CancellationToken cancellationToken)
    {
        if (!_context.Database.IsRelational()) return null;
        return await _context.Database.BeginTransactionAsync(cancellationToken);
    }

    private byte[] NuevoRowVersionSiEnMemoria() =>
        _context.Database.IsRelational() ? [] : [1, 0, 0, 0, 0, 0, 0, 1];

    private void AvanzarRowVersionSiEnMemoria(PeriodoContable periodo)
    {
        if (_context.Database.IsRelational()) return;
        var copia = periodo.RowVersion is { Length: > 0 } ? periodo.RowVersion.ToArray() : new byte[] { 1, 0, 0, 0, 0, 0, 0, 1 };
        unchecked { copia[^1]++; }
        periodo.RowVersion = copia;
    }

    private static (decimal TotalIngresos, decimal TotalGastos, decimal ResultadoEjercicio, string CuentaResultadoCodigo, string CuentaAcumuladaCodigo) CalcularResumenDesdeAsientoCierre(
        AsientoContableConsultaDto asientoDto,
        int anio)
    {
        var totalIngresos = decimal.Round(
            asientoDto.Detalles
                .Where(d => d.CodigoCuenta.StartsWith("6", StringComparison.Ordinal) || d.CodigoCuenta.StartsWith("7", StringComparison.Ordinal))
                .Sum(d => d.Debe),
            2);
        var totalGastos = decimal.Round(
            asientoDto.Detalles
                .Where(d => d.CodigoCuenta.StartsWith("6", StringComparison.Ordinal) || d.CodigoCuenta.StartsWith("7", StringComparison.Ordinal))
                .Sum(d => d.Haber),
            2);
        var resultado = decimal.Round(totalIngresos - totalGastos, 2);
        var ctaRes = asientoDto.Detalles
            .FirstOrDefault(d => string.Equals(d.Referencia, $"RESULTADO-{anio}", StringComparison.Ordinal))?.CodigoCuenta
            ?? "891";
        var ctaAcum = asientoDto.Detalles
            .FirstOrDefault(d => string.Equals(d.Referencia, $"UTILIDAD-{anio}", StringComparison.Ordinal)
                || string.Equals(d.Referencia, $"PERDIDA-{anio}", StringComparison.Ordinal))?.CodigoCuenta
            ?? "591";
        return (totalIngresos, totalGastos, resultado, ctaRes, ctaAcum);
    }

    private static PeriodoContableDto MapearPeriodo(PeriodoContable x) => new(
        x.PeriodoContableId, x.Anio, x.Mes, x.Estado.ToString(), x.FechaCierre,
        x.FechaReapertura, x.Habilitado, Convert.ToBase64String(x.RowVersion));

    private static PeriodoContableHistorialDto MapearHistorial(PeriodoContableHistorial h) => new(
        h.PeriodoContableHistorialId, h.Accion, h.EstadoAnterior.ToString(), h.EstadoNuevo.ToString(), h.Motivo, h.FechaEvento, h.UsuarioId);

    private static bool EsErrorDuplicadoUnico(DbUpdateException ex)
    {
        if (ex.GetBaseException() is SqlException { Number: 2601 or 2627 })
            return true;
        var msg = ex.InnerException?.Message ?? ex.Message;
        return msg.Contains("UNIQUE constraint failed", StringComparison.OrdinalIgnoreCase);
    }

    private static ContabilidadMantenimientoException Error(TipoErrorContabilidadMantenimiento tipo, string mensaje) => new(tipo, mensaje);
}

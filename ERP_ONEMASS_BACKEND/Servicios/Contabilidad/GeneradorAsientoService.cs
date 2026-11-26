using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Servicios.Contabilidad;

/// <summary>
/// Resuelve parametrizaciones contables (multilínea o bicomponente), valida las reglas
/// contables del motor y construye la cabecera y detalles balanceados del AsientoContable.
/// </summary>
public sealed class GeneradorAsientoService
{
    private readonly ApplicationDbContext _context;

    public GeneradorAsientoService(ApplicationDbContext context)
    {
        _context = context;
    }

    public sealed record AsientoGeneradoPreparado(
        AsientoContable Asiento,
        List<(AsientoContableDetalle Detalle, CuentaContable Cuenta)> Lineas);

    public async Task<AsientoGeneradoPreparado> ConstruirAsync(
        ComandoContabilizacion comando,
        CancellationToken cancellationToken = default)
    {
        ValidarComandoBasico(comando);

        var tipoOperacion = comando.TipoOperacionCodigo.Trim().ToUpperInvariant();
        var tipoMovimiento = string.IsNullOrWhiteSpace(comando.TipoMovimientoCodigo) ? null : comando.TipoMovimientoCodigo.Trim().ToUpperInvariant();
        var tipoDocumento = string.IsNullOrWhiteSpace(comando.TipoDocumento) ? null : comando.TipoDocumento.Trim().ToUpperInvariant();
        var monedaCodigo = comando.MonedaCodigo.Trim().ToUpperInvariant();
        var docTipo = comando.DocumentoTipo.Trim().ToUpperInvariant();
        var terceroTipo = string.IsNullOrWhiteSpace(comando.TerceroTipo) ? null : comando.TerceroTipo.Trim().ToUpperInvariant();

        // Regla 5 y 6: Periodo abierto y fecha dentro del periodo
        var periodo = await _context.PeriodoContable
            .AsNoTracking()
            .FirstOrDefaultAsync(p =>
                p.Habilitado &&
                p.Anio == comando.FechaContable.Year &&
                p.Mes == comando.FechaContable.Month,
                cancellationToken);

        if (periodo is null || periodo.Estado != EstadoPeriodoContable.Abierto)
        {
            throw new AsientoContableException(
                TipoErrorAsientoContable.NoProcesable,
                $"No existe un periodo contable abierto para {comando.FechaContable:yyyy-MM}.");
        }

        // Regla 7 y 8: Moneda válida y tipo de cambio obligatorio
        var moneda = await _context.Moneda
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.MonedaCodigo == monedaCodigo && m.Habilitada, cancellationToken);

        if (moneda is null)
        {
            throw new AsientoContableException(
                TipoErrorAsientoContable.NoProcesable,
                $"La moneda '{monedaCodigo}' no existe o está deshabilitada.");
        }

        if (comando.TipoCambio <= 0m)
        {
            throw new AsientoContableException(
                TipoErrorAsientoContable.DatosInvalidos,
                "El tipo de cambio debe ser mayor que cero.");
        }

        if (!moneda.EsMonedaBase && comando.TipoCambio == 1m)
        {
            // Permitir 1.0 solo si es explícito, pero validar que > 0 siempre;
            // cuando la moneda no es base, el tipo de cambio debe haber sido provisto > 0.
        }

        // Regla 11: Sucursal válida si fue indicada
        if (comando.SucursalId.HasValue)
        {
            var sucursalValida = await _context.Sucursal
                .AsNoTracking()
                .AnyAsync(s => s.Id == comando.SucursalId.Value && s.Activo && s.Habilitado, cancellationToken);
            if (!sucursalValida)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.NoProcesable,
                    $"La sucursal {comando.SucursalId.Value} no existe o está inactiva.");
            }
        }

        // Regla 13: Resolver parametrización contable vigente sin ambigüedad
        var parametrizacion = await ResolverParametrizacionAsync(
            tipoOperacion, tipoMovimiento, tipoDocumento, monedaCodigo, comando.SucursalId, comando.FechaContable, cancellationToken);

        var detallesActivos = parametrizacion.Detalles
            .Where(d => d.Habilitado)
            .OrderBy(d => d.Orden)
            .ToList();

        var lineas = new List<(AsientoContableDetalle Detalle, CuentaContable Cuenta)>();
        var centroCostoEfectivo = comando.CentroCostoId ?? parametrizacion.CentroCostoId;

        if (detallesActivos.Count > 0)
        {
            var cuentaIds = detallesActivos.Select(d => d.CuentaContableId).ToList();
            if (comando.CuentaContableDebeOverrideId.HasValue)
                cuentaIds.Add(comando.CuentaContableDebeOverrideId.Value);
            if (comando.CuentaContableHaberOverrideId.HasValue)
                cuentaIds.Add(comando.CuentaContableHaberOverrideId.Value);
            if (comando.LineasDebeOverride is { Count: > 0 })
                cuentaIds.AddRange(comando.LineasDebeOverride.Select(l => l.CuentaContableId));
            cuentaIds = cuentaIds.Distinct().ToList();

            var cuentas = await _context.CuentaContable
                .AsNoTracking()
                .Where(c => cuentaIds.Contains(c.CuentaContableId))
                .ToDictionaryAsync(c => c.CuentaContableId, cancellationToken);

            var debeExpandido = false;
            foreach (var reg in detallesActivos)
            {
                var importe = ResolverImporteConcepto(reg.Concepto, comando);
                if (importe == 0m)
                    continue;

                if (importe < 0m)
                {
                    throw new AsientoContableException(
                        TipoErrorAsientoContable.DatosInvalidos,
                        $"El importe calculado para el concepto '{reg.Concepto}' no puede ser negativo.");
                }

                var esDebe = string.Equals(reg.TipoLinea, "DEBE", StringComparison.OrdinalIgnoreCase);
                var conceptoNorm = reg.Concepto.Trim().ToUpperInvariant();
                if (esDebe && !debeExpandido && comando.LineasDebeOverride is { Count: > 0 })
                {
                    debeExpandido = true;
                    foreach (var l in comando.LineasDebeOverride)
                    {
                        if (l.Importe <= 0m) continue;
                        if (!cuentas.TryGetValue(l.CuentaContableId, out var ctaLinea))
                        {
                            throw new AsientoContableException(
                                TipoErrorAsientoContable.NoProcesable,
                                $"La cuenta contable {l.CuentaContableId} configurada para el asiento no existe.");
                        }

                        var ccLinea = l.CentroCostoId ?? centroCostoEfectivo;
                        ValidarCuentaParaAsiento(ctaLinea, comando.FechaContable, monedaCodigo,
                            ccLinea, terceroTipo, comando.TerceroId, comando.SucursalId, comando.Referencia,
                            reg.RequiereCentroCosto, reg.RequiereTercero);

                        lineas.Add((new AsientoContableDetalle
                        {
                            CuentaContableId = ctaLinea.CuentaContableId,
                            CentroCostoId = ccLinea,
                            SucursalId = comando.SucursalId,
                            TerceroTipo = terceroTipo,
                            TerceroId = comando.TerceroId,
                            Concepto = string.IsNullOrWhiteSpace(l.Concepto) ? conceptoNorm : l.Concepto.Trim().ToUpperInvariant(),
                            Debe = Math.Round(l.Importe, 2),
                            Haber = 0m,
                            Referencia = Truncar(comando.Referencia, 200)
                        }, ctaLinea));
                    }
                    continue;
                }

                int cuentaIdEfectiva;
                if (esDebe && comando.CuentaContableDebeOverrideId.HasValue)
                {
                    cuentaIdEfectiva = comando.CuentaContableDebeOverrideId.Value;
                }
                else if (!esDebe && comando.CuentaContableHaberOverrideId.HasValue)
                {
                    cuentaIdEfectiva = comando.CuentaContableHaberOverrideId.Value;
                }
                else
                {
                    cuentaIdEfectiva = reg.CuentaContableId;
                }

                if (!cuentas.TryGetValue(cuentaIdEfectiva, out var cuenta))
                {
                    throw new AsientoContableException(
                        TipoErrorAsientoContable.NoProcesable,
                        $"La cuenta contable {cuentaIdEfectiva} configurada para el asiento no existe.");
                }

                ValidarCuentaParaAsiento(cuenta, comando.FechaContable, monedaCodigo,
                    centroCostoEfectivo, terceroTipo, comando.TerceroId, comando.SucursalId, comando.Referencia,
                    reg.RequiereCentroCosto, reg.RequiereTercero);

                var detalle = new AsientoContableDetalle
                {
                    CuentaContableId = cuenta.CuentaContableId,
                    CentroCostoId = (cuenta.RequiereCentroCosto || reg.RequiereCentroCosto) ? centroCostoEfectivo : centroCostoEfectivo,
                    SucursalId = comando.SucursalId,
                    TerceroTipo = terceroTipo,
                    TerceroId = comando.TerceroId,
                    Concepto = conceptoNorm,
                    Debe = esDebe ? importe : 0m,
                    Haber = esDebe ? 0m : importe,
                    Referencia = Truncar(comando.Referencia, 200)
                };

                lineas.Add((detalle, cuenta));
            }
        }
        else
        {
            // Fallback bicomponente clásico (CuentaDebeId / CuentaHaberId)
            var cuentaDebeIdEfectiva = comando.CuentaContableDebeOverrideId ?? parametrizacion.CuentaDebeId;
            var cuentaHaberIdEfectiva = comando.CuentaContableHaberOverrideId ?? parametrizacion.CuentaHaberId;

            if (comando.LineasDebeOverride is not { Count: > 0 } && cuentaDebeIdEfectiva == cuentaHaberIdEfectiva)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.NoProcesable,
                    "La cuenta contable Debe y la cuenta contable Haber deben ser distintas.");
            }

            var idsFallback = new List<int> { cuentaDebeIdEfectiva, cuentaHaberIdEfectiva };
            if (comando.LineasDebeOverride is { Count: > 0 })
                idsFallback.AddRange(comando.LineasDebeOverride.Select(l => l.CuentaContableId));
            idsFallback = idsFallback.Distinct().ToList();

            var cuentas = await _context.CuentaContable
                .AsNoTracking()
                .Where(c => idsFallback.Contains(c.CuentaContableId))
                .ToDictionaryAsync(c => c.CuentaContableId, cancellationToken);

            if (!cuentas.TryGetValue(cuentaHaberIdEfectiva, out var cuentaHaber))
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.NoProcesable,
                    "Las cuentas contables de la parametrización no existen.");
            }

            if (comando.LineasDebeOverride is { Count: > 0 })
            {
                foreach (var l in comando.LineasDebeOverride)
                {
                    if (l.Importe <= 0m) continue;
                    if (!cuentas.TryGetValue(l.CuentaContableId, out var ctaDebe))
                        throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, "Las cuentas contables de la parametrización no existen.");
                    if (ctaDebe.CuentaContableId == cuentaHaber.CuentaContableId)
                        throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, "La cuenta contable Debe y la cuenta contable Haber deben ser distintas.");
                    var ccLinea = l.CentroCostoId ?? centroCostoEfectivo;
                    ValidarCuentaParaAsiento(ctaDebe, comando.FechaContable, monedaCodigo,
                        ccLinea, terceroTipo, comando.TerceroId, comando.SucursalId, comando.Referencia, false, false);
                    lineas.Add((new AsientoContableDetalle
                    {
                        CuentaContableId = ctaDebe.CuentaContableId,
                        CentroCostoId = ccLinea,
                        SucursalId = comando.SucursalId,
                        TerceroTipo = terceroTipo,
                        TerceroId = comando.TerceroId,
                        Concepto = string.IsNullOrWhiteSpace(l.Concepto) ? "TOTAL" : l.Concepto.Trim().ToUpperInvariant(),
                        Debe = Math.Round(l.Importe, 2),
                        Haber = 0m,
                        Referencia = Truncar(comando.Referencia, 200)
                    }, ctaDebe));
                }
            }
            else
            {
                if (!cuentas.TryGetValue(cuentaDebeIdEfectiva, out var cuentaDebe))
                {
                    throw new AsientoContableException(
                        TipoErrorAsientoContable.NoProcesable,
                        "Las cuentas contables de la parametrización no existen.");
                }

                ValidarCuentaParaAsiento(cuentaDebe, comando.FechaContable, monedaCodigo,
                    centroCostoEfectivo, terceroTipo, comando.TerceroId, comando.SucursalId, comando.Referencia, false, false);

                var importeDebe = Math.Round(comando.ImporteTotal, 2);
                lineas.Add((new AsientoContableDetalle
                {
                    CuentaContableId = cuentaDebe.CuentaContableId,
                    CentroCostoId = centroCostoEfectivo,
                    SucursalId = comando.SucursalId,
                    TerceroTipo = terceroTipo,
                    TerceroId = comando.TerceroId,
                    Concepto = "TOTAL",
                    Debe = importeDebe,
                    Haber = 0m,
                    Referencia = Truncar(comando.Referencia, 200)
                }, cuentaDebe));
            }

            ValidarCuentaParaAsiento(cuentaHaber, comando.FechaContable, monedaCodigo,
                centroCostoEfectivo, terceroTipo, comando.TerceroId, comando.SucursalId, comando.Referencia, false, false);

            var importeHaber = Math.Round(comando.ImporteTotal, 2);
            lineas.Add((new AsientoContableDetalle
            {
                CuentaContableId = cuentaHaber.CuentaContableId,
                CentroCostoId = null,
                SucursalId = comando.SucursalId,
                TerceroTipo = terceroTipo,
                TerceroId = comando.TerceroId,
                Concepto = "TOTAL",
                Debe = 0m,
                Haber = importeHaber,
                Referencia = Truncar(comando.Referencia, 200)
            }, cuentaHaber));
        }

        if (lineas.Count < 2)
        {
            throw new AsientoContableException(
                TipoErrorAsientoContable.NoProcesable,
                "El asiento generado debe contener al menos dos líneas (Debe y Haber).");
        }

        if (lineas.Count == 2 && lineas[0].Cuenta.CuentaContableId == lineas[1].Cuenta.CuentaContableId)
        {
            throw new AsientoContableException(
                TipoErrorAsientoContable.NoProcesable,
                "La cuenta contable Debe y la cuenta contable Haber deben ser distintas.");
        }

        var totalDebe = Math.Round(lineas.Sum(x => x.Detalle.Debe), 2);
        var totalHaber = Math.Round(lineas.Sum(x => x.Detalle.Haber), 2);

        // Regla 1: Debe = Haber y > 0
        if (totalDebe <= 0m || totalHaber <= 0m || totalDebe != totalHaber)
        {
            throw new AsientoContableException(
                TipoErrorAsientoContable.NoProcesable,
                $"El asiento no cuadra: TotalDebe ({totalDebe:0.00}) != TotalHaber ({totalHaber:0.00}).");
        }

        var ahoraUtc = DateTime.UtcNow;
        var asiento = new AsientoContable
        {
            NumeroAsiento = $"TMP-{Guid.NewGuid():N}"[..24],
            FechaContable = comando.FechaContable,
            TipoOperacionCodigo = tipoOperacion,
            MonedaCodigo = monedaCodigo,
            TipoCambio = comando.TipoCambio,
            PeriodoContableId = periodo.PeriodoContableId,
            SucursalId = comando.SucursalId,
            TipoDocumentoOrigen = docTipo,
            DocumentoOrigenId = comando.DocumentoId,
            TerceroTipo = terceroTipo,
            TerceroId = comando.TerceroId,
            Glosa = Truncar(comando.Glosa.Trim(), 500) ?? tipoOperacion,
            TotalDebe = totalDebe,
            TotalHaber = totalHaber,
            Estado = comando.EstadoInicial,
            FechaCreacion = ahoraUtc,
            CreadoPorUsuarioId = comando.ActorUsuarioId,
            Habilitado = true,
            RowVersion = [1, 0, 0, 0, 0, 0, 0, 1]
        };

        return new AsientoGeneradoPreparado(asiento, lineas);
    }

    private static void ValidarComandoBasico(ComandoContabilizacion c)
    {
        if (string.IsNullOrWhiteSpace(c.TipoOperacionCodigo))
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El tipo de operación contable es obligatorio.");
        if (c.FechaContable == default)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "La fecha contable es obligatoria.");
        if (string.IsNullOrWhiteSpace(c.MonedaCodigo) || c.MonedaCodigo.Trim().Length != 3)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El código de moneda debe tener 3 caracteres.");
        if (string.IsNullOrWhiteSpace(c.DocumentoTipo) || c.DocumentoId <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El documento de origen (tipo e identificador) es obligatorio.");
        if (string.IsNullOrWhiteSpace(c.Glosa))
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "La glosa contable es obligatoria.");
        if (c.ImporteTotal <= 0m)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El importe total debe ser mayor que cero.");
        if (c.ActorUsuarioId <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El actor autenticado debe tener un identificador válido.");
    }

    private async Task<ParametrizacionContable> ResolverParametrizacionAsync(
        string tipoOperacion,
        string? tipoMovimiento,
        string? tipoDocumento,
        string monedaCodigo,
        int? sucursalId,
        DateOnly fechaContable,
        CancellationToken cancellationToken)
    {
        var candidatas = await _context.ParametrizacionContable
            .AsNoTracking()
            .Include(p => p.Detalles)
            .Where(p =>
                p.Habilitado &&
                p.TipoOperacionCodigo == tipoOperacion &&
                (p.MonedaCodigo == monedaCodigo || p.MonedaCodigo == null) &&
                p.FechaInicio <= fechaContable &&
                (!p.FechaFin.HasValue || p.FechaFin.Value >= fechaContable) &&
                (!p.SucursalId.HasValue || p.SucursalId == sucursalId) &&
                (p.TipoMovimientoCodigo == null || p.TipoMovimientoCodigo == tipoMovimiento) &&
                (p.TipoDocumento == null || p.TipoDocumento == tipoDocumento))
            .ToListAsync(cancellationToken);

        if (candidatas.Count == 0)
        {
            throw new AsientoContableException(
                TipoErrorAsientoContable.NoProcesable,
                $"No existe parametrización contable vigente para la operación '{tipoOperacion}' en moneda '{monedaCodigo}' al {fechaContable:yyyy-MM-dd}.");
        }

        // Prioridad determinista: más específica primero (Sucursal, TipoMovimiento, TipoDocumento, Moneda)
        var ordenadas = candidatas
            .Select(p => new
            {
                Param = p,
                Puntaje = (p.SucursalId.HasValue ? 8 : 0)
                        + (p.TipoMovimientoCodigo is not null ? 4 : 0)
                        + (p.TipoDocumento is not null ? 2 : 0)
                        + (p.MonedaCodigo is not null ? 1 : 0)
            })
            .OrderByDescending(x => x.Puntaje)
            .ToList();

        if (ordenadas.Count > 1 && ordenadas[0].Puntaje == ordenadas[1].Puntaje)
        {
            throw new AsientoContableException(
                TipoErrorAsientoContable.Conflicto,
                $"Existe parametrización contable ambigua para la operación '{tipoOperacion}' en moneda '{monedaCodigo}' al {fechaContable:yyyy-MM-dd}.");
        }

        return ordenadas[0].Param;
    }

    private static decimal ResolverImporteConcepto(string concepto, ComandoContabilizacion c) =>
        concepto.Trim().ToUpperInvariant() switch
        {
            "BASE" or "INVENTARIO" or "COSTO_VENTA" => Math.Round(c.ImporteBase, 2),
            "IMPUESTO" => Math.Round(c.Impuesto, 2),
            "DESCUENTO" => Math.Round(c.Descuento, 2),
            "DIFERENCIA_CAMBIO" => Math.Round(c.DiferenciaCambio, 2),
            "TOTAL" or "COBRANZA" or "INGRESO" or "EGRESO" or "CAJA" or "BANCO_ORIGEN" or "BANCO_DESTINO" or "COMISION" or "DIFERENCIA_CAJA" or "FONDO_FIJO" or "REPOSICION"
                => Math.Round(c.ImporteTotal, 2),
            _ => 0m
        };

    private static void ValidarCuentaParaAsiento(
        CuentaContable cuenta,
        DateOnly fechaContable,
        string monedaCodigo,
        int? centroCostoId,
        string? terceroTipo,
        int? terceroId,
        int? sucursalId,
        string? referencia,
        bool lineaRequiereCentroCosto,
        bool lineaRequiereTercero)
    {
        if (!cuenta.Habilitado || !string.Equals(cuenta.Estado, "ACTIVA", StringComparison.OrdinalIgnoreCase))
            throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"La cuenta contable {cuenta.Codigo} está deshabilitada o inactiva.");

        if (!cuenta.PermiteMovimiento)
            throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"La cuenta contable {cuenta.Codigo} no acepta movimientos directos.");

        if (cuenta.VigenciaDesde.HasValue && fechaContable < cuenta.VigenciaDesde.Value)
            throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"La cuenta contable {cuenta.Codigo} aún no está vigente al {fechaContable:yyyy-MM-dd}.");

        if (cuenta.VigenciaHasta.HasValue && fechaContable > cuenta.VigenciaHasta.Value)
            throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"La cuenta contable {cuenta.Codigo} perdió vigencia el {cuenta.VigenciaHasta.Value:yyyy-MM-dd}.");

        if (!string.IsNullOrWhiteSpace(cuenta.MonedaPermitida) &&
            !string.Equals(cuenta.MonedaPermitida.Trim(), monedaCodigo, StringComparison.OrdinalIgnoreCase))
        {
            throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable,
                $"La cuenta contable {cuenta.Codigo} solo admite moneda {cuenta.MonedaPermitida}.");
        }

        if ((cuenta.RequiereCentroCosto || lineaRequiereCentroCosto) && !centroCostoId.HasValue)
            throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"La cuenta contable {cuenta.Codigo} exige centro de costo.");

        if ((cuenta.RequiereTercero || lineaRequiereTercero) && (string.IsNullOrWhiteSpace(terceroTipo) || !terceroId.HasValue || terceroId.Value <= 0))
            throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"La cuenta contable {cuenta.Codigo} exige identificación de tercero.");

        if (cuenta.RequiereSucursal && !sucursalId.HasValue)
            throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"La cuenta contable {cuenta.Codigo} exige sucursal.");

        if (cuenta.RequiereDocumento && string.IsNullOrWhiteSpace(referencia))
            throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"La cuenta contable {cuenta.Codigo} exige referencia documental.");
    }

    private static string? Truncar(string? texto, int max)
    {
        if (string.IsNullOrWhiteSpace(texto)) return null;
        var limpio = texto.Trim();
        return limpio.Length <= max ? limpio : limpio[..max];
    }
}

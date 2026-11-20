using System.Globalization;
using System.Text;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;

public sealed class DALibrosContables
{
    private const int MaxTamanoPagina = 200;
    private static readonly string[] NaturalezasAcreedoras = ["ACREEDORA", "A", "PASIVO", "PATRIMONIO", "INGRESO"];

    private readonly ApplicationDbContext _context;
    private readonly ISucursalScopeService _sucursalScope;

    public DALibrosContables(ApplicationDbContext context, ISucursalScopeService sucursalScope)
    {
        _context = context;
        _sucursalScope = sucursalScope;
    }

    // =========================================================
    // LIBRO DIARIO (paginado en base de datos)
    // =========================================================

    public async Task<LibroDiarioPaginadoDto> ConsultarLibroDiarioAsync(
        LibroDiarioFiltroDto filtro,
        CancellationToken cancellationToken = default)
    {
        var pagina = Math.Max(1, filtro.Pagina);
        var tamano = Math.Clamp(filtro.TamanoPagina <= 0 ? 50 : filtro.TamanoPagina, 1, MaxTamanoPagina);

        var (desde, hasta) = ResolverRangoFechas(filtro.Ejercicio, filtro.Periodo, filtro.FechaDesde, filtro.FechaHasta);
        var estadoFiltro = ResolverEstadoFiltro(filtro.Estado);

        var query = await ConstruirConsultaBaseDetallesAsync(
            desde, hasta, filtro.SucursalId, filtro.CentroCostoId, filtro.TerceroId, filtro.MonedaCodigo, estadoFiltro, cancellationToken);

        if (!string.IsNullOrWhiteSpace(filtro.TipoOperacion))
        {
            var tipoOp = filtro.TipoOperacion.Trim().ToUpperInvariant();
            query = query.Where(d => d.AsientoContable.TipoOperacionCodigo == tipoOp);
        }

        if (!string.IsNullOrWhiteSpace(filtro.NumeroAsiento))
        {
            var num = filtro.NumeroAsiento.Trim();
            query = query.Where(d => d.AsientoContable.NumeroAsiento.Contains(num));
        }

        if (!string.IsNullOrWhiteSpace(filtro.Documento))
        {
            var doc = filtro.Documento.Trim();
            query = query.Where(d =>
                (d.Referencia != null && d.Referencia.Contains(doc)) ||
                (d.AsientoContable.TipoDocumentoOrigen != null && d.AsientoContable.TipoDocumentoOrigen.Contains(doc)));
        }

        if (!string.IsNullOrWhiteSpace(filtro.CuentaCodigo))
        {
            var cta = filtro.CuentaCodigo.Trim();
            query = query.Where(d => d.CuentaContable.Codigo.StartsWith(cta));
        }

        var totalRegistros = await query.CountAsync(cancellationToken);
        var totalDebeConsulta = totalRegistros == 0 ? 0m : await query.SumAsync(d => d.Debe, cancellationToken);
        var totalHaberConsulta = totalRegistros == 0 ? 0m : await query.SumAsync(d => d.Haber, cancellationToken);

        var items = await query
            .OrderBy(d => d.AsientoContable.FechaContable)
            .ThenBy(d => d.AsientoContable.NumeroAsiento)
            .ThenBy(d => d.AsientoContableDetalleId)
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .Select(d => new LibroDiarioLineaDto(
                d.AsientoContableId,
                d.AsientoContableDetalleId,
                d.AsientoContable.NumeroAsiento,
                d.AsientoContable.FechaContable,
                d.AsientoContable.Glosa,
                d.Referencia,
                d.CuentaContable.Codigo,
                d.CuentaContable.Nombre,
                d.Debe,
                d.Haber,
                d.AsientoContable.MonedaCodigo,
                d.AsientoContable.TipoCambio,
                d.CentroCostoId,
                d.CentroCosto != null ? d.CentroCosto.Codigo : null,
                d.SucursalId ?? d.AsientoContable.SucursalId,
                d.Sucursal != null ? d.Sucursal.Codigo : (d.AsientoContable.Sucursal != null ? d.AsientoContable.Sucursal.Codigo : null),
                d.TerceroTipo ?? d.AsientoContable.TerceroTipo,
                d.TerceroId ?? d.AsientoContable.TerceroId,
                d.AsientoContable.TipoOperacionCodigo,
                d.AsientoContable.TipoDocumentoOrigen,
                d.AsientoContable.DocumentoOrigenId,
                d.AsientoContable.Estado.ToString()))
            .ToListAsync(cancellationToken);

        var totalPaginas = totalRegistros == 0 ? 0 : (int)Math.Ceiling(totalRegistros / (double)tamano);

        return new LibroDiarioPaginadoDto(
            pagina,
            tamano,
            totalRegistros,
            totalPaginas,
            items.Sum(x => x.Debe),
            items.Sum(x => x.Haber),
            totalDebeConsulta,
            totalHaberConsulta,
            items);
    }

    public async Task<byte[]> ExportarLibroDiarioCsvAsync(
        LibroDiarioFiltroDto filtro,
        string usuarioExportador,
        CancellationToken cancellationToken = default)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"# Libro Diario - Generado UTC: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}Z - Usuario: {usuarioExportador} - Moneda: {filtro.MonedaCodigo ?? "TODAS"}");
        sb.AppendLine("NumeroAsiento,FechaContable,TipoOperacion,Documento,CodigoCuenta,NombreCuenta,Debe,Haber,Moneda,Sucursal,CentroCosto,Glosa");

        int pagina = 1;
        decimal totalDebe = 0m;
        decimal totalHaber = 0m;

        while (true)
        {
            var paginaFiltro = new LibroDiarioFiltroDto
            {
                Ejercicio = filtro.Ejercicio,
                Periodo = filtro.Periodo,
                FechaDesde = filtro.FechaDesde,
                FechaHasta = filtro.FechaHasta,
                TipoOperacion = filtro.TipoOperacion,
                NumeroAsiento = filtro.NumeroAsiento,
                Documento = filtro.Documento,
                TerceroId = filtro.TerceroId,
                SucursalId = filtro.SucursalId,
                CentroCostoId = filtro.CentroCostoId,
                CuentaCodigo = filtro.CuentaCodigo,
                MonedaCodigo = filtro.MonedaCodigo,
                Estado = filtro.Estado,
                Pagina = pagina,
                TamanoPagina = MaxTamanoPagina
            };

            var lote = await ConsultarLibroDiarioAsync(paginaFiltro, cancellationToken);
            foreach (var r in lote.Items)
            {
                sb.AppendLine(string.Join(",",
                    EscaparCsv(r.NumeroAsiento),
                    r.FechaContable.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    EscaparCsv(r.TipoOperacionCodigo),
                    EscaparCsv(r.Documento),
                    EscaparCsv(r.CodigoCuenta),
                    EscaparCsv(r.NombreCuenta),
                    r.Debe.ToString("0.00", CultureInfo.InvariantCulture),
                    r.Haber.ToString("0.00", CultureInfo.InvariantCulture),
                    EscaparCsv(r.MonedaCodigo),
                    EscaparCsv(r.CodigoSucursal),
                    EscaparCsv(r.CodigoCentroCosto),
                    EscaparCsv(r.Glosa)));
            }

            totalDebe = lote.TotalDebeConsulta;
            totalHaber = lote.TotalHaberConsulta;

            if (pagina >= lote.TotalPaginas || lote.Items.Count == 0)
                break;

            pagina++;
        }

        sb.AppendLine($"TOTALES,,,,,,{totalDebe.ToString("0.00", CultureInfo.InvariantCulture)},{totalHaber.ToString("0.00", CultureInfo.InvariantCulture)},,,,");
        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    // =========================================================
    // LIBRO MAYOR (derivado de AsientoContableDetalle contabilizado)
    // =========================================================

    public async Task<LibroMayorRespuestaDto> ConsultarLibroMayorAsync(
        LibroMayorFiltroDto filtro,
        CancellationToken cancellationToken = default)
    {
        var (desde, hasta) = ResolverRangoFechas(filtro.Ejercicio, filtro.Periodo, filtro.FechaDesde, filtro.FechaHasta);

        var queryPeriodo = await ConstruirConsultaBaseDetallesAsync(
            desde, hasta, filtro.SucursalId, filtro.CentroCostoId, filtro.TerceroId, filtro.MonedaCodigo, EstadoAsientoContable.Contabilizado, cancellationToken);

        queryPeriodo = AplicarFiltroCuentas(queryPeriodo, filtro.CuentaCodigo, filtro.CuentaDesde, filtro.CuentaHasta);

        var movimientosPeriodo = await queryPeriodo
            .OrderBy(d => d.CuentaContable.Codigo)
            .ThenBy(d => d.AsientoContable.FechaContable)
            .ThenBy(d => d.AsientoContable.NumeroAsiento)
            .ThenBy(d => d.AsientoContableDetalleId)
            .Select(d => new
            {
                d.CuentaContableId,
                CodigoCuenta = d.CuentaContable.Codigo,
                NombreCuenta = d.CuentaContable.Nombre,
                NaturalezaCodigo = d.CuentaContable.NaturalezaCodigo,
                d.AsientoContableId,
                d.AsientoContableDetalleId,
                d.AsientoContable.NumeroAsiento,
                d.AsientoContable.FechaContable,
                d.AsientoContable.Glosa,
                d.Referencia,
                d.AsientoContable.TipoOperacionCodigo,
                SucursalId = d.SucursalId ?? d.AsientoContable.SucursalId,
                d.CentroCostoId,
                TerceroId = d.TerceroId ?? d.AsientoContable.TerceroId,
                d.Debe,
                d.Haber
            })
            .ToListAsync(cancellationToken);

        // Saldos iniciales (movimientos contabilizados estrictamente anteriores a fechaDesde)
        var saldosIniciales = new Dictionary<int, (decimal Debe, decimal Haber, string Codigo, string Nombre, string Naturaleza)>();
        if (desde.HasValue)
        {
            var queryInicial = await ConstruirConsultaBaseDetallesAsync(
                null, desde.Value.AddDays(-1), filtro.SucursalId, filtro.CentroCostoId, filtro.TerceroId, filtro.MonedaCodigo, EstadoAsientoContable.Contabilizado, cancellationToken);

            queryInicial = AplicarFiltroCuentas(queryInicial, filtro.CuentaCodigo, filtro.CuentaDesde, filtro.CuentaHasta);

            var iniciales = await queryInicial
                .GroupBy(d => new { d.CuentaContableId, d.CuentaContable.Codigo, d.CuentaContable.Nombre, d.CuentaContable.NaturalezaCodigo })
                .Select(g => new
                {
                    g.Key.CuentaContableId,
                    g.Key.Codigo,
                    g.Key.Nombre,
                    g.Key.NaturalezaCodigo,
                    Debe = g.Sum(x => x.Debe),
                    Haber = g.Sum(x => x.Haber)
                })
                .ToListAsync(cancellationToken);

            foreach (var ini in iniciales)
            {
                saldosIniciales[ini.CuentaContableId] = (ini.Debe, ini.Haber, ini.Codigo, ini.Nombre, ini.NaturalezaCodigo);
            }
        }

        var porCuenta = movimientosPeriodo
            .GroupBy(m => m.CuentaContableId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var todasLasCuentasIds = porCuenta.Keys.Union(saldosIniciales.Keys).Distinct().ToList();
        var cuentasRespuesta = new List<LibroMayorCuentaDto>();

        foreach (var cuentaId in todasLasCuentasIds)
        {
            porCuenta.TryGetValue(cuentaId, out var movs);
            movs ??= [];

            var tieneInicial = saldosIniciales.TryGetValue(cuentaId, out var ini);
            var codigo = movs.FirstOrDefault()?.CodigoCuenta ?? ini.Codigo;
            var nombre = movs.FirstOrDefault()?.NombreCuenta ?? ini.Nombre;
            var naturalezaRaw = movs.FirstOrDefault()?.NaturalezaCodigo ?? ini.Naturaleza;
            var esAcreedora = EsAcreedora(naturalezaRaw);
            var naturalezaLabel = esAcreedora ? "ACREEDORA" : "DEUDORA";

            decimal saldoInicial = tieneInicial
                ? (esAcreedora ? ini.Haber - ini.Debe : ini.Debe - ini.Haber)
                : 0m;

            decimal acumulado = saldoInicial;
            decimal movDebeTotal = 0m;
            decimal movHaberTotal = 0m;
            var lineas = new List<LibroMayorMovimientoDto>(movs.Count);

            foreach (var m in movs)
            {
                movDebeTotal += m.Debe;
                movHaberTotal += m.Haber;
                acumulado += esAcreedora ? (m.Haber - m.Debe) : (m.Debe - m.Haber);

                lineas.Add(new LibroMayorMovimientoDto(
                    m.AsientoContableId,
                    m.AsientoContableDetalleId,
                    m.NumeroAsiento,
                    m.FechaContable,
                    m.Glosa,
                    m.Referencia,
                    m.TipoOperacionCodigo,
                    m.SucursalId,
                    m.CentroCostoId,
                    m.TerceroId,
                    m.Debe,
                    m.Haber,
                    acumulado));
            }

            cuentasRespuesta.Add(new LibroMayorCuentaDto(
                cuentaId,
                codigo,
                nombre,
                naturalezaLabel,
                saldoInicial,
                movDebeTotal,
                movHaberTotal,
                acumulado,
                lineas));
        }

        cuentasRespuesta = cuentasRespuesta.OrderBy(c => c.CodigoCuenta, StringComparer.Ordinal).ToList();

        return new LibroMayorRespuestaDto(
            desde,
            hasta,
            filtro.MonedaCodigo?.Trim().ToUpperInvariant(),
            new LibroMayorResumenDto(
                cuentasRespuesta.Count,
                cuentasRespuesta.Sum(c => c.MovimientoDebe),
                cuentasRespuesta.Sum(c => c.MovimientoHaber)),
            cuentasRespuesta);
    }

    // =========================================================
    // BALANCE DE COMPROBACIÓN
    // =========================================================

    public async Task<BalanceComprobacionRespuestaDto> ConsultarBalanceComprobacionAsync(
        BalanceComprobacionFiltroDto filtro,
        CancellationToken cancellationToken = default)
    {
        var (desde, hasta) = ResolverRangoFechas(filtro.Ejercicio, filtro.Periodo, filtro.FechaDesde, filtro.FechaHasta);

        var queryPeriodo = await ConstruirConsultaBaseDetallesAsync(
            desde, hasta, filtro.SucursalId, filtro.CentroCostoId, null, filtro.MonedaCodigo, EstadoAsientoContable.Contabilizado, cancellationToken);

        var movsPeriodo = await queryPeriodo
            .GroupBy(d => d.CuentaContableId)
            .Select(g => new
            {
                CuentaContableId = g.Key,
                Debe = g.Sum(x => x.Debe),
                Haber = g.Sum(x => x.Haber)
            })
            .ToDictionaryAsync(x => x.CuentaContableId, cancellationToken);

        var movsIniciales = new Dictionary<int, (decimal Debe, decimal Haber)>();
        if (desde.HasValue)
        {
            var queryInicial = await ConstruirConsultaBaseDetallesAsync(
                null, desde.Value.AddDays(-1), filtro.SucursalId, filtro.CentroCostoId, null, filtro.MonedaCodigo, EstadoAsientoContable.Contabilizado, cancellationToken);

            var iniciales = await queryInicial
                .GroupBy(d => d.CuentaContableId)
                .Select(g => new
                {
                    CuentaContableId = g.Key,
                    Debe = g.Sum(x => x.Debe),
                    Haber = g.Sum(x => x.Haber)
                })
                .ToListAsync(cancellationToken);

            foreach (var ini in iniciales)
                movsIniciales[ini.CuentaContableId] = (ini.Debe, ini.Haber);
        }

        var cuentasQuery = _context.CuentaContable.AsNoTracking().AsQueryable();
        if (filtro.Nivel.HasValue)
            cuentasQuery = cuentasQuery.Where(c => c.Nivel <= filtro.Nivel.Value);

        var cuentas = await cuentasQuery
            .OrderBy(c => c.Codigo)
            .Select(c => new { c.CuentaContableId, c.Codigo, c.Nombre, c.Nivel, c.NaturalezaCodigo, c.Habilitado })
            .ToListAsync(cancellationToken);

        var lineas = new List<BalanceComprobacionLineaDto>();

        foreach (var c in cuentas)
        {
            movsIniciales.TryGetValue(c.CuentaContableId, out var ini);
            movsPeriodo.TryGetValue(c.CuentaContableId, out var per);

            var iniDebeRaw = ini.Debe;
            var iniHaberRaw = ini.Haber;
            var movDebe = per?.Debe ?? 0m;
            var movHaber = per?.Haber ?? 0m;

            var tieneMovimiento = iniDebeRaw != 0m || iniHaberRaw != 0m || movDebe != 0m || movHaber != 0m;
            if (!c.Habilitado && !tieneMovimiento) continue;
            if (filtro.SoloConMovimiento && !tieneMovimiento) continue;

            var saldoIniNeto = iniDebeRaw - iniHaberRaw;
            var saldoInicialDebe = saldoIniNeto > 0m ? saldoIniNeto : 0m;
            var saldoInicialHaber = saldoIniNeto < 0m ? Math.Abs(saldoIniNeto) : 0m;

            var saldoFinalNeto = (iniDebeRaw + movDebe) - (iniHaberRaw + movHaber);
            var saldoFinalDebe = saldoFinalNeto > 0m ? saldoFinalNeto : 0m;
            var saldoFinalHaber = saldoFinalNeto < 0m ? Math.Abs(saldoFinalNeto) : 0m;

            lineas.Add(new BalanceComprobacionLineaDto(
                c.CuentaContableId,
                c.Codigo,
                c.Nombre,
                c.Nivel,
                EsAcreedora(c.NaturalezaCodigo) ? "ACREEDORA" : "DEUDORA",
                saldoInicialDebe,
                saldoInicialHaber,
                movDebe,
                movHaber,
                saldoFinalDebe,
                saldoFinalHaber));
        }

        var totalIniDebe = lineas.Sum(x => x.SaldoInicialDebe);
        var totalIniHaber = lineas.Sum(x => x.SaldoInicialHaber);
        var totalMovDebe = lineas.Sum(x => x.MovimientoDebe);
        var totalMovHaber = lineas.Sum(x => x.MovimientoHaber);
        var totalFinDebe = lineas.Sum(x => x.SaldoFinalDebe);
        var totalFinHaber = lineas.Sum(x => x.SaldoFinalHaber);

        return new BalanceComprobacionRespuestaDto(
            desde,
            hasta,
            filtro.MonedaCodigo?.Trim().ToUpperInvariant(),
            totalIniDebe,
            totalIniHaber,
            totalMovDebe,
            totalMovHaber,
            totalFinDebe,
            totalFinHaber,
            totalMovDebe == totalMovHaber,
            totalFinDebe == totalFinHaber,
            lineas);
    }

    public async Task<byte[]> ExportarBalanceComprobacionCsvAsync(
        BalanceComprobacionFiltroDto filtro,
        string usuarioExportador,
        CancellationToken cancellationToken = default)
    {
        var balance = await ConsultarBalanceComprobacionAsync(filtro, cancellationToken);
        var sb = new StringBuilder();
        sb.AppendLine($"# Balance de Comprobación - Generado UTC: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}Z - Usuario: {usuarioExportador} - Moneda: {balance.MonedaCodigo ?? "TODAS"}");
        sb.AppendLine("Codigo,Nombre,Nivel,Naturaleza,SaldoInicialDebe,SaldoInicialHaber,MovimientoDebe,MovimientoHaber,SaldoFinalDebe,SaldoFinalHaber");

        foreach (var l in balance.Lineas)
        {
            sb.AppendLine(string.Join(",",
                EscaparCsv(l.Codigo),
                EscaparCsv(l.Nombre),
                l.Nivel,
                EscaparCsv(l.Naturaleza),
                l.SaldoInicialDebe.ToString("0.00", CultureInfo.InvariantCulture),
                l.SaldoInicialHaber.ToString("0.00", CultureInfo.InvariantCulture),
                l.MovimientoDebe.ToString("0.00", CultureInfo.InvariantCulture),
                l.MovimientoHaber.ToString("0.00", CultureInfo.InvariantCulture),
                l.SaldoFinalDebe.ToString("0.00", CultureInfo.InvariantCulture),
                l.SaldoFinalHaber.ToString("0.00", CultureInfo.InvariantCulture)));
        }

        sb.AppendLine(string.Join(",",
            "TOTALES", "", "", "",
            balance.TotalSaldoInicialDebe.ToString("0.00", CultureInfo.InvariantCulture),
            balance.TotalSaldoInicialHaber.ToString("0.00", CultureInfo.InvariantCulture),
            balance.TotalMovimientoDebe.ToString("0.00", CultureInfo.InvariantCulture),
            balance.TotalMovimientoHaber.ToString("0.00", CultureInfo.InvariantCulture),
            balance.TotalSaldoFinalDebe.ToString("0.00", CultureInfo.InvariantCulture),
            balance.TotalSaldoFinalHaber.ToString("0.00", CultureInfo.InvariantCulture)));

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    // =========================================================
    // HELPERS COMUNES
    // =========================================================

    private async Task<IQueryable<AsientoContableDetalle>> ConstruirConsultaBaseDetallesAsync(
        DateOnly? fechaDesde,
        DateOnly? fechaHasta,
        int? sucursalId,
        int? centroCostoId,
        int? terceroId,
        string? monedaCodigo,
        EstadoAsientoContable? estado,
        CancellationToken cancellationToken)
    {
        var alcance = await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
        if (sucursalId.HasValue)
        {
            await _sucursalScope.ValidarConsultaSucursalAsync(sucursalId.Value, cancellationToken);
        }

        var query = _context.AsientoContableDetalle
            .AsNoTracking()
            .Where(d => d.AsientoContable.Habilitado);

        if (estado.HasValue)
            query = query.Where(d => d.AsientoContable.Estado == estado.Value);

        if (fechaDesde.HasValue)
            query = query.Where(d => d.AsientoContable.FechaContable >= fechaDesde.Value);

        if (fechaHasta.HasValue)
            query = query.Where(d => d.AsientoContable.FechaContable <= fechaHasta.Value);

        if (sucursalId.HasValue)
        {
            query = query.Where(d => (d.SucursalId ?? d.AsientoContable.SucursalId) == sucursalId.Value);
        }
        else if (!alcance.AlcanceGlobalConsulta)
        {
            var permitidas = alcance.SucursalesConsultaIds;
            query = query.Where(d =>
                (d.SucursalId.HasValue && permitidas.Contains(d.SucursalId.Value)) ||
                (d.AsientoContable.SucursalId.HasValue && permitidas.Contains(d.AsientoContable.SucursalId.Value)));
        }

        if (centroCostoId.HasValue)
            query = query.Where(d => d.CentroCostoId == centroCostoId.Value);

        if (terceroId.HasValue)
            query = query.Where(d => (d.TerceroId ?? d.AsientoContable.TerceroId) == terceroId.Value);

        if (!string.IsNullOrWhiteSpace(monedaCodigo))
        {
            var mon = monedaCodigo.Trim().ToUpperInvariant();
            query = query.Where(d => d.AsientoContable.MonedaCodigo == mon);
        }

        return query;
    }

    private static IQueryable<AsientoContableDetalle> AplicarFiltroCuentas(
        IQueryable<AsientoContableDetalle> query,
        string? cuentaCodigo,
        string? cuentaDesde,
        string? cuentaHasta)
    {
        if (!string.IsNullOrWhiteSpace(cuentaCodigo))
        {
            var cod = cuentaCodigo.Trim();
            query = query.Where(d => d.CuentaContable.Codigo.StartsWith(cod));
        }

        if (!string.IsNullOrWhiteSpace(cuentaDesde))
        {
            var desde = cuentaDesde.Trim();
            query = query.Where(d => string.Compare(d.CuentaContable.Codigo, desde) >= 0);
        }

        if (!string.IsNullOrWhiteSpace(cuentaHasta))
        {
            var hasta = cuentaHasta.Trim();
            query = query.Where(d => string.Compare(d.CuentaContable.Codigo, hasta) <= 0);
        }

        return query;
    }

    private static (DateOnly? Desde, DateOnly? Hasta) ResolverRangoFechas(
        int? ejercicio, int? periodo, DateOnly? fechaDesde, DateOnly? fechaHasta)
    {
        DateOnly? desde = fechaDesde;
        DateOnly? hasta = fechaHasta;

        if (ejercicio.HasValue && ejercicio.Value is >= 2000 and <= 2100)
        {
            if (periodo.HasValue && periodo.Value is >= 1 and <= 12)
            {
                desde ??= new DateOnly(ejercicio.Value, periodo.Value, 1);
                hasta ??= new DateOnly(ejercicio.Value, periodo.Value, DateTime.DaysInMonth(ejercicio.Value, periodo.Value));
            }
            else
            {
                desde ??= new DateOnly(ejercicio.Value, 1, 1);
                hasta ??= new DateOnly(ejercicio.Value, 12, 31);
            }
        }

        if (desde.HasValue && hasta.HasValue && hasta.Value < desde.Value)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "La fecha final no puede ser anterior a la fecha inicial.");

        return (desde, hasta);
    }

    private static EstadoAsientoContable? ResolverEstadoFiltro(string? estado)
    {
        if (string.IsNullOrWhiteSpace(estado))
            return EstadoAsientoContable.Contabilizado;

        if (string.Equals(estado.Trim(), "TODOS", StringComparison.OrdinalIgnoreCase))
            return null;

        if (Enum.TryParse<EstadoAsientoContable>(estado.Trim(), ignoreCase: true, out var parsed))
            return parsed;

        throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, $"Estado de asiento no válido: '{estado}'.");
    }

    private static bool EsAcreedora(string? naturaleza) =>
        NaturalezasAcreedoras.Contains((naturaleza ?? string.Empty).Trim().ToUpperInvariant(), StringComparer.Ordinal);

    private static string EscaparCsv(string? valor)
    {
        if (string.IsNullOrEmpty(valor)) return string.Empty;
        if (valor.Contains(',') || valor.Contains('"') || valor.Contains('\n') || valor.Contains('\r'))
            return $"\"{valor.Replace("\"", "\"\"")}\"";
        return valor;
    }
}

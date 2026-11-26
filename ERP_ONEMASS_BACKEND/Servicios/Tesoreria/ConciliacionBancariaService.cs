using System.Globalization;
using System.Text;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Models.DTOs.Tesoreria;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Tesoreria;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Servicios.Tesoreria;

public sealed class ConciliacionBancariaService
{
    private static readonly string[] FormatosFechaCsv =
    [
        "yyyy-MM-dd",
        "dd/MM/yyyy",
        "yyyy/MM/dd",
        "dd-MM-yyyy"
    ];

    private readonly ApplicationDbContext _context;
    private readonly ISucursalScopeService _sucursalScope;

    public ConciliacionBancariaService(
        ApplicationDbContext context,
        ISucursalScopeService sucursalScope)
    {
        _context = context;
        _sucursalScope = sucursalScope;
    }

    public static string EnmascararNumeroCuenta(string? numeroCuenta)
    {
        var limpio = (numeroCuenta ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(limpio))
            return "****0000";

        var ultimos4 = limpio.Length <= 4 ? limpio.PadLeft(4, '0') : limpio[^4..];
        return $"****{ultimos4}";
    }

    public static string NormalizarReferenciaExtracto(string? referencia)
    {
        var limpia = LimpiarTexto(referencia);
        if (string.IsNullOrWhiteSpace(limpia))
            return string.Empty;

        var sb = new StringBuilder(limpia.Length);
        foreach (var ch in limpia.ToUpperInvariant())
        {
            if (char.IsLetterOrDigit(ch))
                sb.Append(ch);
        }

        var resultado = sb.ToString();
        return resultado.Length <= 100 ? resultado : resultado[..100];
    }

    // =========================================================
    // CONSULTAS
    // =========================================================

    public async Task<List<ConciliacionBancariaResumenDto>> ListarAsync(
        int? cuentaBancariaId,
        int? anio,
        int? mes,
        string? estado,
        CancellationToken cancellationToken)
    {
        await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);

        EstadoConciliacionBancaria? estadoFiltro = null;
        if (!string.IsNullOrWhiteSpace(estado))
        {
            if (!Enum.TryParse<EstadoConciliacionBancaria>(estado.Trim(), true, out var parsed))
                throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, $"El estado '{estado}' no es válido para conciliación bancaria.");
            estadoFiltro = parsed;
        }

        var query = _context.ConciliacionBancaria.AsNoTracking()
            .Include(c => c.CuentaBancaria)
                .ThenInclude(cb => cb.EntidadBancaria)
            .Include(c => c.Lineas.Where(l => l.Habilitado))
            .Where(c => c.Habilitado);

        if (cuentaBancariaId.HasValue)
            query = query.Where(c => c.CuentaBancariaId == cuentaBancariaId.Value);
        if (anio.HasValue)
            query = query.Where(c => c.Anio == anio.Value);
        if (mes.HasValue)
            query = query.Where(c => c.Mes == mes.Value);
        if (estadoFiltro.HasValue)
            query = query.Where(c => c.Estado == estadoFiltro.Value);

        var items = await query
            .OrderByDescending(c => c.Anio)
            .ThenByDescending(c => c.Mes)
            .ThenByDescending(c => c.ConciliacionBancariaId)
            .ToListAsync(cancellationToken);

        return items.Select(MapearResumen).ToList();
    }

    public async Task<ConciliacionBancariaDetalleDto> ObtenerPorIdAsync(
        long conciliacionBancariaId,
        CancellationToken cancellationToken)
    {
        await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
        return await CargarDetalleAsync(conciliacionBancariaId, cancellationToken);
    }

    public async Task<PartidasPendientesConciliacionDto> ObtenerPartidasPendientesAsync(
        long conciliacionBancariaId,
        CancellationToken cancellationToken)
    {
        await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);

        var conc = await _context.ConciliacionBancaria.AsNoTracking()
            .Include(c => c.CuentaBancaria)
                .ThenInclude(cb => cb.EntidadBancaria)
            .Include(c => c.Lineas.Where(l => l.Habilitado))
            .FirstOrDefaultAsync(c => c.ConciliacionBancariaId == conciliacionBancariaId && c.Habilitado, cancellationToken)
            ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoEncontrado, $"No existe la conciliación bancaria {conciliacionBancariaId}.");

        var finPeriodo = FinDeMes(conc.Anio, conc.Mes);

        var movimientosLibrosPendientes = await _context.MovimientoBancario.AsNoTracking()
            .Where(m => m.Habilitado
                && m.CuentaBancariaId == conc.CuentaBancariaId
                && m.Estado != EstadoMovimientoBancario.Anulado
                && m.FechaOperacion <= finPeriodo
                && !m.Conciliado)
            .OrderBy(m => m.FechaOperacion)
            .ThenBy(m => m.MovimientoBancarioId)
            .ToListAsync(cancellationToken);

        var lineasPendientes = conc.Lineas
            .Where(l => l.Estado == EstadoLineaExtractoBancario.Pendiente)
            .OrderBy(l => l.NumeroLinea)
            .Select(MapearLinea)
            .ToList();

        var saldoLibros = conc.Estado == EstadoConciliacionBancaria.Cerrada
            ? conc.SaldoSegunLibros
            : await CalcularSaldoSegunLibrosAsync(conc.CuentaBancariaId, finPeriodo, cancellationToken);
        var diferencia = decimal.Round(conc.SaldoFinalExtracto - saldoLibros, 2);

        var abonosLibrosEnTransito = decimal.Round(movimientosLibrosPendientes.Sum(m => m.Abono), 2);
        var cargosLibrosEnTransito = decimal.Round(movimientosLibrosPendientes.Sum(m => m.Cargo), 2);
        var abonosBancoNoReg = decimal.Round(lineasPendientes.Sum(l => l.Abono), 2);
        var cargosBancoNoReg = decimal.Round(lineasPendientes.Sum(l => l.Cargo), 2);

        var saldoExtractoAjustado = conc.SaldoFinalExtracto + abonosLibrosEnTransito - cargosLibrosEnTransito;
        var saldoLibrosAjustado = saldoLibros + abonosBancoNoReg - cargosBancoNoReg;
        var diferenciaConciliada = decimal.Round(saldoExtractoAjustado - saldoLibrosAjustado, 2);

        return new PartidasPendientesConciliacionDto
        {
            ConciliacionBancariaId = conc.ConciliacionBancariaId,
            Codigo = conc.Codigo,
            CuentaBancariaId = conc.CuentaBancariaId,
            NumeroCuentaEnmascarado = EnmascararNumeroCuenta(conc.CuentaBancaria.NumeroCuenta),
            MonedaCodigo = conc.CuentaBancaria.MonedaCodigo,
            Anio = conc.Anio,
            Mes = conc.Mes,
            Estado = conc.Estado.ToString(),
            SaldoFinalExtracto = conc.SaldoFinalExtracto,
            SaldoSegunLibros = saldoLibros,
            Diferencia = diferencia,
            AbonosLibrosEnTransito = abonosLibrosEnTransito,
            CargosLibrosEnTransito = cargosLibrosEnTransito,
            AbonosBancoNoRegistrados = abonosBancoNoReg,
            CargosBancoNoRegistrados = cargosBancoNoReg,
            DiferenciaConciliada = diferenciaConciliada,
            LineasExtractoPendientes = lineasPendientes,
            MovimientosLibrosEnTransito = movimientosLibrosPendientes.Select(MapearPartidaLibroPendiente).ToList()
        };
    }

    // =========================================================
    // CREACIÓN MENSUAL
    // =========================================================

    public async Task<ConciliacionBancariaDetalleDto> CrearAsync(
        CrearConciliacionBancariaDto dto,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        if (dto.Anio < 2000 || dto.Anio > 2100)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, "El año debe estar comprendido entre 2000 y 2100.");
        if (dto.Mes < 1 || dto.Mes > 12)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, "El mes debe estar comprendido entre 1 y 12.");

        await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);

        var cuenta = await _context.CuentaBancaria.AsNoTracking()
            .FirstOrDefaultAsync(c => c.CuentaBancariaId == dto.CuentaBancariaId && c.Habilitado, cancellationToken)
            ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, $"La cuenta bancaria {dto.CuentaBancariaId} no existe o está inactiva.");

        var existeDuplicada = await _context.ConciliacionBancaria.AsNoTracking()
            .AnyAsync(c => c.Habilitado
                && c.CuentaBancariaId == dto.CuentaBancariaId
                && c.Anio == dto.Anio
                && c.Mes == dto.Mes, cancellationToken);

        if (existeDuplicada)
        {
            throw new TesoreriaOperacionException(
                TipoErrorTesoreria.Conflicto,
                $"Ya existe una conciliación bancaria activa para la cuenta {EnmascararNumeroCuenta(cuenta.NumeroCuenta)} en el periodo {dto.Anio}-{dto.Mes:D2}.");
        }

        var finPeriodo = FinDeMes(dto.Anio, dto.Mes);
        var saldoInicial = decimal.Round(dto.SaldoInicialBanco, 2);
        var saldoFinal = decimal.Round(dto.SaldoFinalExtracto, 2);
        var saldoLibros = await CalcularSaldoSegunLibrosAsync(cuenta.CuentaBancariaId, finPeriodo, cancellationToken);
        var diferencia = decimal.Round(saldoFinal - saldoLibros, 2);

        long idCreado;
        try
        {
            idCreado = await TesoreriaValidacionHelper.EjecutarEnTransaccionAsync(_context, async ct =>
            {
                var ahora = DateTime.UtcNow;
                var entidad = new ConciliacionBancaria
                {
                    Codigo = TesoreriaValidacionHelper.TemporalCodigo(),
                    CuentaBancariaId = cuenta.CuentaBancariaId,
                    Anio = dto.Anio,
                    Mes = dto.Mes,
                    SaldoInicialBanco = saldoInicial,
                    SaldoFinalExtracto = saldoFinal,
                    SaldoSegunLibros = saldoLibros,
                    Diferencia = diferencia,
                    Estado = EstadoConciliacionBancaria.Borrador,
                    Observacion = LimpiarTextoOpcional(dto.Observacion, 500),
                    FechaCreacion = ahora,
                    CreadoPorUsuarioId = usuarioId,
                    Habilitado = true,
                    RowVersion = TesoreriaValidacionHelper.NuevoRowVersion()
                };

                _context.ConciliacionBancaria.Add(entidad);
                await _context.SaveChangesAsync(ct);

                entidad.Codigo = $"CONC-{dto.Anio}{dto.Mes:D2}-{entidad.ConciliacionBancariaId:D6}";
                TesoreriaValidacionHelper.AvanzarRowVersionEnMemoria(_context, entidad);
                await _context.SaveChangesAsync(ct);

                return entidad.ConciliacionBancariaId;
            }, cancellationToken);
        }
        catch (DbUpdateException ex) when (EsErrorDuplicadoUnico(ex))
        {
            throw new TesoreriaOperacionException(
                TipoErrorTesoreria.Conflicto,
                $"Ya existe una conciliación bancaria activa para la cuenta {EnmascararNumeroCuenta(cuenta.NumeroCuenta)} en el periodo {dto.Anio}-{dto.Mes:D2}.");
        }

        return await CargarDetalleAsync(idCreado, cancellationToken);
    }

    // =========================================================
    // REGISTRO E IMPORTACIÓN DE LÍNEAS DEL EXTRACTO
    // =========================================================

    public async Task<ConciliacionBancariaDetalleDto> RegistrarLineasJsonAsync(
        long conciliacionBancariaId,
        RegistrarLineasExtractoDto dto,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        if (dto.Lineas is null || dto.Lineas.Count == 0)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, "Debe enviar al menos una línea de extracto bancario.");

        await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);

        var lineasValidas = ValidarYConstruirLineas(dto.Lineas);
        return await InsertarLineasAsync(conciliacionBancariaId, lineasValidas, usuarioId, cancellationToken);
    }

    public async Task<ConciliacionBancariaDetalleDto> ImportarLineasCsvAsync(
        long conciliacionBancariaId,
        ImportarExtractoCsvDto dto,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(dto.ContenidoCsv))
            throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, "El contenido CSV del extracto bancario es obligatorio.");

        await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);

        var entradas = ParsearCsv(dto.ContenidoCsv, dto.TieneEncabezado);
        var lineasValidas = ValidarYConstruirLineas(entradas);
        return await InsertarLineasAsync(conciliacionBancariaId, lineasValidas, usuarioId, cancellationToken);
    }

    // =========================================================
    // EMPAREJAMIENTO AUTOMÁTICO, MANUAL Y DESEMPAREJAMIENTO
    // =========================================================

    public async Task<ResultadoEmparejamientoAutomaticoDto> EmparejarAutomaticoAsync(
        long conciliacionBancariaId,
        EmparejarAutomaticoDto dto,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        if (dto.ToleranciaDias < 0 || dto.ToleranciaDias > 30)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, "La tolerancia de días debe estar entre 0 y 30.");

        await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);

        var (evaluadas, emparejadas, pendientes) = await TesoreriaValidacionHelper.EjecutarEnTransaccionAsync(_context, async ct =>
        {
            var conc = await _context.ConciliacionBancaria
                .Include(c => c.Lineas.Where(l => l.Habilitado))
                .FirstOrDefaultAsync(c => c.ConciliacionBancariaId == conciliacionBancariaId && c.Habilitado, ct)
                ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoEncontrado, $"No existe la conciliación bancaria {conciliacionBancariaId}.");

            ValidarNoCerrada(conc);

            var lineasPendientes = conc.Lineas
                .Where(l => l.Estado == EstadoLineaExtractoBancario.Pendiente)
                .OrderBy(l => l.NumeroLinea)
                .ToList();

            if (lineasPendientes.Count == 0)
            {
                await RecalcularCabeceraConciliacionAsync(conc, usuarioId, ct);
                await _context.SaveChangesAsync(ct);
                return (0, 0, 0);
            }

            var fechaMin = lineasPendientes.Min(l => l.Fecha).AddDays(-dto.ToleranciaDias);
            var fechaMax = lineasPendientes.Max(l => l.Fecha).AddDays(dto.ToleranciaDias);

            var idsVinculadosActivos = await _context.ExtractoBancarioLinea.AsNoTracking()
                .Where(l => l.Habilitado && l.MovimientoBancarioId != null)
                .Select(l => l.MovimientoBancarioId!.Value)
                .ToListAsync(ct);
            var ocupados = idsVinculadosActivos.ToHashSet();

            var candidatos = await _context.MovimientoBancario
                .Where(m => m.Habilitado
                    && m.CuentaBancariaId == conc.CuentaBancariaId
                    && m.Estado != EstadoMovimientoBancario.Anulado
                    && !m.Conciliado
                    && m.FechaOperacion >= fechaMin
                    && m.FechaOperacion <= fechaMax)
                .OrderBy(m => m.FechaOperacion)
                .ThenBy(m => m.MovimientoBancarioId)
                .ToListAsync(ct);

            var disponibles = candidatos
                .Where(m => !ocupados.Contains(m.MovimientoBancarioId))
                .ToList();

            var ahora = DateTime.UtcNow;
            int totalEmparejadas = 0;

            foreach (var linea in lineasPendientes)
            {
                var match = disponibles
                    .Where(m => m.Cargo == linea.Cargo
                        && m.Abono == linea.Abono
                        && string.Equals(NormalizarReferenciaExtracto(m.Referencia), linea.ReferenciaNormalizada, StringComparison.Ordinal)
                        && Math.Abs(linea.Fecha.DayNumber - m.FechaOperacion.DayNumber) <= dto.ToleranciaDias)
                    .OrderBy(m => Math.Abs(linea.Fecha.DayNumber - m.FechaOperacion.DayNumber))
                    .ThenBy(m => m.MovimientoBancarioId)
                    .FirstOrDefault();

                if (match is null)
                    continue;

                disponibles.Remove(match);
                ocupados.Add(match.MovimientoBancarioId);

                linea.MovimientoBancarioId = match.MovimientoBancarioId;
                linea.Estado = EstadoLineaExtractoBancario.Conciliada;
                linea.EsEmparejamientoManual = false;
                linea.FechaEmparejamientoUtc = ahora;
                linea.EmparejadoPorUsuarioId = usuarioId;
                linea.FechaModificacion = ahora;
                linea.ModificadoPorUsuarioId = usuarioId;
                TesoreriaValidacionHelper.AvanzarRowVersionEnMemoria(_context, linea);

                match.Conciliado = true;
                match.FechaModificacion = ahora;
                match.ModificadoPorUsuarioId = usuarioId;
                TesoreriaValidacionHelper.AvanzarRowVersionEnMemoria(_context, match);

                totalEmparejadas++;
            }

            if (conc.Estado == EstadoConciliacionBancaria.Borrador && (totalEmparejadas > 0 || conc.Lineas.Count > 0))
                conc.Estado = EstadoConciliacionBancaria.EnProceso;

            await RecalcularCabeceraConciliacionAsync(conc, usuarioId, ct);
            await _context.SaveChangesAsync(ct);

            var restantes = conc.Lineas.Count(l => l.Estado == EstadoLineaExtractoBancario.Pendiente);
            return (lineasPendientes.Count, totalEmparejadas, restantes);
        }, cancellationToken);

        var detalle = await CargarDetalleAsync(conciliacionBancariaId, cancellationToken);
        return new ResultadoEmparejamientoAutomaticoDto
        {
            ConciliacionBancariaId = conciliacionBancariaId,
            ToleranciaDias = dto.ToleranciaDias,
            LineasEvaluadas = evaluadas,
            LineasEmparejadas = emparejadas,
            LineasPendientesRestantes = pendientes,
            Conciliacion = detalle
        };
    }

    public async Task<ConciliacionBancariaDetalleDto> EmparejarManualAsync(
        long conciliacionBancariaId,
        long extractoBancarioLineaId,
        EmparejarManualLineaDto dto,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);

        try
        {
            await TesoreriaValidacionHelper.EjecutarEnTransaccionAsync(_context, async ct =>
            {
                var conc = await _context.ConciliacionBancaria
                    .Include(c => c.Lineas.Where(l => l.Habilitado))
                    .FirstOrDefaultAsync(c => c.ConciliacionBancariaId == conciliacionBancariaId && c.Habilitado, ct)
                    ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoEncontrado, $"No existe la conciliación bancaria {conciliacionBancariaId}.");

                ValidarNoCerrada(conc);

                var linea = conc.Lineas.FirstOrDefault(l => l.ExtractoBancarioLineaId == extractoBancarioLineaId)
                    ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoEncontrado, $"No existe la línea {extractoBancarioLineaId} en la conciliación {conciliacionBancariaId}.");

                if (linea.Estado == EstadoLineaExtractoBancario.Conciliada || linea.MovimientoBancarioId.HasValue)
                {
                    throw new TesoreriaOperacionException(
                        TipoErrorTesoreria.Conflicto,
                        $"La línea {linea.NumeroLinea} del extracto ya se encuentra conciliada.");
                }

                var mov = await _context.MovimientoBancario
                    .FirstOrDefaultAsync(m => m.MovimientoBancarioId == dto.MovimientoBancarioId && m.Habilitado, ct)
                    ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoEncontrado, $"No existe el movimiento bancario {dto.MovimientoBancarioId}.");

                if (mov.Estado == EstadoMovimientoBancario.Anulado)
                    throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, "No se puede conciliar un movimiento bancario anulado.");

                if (mov.CuentaBancariaId != conc.CuentaBancariaId)
                    throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, "El movimiento bancario pertenece a otra cuenta bancaria.");

                var vinculadoEnOtra = await _context.ExtractoBancarioLinea.AsNoTracking()
                    .AnyAsync(l => l.Habilitado && l.MovimientoBancarioId == mov.MovimientoBancarioId, ct);

                if (mov.Conciliado || vinculadoEnOtra)
                {
                    throw new TesoreriaOperacionException(
                        TipoErrorTesoreria.Conflicto,
                        $"El movimiento bancario {mov.MovimientoBancarioId} ya se encuentra conciliado.");
                }

                if (linea.Cargo != mov.Cargo || linea.Abono != mov.Abono)
                {
                    throw new TesoreriaOperacionException(
                        TipoErrorTesoreria.NoProcesable,
                        $"El monto o sentido de la línea del extracto (Cargo: {linea.Cargo:F2}, Abono: {linea.Abono:F2}) no coincide con el movimiento bancario (Cargo: {mov.Cargo:F2}, Abono: {mov.Abono:F2}).");
                }

                var ahora = DateTime.UtcNow;
                linea.MovimientoBancarioId = mov.MovimientoBancarioId;
                linea.Estado = EstadoLineaExtractoBancario.Conciliada;
                linea.EsEmparejamientoManual = true;
                linea.FechaEmparejamientoUtc = ahora;
                linea.EmparejadoPorUsuarioId = usuarioId;
                linea.FechaModificacion = ahora;
                linea.ModificadoPorUsuarioId = usuarioId;
                TesoreriaValidacionHelper.AvanzarRowVersionEnMemoria(_context, linea);

                mov.Conciliado = true;
                mov.FechaModificacion = ahora;
                mov.ModificadoPorUsuarioId = usuarioId;
                TesoreriaValidacionHelper.AvanzarRowVersionEnMemoria(_context, mov);

                if (conc.Estado == EstadoConciliacionBancaria.Borrador)
                    conc.Estado = EstadoConciliacionBancaria.EnProceso;

                await RecalcularCabeceraConciliacionAsync(conc, usuarioId, ct);
                await _context.SaveChangesAsync(ct);
                return true;
            }, cancellationToken);
        }
        catch (DbUpdateException ex) when (EsErrorDuplicadoUnico(ex))
        {
            throw new TesoreriaOperacionException(
                TipoErrorTesoreria.Conflicto,
                $"El movimiento bancario {dto.MovimientoBancarioId} ya fue conciliado en otra línea activa.");
        }

        return await CargarDetalleAsync(conciliacionBancariaId, cancellationToken);
    }

    public async Task<ConciliacionBancariaDetalleDto> DesemparejarAsync(
        long conciliacionBancariaId,
        long extractoBancarioLineaId,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);

        await TesoreriaValidacionHelper.EjecutarEnTransaccionAsync(_context, async ct =>
        {
            var conc = await _context.ConciliacionBancaria
                .Include(c => c.Lineas.Where(l => l.Habilitado))
                .FirstOrDefaultAsync(c => c.ConciliacionBancariaId == conciliacionBancariaId && c.Habilitado, ct)
                ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoEncontrado, $"No existe la conciliación bancaria {conciliacionBancariaId}.");

            ValidarNoCerrada(conc);

            var linea = conc.Lineas.FirstOrDefault(l => l.ExtractoBancarioLineaId == extractoBancarioLineaId)
                ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoEncontrado, $"No existe la línea {extractoBancarioLineaId} en la conciliación {conciliacionBancariaId}.");

            if (linea.Estado != EstadoLineaExtractoBancario.Conciliada || !linea.MovimientoBancarioId.HasValue)
            {
                throw new TesoreriaOperacionException(
                    TipoErrorTesoreria.Conflicto,
                    $"La línea {linea.NumeroLinea} no se encuentra emparejada.");
            }

            var movimientoId = linea.MovimientoBancarioId.Value;
            var mov = await _context.MovimientoBancario
                .FirstOrDefaultAsync(m => m.MovimientoBancarioId == movimientoId, ct);

            var ahora = DateTime.UtcNow;
            linea.MovimientoBancarioId = null;
            linea.Estado = EstadoLineaExtractoBancario.Pendiente;
            linea.EsEmparejamientoManual = false;
            linea.FechaEmparejamientoUtc = null;
            linea.EmparejadoPorUsuarioId = null;
            linea.FechaModificacion = ahora;
            linea.ModificadoPorUsuarioId = usuarioId;
            TesoreriaValidacionHelper.AvanzarRowVersionEnMemoria(_context, linea);

            if (mov is not null)
            {
                mov.Conciliado = false;
                mov.FechaModificacion = ahora;
                mov.ModificadoPorUsuarioId = usuarioId;
                TesoreriaValidacionHelper.AvanzarRowVersionEnMemoria(_context, mov);
            }

            conc.Estado = EstadoConciliacionBancaria.EnProceso;
            await RecalcularCabeceraConciliacionAsync(conc, usuarioId, ct);
            await _context.SaveChangesAsync(ct);
            return true;
        }, cancellationToken);

        return await CargarDetalleAsync(conciliacionBancariaId, cancellationToken);
    }

    // =========================================================
    // CIERRE CONTROLADO CON CONCURRENCIA OPTIMISTA
    // =========================================================

    public async Task<ConciliacionBancariaDetalleDto> CerrarAsync(
        long conciliacionBancariaId,
        CerrarConciliacionBancariaDto dto,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
        var rvSolicitado = TesoreriaValidacionHelper.DecodificarRowVersion(dto.RowVersion, nameof(dto.RowVersion));

        try
        {
            await TesoreriaValidacionHelper.EjecutarEnTransaccionAsync(_context, async ct =>
            {
                var conc = await _context.ConciliacionBancaria
                    .Include(c => c.Lineas.Where(l => l.Habilitado))
                    .FirstOrDefaultAsync(c => c.ConciliacionBancariaId == conciliacionBancariaId && c.Habilitado, ct)
                    ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoEncontrado, $"No existe la conciliación bancaria {conciliacionBancariaId}.");

                ValidarNoCerrada(conc);
                TesoreriaValidacionHelper.ValidarRowVersion(
                    conc.RowVersion,
                    rvSolicitado,
                    "La conciliación bancaria fue modificada por otro usuario. Actualice antes de cerrar.");

                var ahora = DateTime.UtcNow;
                await RecalcularCabeceraConciliacionAsync(conc, usuarioId, ct);
                conc.Estado = EstadoConciliacionBancaria.Cerrada;
                conc.CerradoPorUsuarioId = usuarioId;
                conc.FechaCierreUtc = ahora;
                if (!string.IsNullOrWhiteSpace(dto.Observacion))
                    conc.Observacion = LimpiarTextoOpcional(dto.Observacion, 500);

                await _context.SaveChangesAsync(ct);
                return true;
            }, cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new TesoreriaOperacionException(
                TipoErrorTesoreria.Conflicto,
                "La conciliación bancaria fue modificada por otro usuario. Actualice antes de cerrar.");
        }

        return await CargarDetalleAsync(conciliacionBancariaId, cancellationToken);
    }

    // =========================================================
    // HELPERS PRIVADOS
    // =========================================================

    private async Task<ConciliacionBancariaDetalleDto> InsertarLineasAsync(
        long conciliacionBancariaId,
        List<ExtractoBancarioLinea> nuevasLineas,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        await TesoreriaValidacionHelper.EjecutarEnTransaccionAsync(_context, async ct =>
        {
            var conc = await _context.ConciliacionBancaria
                .Include(c => c.Lineas.Where(l => l.Habilitado))
                .FirstOrDefaultAsync(c => c.ConciliacionBancariaId == conciliacionBancariaId && c.Habilitado, ct)
                ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoEncontrado, $"No existe la conciliación bancaria {conciliacionBancariaId}.");

            ValidarNoCerrada(conc);

            var ahora = DateTime.UtcNow;
            var siguienteNumero = conc.Lineas.Count == 0 ? 1 : conc.Lineas.Max(l => l.NumeroLinea) + 1;

            foreach (var linea in nuevasLineas)
            {
                linea.ConciliacionBancariaId = conc.ConciliacionBancariaId;
                linea.NumeroLinea = siguienteNumero++;
                linea.Estado = EstadoLineaExtractoBancario.Pendiente;
                linea.FechaCreacion = ahora;
                linea.CreadoPorUsuarioId = usuarioId;
                linea.Habilitado = true;
                linea.RowVersion = TesoreriaValidacionHelper.NuevoRowVersion();
                _context.ExtractoBancarioLinea.Add(linea);
            }

            if (conc.Estado == EstadoConciliacionBancaria.Borrador)
                conc.Estado = EstadoConciliacionBancaria.EnProceso;

            await RecalcularCabeceraConciliacionAsync(conc, usuarioId, ct);
            await _context.SaveChangesAsync(ct);
            return true;
        }, cancellationToken);

        return await CargarDetalleAsync(conciliacionBancariaId, cancellationToken);
    }

    private async Task<ConciliacionBancariaDetalleDto> CargarDetalleAsync(
        long conciliacionBancariaId,
        CancellationToken cancellationToken)
    {
        var conc = await _context.ConciliacionBancaria.AsNoTracking()
            .Include(c => c.CuentaBancaria)
                .ThenInclude(cb => cb.EntidadBancaria)
            .Include(c => c.Lineas.Where(l => l.Habilitado))
            .FirstOrDefaultAsync(c => c.ConciliacionBancariaId == conciliacionBancariaId && c.Habilitado, cancellationToken)
            ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoEncontrado, $"No existe la conciliación bancaria {conciliacionBancariaId}.");

        var finPeriodo = FinDeMes(conc.Anio, conc.Mes);
        var movimientosPendientes = await _context.MovimientoBancario.AsNoTracking()
            .Where(m => m.Habilitado
                && m.CuentaBancariaId == conc.CuentaBancariaId
                && m.Estado != EstadoMovimientoBancario.Anulado
                && m.FechaOperacion <= finPeriodo
                && !m.Conciliado)
            .Select(m => new { m.Cargo, m.Abono })
            .ToListAsync(cancellationToken);

        var saldoLibrosActual = conc.Estado == EstadoConciliacionBancaria.Cerrada
            ? conc.SaldoSegunLibros
            : await CalcularSaldoSegunLibrosAsync(conc.CuentaBancariaId, finPeriodo, cancellationToken);
        var diferenciaActual = decimal.Round(conc.SaldoFinalExtracto - saldoLibrosActual, 2);

        var lineasOrdenadas = conc.Lineas.OrderBy(l => l.NumeroLinea).ToList();
        var totalAbonosExtracto = decimal.Round(lineasOrdenadas.Sum(l => l.Abono), 2);
        var totalCargosExtracto = decimal.Round(lineasOrdenadas.Sum(l => l.Cargo), 2);
        var saldoExtractoCalculado = decimal.Round(conc.SaldoInicialBanco + totalAbonosExtracto - totalCargosExtracto, 2);

        var abonosLibrosEnTransito = decimal.Round(movimientosPendientes.Sum(m => m.Abono), 2);
        var cargosLibrosEnTransito = decimal.Round(movimientosPendientes.Sum(m => m.Cargo), 2);
        var abonosBancoNoReg = decimal.Round(lineasOrdenadas.Where(l => l.Estado == EstadoLineaExtractoBancario.Pendiente).Sum(l => l.Abono), 2);
        var cargosBancoNoReg = decimal.Round(lineasOrdenadas.Where(l => l.Estado == EstadoLineaExtractoBancario.Pendiente).Sum(l => l.Cargo), 2);

        var saldoExtractoAjustado = conc.SaldoFinalExtracto + abonosLibrosEnTransito - cargosLibrosEnTransito;
        var saldoLibrosAjustado = saldoLibrosActual + abonosBancoNoReg - cargosBancoNoReg;

        return new ConciliacionBancariaDetalleDto
        {
            ConciliacionBancariaId = conc.ConciliacionBancariaId,
            Codigo = conc.Codigo,
            CuentaBancariaId = conc.CuentaBancariaId,
            EntidadBancariaNombre = conc.CuentaBancaria.EntidadBancaria?.Nombre ?? string.Empty,
            NumeroCuentaEnmascarado = EnmascararNumeroCuenta(conc.CuentaBancaria.NumeroCuenta),
            MonedaCodigo = conc.CuentaBancaria.MonedaCodigo,
            Anio = conc.Anio,
            Mes = conc.Mes,
            SaldoInicialBanco = conc.SaldoInicialBanco,
            SaldoFinalExtracto = conc.SaldoFinalExtracto,
            SaldoSegunLibros = saldoLibrosActual,
            Diferencia = diferenciaActual,
            TotalAbonosExtracto = totalAbonosExtracto,
            TotalCargosExtracto = totalCargosExtracto,
            SaldoExtractoCalculado = saldoExtractoCalculado,
            AbonosLibrosEnTransito = abonosLibrosEnTransito,
            CargosLibrosEnTransito = cargosLibrosEnTransito,
            AbonosBancoNoRegistrados = abonosBancoNoReg,
            CargosBancoNoRegistrados = cargosBancoNoReg,
            DiferenciaConciliada = decimal.Round(saldoExtractoAjustado - saldoLibrosAjustado, 2),
            Estado = conc.Estado.ToString(),
            Observacion = conc.Observacion,
            CerradoPorUsuarioId = conc.CerradoPorUsuarioId,
            FechaCierreUtc = conc.FechaCierreUtc,
            RowVersion = Convert.ToBase64String(conc.RowVersion),
            Lineas = lineasOrdenadas.Select(MapearLinea).ToList()
        };
    }

    private async Task RecalcularCabeceraConciliacionAsync(
        ConciliacionBancaria conc,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        var finPeriodo = FinDeMes(conc.Anio, conc.Mes);
        conc.SaldoSegunLibros = await CalcularSaldoSegunLibrosAsync(conc.CuentaBancariaId, finPeriodo, cancellationToken);
        conc.Diferencia = decimal.Round(conc.SaldoFinalExtracto - conc.SaldoSegunLibros, 2);
        conc.FechaModificacion = DateTime.UtcNow;
        conc.ModificadoPorUsuarioId = usuarioId;
        TesoreriaValidacionHelper.AvanzarRowVersionEnMemoria(_context, conc);
    }

    private async Task<decimal> CalcularSaldoSegunLibrosAsync(
        int cuentaBancariaId,
        DateOnly finPeriodo,
        CancellationToken cancellationToken)
    {
        var movimientos = await _context.MovimientoBancario.AsNoTracking()
            .Where(m => m.Habilitado
                && m.CuentaBancariaId == cuentaBancariaId
                && m.Estado != EstadoMovimientoBancario.Anulado
                && m.FechaOperacion <= finPeriodo)
            .Select(m => new { m.Abono, m.Cargo })
            .ToListAsync(cancellationToken);

        return decimal.Round(movimientos.Sum(m => m.Abono - m.Cargo), 2);
    }

    private static void ValidarNoCerrada(ConciliacionBancaria conc)
    {
        if (conc.Estado == EstadoConciliacionBancaria.Cerrada)
        {
            throw new TesoreriaOperacionException(
                TipoErrorTesoreria.Conflicto,
                $"La conciliación bancaria '{conc.Codigo}' se encuentra cerrada y no admite modificaciones.");
        }
    }

    private static List<ExtractoBancarioLinea> ValidarYConstruirLineas(List<LineaExtractoEntradaDto> entradas)
    {
        var resultado = new List<ExtractoBancarioLinea>(entradas.Count);

        for (int i = 0; i < entradas.Count; i++)
        {
            var e = entradas[i];
            int fila = i + 1;

            var refLimpia = LimpiarTexto(e.Referencia);
            var refNorm = NormalizarReferenciaExtracto(refLimpia);
            if (string.IsNullOrWhiteSpace(refLimpia) || string.IsNullOrEmpty(refNorm))
                throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, $"Fila {fila}: la referencia es obligatoria y debe contener caracteres alfanuméricos.");
            if (refLimpia.Length > 100)
                throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, $"Fila {fila}: la referencia excede los 100 caracteres.");

            var descLimpia = LimpiarTexto(e.Descripcion);
            if (string.IsNullOrWhiteSpace(descLimpia))
                throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, $"Fila {fila}: la descripción es obligatoria.");
            if (descLimpia.Length > 300)
                throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, $"Fila {fila}: la descripción excede los 300 caracteres.");

            var cargo = decimal.Round(e.Cargo, 2);
            var abono = decimal.Round(e.Abono, 2);

            if (cargo < 0m || abono < 0m)
                throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, $"Fila {fila}: el cargo y abono no pueden ser negativos.");
            if ((cargo > 0m && abono > 0m) || (cargo == 0m && abono == 0m))
                throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, $"Fila {fila}: debe indicar exactamente un importe positivo en Cargo o en Abono.");

            resultado.Add(new ExtractoBancarioLinea
            {
                Fecha = e.Fecha,
                Referencia = refLimpia,
                ReferenciaNormalizada = refNorm,
                Descripcion = descLimpia,
                Cargo = cargo,
                Abono = abono
            });
        }

        return resultado;
    }

    private static List<LineaExtractoEntradaDto> ParsearCsv(string contenidoCsv, bool tieneEncabezado)
    {
        var filasBrutas = contenidoCsv
            .Replace("\r\n", "\n")
            .Replace('\r', '\n')
            .Split('\n')
            .Select(l => l.TrimEnd())
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .ToList();

        if (filasBrutas.Count == 0)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, "El archivo CSV no contiene registros.");

        var delimitador = DetectarDelimitadorCsv(filasBrutas[0]);
        int indiceInicio = 0;

        if (tieneEncabezado)
        {
            var headerCols = DividirFilaCsv(filasBrutas[0], delimitador);
            if (headerCols.Count != 5 || !EsEncabezadoValido(headerCols))
            {
                throw new TesoreriaOperacionException(
                    TipoErrorTesoreria.DatosInvalidos,
                    "El encabezado del CSV es inválido. Se esperan las columnas: Fecha,Referencia,Descripcion,Cargo,Abono.");
            }
            indiceInicio = 1;
        }

        if (indiceInicio >= filasBrutas.Count)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, "El archivo CSV no contiene líneas de detalle después del encabezado.");

        var resultado = new List<LineaExtractoEntradaDto>(filasBrutas.Count - indiceInicio);

        for (int i = indiceInicio; i < filasBrutas.Count; i++)
        {
            int numeroFilaCsv = i + 1;
            var cols = DividirFilaCsv(filasBrutas[i], delimitador);
            if (cols.Count != 5)
            {
                throw new TesoreriaOperacionException(
                    TipoErrorTesoreria.DatosInvalidos,
                    $"Línea CSV {numeroFilaCsv}: se esperaban 5 columnas (Fecha,Referencia,Descripcion,Cargo,Abono) y se recibieron {cols.Count}.");
            }

            if (!DateOnly.TryParseExact(cols[0].Trim(), FormatosFechaCsv, CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha))
            {
                throw new TesoreriaOperacionException(
                    TipoErrorTesoreria.DatosInvalidos,
                    $"Línea CSV {numeroFilaCsv}: fecha inválida '{cols[0].Trim()}'. Use formato yyyy-MM-dd o dd/MM/yyyy.");
            }

            var cargo = ParsearMontoCsv(cols[3], "Cargo", numeroFilaCsv);
            var abono = ParsearMontoCsv(cols[4], "Abono", numeroFilaCsv);

            resultado.Add(new LineaExtractoEntradaDto
            {
                Fecha = fecha,
                Referencia = cols[1].Trim(),
                Descripcion = cols[2].Trim(),
                Cargo = cargo,
                Abono = abono
            });
        }

        return resultado;
    }

    private static decimal ParsearMontoCsv(string raw, string campo, int numeroFilaCsv)
    {
        var limpio = (raw ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(limpio))
            return 0m;

        if (!decimal.TryParse(limpio, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var valor))
        {
            throw new TesoreriaOperacionException(
                TipoErrorTesoreria.DatosInvalidos,
                $"Línea CSV {numeroFilaCsv}: valor inválido en {campo} ('{limpio}').");
        }

        return valor;
    }

    private static char DetectarDelimitadorCsv(string primeraLinea)
    {
        int puntoComa = primeraLinea.Count(c => c == ';');
        int coma = primeraLinea.Count(c => c == ',');
        return puntoComa > coma ? ';' : ',';
    }

    private static List<string> DividirFilaCsv(string linea, char delimitador)
    {
        var columnas = new List<string>();
        var actual = new StringBuilder();
        bool enComillas = false;

        for (int i = 0; i < linea.Length; i++)
        {
            var ch = linea[i];
            if (enComillas)
            {
                if (ch == '"')
                {
                    if (i + 1 < linea.Length && linea[i + 1] == '"')
                    {
                        actual.Append('"');
                        i++;
                    }
                    else
                    {
                        enComillas = false;
                    }
                }
                else
                {
                    actual.Append(ch);
                }
            }
            else if (ch == '"')
            {
                enComillas = true;
            }
            else if (ch == delimitador)
            {
                columnas.Add(actual.ToString());
                actual.Clear();
            }
            else
            {
                actual.Append(ch);
            }
        }

        if (enComillas)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, "Formato CSV inválido: comillas sin cerrar.");

        columnas.Add(actual.ToString());
        return columnas;
    }

    private static bool EsEncabezadoValido(List<string> cols)
    {
        static string Norm(string s) => s.Trim().TrimStart('\uFEFF').ToUpperInvariant()
            .Replace("Ó", "O", StringComparison.Ordinal);

        return Norm(cols[0]) == "FECHA"
            && Norm(cols[1]) == "REFERENCIA"
            && Norm(cols[2]) == "DESCRIPCION"
            && Norm(cols[3]) == "CARGO"
            && Norm(cols[4]) == "ABONO";
    }

    private static DateOnly FinDeMes(int anio, int mes) => new DateOnly(anio, mes, 1).AddMonths(1).AddDays(-1);

    private static string LimpiarTexto(string? texto) =>
        string.Join(" ", (texto ?? string.Empty).Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries));

    private static string? LimpiarTextoOpcional(string? texto, int maxLen)
    {
        if (string.IsNullOrWhiteSpace(texto)) return null;
        var limpia = LimpiarTexto(texto);
        return limpia.Length <= maxLen ? limpia : limpia[..maxLen];
    }

    private static bool EsErrorDuplicadoUnico(DbUpdateException ex)
    {
        if (ex.GetBaseException() is SqlException { Number: 2601 or 2627 })
            return true;
        var msg = ex.InnerException?.Message ?? ex.Message;
        return msg.Contains("UNIQUE constraint failed", StringComparison.OrdinalIgnoreCase);
    }

    private static ConciliacionBancariaResumenDto MapearResumen(ConciliacionBancaria c)
    {
        int conciliadas = c.Lineas.Count(l => l.Estado == EstadoLineaExtractoBancario.Conciliada);
        int pendientes = c.Lineas.Count(l => l.Estado == EstadoLineaExtractoBancario.Pendiente);
        return new ConciliacionBancariaResumenDto
        {
            ConciliacionBancariaId = c.ConciliacionBancariaId,
            Codigo = c.Codigo,
            CuentaBancariaId = c.CuentaBancariaId,
            EntidadBancariaNombre = c.CuentaBancaria?.EntidadBancaria?.Nombre ?? string.Empty,
            NumeroCuentaEnmascarado = EnmascararNumeroCuenta(c.CuentaBancaria?.NumeroCuenta),
            MonedaCodigo = c.CuentaBancaria?.MonedaCodigo ?? string.Empty,
            Anio = c.Anio,
            Mes = c.Mes,
            SaldoInicialBanco = c.SaldoInicialBanco,
            SaldoFinalExtracto = c.SaldoFinalExtracto,
            SaldoSegunLibros = c.SaldoSegunLibros,
            Diferencia = c.Diferencia,
            Estado = c.Estado.ToString(),
            TotalLineas = c.Lineas.Count,
            LineasConciliadas = conciliadas,
            LineasPendientes = pendientes,
            FechaCierreUtc = c.FechaCierreUtc,
            RowVersion = Convert.ToBase64String(c.RowVersion)
        };
    }

    private static ExtractoBancarioLineaDto MapearLinea(ExtractoBancarioLinea l) => new()
    {
        ExtractoBancarioLineaId = l.ExtractoBancarioLineaId,
        NumeroLinea = l.NumeroLinea,
        Fecha = l.Fecha,
        Referencia = l.Referencia,
        ReferenciaNormalizada = l.ReferenciaNormalizada,
        Descripcion = l.Descripcion,
        Cargo = l.Cargo,
        Abono = l.Abono,
        Estado = l.Estado.ToString(),
        MovimientoBancarioId = l.MovimientoBancarioId,
        EsEmparejamientoManual = l.EsEmparejamientoManual,
        FechaEmparejamientoUtc = l.FechaEmparejamientoUtc,
        RowVersion = Convert.ToBase64String(l.RowVersion)
    };

    private static PartidaLibroPendienteDto MapearPartidaLibroPendiente(MovimientoBancario m) => new()
    {
        MovimientoBancarioId = m.MovimientoBancarioId,
        Codigo = m.Codigo,
        SucursalId = m.SucursalId,
        FechaOperacion = m.FechaOperacion,
        FechaValor = m.FechaValor,
        TipoMovimiento = m.TipoMovimiento.ToString(),
        MonedaCodigo = m.MonedaCodigo,
        Cargo = m.Cargo,
        Abono = m.Abono,
        Referencia = m.Referencia,
        ReferenciaNormalizada = NormalizarReferenciaExtracto(m.Referencia),
        Descripcion = m.Descripcion,
        DocumentoOrigenTipo = m.DocumentoOrigenTipo,
        DocumentoOrigenId = m.DocumentoOrigenId
    };
}

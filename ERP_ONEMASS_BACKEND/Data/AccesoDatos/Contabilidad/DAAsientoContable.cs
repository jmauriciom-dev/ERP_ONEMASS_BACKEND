using System.Security.Cryptography;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Pagos;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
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
        NoAutorizado,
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
        private readonly ISucursalScopeService? _sucursalScope;

        public DAAsientoContable(ApplicationDbContext context, ILogger<DAAsientoContable> logger, ISucursalScopeService sucursalScope)
        {
            _context = context;
            _logger = logger;
            _sucursalScope = sucursalScope;
        }

        public DAAsientoContable(ApplicationDbContext context, ILogger<DAAsientoContable> logger)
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

            var rowVersionPagoSolicitado = DecodificarRowVersion(
                solicitud?.RowVersionPagoProveedor,
                nameof(GenerarAsientoPagoProveedorDto.RowVersionPagoProveedor));

            var strategy = _context.Database.CreateExecutionStrategy();

            return await strategy.ExecuteAsync(async () =>
            {
                _context.ChangeTracker.Clear();

                await using var transaction =
                    _context.Database.IsRelational() && _context.Database.CurrentTransaction is null
                        ? await _context.Database.BeginTransactionAsync(cancellationToken)
                        : null;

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
                    await ValidarAlcanceProgramacionAsync(pago.OrdenPago.ProgramacionPagoId, operar: true, cancellationToken);

                    ValidarRowVersion(
                        pago.RowVersion,
                        rowVersionPagoSolicitado,
                        "El pago a proveedor fue modificado por otro proceso. Recargue los datos e intente de nuevo.");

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
                    if (transaction is not null)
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
                    if (transaction is not null) { try { await transaction.RollbackAsync(cancellationToken); } catch { /* ignorar */ } }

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
                    if (transaction is not null) { try { await transaction.RollbackAsync(cancellationToken); } catch { /* ignorar */ } }

                    throw;
                }
                catch
                {
                    if (transaction is not null) { try { await transaction.RollbackAsync(cancellationToken); } catch { /* ignorar */ } }

                    throw;
                }
            });
        }

        // ---------------------------------------------------------
        // Consultas tipadas de lectura
        // ---------------------------------------------------------

        /// <summary>
        /// Obtiene el detalle completo de un asiento contable habilitado.
        /// </summary>
        public async Task<AsientoContableConsultaDto?> ObtenerPorIdAsync(
            long asientoContableId,
            CancellationToken cancellationToken = default)
        {
            if (asientoContableId <= 0)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.DatosInvalidos,
                    "El identificador del asiento contable debe ser mayor que cero.");
            }

            var programacionId = await _context.PagoProveedor
                .Where(x => x.AsientoContableId == asientoContableId && x.Habilitado)
                .Select(x => (long?)x.OrdenPago.ProgramacionPagoId)
                .FirstOrDefaultAsync(cancellationToken);

            if (programacionId.HasValue)
            {
                await ValidarAlcanceProgramacionAsync(programacionId.Value, operar: false, cancellationToken);
            }
            else
            {
                var sucursalAsiento = await _context.AsientoContable
                    .AsNoTracking()
                    .Where(a => a.AsientoContableId == asientoContableId && a.Habilitado)
                    .Select(a => new { a.AsientoContableId, a.SucursalId })
                    .FirstOrDefaultAsync(cancellationToken);
                if (sucursalAsiento is null)
                    return null;
                if (sucursalAsiento.SucursalId.HasValue && _sucursalScope is not null)
                {
                    try
                    {
                        await _sucursalScope.ValidarConsultaSucursalAsync(sucursalAsiento.SucursalId.Value, cancellationToken);
                    }
                    catch (AlcanceSucursalException)
                    {
                        return null;
                    }
                }
            }

            return await ObtenerConsultaInternoAsync(asientoContableId, cancellationToken);
        }

        /// <summary>
        /// Consulta paginada de asientos contables con filtros por ejercicio, período,
        /// rango de fechas, estado, tipo de operación, número de asiento y sucursal.
        /// </summary>
        public async Task<AsientoContablePaginadoDto> ListarPaginadoAsync(
            AsientoContableFiltroDto filtro,
            CancellationToken cancellationToken = default)
        {
            var pagina = Math.Max(1, filtro.Pagina);
            var tamano = Math.Clamp(filtro.TamanoPagina <= 0 ? 20 : filtro.TamanoPagina, 1, 200);

            DateOnly? desde = filtro.FechaDesde;
            DateOnly? hasta = filtro.FechaHasta;

            if (filtro.Ejercicio.HasValue)
            {
                if (filtro.Ejercicio.Value < 2000 || filtro.Ejercicio.Value > 2100)
                    throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El ejercicio debe estar entre 2000 y 2100.");
                var iniEj = new DateOnly(filtro.Ejercicio.Value, 1, 1);
                var finEj = new DateOnly(filtro.Ejercicio.Value, 12, 31);
                desde = desde.HasValue && desde.Value > iniEj ? desde.Value : iniEj;
                hasta = hasta.HasValue && hasta.Value < finEj ? hasta.Value : finEj;
            }

            if (!string.IsNullOrWhiteSpace(filtro.Periodo))
            {
                var parts = filtro.Periodo.Trim().Split('-', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length != 2 ||
                    !int.TryParse(parts[0], out var anioP) ||
                    !int.TryParse(parts[1], out var mesP) ||
                    anioP < 2000 || anioP > 2100 || mesP < 1 || mesP > 12)
                {
                    throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El parámetro periodo debe tener formato YYYY-MM.");
                }
                var iniP = new DateOnly(anioP, mesP, 1);
                var finP = iniP.AddMonths(1).AddDays(-1);
                desde = desde.HasValue && desde.Value > iniP ? desde.Value : iniP;
                hasta = hasta.HasValue && hasta.Value < finP ? hasta.Value : finP;
            }

            if (desde.HasValue && hasta.HasValue && desde.Value > hasta.Value)
                throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "FechaDesde no puede ser mayor que FechaHasta.");

            EstadoAsientoContable? estadoFiltro = null;
            if (!string.IsNullOrWhiteSpace(filtro.Estado))
            {
                if (!Enum.TryParse<EstadoAsientoContable>(filtro.Estado.Trim(), true, out var est))
                    throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, $"Estado de asiento contable inválido: '{filtro.Estado}'.");
                estadoFiltro = est;
            }

            if (filtro.SucursalId.HasValue && _sucursalScope is not null)
                await _sucursalScope.ValidarConsultaSucursalAsync(filtro.SucursalId.Value, cancellationToken);

            var query = _context.AsientoContable
                .AsNoTracking()
                .Where(a => a.Habilitado);

            if (_sucursalScope is not null)
            {
                var alcance = await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
                if (!alcance.AlcanceGlobalConsulta)
                {
                    var permitidas = alcance.SucursalesConsultaIds;
                    var pagosPermitidos = _context.PagoProveedor
                        .Where(p => p.Habilitado && p.AsientoContableId != null)
                        .Where(p => _context.ProgramacionPagoDetalle
                            .Where(pd => pd.ProgramacionPagoId == p.OrdenPago.ProgramacionPagoId)
                            .Select(pd => pd.CuentaPorPagar.ComprobanteProveedor.Recepcion == null
                                ? (int?)null
                                : pd.CuentaPorPagar.ComprobanteProveedor.Recepcion.SucursalId)
                            .Any(sid => sid != null && permitidas.Contains(sid.Value)))
                        .Select(p => p.AsientoContableId!.Value);

                    query = query.Where(a =>
                        (a.SucursalId != null && permitidas.Contains(a.SucursalId.Value)) ||
                        pagosPermitidos.Contains(a.AsientoContableId));
                }
            }

            if (desde.HasValue)
                query = query.Where(a => a.FechaContable >= desde.Value);
            if (hasta.HasValue)
                query = query.Where(a => a.FechaContable <= hasta.Value);
            if (estadoFiltro.HasValue)
                query = query.Where(a => a.Estado == estadoFiltro.Value);
            if (!string.IsNullOrWhiteSpace(filtro.TipoOperacion))
            {
                var tipoOp = filtro.TipoOperacion.Trim().ToUpperInvariant();
                query = query.Where(a => a.TipoOperacionCodigo == tipoOp);
            }
            if (!string.IsNullOrWhiteSpace(filtro.NumeroAsiento))
            {
                var num = filtro.NumeroAsiento.Trim();
                query = query.Where(a => a.NumeroAsiento.Contains(num));
            }
            if (filtro.SucursalId.HasValue)
            {
                var sid = filtro.SucursalId.Value;
                query = query.Where(a =>
                    a.SucursalId == sid ||
                    a.Detalles.Any(d => d.SucursalId == sid) ||
                    _context.PagoProveedor.Any(p =>
                        p.Habilitado && p.AsientoContableId == a.AsientoContableId &&
                        _context.ProgramacionPagoDetalle.Any(pd =>
                            pd.ProgramacionPagoId == p.OrdenPago.ProgramacionPagoId &&
                            pd.CuentaPorPagar.ComprobanteProveedor.Recepcion != null &&
                            pd.CuentaPorPagar.ComprobanteProveedor.Recepcion.SucursalId == sid)));
            }

            var totalRegistros = await query.CountAsync(cancellationToken);
            var totalDebeConsulta = totalRegistros == 0 ? 0m : await query.SumAsync(a => a.TotalDebe, cancellationToken);
            var totalHaberConsulta = totalRegistros == 0 ? 0m : await query.SumAsync(a => a.TotalHaber, cancellationToken);

            var asientos = await query
                .AsSplitQuery()
                .Include(a => a.AsientoReversado)
                .Include(a => a.Detalles)
                    .ThenInclude(d => d.CuentaContable)
                .Include(a => a.Detalles)
                    .ThenInclude(d => d.CentroCosto)
                .OrderByDescending(a => a.FechaContable)
                .ThenByDescending(a => a.AsientoContableId)
                .Skip((pagina - 1) * tamano)
                .Take(tamano)
                .ToListAsync(cancellationToken);

            var idsPagina = asientos.Select(a => a.AsientoContableId).ToList();
            var creadorIds = asientos
                .Where(a => a.CreadoPorUsuarioId.HasValue)
                .Select(a => a.CreadoPorUsuarioId!.Value)
                .Distinct()
                .ToList();

            var creadores = creadorIds.Count == 0
                ? new Dictionary<int, string>()
                : await _context.Usuario.AsNoTracking()
                    .Where(u => creadorIds.Contains(u.UsuarioId))
                    .ToDictionaryAsync(u => u.UsuarioId, u => (u.Nombre + " " + u.Apellidos).Trim(), cancellationToken);

            var pagos = idsPagina.Count == 0
                ? new Dictionary<long, (long PagoProveedorId, long OrdenPagoId, string? ReferenciaBancaria)>()
                : (await _context.PagoProveedor.AsNoTracking()
                    .Where(p => p.Habilitado && p.AsientoContableId != null && idsPagina.Contains(p.AsientoContableId.Value))
                    .Select(p => new { AsientoId = p.AsientoContableId!.Value, p.PagoProveedorId, p.OrdenPagoId, p.ReferenciaBancaria })
                    .ToListAsync(cancellationToken))
                    .GroupBy(x => x.AsientoId)
                    .ToDictionary(g => g.Key, g => (
                        PagoProveedorId: g.First().PagoProveedorId,
                        OrdenPagoId: g.First().OrdenPagoId,
                        ReferenciaBancaria: (string?)g.First().ReferenciaBancaria));

            var reversiones = idsPagina.Count == 0
                ? new Dictionary<long, (long AsientoId, string NumeroAsiento)>()
                : (await _context.AsientoContable.AsNoTracking()
                    .Where(r => r.Habilitado && r.AsientoReversadoId != null && idsPagina.Contains(r.AsientoReversadoId.Value))
                    .Select(r => new { OriginalId = r.AsientoReversadoId!.Value, r.AsientoContableId, r.NumeroAsiento })
                    .ToListAsync(cancellationToken))
                    .GroupBy(x => x.OriginalId)
                    .ToDictionary(g => g.Key, g => (
                        AsientoId: g.First().AsientoContableId,
                        NumeroAsiento: g.First().NumeroAsiento));

            var items = asientos.Select(a =>
            {
                creadores.TryGetValue(a.CreadoPorUsuarioId ?? -1, out var creador);
                pagos.TryGetValue(a.AsientoContableId, out var pagoInfo);
                var tieneRev = reversiones.TryGetValue(a.AsientoContableId, out var revInfo);
                return ConstruirConsultaDto(
                    a,
                    creador,
                    pagoInfo.PagoProveedorId == 0 ? null : pagoInfo.PagoProveedorId,
                    pagoInfo.OrdenPagoId == 0 ? null : pagoInfo.OrdenPagoId,
                    pagoInfo.ReferenciaBancaria,
                    tieneRev ? revInfo.AsientoId : null,
                    tieneRev ? revInfo.NumeroAsiento : null);
            }).ToList();

            var totalPaginas = totalRegistros == 0 ? 0 : (int)Math.Ceiling(totalRegistros / (double)tamano);

            return new AsientoContablePaginadoDto(
                Pagina: pagina,
                TamanoPagina: tamano,
                TotalRegistros: totalRegistros,
                TotalPaginas: totalPaginas,
                TotalDebeConsulta: totalDebeConsulta,
                TotalHaberConsulta: totalHaberConsulta,
                Items: items);
        }

        /// <summary>
        /// Obtiene el asiento contable asociado a un PagoProveedor habilitado,
        /// reutilizando la proyección común de detalle de asiento.
        /// </summary>
        public async Task<AsientoContableConsultaDto> ObtenerPorPagoProveedorIdAsync(
            long pagoProveedorId,
            CancellationToken cancellationToken = default)
        {
            if (pagoProveedorId <= 0)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.DatosInvalidos,
                    "El identificador del pago a proveedor debe ser mayor que cero.");
            }

            var pago = await _context.PagoProveedor
                .AsNoTracking()
                .Where(p => p.PagoProveedorId == pagoProveedorId && p.Habilitado)
                .Select(p => new { p.PagoProveedorId, p.AsientoContableId })
                .FirstOrDefaultAsync(cancellationToken);

            if (pago is null)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.NoEncontrado,
                    "Pago a proveedor no encontrado.");
            }
            var programacionId = await _context.PagoProveedor
                .Where(x => x.PagoProveedorId == pagoProveedorId)
                .Select(x => x.OrdenPago.ProgramacionPagoId)
                .FirstAsync(cancellationToken);
            await ValidarAlcanceProgramacionAsync(programacionId, operar: false, cancellationToken);

            if (!pago.AsientoContableId.HasValue)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.NoEncontrado,
                    "El pago a proveedor todavía no tiene un asiento contable generado.");
            }

            var asiento = await ObtenerConsultaInternoAsync(pago.AsientoContableId.Value, cancellationToken);
            if (asiento is null)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.NoEncontrado,
                    "El asiento contable asociado no fue encontrado o está inhabilitado.");
            }

            return asiento;
        }

        // ---------------------------------------------------------
        // ContabilizarAsync (Propuesto -> Contabilizado)
        // ---------------------------------------------------------

        /// <summary>
        /// Contabiliza de forma idempotente un AsientoContable en estado Propuesto.
        /// No modifica importes, detalles, fecha contable ni cuentas; únicamente
        /// cambia Estado a Contabilizado y registra FechaModificacion y ModificadoPorUsuarioId.
        /// </summary>
        public Task<ContabilizarAsientoRespuestaDto> ContabilizarAsync(
            long asientoContableId,
            int usuarioId,
            ContabilizarAsientoDto? solicitud,
            CancellationToken cancellationToken = default) =>
            ContabilizarAsync(asientoContableId, usuarioId, solicitud, esContadorGeneral: true, cancellationToken);

        public async Task<ContabilizarAsientoRespuestaDto> ContabilizarAsync(
            long asientoContableId,
            int usuarioId,
            ContabilizarAsientoDto? solicitud,
            bool esContadorGeneral,
            CancellationToken cancellationToken = default)
        {
            if (asientoContableId <= 0)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.DatosInvalidos,
                    "El identificador del asiento contable debe ser mayor que cero.");
            }

            if (usuarioId <= 0)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.DatosInvalidos,
                    "El usuario autenticado no posee un identificador válido.");
            }

            var rowVersionSolicitado = DecodificarRowVersion(
                solicitud?.RowVersion,
                nameof(ContabilizarAsientoDto.RowVersion));

            var strategy = _context.Database.CreateExecutionStrategy();

            return await strategy.ExecuteAsync(async () =>
            {
                _context.ChangeTracker.Clear();

                await using var transaction =
                    _context.Database.IsRelational() && _context.Database.CurrentTransaction is null
                        ? await _context.Database.BeginTransactionAsync(cancellationToken)
                        : null;

                try
                {
                    var asiento = await _context.AsientoContable
                        .Include(a => a.Detalles)
                            .ThenInclude(d => d.CuentaContable)
                        .FirstOrDefaultAsync(a => a.AsientoContableId == asientoContableId, cancellationToken);

                    if (asiento is null || !asiento.Habilitado)
                    {
                        throw new AsientoContableException(
                            TipoErrorAsientoContable.NoEncontrado,
                            "Asiento contable no encontrado o inhabilitado.");
                    }
                    var esPagoProveedor = string.Equals(asiento.TipoOperacionCodigo, TipoOperacionPagoProveedor, StringComparison.Ordinal);
                    if (esPagoProveedor)
                    {
                        var programacionId = await _context.PagoProveedor
                            .Where(x => x.AsientoContableId == asientoContableId && x.Habilitado)
                            .Select(x => (long?)x.OrdenPago.ProgramacionPagoId)
                            .FirstOrDefaultAsync(cancellationToken);
                        if (!programacionId.HasValue)
                            throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, "Asiento contable no encontrado o inhabilitado.");
                        await ValidarAlcanceProgramacionAsync(programacionId.Value, operar: true, cancellationToken);
                    }
                    else if (asiento.SucursalId.HasValue && _sucursalScope is not null)
                    {
                        await _sucursalScope.ValidarOperacionSucursalAsync(asiento.SucursalId.Value, cancellationToken);
                    }

                    ValidarRowVersion(
                        asiento.RowVersion,
                        rowVersionSolicitado,
                        "El asiento contable fue modificado por otro proceso. Recargue los datos e intente de nuevo.");

                    if (string.Equals(asiento.TipoOperacionCodigo, "CIERRE_EJERCICIO", StringComparison.Ordinal) &&
                        !esContadorGeneral)
                    {
                        throw new AsientoContableException(
                            TipoErrorAsientoContable.NoAutorizado,
                            "Solo CONTADOR_GENERAL puede contabilizar el asiento de cierre del ejercicio.");
                    }

                    if (esPagoProveedor)
                    {
                        var ejecutadoPorMismoUsuario = await _context.PagoProveedor
                            .AnyAsync(x => x.AsientoContableId == asientoContableId && x.OrdenPago.UsuarioEjecutorId == usuarioId, cancellationToken);
                        if (ejecutadoPorMismoUsuario)
                            throw new AsientoContableException(TipoErrorAsientoContable.NoAutorizado, "El usuario que ejecutó el pago no puede contabilizar su asiento.");
                    }

                    if (string.Equals(asiento.TipoOperacionCodigo, DAParametrizacionContable.CobranzaCliente, StringComparison.Ordinal))
                    {
                        var cobranzaOperadaPorMismoUsuario = await _context.CobranzaCliente
                            .AnyAsync(c =>
                                (c.AsientoContableId == asientoContableId ||
                                 (asiento.TipoDocumentoOrigen == "COBRANZA_CLIENTE" && asiento.DocumentoOrigenId == c.CobranzaClienteId)) &&
                                (c.ConfirmadoPorUsuarioId == usuarioId ||
                                 c.AplicadoPorUsuarioId == usuarioId ||
                                 c.Aplicaciones.Any(a => a.CreadoPorUsuarioId == usuarioId)),
                                cancellationToken);
                        if (cobranzaOperadaPorMismoUsuario)
                        {
                            throw new AsientoContableException(
                                TipoErrorAsientoContable.NoAutorizado,
                                "El usuario que confirmó o aplicó la cobranza no puede contabilizar su asiento.");
                        }
                    }

                    // SoD Fase 3: quien confirma ingreso, ejecuta egreso, ejecuta transferencia o rinde/repone fondo no contabiliza el mismo movimiento
                    if (string.Equals(asiento.TipoOperacionCodigo, DAParametrizacionContable.IngresoTesoreria, StringComparison.Ordinal))
                    {
                        var mismoActor = await _context.IngresoTesoreria.AnyAsync(i =>
                            (i.AsientoContableId == asientoContableId || (asiento.TipoDocumentoOrigen == "INGRESO_TESORERIA" && asiento.DocumentoOrigenId == i.IngresoTesoreriaId)) &&
                            i.ConfirmadoPorUsuarioId == usuarioId, cancellationToken);
                        if (mismoActor)
                            throw new AsientoContableException(TipoErrorAsientoContable.NoAutorizado, "El usuario que confirmó el ingreso no puede contabilizar su asiento.");
                    }

                    if (string.Equals(asiento.TipoOperacionCodigo, DAParametrizacionContable.EgresoTesoreria, StringComparison.Ordinal))
                    {
                        var mismoActor = await _context.EgresoTesoreria.AnyAsync(e =>
                            (e.AsientoContableId == asientoContableId || (asiento.TipoDocumentoOrigen == "EGRESO_TESORERIA" && asiento.DocumentoOrigenId == e.EgresoTesoreriaId)) &&
                            e.EjecutadoPorUsuarioId == usuarioId, cancellationToken);
                        if (mismoActor)
                            throw new AsientoContableException(TipoErrorAsientoContable.NoAutorizado, "El usuario que ejecutó el egreso no puede contabilizar su asiento.");
                    }

                    if (string.Equals(asiento.TipoOperacionCodigo, DAParametrizacionContable.TransferenciaBancaria, StringComparison.Ordinal))
                    {
                        var mismoActor = await _context.TransferenciaBancaria.AnyAsync(t =>
                            (t.AsientoContableId == asientoContableId || (asiento.TipoDocumentoOrigen == "TRANSFERENCIA_BANCARIA" && asiento.DocumentoOrigenId == t.TransferenciaBancariaId)) &&
                            t.EjecutadoPorUsuarioId == usuarioId, cancellationToken);
                        if (mismoActor)
                            throw new AsientoContableException(TipoErrorAsientoContable.NoAutorizado, "El usuario que ejecutó la transferencia bancaria no puede contabilizar su asiento.");
                    }

                    if (string.Equals(asiento.TipoOperacionCodigo, DAParametrizacionContable.RendicionFondoFijo, StringComparison.Ordinal))
                    {
                        var mismoActor = await _context.RendicionFondoFijo.AnyAsync(r =>
                            (r.AsientoContableId == asientoContableId || (asiento.TipoDocumentoOrigen == "RENDICION_FONDO_FIJO" && asiento.DocumentoOrigenId == r.RendicionFondoFijoId)) &&
                            r.ResponsableUsuarioId == usuarioId, cancellationToken);
                        if (mismoActor)
                            throw new AsientoContableException(TipoErrorAsientoContable.NoAutorizado, "El responsable que registró la rendición no puede contabilizar su asiento.");
                    }

                    if (string.Equals(asiento.TipoOperacionCodigo, DAParametrizacionContable.ReposicionFondoFijo, StringComparison.Ordinal))
                    {
                        var mismoActor = await _context.ReposicionFondoFijo.AnyAsync(rp =>
                            (rp.AsientoContableId == asientoContableId || (asiento.TipoDocumentoOrigen == "REPOSICION_FONDO_FIJO" && asiento.DocumentoOrigenId == rp.ReposicionFondoFijoId)) &&
                            rp.EjecutadoPorUsuarioId == usuarioId, cancellationToken);
                        if (mismoActor)
                            throw new AsientoContableException(TipoErrorAsientoContable.NoAutorizado, "El usuario que ejecutó la reposición de fondo fijo no puede contabilizar su asiento.");
                    }

                    if (asiento.Estado != EstadoAsientoContable.Propuesto &&
                        asiento.Estado != EstadoAsientoContable.Contabilizado)
                    {
                        throw new AsientoContableException(
                            TipoErrorAsientoContable.Conflicto,
                            $"No se puede contabilizar un asiento en estado {asiento.Estado}. Solo se admite la transición Propuesto -> Contabilizado.");
                    }

                    // Validar todas las precondiciones contables, periodo y respaldo de pago
                    // tanto en Propuesto como en la verificación de consistencia idempotente.
                    await ValidarAsientoParaContabilizarAsync(asiento, cancellationToken);

                    var detallesOrdenados = asiento.Detalles
                        .OrderByDescending(d => d.Debe)
                        .ThenBy(d => d.AsientoContableDetalleId)
                        .Select(d => MapearDetalle(d, d.CuentaContable))
                        .ToList();

                    if (asiento.Estado == EstadoAsientoContable.Contabilizado)
                    {
                        if (transaction is not null)
                await transaction.RollbackAsync(cancellationToken);

                        return new ContabilizarAsientoRespuestaDto(
                            AsientoContableId:      asiento.AsientoContableId,
                            NumeroAsiento:          asiento.NumeroAsiento,
                            FechaContable:          asiento.FechaContable,
                            TipoOperacionCodigo:    asiento.TipoOperacionCodigo,
                            MonedaCodigo:           asiento.MonedaCodigo,
                            Glosa:                  asiento.Glosa,
                            TotalDebe:              asiento.TotalDebe,
                            TotalHaber:             asiento.TotalHaber,
                            Estado:                 asiento.Estado.ToString(),
                            FechaModificacion:      asiento.FechaModificacion,
                            RowVersion:             Convert.ToBase64String(asiento.RowVersion),
                            TipoResultado:          "EXISTENTE",
                            Mensaje:                "El asiento contable ya se encontraba contabilizado.",
                            Detalles:               detallesOrdenados);
                    }

                    // Propuesto -> Contabilizado (auditoría temporal vía FechaModificacion / ModificadoPorUsuarioId)
                    var ahoraContabilizacion = DateTime.UtcNow;
                    asiento.Estado = EstadoAsientoContable.Contabilizado;
                    asiento.FechaModificacion = ahoraContabilizacion;
                    asiento.ModificadoPorUsuarioId = usuarioId;

                    await SincronizarEstadoOrigenFase3AlContabilizarAsync(asiento, usuarioId, ahoraContabilizacion, cancellationToken);

                    await _context.SaveChangesAsync(cancellationToken);
                    if (transaction is not null)
                        await transaction.CommitAsync(cancellationToken);

                    _logger.LogInformation(
                        "AsientoContable {AsientoContableId} ({NumeroAsiento}) contabilizado por Usuario {UsuarioId}.",
                        asiento.AsientoContableId,
                        asiento.NumeroAsiento,
                        usuarioId);

                    return new ContabilizarAsientoRespuestaDto(
                        AsientoContableId:      asiento.AsientoContableId,
                        NumeroAsiento:          asiento.NumeroAsiento,
                        FechaContable:          asiento.FechaContable,
                        TipoOperacionCodigo:    asiento.TipoOperacionCodigo,
                        MonedaCodigo:           asiento.MonedaCodigo,
                        Glosa:                  asiento.Glosa,
                        TotalDebe:              asiento.TotalDebe,
                        TotalHaber:             asiento.TotalHaber,
                        Estado:                 asiento.Estado.ToString(),
                        FechaModificacion:      asiento.FechaModificacion,
                        RowVersion:             Convert.ToBase64String(asiento.RowVersion),
                        TipoResultado:          "CONTABILIZADO",
                        Mensaje:                "Asiento contable contabilizado exitosamente.",
                        Detalles:               detallesOrdenados);
                }
                catch (DbUpdateConcurrencyException ex)
                {
                    if (transaction is not null) { try { await transaction.RollbackAsync(cancellationToken); } catch { /* ignorar */ } }

                    _logger.LogWarning(
                        ex,
                        "Conflicto de concurrencia al contabilizar AsientoContable {AsientoContableId}.",
                        asientoContableId);

                    throw new AsientoContableException(
                        TipoErrorAsientoContable.Conflicto,
                        "El asiento contable fue modificado concurrentemente por otro proceso. Recargue los datos e intente de nuevo.");
                }
                catch (AsientoContableException)
                {
                    if (transaction is not null) { try { await transaction.RollbackAsync(cancellationToken); } catch { /* ignorar */ } }

                    throw;
                }
                catch
                {
                    if (transaction is not null) { try { await transaction.RollbackAsync(cancellationToken); } catch { /* ignorar */ } }

                    throw;
                }
            });
        }

        // ---------------------------------------------------------
        // Validación e idempotencia
        // ---------------------------------------------------------

        private async Task<GenerarAsientoPagoRespuestaDto> ResolverIdempotenciaAsync(
            PagoProveedor pago,
            Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? transaction,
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

            if (transaction is not null)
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

        private async Task ValidarPrecondicionesCierreEjercicioParaContabilizarAsync(
            AsientoContable asiento,
            CancellationToken cancellationToken)
        {
            var anio = asiento.FechaContable.Year;
            var periodosEjercicio = await _context.PeriodoContable
                .AsNoTracking()
                .Where(p => p.Habilitado && p.Anio == anio)
                .ToListAsync(cancellationToken);

            if (periodosEjercicio.Count == 0)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.NoEncontrado,
                    $"No existen periodos contables habilitados para el ejercicio {anio}.");
            }

            if (periodosEjercicio.Any(p => p.Estado == EstadoPeriodoContable.Abierto))
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.Conflicto,
                    $"No se puede contabilizar el asiento de cierre del ejercicio {anio} mientras existan periodos contables abiertos.");
            }

            var iniEj = new DateOnly(anio, 1, 1);
            var finEj = new DateOnly(anio, 12, 31);
            var tieneOtrosPropuestos = await _context.AsientoContable
                .AsNoTracking()
                .AnyAsync(a => a.Habilitado
                    && a.AsientoContableId != asiento.AsientoContableId
                    && a.FechaContable >= iniEj
                    && a.FechaContable <= finEj
                    && a.Estado == EstadoAsientoContable.Propuesto, cancellationToken);

            if (tieneOtrosPropuestos)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.Conflicto,
                    $"No se puede contabilizar el asiento de cierre del ejercicio {anio} porque existen otros asientos pendientes en estado Propuesto.");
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

        private async Task ValidarAlcanceProgramacionAsync(long programacionId, bool operar, CancellationToken cancellationToken)
        {
            if (_sucursalScope is null) return;
            var sucursales = await _context.ProgramacionPagoDetalle
                .Where(x => x.ProgramacionPagoId == programacionId)
                .Select(x => x.CuentaPorPagar.ComprobanteProveedor.Recepcion == null ? (int?)null : x.CuentaPorPagar.ComprobanteProveedor.Recepcion.SucursalId)
                .Distinct().ToListAsync(cancellationToken);
            if (sucursales.Count != 1 || !sucursales[0].HasValue)
                throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, "El asiento contable no existe o está fuera del alcance.");
            try
            {
                if (operar) await _sucursalScope.ValidarOperacionSucursalAsync(sucursales[0].GetValueOrDefault(), cancellationToken);
                else await _sucursalScope.ValidarConsultaSucursalAsync(sucursales[0].GetValueOrDefault(), cancellationToken);
            }
            catch (AlcanceSucursalException)
            {
                throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, "El asiento contable no existe o está fuera del alcance.");
            }
        }

        private async Task<AsientoContableConsultaDto?> ObtenerConsultaInternoAsync(
            long asientoContableId,
            CancellationToken cancellationToken)
        {
            var asiento = await _context.AsientoContable
                .AsNoTracking()
                .Include(a => a.AsientoReversado)
                .Include(a => a.Detalles)
                    .ThenInclude(d => d.CuentaContable)
                .Include(a => a.Detalles)
                    .ThenInclude(d => d.CentroCosto)
                .FirstOrDefaultAsync(
                    a => a.AsientoContableId == asientoContableId && a.Habilitado,
                    cancellationToken);

            if (asiento is null)
            {
                return null;
            }

            string? nombreCreador = null;
            if (asiento.CreadoPorUsuarioId.HasValue)
            {
                nombreCreador = await _context.Usuario
                    .AsNoTracking()
                    .Where(u => u.UsuarioId == asiento.CreadoPorUsuarioId.Value)
                    .Select(u => (u.Nombre + " " + u.Apellidos).Trim())
                    .FirstOrDefaultAsync(cancellationToken);
            }

            var pagoVinculado = await _context.PagoProveedor
                .AsNoTracking()
                .Where(p => p.AsientoContableId == asiento.AsientoContableId && p.Habilitado)
                .Select(p => new
                {
                    p.PagoProveedorId,
                    p.OrdenPagoId,
                    p.ReferenciaBancaria
                })
                .FirstOrDefaultAsync(cancellationToken);

            var asientoReversion = await _context.AsientoContable
                .AsNoTracking()
                .Where(r => r.AsientoReversadoId == asiento.AsientoContableId && r.Habilitado)
                .Select(r => new { r.AsientoContableId, r.NumeroAsiento })
                .FirstOrDefaultAsync(cancellationToken);

            return ConstruirConsultaDto(
                asiento,
                nombreCreador,
                pagoVinculado?.PagoProveedorId,
                pagoVinculado?.OrdenPagoId,
                pagoVinculado?.ReferenciaBancaria,
                asientoReversion?.AsientoContableId,
                asientoReversion?.NumeroAsiento);
        }

        private static AsientoContableConsultaDto ConstruirConsultaDto(
            AsientoContable asiento,
            string? nombreCreador,
            long? pagoProveedorId,
            long? ordenPagoId,
            string? referenciaBancaria,
            long? asientoReversionId,
            string? numeroAsientoReversion)
        {
            var detallesDto = asiento.Detalles
                .OrderByDescending(d => d.Debe)
                .ThenBy(d => d.AsientoContableDetalleId)
                .Select(d => new AsientoContableConsultaDetalleDto(
                    AsientoContableDetalleId: d.AsientoContableDetalleId,
                    CuentaContableId:         d.CuentaContableId,
                    CodigoCuenta:             d.CuentaContable?.Codigo ?? string.Empty,
                    NombreCuenta:             d.CuentaContable?.Nombre ?? string.Empty,
                    NaturalezaCodigo:         d.CuentaContable?.NaturalezaCodigo ?? string.Empty,
                    CentroCostoId:            d.CentroCostoId,
                    CodigoCentroCosto:        d.CentroCosto?.Codigo,
                    NombreCentroCosto:        d.CentroCosto?.Nombre,
                    Debe:                     d.Debe,
                    Haber:                    d.Haber,
                    Referencia:               d.Referencia,
                    SucursalId:               d.SucursalId
                ))
                .ToList();

            return new AsientoContableConsultaDto(
                AsientoContableId:      asiento.AsientoContableId,
                NumeroAsiento:          asiento.NumeroAsiento,
                FechaContable:          asiento.FechaContable,
                TipoOperacionCodigo:    asiento.TipoOperacionCodigo,
                MonedaCodigo:           asiento.MonedaCodigo,
                Glosa:                  asiento.Glosa,
                TotalDebe:              asiento.TotalDebe,
                TotalHaber:             asiento.TotalHaber,
                Estado:                 asiento.Estado.ToString(),
                FechaCreacion:          asiento.FechaCreacion,
                Creador:                nombreCreador,
                FechaModificacion:      asiento.FechaModificacion,
                Habilitado:             asiento.Habilitado,
                RowVersion:             Convert.ToBase64String(asiento.RowVersion),
                PagoProveedorId:        pagoProveedorId,
                OrdenPagoId:            ordenPagoId,
                ReferenciaBancaria:     referenciaBancaria,
                Detalles:               detallesDto,
                TipoCambio:             asiento.TipoCambio,
                PeriodoContableId:      asiento.PeriodoContableId,
                SucursalId:             asiento.SucursalId,
                CreadoPorUsuarioId:     asiento.CreadoPorUsuarioId,
                ModificadoPorUsuarioId: asiento.ModificadoPorUsuarioId,
                AsientoReversadoId:     asiento.AsientoReversadoId,
                NumeroAsientoReversado: asiento.AsientoReversado?.NumeroAsiento,
                AsientoReversionId:     asientoReversionId,
                NumeroAsientoReversion: numeroAsientoReversion);
        }

        private async Task SincronizarEstadoOrigenFase3AlContabilizarAsync(
            AsientoContable asiento,
            int usuarioId,
            DateTime ahoraUtc,
            CancellationToken cancellationToken)
        {
            if (string.Equals(asiento.TipoOperacionCodigo, DAParametrizacionContable.IngresoTesoreria, StringComparison.Ordinal))
            {
                var ing = await _context.IngresoTesoreria.FirstOrDefaultAsync(
                    x => x.AsientoContableId == asiento.AsientoContableId && x.Habilitado, cancellationToken);
                if (ing is not null && ing.Estado == EstadoIngresoTesoreria.Confirmado)
                {
                    ing.Estado = EstadoIngresoTesoreria.Contabilizado;
                    ing.ModificadoPorUsuarioId = usuarioId;
                    ing.FechaModificacion = ahoraUtc;
                }
            }
            else if (string.Equals(asiento.TipoOperacionCodigo, DAParametrizacionContable.EgresoTesoreria, StringComparison.Ordinal))
            {
                var egr = await _context.EgresoTesoreria.FirstOrDefaultAsync(
                    x => x.AsientoContableId == asiento.AsientoContableId && x.Habilitado, cancellationToken);
                if (egr is not null && egr.Estado == EstadoEgresoTesoreria.Ejecutado)
                {
                    egr.Estado = EstadoEgresoTesoreria.Contabilizado;
                    egr.ModificadoPorUsuarioId = usuarioId;
                    egr.FechaModificacion = ahoraUtc;
                }
            }
            else if (string.Equals(asiento.TipoOperacionCodigo, DAParametrizacionContable.RendicionFondoFijo, StringComparison.Ordinal))
            {
                var ren = await _context.RendicionFondoFijo.FirstOrDefaultAsync(
                    x => x.AsientoContableId == asiento.AsientoContableId && x.Habilitado, cancellationToken);
                if (ren is not null && ren.Estado == EstadoRendicionFondoFijo.Aprobada)
                {
                    ren.Estado = EstadoRendicionFondoFijo.Contabilizada;
                    ren.ModificadoPorUsuarioId = usuarioId;
                    ren.FechaModificacion = ahoraUtc;
                }
            }
            else if (string.Equals(asiento.TipoOperacionCodigo, DAParametrizacionContable.ReposicionFondoFijo, StringComparison.Ordinal))
            {
                var rep = await _context.ReposicionFondoFijo.FirstOrDefaultAsync(
                    x => x.AsientoContableId == asiento.AsientoContableId && x.Habilitado, cancellationToken);
                if (rep is not null && rep.Estado == EstadoReposicionFondoFijo.Ejecutada)
                {
                    rep.Estado = EstadoReposicionFondoFijo.Contabilizada;
                    rep.ModificadoPorUsuarioId = usuarioId;
                    rep.FechaModificacion = ahoraUtc;
                }
            }
            else if (string.Equals(asiento.TipoOperacionCodigo, DAParametrizacionContable.ComisionBancaria, StringComparison.Ordinal))
            {
                var com = await _context.ComisionBancaria.FirstOrDefaultAsync(
                    x => x.AsientoContableId == asiento.AsientoContableId && x.Habilitado, cancellationToken);
                if (com is not null && com.Estado == EstadoComisionBancaria.Confirmada)
                {
                    com.Estado = EstadoComisionBancaria.Contabilizada;
                    com.ModificadoPorUsuarioId = usuarioId;
                    com.FechaModificacion = ahoraUtc;
                }
            }
            else if (string.Equals(asiento.TipoOperacionCodigo, DAParametrizacionContable.DepreciacionActivoFijo, StringComparison.Ordinal))
            {
                var dep = await _context.DepreciacionActivo.FirstOrDefaultAsync(
                    x => x.AsientoContableId == asiento.AsientoContableId && x.Habilitado, cancellationToken);
                if (dep is not null && dep.Estado == ActivosFijosContabilidadConstantes.EstadoDepreciacionGenerada)
                {
                    dep.Contabilizado = true;
                    dep.Estado = ActivosFijosContabilidadConstantes.EstadoDepreciacionContabilizada;
                    dep.ModificadoPorUsuarioId = usuarioId;
                    dep.FechaModificacion = ahoraUtc;
                }
            }
            else if (asiento.TipoOperacionCodigo is DAParametrizacionContable.NotaCreditoVenta
                or DAParametrizacionContable.NotaDebitoVenta
                or DAParametrizacionContable.NotaCreditoCompra
                or DAParametrizacionContable.NotaDebitoCompra)
            {
                var nota = await _context.NotaCreditoDebito.FirstOrDefaultAsync(
                    x => x.AsientoContableId == asiento.AsientoContableId && x.Habilitado, cancellationToken);
                if (nota is not null && nota.Estado is NotasCreditoDebitoConstantes.EstadoAplicada or NotasCreditoDebitoConstantes.EstadoEmitida)
                {
                    nota.Estado = NotasCreditoDebitoConstantes.EstadoContabilizada;
                    nota.ModificadoPorUsuarioId = usuarioId;
                    nota.FechaModificacion = ahoraUtc;
                }
            }
            else if (string.Equals(asiento.TipoOperacionCodigo, DAParametrizacionContable.LiquidacionMensualIgv, StringComparison.Ordinal))
            {
                var liq = await _context.LiquidacionMensualIgv.FirstOrDefaultAsync(
                    x => x.AsientoContableId == asiento.AsientoContableId && x.Habilitado, cancellationToken);
                if (liq is not null && liq.Estado is LiquidacionIgvConstantes.EstadoGenerada or LiquidacionIgvConstantes.EstadoCerrada or LiquidacionIgvConstantes.EstadoReabierta)
                {
                    liq.Estado = LiquidacionIgvConstantes.EstadoContabilizada;
                    liq.ModificadoPorUsuarioId = usuarioId;
                    liq.FechaModificacion = ahoraUtc;
                }
            }
            else if (asiento.TipoOperacionCodigo is DAParametrizacionContable.DetraccionCompra or DAParametrizacionContable.DetraccionVenta)
            {
                var det = await _context.OperacionDetraccion.FirstOrDefaultAsync(
                    x => x.AsientoContableId == asiento.AsientoContableId && x.Habilitado, cancellationToken);
                if (det is not null && det.Estado != DetraccionesConstantes.EstadoAnulada)
                {
                    det.Estado = DetraccionesConstantes.EstadoContabilizada;
                    det.ModificadoPorUsuarioId = usuarioId;
                    det.FechaModificacion = ahoraUtc;
                }
            }

            var movsBanco = await _context.MovimientoBancario
                .Where(m => m.AsientoContableId == asiento.AsientoContableId && m.Habilitado && m.Estado == EstadoMovimientoBancario.Confirmado)
                .ToListAsync(cancellationToken);
            foreach (var mb in movsBanco)
            {
                mb.Estado = EstadoMovimientoBancario.Contabilizado;
                mb.ModificadoPorUsuarioId = usuarioId;
                mb.FechaModificacion = ahoraUtc;
            }
        }

        private async Task ValidarAsientoParaContabilizarAsync(
            AsientoContable asiento,
            CancellationToken cancellationToken)
        {
            var esPagoProveedor = string.Equals(asiento.TipoOperacionCodigo, TipoOperacionPagoProveedor, StringComparison.Ordinal);
            var operacionesContabilizables = new[]
            {
                TipoOperacionPagoProveedor,
                DAParametrizacionContable.ReconocimientoFacturaProveedor,
                DAParametrizacionContable.DestinoCompraMercaderia,
                DAParametrizacionContable.VentaMercaderia,
                DAParametrizacionContable.CostoVenta,
                DAParametrizacionContable.CobranzaCliente,
                DAParametrizacionContable.IngresoTesoreria,
                DAParametrizacionContable.EgresoTesoreria,
                DAParametrizacionContable.CierreCajaDiferencia,
                DAParametrizacionContable.RendicionFondoFijo,
                DAParametrizacionContable.ReposicionFondoFijo,
                DAParametrizacionContable.TransferenciaBancaria,
                DAParametrizacionContable.DepositoCajaBanco,
                DAParametrizacionContable.RetiroBancoCaja,
                DAParametrizacionContable.ComisionBancaria,
                DAParametrizacionContable.CapitalizacionActivoFijo,
                DAParametrizacionContable.MejoraActivoFijo,
                DAParametrizacionContable.DepreciacionActivoFijo,
                DAParametrizacionContable.NotaCreditoVenta,
                DAParametrizacionContable.NotaDebitoVenta,
                DAParametrizacionContable.NotaCreditoCompra,
                DAParametrizacionContable.NotaDebitoCompra,
                DAParametrizacionContable.LiquidacionMensualIgv,
                DAParametrizacionContable.DetraccionCompra,
                DAParametrizacionContable.DetraccionVenta,
                "ASIENTO_MANUAL",
                "AJUSTE_CONTABLE",
                "REVERSION_ASIENTO",
                "CIERRE_EJERCICIO"
            };

            if (!operacionesContabilizables.Contains(asiento.TipoOperacionCodigo, StringComparer.Ordinal))
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.Conflicto,
                    $"No se admite contabilizar asientos de tipo '{asiento.TipoOperacionCodigo}'.");
            }

            if (asiento.TotalDebe <= 0m || asiento.TotalHaber <= 0m)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.NoProcesable,
                    "TotalDebe y TotalHaber del asiento deben ser mayores que cero.");
            }

            if (asiento.TotalDebe != asiento.TotalHaber)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.Conflicto,
                    $"Asiento descuadrado: TotalDebe ({asiento.TotalDebe:F2}) difiere de TotalHaber ({asiento.TotalHaber:F2}).");
            }

            var moneda = await _context.Moneda
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.MonedaCodigo == asiento.MonedaCodigo, cancellationToken);

            if (moneda is null)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.NoEncontrado,
                    $"La moneda '{asiento.MonedaCodigo}' del asiento no existe.");
            }

            if (!moneda.Habilitada)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.NoProcesable,
                    $"La moneda '{asiento.MonedaCodigo}' del asiento no está habilitada.");
            }

            var detalles = asiento.Detalles.ToList();
            if (esPagoProveedor && detalles.Count != 2)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.Conflicto,
                    $"El asiento debe tener exactamente 2 líneas de detalle para contabilizar (actual: {detalles.Count}).");
            }
            if (!esPagoProveedor && detalles.Count < 2)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.Conflicto,
                    $"El asiento debe tener al menos 2 líneas de detalle para contabilizar (actual: {detalles.Count}).");
            }

            foreach (var d in detalles)
            {
                if (d.Debe < 0m || d.Haber < 0m ||
                    (d.Debe > 0m && d.Haber > 0m) ||
                    (d.Debe == 0m && d.Haber == 0m))
                {
                    throw new AsientoContableException(
                        TipoErrorAsientoContable.Conflicto,
                        $"La línea {d.AsientoContableDetalleId} tiene importes Debe/Haber inválidos.");
                }
            }

            var lineasDebe = detalles.Where(d => d.Debe > 0m && d.Haber == 0m).ToList();
            var lineasHaber = detalles.Where(d => d.Haber > 0m && d.Debe == 0m).ToList();

            if (esPagoProveedor && (lineasDebe.Count != 1 || lineasHaber.Count != 1))
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.Conflicto,
                    "El asiento debe contener exactamente una línea en Debe y una línea en Haber.");
            }

            if (!esPagoProveedor && (lineasDebe.Count == 0 || lineasHaber.Count == 0))
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.Conflicto,
                    "El asiento debe contener al menos una línea en Debe y una línea en Haber.");
            }

            var sumaDebe = lineasDebe.Sum(d => d.Debe);
            var sumaHaber = lineasHaber.Sum(d => d.Haber);

            if (Math.Abs(sumaDebe - asiento.TotalDebe) > ToleranciaMonetaria ||
                Math.Abs(sumaHaber - asiento.TotalHaber) > ToleranciaMonetaria)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.Conflicto,
                    "La suma de las líneas Debe/Haber no coincide con los totales de cabecera del asiento.");
            }

            if (esPagoProveedor)
            {
                var detalleDebe = lineasDebe[0];
                var detalleHaber = lineasHaber[0];

                ValidarCuentaContable(detalleDebe.CuentaContable, "Debe", esAcreedora: true);
                ValidarCuentaContable(detalleHaber.CuentaContable, "Haber", esAcreedora: false);

                if (detalleDebe.CuentaContableId == detalleHaber.CuentaContableId)
                {
                    throw new AsientoContableException(
                        TipoErrorAsientoContable.Conflicto,
                        "Las cuentas contables de Debe y Haber deben ser distintas.");
                }
            }
            else
            {
                foreach (var d in detalles)
                {
                    if (d.CuentaContable is null || !d.CuentaContable.Habilitado || !d.CuentaContable.PermiteMovimiento)
                    {
                        throw new AsientoContableException(
                            TipoErrorAsientoContable.NoProcesable,
                            $"La cuenta contable {d.CuentaContableId} del asiento está inhabilitada o no permite movimientos.");
                    }
                }
            }

            if (string.Equals(asiento.TipoOperacionCodigo, "CIERRE_EJERCICIO", StringComparison.Ordinal))
            {
                await ValidarPrecondicionesCierreEjercicioParaContabilizarAsync(asiento, cancellationToken);
            }
            else
            {
                // Validar periodo contable abierto según FechaContable
                await ValidarPeriodoAbiertoAsync(asiento.FechaContable, cancellationToken);
            }

            if (!esPagoProveedor)
            {
                return;
            }

            // Validar vínculo único y vigencia financiera de PagoProveedor
            var pagosVinculados = await _context.PagoProveedor
                .Include(p => p.OrdenPago)
                    .ThenInclude(o => o.ProgramacionPago)
                .Include(p => p.OrdenPago)
                    .ThenInclude(o => o.CuentaBancariaOrigen)
                .Where(p => p.AsientoContableId == asiento.AsientoContableId && p.Habilitado)
                .ToListAsync(cancellationToken);

            if (pagosVinculados.Count == 0)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.NoEncontrado,
                    "No existe un pago a proveedor habilitado vinculado a este asiento contable.");
            }

            if (pagosVinculados.Count > 1)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.Conflicto,
                    "Existen múltiples pagos vinculados al mismo asiento contable.");
            }

            var pago = pagosVinculados[0];

            if (!string.Equals(pago.MonedaCodigo, asiento.MonedaCodigo, StringComparison.OrdinalIgnoreCase) ||
                Math.Abs(pago.ImporteConfirmado - asiento.TotalDebe) > ToleranciaMonetaria ||
                Math.Abs(pago.ImporteConfirmado - asiento.TotalHaber) > ToleranciaMonetaria)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.Conflicto,
                    "El importe o moneda del PagoProveedor vinculado no coincide con los totales del asiento.");
            }

            await ValidarYListarEvidenciaPagoAsync(pago, cancellationToken);
        }

        private static byte[]? DecodificarRowVersion(string? rowVersionBase64, string nombreCampo)
        {
            if (rowVersionBase64 is null)
            {
                return null;
            }

            if (string.IsNullOrWhiteSpace(rowVersionBase64))
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.DatosInvalidos,
                    $"{nombreCampo} debe ser un token Base64 válido.");
            }

            try
            {
                return Convert.FromBase64String(rowVersionBase64);
            }
            catch (FormatException)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.DatosInvalidos,
                    $"{nombreCampo} no tiene formato Base64 válido.");
            }
        }

        private static void ValidarRowVersion(byte[] actual, byte[]? solicitado, string mensajeConflicto)
        {
            if (solicitado is not null &&
                !CryptographicOperations.FixedTimeEquals(actual, solicitado))
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.Conflicto,
                    mensajeConflicto);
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

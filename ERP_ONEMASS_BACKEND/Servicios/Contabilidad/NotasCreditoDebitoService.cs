using System.Security.Cryptography;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorCobrar;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace ERP_ONEMASS_BACKEND.Servicios.Contabilidad;

public sealed class NotasCreditoDebitoService
{
    private readonly ApplicationDbContext _context;
    private readonly ISucursalScopeService _sucursalScope;
    private readonly DAAsientoContable _daAsiento;
    private readonly AsientoManualReversionService _manualReversion;
    private readonly ILogger<NotasCreditoDebitoService> _logger;

    public NotasCreditoDebitoService(
        ApplicationDbContext context,
        ISucursalScopeService sucursalScope,
        DAAsientoContable daAsiento,
        AsientoManualReversionService manualReversion,
        ILogger<NotasCreditoDebitoService> logger)
    {
        _context = context;
        _sucursalScope = sucursalScope;
        _daAsiento = daAsiento;
        _manualReversion = manualReversion;
        _logger = logger;
    }

    // =========================================================
    // 1. LISTADO Y DETALLE
    // =========================================================

    public async Task<NotaCreditoDebitoPaginadoDto> ListarAsync(
        NotaCreditoDebitoFiltroDto filtro,
        CancellationToken cancellationToken = default)
    {
        var pagina = Math.Max(1, filtro.Pagina);
        var tamano = Math.Clamp(filtro.TamanoPagina <= 0 ? 20 : filtro.TamanoPagina, 1, 200);

        var alcance = await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
        var query = _context.NotaCreditoDebito
            .AsNoTracking()
            .Include(n => n.Sucursal)
            .Include(n => n.Cliente)
            .Include(n => n.Proveedor)
            .Include(n => n.ComprobanteVentaOrigen)
            .Include(n => n.ComprobanteProveedorOrigen)
            .Include(n => n.AsientoContable)
            .Include(n => n.Detalles).ThenInclude(d => d.Producto)
            .Include(n => n.Detalles).ThenInclude(d => d.CuentaContable)
            .Include(n => n.Detalles).ThenInclude(d => d.CentroCosto)
            .Include(n => n.Aplicaciones)
            .Where(n => n.Habilitado);

        if (filtro.SucursalId.HasValue)
        {
            await _sucursalScope.ValidarConsultaSucursalAsync(filtro.SucursalId.Value, cancellationToken);
            query = query.Where(n => n.SucursalId == filtro.SucursalId.Value);
        }
        else if (!alcance.AlcanceGlobalConsulta)
        {
            var permitidas = alcance.SucursalesConsultaIds;
            query = query.Where(n => permitidas.Contains(n.SucursalId));
        }

        if (!string.IsNullOrWhiteSpace(filtro.Ambito))
        {
            var amb = filtro.Ambito.Trim().ToUpperInvariant();
            query = query.Where(n => n.Ambito == amb);
        }

        if (!string.IsNullOrWhiteSpace(filtro.TipoNota))
        {
            var tn = filtro.TipoNota.Trim().ToUpperInvariant();
            query = query.Where(n => n.TipoNota == tn);
        }

        if (!string.IsNullOrWhiteSpace(filtro.Estado))
        {
            var est = filtro.Estado.Trim().ToUpperInvariant();
            query = query.Where(n => n.Estado == est);
        }

        if (filtro.ClienteId.HasValue)
            query = query.Where(n => n.ClienteId == filtro.ClienteId.Value);
        if (filtro.ProveedorId.HasValue)
            query = query.Where(n => n.ProveedorId == filtro.ProveedorId.Value);
        if (filtro.ComprobanteVentaOrigenId.HasValue)
            query = query.Where(n => n.ComprobanteVentaOrigenId == filtro.ComprobanteVentaOrigenId.Value);
        if (filtro.ComprobanteProveedorOrigenId.HasValue)
            query = query.Where(n => n.ComprobanteProveedorOrigenId == filtro.ComprobanteProveedorOrigenId.Value);
        if (filtro.FechaDesde.HasValue)
            query = query.Where(n => n.FechaEmision >= filtro.FechaDesde.Value);
        if (filtro.FechaHasta.HasValue)
            query = query.Where(n => n.FechaEmision <= filtro.FechaHasta.Value);

        if (!string.IsNullOrWhiteSpace(filtro.SerieNumero))
        {
            var term = filtro.SerieNumero.Trim().ToUpperInvariant();
            query = query.Where(n => (n.Serie + "-" + n.Numero).Contains(term) || n.Codigo.Contains(term));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(n => n.FechaEmision)
            .ThenByDescending(n => n.NotaCreditoDebitoId)
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .ToListAsync(cancellationToken);

        var totalPaginas = Math.Max(1, (int)Math.Ceiling(total / (double)tamano));
        return new NotaCreditoDebitoPaginadoDto(pagina, tamano, total, totalPaginas, items.Select(MapearDto).ToList());
    }

    public async Task<NotaCreditoDebitoDto?> ObtenerPorIdAsync(
        long notaId,
        CancellationToken cancellationToken = default)
    {
        if (notaId <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Identificador de nota inválido.");

        var nota = await CargarNotaCompletaAsync(notaId, asNoTracking: true, cancellationToken);
        if (nota is null) return null;

        await _sucursalScope.ValidarConsultaSucursalAsync(nota.SucursalId, cancellationToken);
        return MapearDto(nota);
    }

    public async Task<List<AplicacionNotaCreditoDebitoDto>> ListarAplicacionesAsync(
        long notaId,
        CancellationToken cancellationToken = default)
    {
        var nota = await _context.NotaCreditoDebito
            .AsNoTracking()
            .FirstOrDefaultAsync(n => n.NotaCreditoDebitoId == notaId && n.Habilitado, cancellationToken)
            ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe la nota {notaId}.");

        await _sucursalScope.ValidarConsultaSucursalAsync(nota.SucursalId, cancellationToken);

        var apps = await _context.AplicacionNotaCreditoDebito
            .AsNoTracking()
            .Where(a => a.NotaCreditoDebitoId == notaId && a.Habilitado)
            .OrderBy(a => a.AplicacionNotaCreditoDebitoId)
            .ToListAsync(cancellationToken);

        return apps.Select(MapearAplicacion).ToList();
    }

    // =========================================================
    // 2. CREAR Y EDITAR (BORRADOR)
    // =========================================================

    public async Task<NotaCreditoDebitoDto> CrearAsync(
        CrearNotaCreditoDebitoDto dto,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (usuarioId <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Usuario autenticado inválido.");

        var (ambito, tipoNota, tipoComprobanteCodigo, codigoSunatDoc, codigoMotivo, descMotivo) =
            NormalizarYValidarCatalogos(dto.Ambito, dto.TipoNota, dto.CodigoMotivoSunat);

        var serie = NormalizarSerieNumero(dto.Serie, "Serie");
        var numero = NormalizarSerieNumero(dto.Numero, "Numero");
        var motivoSustento = NormalizarTextoObligatorio(dto.MotivoSustento, 300, "MotivoSustento");
        var monedaCodigo = (dto.MonedaCodigo ?? string.Empty).Trim().ToUpperInvariant();
        var fechaContable = dto.FechaContable ?? dto.FechaEmision;

        if (dto.Lineas is null || dto.Lineas.Count == 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Debe registrar al menos una línea en la nota.");

        var moneda = await _context.Moneda.AsNoTracking()
            .FirstOrDefaultAsync(m => m.MonedaCodigo == monedaCodigo && m.Habilitada, cancellationToken)
            ?? throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"La moneda '{monedaCodigo}' no existe o está deshabilitada.");

        var tipoCambio = await ResolverTipoCambioAsync(moneda, dto.TipoCambio, dto.FechaEmision, cancellationToken);

        var strategy = _context.Database.CreateExecutionStrategy();
        var notaId = await strategy.ExecuteAsync(async () =>
        {
            _context.ChangeTracker.Clear();
            await using var tx = await IniciarTransaccionSiRelacionalAsync(cancellationToken);

            tipoComprobanteCodigo = await AsegurarTipoComprobanteNotaAsync(
                tipoComprobanteCodigo, codigoSunatDoc, tipoNota == NotasCreditoDebitoConstantes.TipoNotaDebito, cancellationToken);

            var origen = await ResolverYValidarOrigenAsync(
                ambito, tipoNota, dto.ComprobanteOrigenId, dto.FechaEmision, monedaCodigo, cancellationToken);

            await ValidarOperacionSucursalAsync(origen.SucursalId, cancellationToken);

            await ValidarNoDuplicadoAsync(ambito, origen.ProveedorId, tipoNota, serie, numero, excluirNotaId: null, cancellationToken);

            var tasaIgvDefault = dto.PorcentajeIgv ?? InferirTasaIgv(origen.Subtotal, origen.Impuesto);
            var (lineasPrep, totalBase, totalIgv, totalNota) = await ConstruirYValidarLineasAsync(
                dto.Lineas, tasaIgvDefault, cancellationToken);

            await ValidarSaldoDisponibleOrigenAsync(
                ambito, tipoNota, origen, totalNota, excluirNotaId: null, cancellationToken);

            var ahora = DateTime.UtcNow;
            var nota = new NotaCreditoDebito
            {
                Codigo = $"TMP-NCD-{Guid.NewGuid():N}"[..24],
                Ambito = ambito,
                TipoNota = tipoNota,
                TipoComprobanteCodigo = tipoComprobanteCodigo,
                CodigoSunatTipoDocumento = codigoSunatDoc,
                CodigoMotivoSunat = codigoMotivo,
                DescripcionMotivoSunat = descMotivo,
                Serie = serie,
                Numero = numero,
                FechaEmision = dto.FechaEmision,
                FechaContable = fechaContable,
                SucursalId = origen.SucursalId,
                ClienteId = origen.ClienteId,
                ProveedorId = origen.ProveedorId,
                ComprobanteVentaOrigenId = origen.ComprobanteVentaId,
                ComprobanteProveedorOrigenId = origen.ComprobanteProveedorId,
                CuentaPorCobrarOrigenId = origen.CuentaPorCobrarId,
                CuentaPorPagarOrigenId = origen.CuentaPorPagarId,
                MotivoSustento = motivoSustento,
                MonedaCodigo = monedaCodigo,
                TipoCambio = tipoCambio,
                PorcentajeIgv = tasaIgvDefault,
                BaseImponible = totalBase,
                Igv = totalIgv,
                ImporteTotal = totalNota,
                ImporteAplicado = 0m,
                SaldoDisponible = totalNota,
                Estado = NotasCreditoDebitoConstantes.EstadoBorrador,
                FechaCreacion = ahora,
                CreadoPorUsuarioId = usuarioId,
                Habilitado = true,
                RowVersion = NuevoRowVersionSiEnMemoria()
            };

            _context.NotaCreditoDebito.Add(nota);
            await _context.SaveChangesAsync(cancellationToken);

            var prefijoCod = tipoNota == NotasCreditoDebitoConstantes.TipoNotaCredito ? "NC" : "ND";
            nota.Codigo = $"{prefijoCod}-{ambito[0]}-{dto.FechaEmision.Year}-{nota.NotaCreditoDebitoId:D6}";

            foreach (var lp in lineasPrep)
            {
                lp.NotaCreditoDebitoId = nota.NotaCreditoDebitoId;
                lp.FechaCreacion = ahora;
                lp.CreadoPorUsuarioId = usuarioId;
                lp.Habilitado = true;
                lp.RowVersion = NuevoRowVersionSiEnMemoria();
                _context.NotaCreditoDebitoDetalle.Add(lp);
            }

            await _context.SaveChangesAsync(cancellationToken);
            if (tx is not null) await tx.CommitAsync(cancellationToken);
            return nota.NotaCreditoDebitoId;
        });

        return (await ObtenerPorIdAsync(notaId, cancellationToken))!;
    }

    public async Task<NotaCreditoDebitoDto> EditarAsync(
        long notaId,
        EditarNotaCreditoDebitoDto dto,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (notaId <= 0 || usuarioId <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Datos inválidos para editar la nota.");

        var rvSolicitado = DecodificarRowVersionObligatorio(dto.RowVersion, nameof(dto.RowVersion));
        var serie = NormalizarSerieNumero(dto.Serie, "Serie");
        var numero = NormalizarSerieNumero(dto.Numero, "Numero");
        var motivoSustento = NormalizarTextoObligatorio(dto.MotivoSustento, 300, "MotivoSustento");
        var fechaContable = dto.FechaContable ?? dto.FechaEmision;

        if (dto.Lineas is null || dto.Lineas.Count == 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Debe registrar al menos una línea en la nota.");

        var strategy = _context.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            _context.ChangeTracker.Clear();
            await using var tx = await IniciarTransaccionSiRelacionalAsync(cancellationToken);

            var nota = await _context.NotaCreditoDebito
                .Include(n => n.Detalles)
                .FirstOrDefaultAsync(n => n.NotaCreditoDebitoId == notaId && n.Habilitado, cancellationToken)
                ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe la nota {notaId}.");

            await ValidarOperacionSucursalAsync(nota.SucursalId, cancellationToken);
            ValidarRowVersion(nota.RowVersion, rvSolicitado, "La nota fue modificada concurrentemente.");

            if (nota.Estado != NotasCreditoDebitoConstantes.EstadoBorrador)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.Conflicto,
                    $"Solo se puede editar una nota en estado {NotasCreditoDebitoConstantes.EstadoBorrador} (estado actual: {nota.Estado}).");
            }

            var (_, _, _, _, codigoMotivo, descMotivo) = NormalizarYValidarCatalogos(nota.Ambito, nota.TipoNota, dto.CodigoMotivoSunat);
            var moneda = await _context.Moneda.AsNoTracking().FirstAsync(m => m.MonedaCodigo == nota.MonedaCodigo, cancellationToken);
            var tipoCambio = await ResolverTipoCambioAsync(moneda, dto.TipoCambio ?? (moneda.EsMonedaBase ? 1m : nota.TipoCambio), dto.FechaEmision, cancellationToken);

            var origenId = nota.Ambito == NotasCreditoDebitoConstantes.AmbitoVenta
                ? nota.ComprobanteVentaOrigenId!.Value
                : nota.ComprobanteProveedorOrigenId!.Value;
            var origen = await ResolverYValidarOrigenAsync(nota.Ambito, nota.TipoNota, origenId, dto.FechaEmision, nota.MonedaCodigo, cancellationToken);

            await ValidarNoDuplicadoAsync(nota.Ambito, nota.ProveedorId, nota.TipoNota, serie, numero, nota.NotaCreditoDebitoId, cancellationToken);

            var tasaIgvDefault = dto.PorcentajeIgv ?? nota.PorcentajeIgv;
            var (lineasPrep, totalBase, totalIgv, totalNota) = await ConstruirYValidarLineasAsync(dto.Lineas, tasaIgvDefault, cancellationToken);

            await ValidarSaldoDisponibleOrigenAsync(nota.Ambito, nota.TipoNota, origen, totalNota, nota.NotaCreditoDebitoId, cancellationToken);

            var ahora = DateTime.UtcNow;
            nota.CodigoMotivoSunat = codigoMotivo;
            nota.DescripcionMotivoSunat = descMotivo;
            nota.Serie = serie;
            nota.Numero = numero;
            nota.FechaEmision = dto.FechaEmision;
            nota.FechaContable = fechaContable;
            nota.MotivoSustento = motivoSustento;
            nota.TipoCambio = tipoCambio;
            nota.PorcentajeIgv = tasaIgvDefault;
            nota.BaseImponible = totalBase;
            nota.Igv = totalIgv;
            nota.ImporteTotal = totalNota;
            nota.SaldoDisponible = totalNota;
            nota.FechaModificacion = ahora;
            nota.ModificadoPorUsuarioId = usuarioId;
            AvanzarRowVersionSiEnMemoria(nota);

            foreach (var detViejo in nota.Detalles.Where(d => d.Habilitado))
            {
                detViejo.Habilitado = false;
                detViejo.FechaModificacion = ahora;
                detViejo.ModificadoPorUsuarioId = usuarioId;
            }
            _context.NotaCreditoDebitoDetalle.RemoveRange(nota.Detalles);

            foreach (var lp in lineasPrep)
            {
                lp.NotaCreditoDebitoId = nota.NotaCreditoDebitoId;
                lp.FechaCreacion = ahora;
                lp.CreadoPorUsuarioId = usuarioId;
                lp.Habilitado = true;
                lp.RowVersion = NuevoRowVersionSiEnMemoria();
                _context.NotaCreditoDebitoDetalle.Add(lp);
            }

            await _context.SaveChangesAsync(cancellationToken);
            if (tx is not null) await tx.CommitAsync(cancellationToken);
        });

        return (await ObtenerPorIdAsync(notaId, cancellationToken))!;
    }

    // =========================================================
    // 3. VALIDAR Y EMITIR
    // =========================================================

    public async Task<NotaCreditoDebitoDto> ValidarYEmitirAsync(
        long notaId,
        EmitirNotaCreditoDebitoDto dto,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (notaId <= 0 || usuarioId <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Datos inválidos para emitir la nota.");

        var rvSolicitado = DecodificarRowVersionObligatorio(dto.RowVersion, nameof(dto.RowVersion));

        var strategy = _context.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            _context.ChangeTracker.Clear();
            await using var tx = await IniciarTransaccionSiRelacionalAsync(cancellationToken);

            var nota = await _context.NotaCreditoDebito
                .Include(n => n.Detalles)
                .FirstOrDefaultAsync(n => n.NotaCreditoDebitoId == notaId && n.Habilitado, cancellationToken)
                ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe la nota {notaId}.");

            await ValidarOperacionSucursalAsync(nota.SucursalId, cancellationToken);
            ValidarRowVersion(nota.RowVersion, rvSolicitado, "La nota fue modificada concurrentemente.");

            if (nota.Estado != NotasCreditoDebitoConstantes.EstadoBorrador)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.Conflicto,
                    $"Solo se pueden emitir notas en estado {NotasCreditoDebitoConstantes.EstadoBorrador} (estado actual: {nota.Estado}).");
            }

            await ValidarPeriodoAbiertoAsync(nota.FechaContable, cancellationToken);

            var moneda = await _context.Moneda.AsNoTracking().FirstAsync(m => m.MonedaCodigo == nota.MonedaCodigo, cancellationToken);
            if (!moneda.EsMonedaBase && nota.TipoCambio <= 0m)
                throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, "Las notas en moneda extranjera requieren tipo de cambio mayor que cero.");

            var origenId = nota.Ambito == NotasCreditoDebitoConstantes.AmbitoVenta
                ? nota.ComprobanteVentaOrigenId!.Value
                : nota.ComprobanteProveedorOrigenId!.Value;
            var origen = await ResolverYValidarOrigenAsync(nota.Ambito, nota.TipoNota, origenId, nota.FechaEmision, nota.MonedaCodigo, cancellationToken);
            await ValidarNoDuplicadoAsync(nota.Ambito, nota.ProveedorId, nota.TipoNota, nota.Serie, nota.Numero, nota.NotaCreditoDebitoId, cancellationToken);
            await ValidarSaldoDisponibleOrigenAsync(nota.Ambito, nota.TipoNota, origen, nota.ImporteTotal, nota.NotaCreditoDebitoId, cancellationToken);

            nota.Estado = NotasCreditoDebitoConstantes.EstadoEmitida;
            nota.FechaModificacion = DateTime.UtcNow;
            nota.ModificadoPorUsuarioId = usuarioId;
            AvanzarRowVersionSiEnMemoria(nota);

            await _context.SaveChangesAsync(cancellationToken);
            if (tx is not null) await tx.CommitAsync(cancellationToken);
        });

        return (await ObtenerPorIdAsync(notaId, cancellationToken))!;
    }

    // =========================================================
    // 4. APLICAR A CXC / CXP
    // =========================================================

    public async Task<NotaCreditoDebitoDto> AplicarAsync(
        long notaId,
        AplicarNotaCreditoDebitoDto dto,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (notaId <= 0 || usuarioId <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Datos inválidos para aplicar la nota.");

        var rvNota = DecodificarRowVersionObligatorio(dto.RowVersionNota, nameof(dto.RowVersionNota));
        var rvCuenta = DecodificarRowVersionObligatorio(dto.RowVersionCuentaOrigen, nameof(dto.RowVersionCuentaOrigen));

        var strategy = _context.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            _context.ChangeTracker.Clear();
            await using var tx = await IniciarTransaccionSiRelacionalAsync(cancellationToken);

            var nota = await _context.NotaCreditoDebito
                .Include(n => n.Aplicaciones)
                .FirstOrDefaultAsync(n => n.NotaCreditoDebitoId == notaId && n.Habilitado, cancellationToken)
                ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe la nota {notaId}.");

            await ValidarOperacionSucursalAsync(nota.SucursalId, cancellationToken);
            ValidarRowVersion(nota.RowVersion, rvNota, "La nota fue modificada concurrentemente.");

            if (nota.Estado != NotasCreditoDebitoConstantes.EstadoEmitida && nota.Estado != NotasCreditoDebitoConstantes.EstadoAplicada)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.Conflicto,
                    $"Solo se pueden aplicar notas en estado EMITIDA o parcialmente APLICADA (estado actual: {nota.Estado}).");
            }

            if (nota.SaldoDisponible <= 0m)
                throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, "La nota ya fue aplicada en su totalidad.");

            await ValidarPeriodoAbiertoAsync(nota.FechaContable, cancellationToken);

            var importeSolicitado = dto.ImporteAplicar.HasValue ? decimal.Round(dto.ImporteAplicar.Value, 2) : nota.SaldoDisponible;
            if (importeSolicitado <= 0m || importeSolicitado > nota.SaldoDisponible)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.NoProcesable,
                    $"El importe a aplicar ({importeSolicitado:F2}) debe ser mayor que cero y no superar el saldo disponible de la nota ({nota.SaldoDisponible:F2}).");
            }

            var fechaAplicacion = dto.FechaAplicacion ?? nota.FechaEmision;
            var ahora = DateTime.UtcNow;

            if (nota.Ambito == NotasCreditoDebitoConstantes.AmbitoVenta)
            {
                var cxcId = dto.CuentaPorCobrarId ?? nota.CuentaPorCobrarOrigenId
                    ?? throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, "Debe indicar CuentaPorCobrarId para aplicar una nota de venta.");
                await AplicarSobreCxcAsync(nota, cxcId, dto.CuotaCuentaPorCobrarId, rvCuenta, importeSolicitado, fechaAplicacion, dto.Observacion, usuarioId, ahora, cancellationToken);
            }
            else
            {
                var cxpId = dto.CuentaPorPagarId ?? nota.CuentaPorPagarOrigenId
                    ?? throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, "Debe indicar CuentaPorPagarId para aplicar una nota de compra.");
                await AplicarSobreCxpAsync(nota, cxpId, dto.CuotaCuentaPorPagarId, rvCuenta, importeSolicitado, fechaAplicacion, dto.Observacion, usuarioId, ahora, cancellationToken);
            }

            await _context.SaveChangesAsync(cancellationToken);
            if (tx is not null) await tx.CommitAsync(cancellationToken);
        });

        return (await ObtenerPorIdAsync(notaId, cancellationToken))!;
    }

    // =========================================================
    // 5. CONTABILIZAR NOTA (GENERA ASIENTO PROPUESTO E IDEMPOTENTE)
    // =========================================================

    public async Task<ContabilizarNotaRespuestaDto> ContabilizarAsync(
        long notaId,
        ContabilizarNotaCreditoDebitoDto dto,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (notaId <= 0 || usuarioId <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Datos inválidos para contabilizar la nota.");

        var rvSolicitado = DecodificarRowVersionObligatorio(dto.RowVersion, nameof(dto.RowVersion));

        var strategy = _context.Database.CreateExecutionStrategy();
        var res = await strategy.ExecuteAsync(async () =>
        {
            _context.ChangeTracker.Clear();
            await using var tx = await IniciarTransaccionSiRelacionalAsync(cancellationToken);

            var nota = await _context.NotaCreditoDebito
                .Include(n => n.Detalles)
                .Include(n => n.Aplicaciones)
                .Include(n => n.Cliente)
                .Include(n => n.Proveedor)
                .Include(n => n.ComprobanteVentaOrigen)
                .Include(n => n.ComprobanteProveedorOrigen)
                .FirstOrDefaultAsync(n => n.NotaCreditoDebitoId == notaId && n.Habilitado, cancellationToken)
                ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe la nota {notaId}.");

            await ValidarOperacionSucursalAsync(nota.SucursalId, cancellationToken);
            ValidarRowVersion(nota.RowVersion, rvSolicitado, "La nota fue modificada concurrentemente.");

            // Idempotencia si ya posee asiento activo
            if (nota.AsientoContableId.HasValue)
            {
                if (tx is not null) await tx.RollbackAsync(cancellationToken);
                return (EsExistente: true, AsientoId: nota.AsientoContableId.Value);
            }

            if (nota.Estado == NotasCreditoDebitoConstantes.EstadoAnulada || nota.Estado == NotasCreditoDebitoConstantes.EstadoRevertida)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.Conflicto,
                    $"No se puede contabilizar una nota en estado {nota.Estado}.");
            }

            if (nota.Estado == NotasCreditoDebitoConstantes.EstadoBorrador)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.Conflicto,
                    "Debe validar y emitir la nota antes de generar su asiento contable.");
            }

            await ValidarPeriodoAbiertoAsync(nota.FechaContable, cancellationToken);

            var ahora = DateTime.UtcNow;

            // Si la nota está EMITIDA con saldo pendiente y existe CxC/CxP origen, aplicar dentro de la misma transacción si está habilitado
            if (nota.SaldoDisponible > 0m)
            {
                if (!dto.AplicarAutomaticamenteSiPendiente)
                {
                    throw new AsientoContableException(
                        TipoErrorAsientoContable.Conflicto,
                        "La nota aún tiene saldo pendiente por aplicar a CxC/CxP.");
                }

                if (nota.Ambito == NotasCreditoDebitoConstantes.AmbitoVenta && nota.CuentaPorCobrarOrigenId.HasValue)
                {
                    await AplicarSobreCxcAsync(nota, nota.CuentaPorCobrarOrigenId.Value, null, null, nota.SaldoDisponible, nota.FechaEmision, "Aplicación automática al contabilizar nota", usuarioId, ahora, cancellationToken);
                }
                else if (nota.Ambito == NotasCreditoDebitoConstantes.AmbitoCompra && nota.CuentaPorPagarOrigenId.HasValue)
                {
                    await AplicarSobreCxpAsync(nota, nota.CuentaPorPagarOrigenId.Value, null, null, nota.SaldoDisponible, nota.FechaEmision, "Aplicación automática al contabilizar nota", usuarioId, ahora, cancellationToken);
                }
            }

            var tipoOperacion = ResolverTipoOperacionNota(nota.Ambito, nota.TipoNota);
            var docRef = $"{nota.TipoComprobanteCodigo} {nota.Serie}-{nota.Numero}";
            var esVenta = nota.Ambito == NotasCreditoDebitoConstantes.AmbitoVenta;
            var terceroTipo = esVenta ? "CLIENTE" : "PROVEEDOR";
            var terceroId = esVenta ? nota.ClienteId : nota.ProveedorId;
            var terceroNombre = esVenta ? nota.Cliente?.RazonSocial : nota.Proveedor?.RazonSocial;
            var glosa = $"{(nota.TipoNota == NotasCreditoDebitoConstantes.TipoNotaCredito ? "Nota de Crédito" : "Nota de Débito")} {docRef} - {terceroNombre} ({nota.MotivoSustento})";

            var detallesAsiento = await ConstruirLineasAsientoNotaAsync(nota, cancellationToken);
            if (detallesAsiento.Sum(d => d.Debe) != nota.ImporteTotal || detallesAsiento.Sum(d => d.Haber) != nota.ImporteTotal)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.NoProcesable,
                    "Error interno de cuadratura al construir el asiento de la nota.");
            }

            var asiento = new AsientoContable
            {
                NumeroAsiento = GenerarNumeroTemporal(),
                FechaContable = nota.FechaContable,
                TipoOperacionCodigo = tipoOperacion,
                TipoDocumentoOrigen = tipoOperacion,
                DocumentoOrigenId = nota.NotaCreditoDebitoId,
                SucursalId = nota.SucursalId,
                MonedaCodigo = nota.MonedaCodigo,
                TipoCambio = nota.TipoCambio,
                Glosa = Truncar(glosa, 500),
                TotalDebe = nota.ImporteTotal,
                TotalHaber = nota.ImporteTotal,
                Estado = EstadoAsientoContable.Propuesto,
                PeriodoContableId = await ObtenerPeriodoIdAsync(nota.FechaContable, cancellationToken),
                FechaCreacion = ahora,
                CreadoPorUsuarioId = usuarioId,
                Habilitado = true,
                RowVersion = NuevoRowVersionSiEnMemoria()
            };

            _context.AsientoContable.Add(asiento);
            await _context.SaveChangesAsync(cancellationToken);

            var prefijo = nota.TipoNota == NotasCreditoDebitoConstantes.TipoNotaCredito
                ? (esVenta ? "NCV" : "NCC")
                : (esVenta ? "NDV" : "NDC");
            asiento.NumeroAsiento = $"{prefijo}-{nota.FechaContable.Year}-{asiento.AsientoContableId:D8}";

            foreach (var l in detallesAsiento)
            {
                l.AsientoContableId = asiento.AsientoContableId;
                l.SucursalId ??= nota.SucursalId;
                l.TerceroTipo ??= terceroTipo;
                l.TerceroId ??= terceroId;
                l.Referencia = Truncar(l.Referencia ?? docRef, 200);
                _context.AsientoContableDetalle.Add(l);
            }

            nota.AsientoContableId = asiento.AsientoContableId;
            if (nota.Estado == NotasCreditoDebitoConstantes.EstadoEmitida && nota.SaldoDisponible == 0m)
                nota.Estado = NotasCreditoDebitoConstantes.EstadoAplicada;
            nota.FechaModificacion = ahora;
            nota.ModificadoPorUsuarioId = usuarioId;
            AvanzarRowVersionSiEnMemoria(nota);

            await _context.SaveChangesAsync(cancellationToken);
            if (tx is not null) await tx.CommitAsync(cancellationToken);

            return (EsExistente: false, AsientoId: asiento.AsientoContableId);
        });

        var notaDto = (await ObtenerPorIdAsync(notaId, cancellationToken))!;
        var asientoDto = (await _daAsiento.ObtenerPorIdAsync(res.AsientoId, cancellationToken))!;
        return new ContabilizarNotaRespuestaDto(
            res.EsExistente ? "EXISTENTE" : "CREADO",
            res.EsExistente
                ? "La nota ya contaba con un asiento contable generado."
                : "Asiento contable de la nota generado en estado Propuesto.",
            notaDto,
            asientoDto);
    }

    // =========================================================
    // 6. REVERSIÓN CONTROLADA DE NOTA
    // =========================================================

    public async Task<RevertirNotaRespuestaDto> RevertirAsync(
        long notaId,
        RevertirNotaCreditoDebitoDto dto,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (notaId <= 0 || usuarioId <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Datos inválidos para revertir la nota.");

        var rvSolicitado = DecodificarRowVersionObligatorio(dto.RowVersion, nameof(dto.RowVersion));
        var motivoLimpio = NormalizarTextoObligatorio(dto.Motivo, 300, "Motivo");

        var notaPre = await _context.NotaCreditoDebito
            .AsNoTracking()
            .FirstOrDefaultAsync(n => n.NotaCreditoDebitoId == notaId && n.Habilitado, cancellationToken)
            ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe la nota {notaId}.");

        await ValidarOperacionSucursalAsync(notaPre.SucursalId, cancellationToken);
        ValidarRowVersion(notaPre.RowVersion, rvSolicitado, "La nota fue modificada concurrentemente.");

        if (notaPre.Estado == NotasCreditoDebitoConstantes.EstadoRevertida || notaPre.Estado == NotasCreditoDebitoConstantes.EstadoAnulada)
            throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, $"La nota ya se encuentra en estado {notaPre.Estado}.");

        string accionAsiento = "SIN_ASIENTO";
        long? asientoReversionId = null;

        if (notaPre.AsientoContableId.HasValue)
        {
            var asientoOrig = await _context.AsientoContable.AsNoTracking()
                .FirstAsync(a => a.AsientoContableId == notaPre.AsientoContableId.Value, cancellationToken);

            if (asientoOrig.Estado == EstadoAsientoContable.Contabilizado)
            {
                var fechaRev = dto.FechaReversion ?? HoraPeru.Hoy();
                var periodoRevId = dto.PeriodoReversionId
                    ?? (await _context.PeriodoContable.AsNoTracking()
                        .FirstOrDefaultAsync(p => p.Habilitado && p.Anio == fechaRev.Year && p.Mes == fechaRev.Month, cancellationToken))?.PeriodoContableId
                    ?? throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"No existe período contable abierto para {fechaRev:yyyy-MM}.");

                var revResp = await _manualReversion.ReversarAsync(
                    asientoOrig.AsientoContableId,
                    new ReversarAsientoContableDto
                    {
                        FechaReversion = fechaRev,
                        PeriodoReversionId = periodoRevId,
                        Motivo = motivoLimpio,
                        RowVersion = Convert.ToBase64String(asientoOrig.RowVersion)
                    },
                    usuarioId,
                    cancellationToken);

                accionAsiento = "REVERTIDO_ESPEJO";
                asientoReversionId = revResp.AsientoReversion.AsientoContableId;
            }
            else if (asientoOrig.Estado == EstadoAsientoContable.Propuesto)
            {
                await ValidarPeriodoAbiertoAsync(asientoOrig.FechaContable, cancellationToken);
                accionAsiento = "ANULADO";
            }
        }
        else if (notaPre.Estado != NotasCreditoDebitoConstantes.EstadoBorrador)
        {
            await ValidarPeriodoAbiertoAsync(notaPre.FechaContable, cancellationToken);
        }

        var strategy = _context.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            _context.ChangeTracker.Clear();
            await using var tx = await IniciarTransaccionSiRelacionalAsync(cancellationToken);

            var nota = await _context.NotaCreditoDebito
                .Include(n => n.Aplicaciones)
                .FirstAsync(n => n.NotaCreditoDebitoId == notaId && n.Habilitado, cancellationToken);

            var ahora = DateTime.UtcNow;

            if (accionAsiento == "ANULADO" && nota.AsientoContableId.HasValue)
            {
                var asProp = await _context.AsientoContable.FirstAsync(a => a.AsientoContableId == nota.AsientoContableId.Value, cancellationToken);
                if (asProp.Estado != EstadoAsientoContable.Propuesto)
                    throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, "El asiento cambió de estado concurrentemente.");
                asProp.Estado = EstadoAsientoContable.Anulado;
                asProp.FechaModificacion = ahora;
                asProp.ModificadoPorUsuarioId = usuarioId;
                AvanzarRowVersionSiEnMemoria(asProp);
            }

            foreach (var app in nota.Aplicaciones.Where(a => a.Habilitado && a.Estado == NotasCreditoDebitoConstantes.EstadoAplicacionAplicada))
            {
                await RevertirAplicacionAsync(nota, app, motivoLimpio, usuarioId, ahora, cancellationToken);
                app.Estado = NotasCreditoDebitoConstantes.EstadoAplicacionRevertida;
                app.FechaModificacion = ahora;
                app.ModificadoPorUsuarioId = usuarioId;
                AvanzarRowVersionSiEnMemoria(app);
            }

            nota.Estado = NotasCreditoDebitoConstantes.EstadoRevertida;
            nota.ImporteAplicado = 0m;
            nota.SaldoDisponible = 0m;
            nota.AsientoReversionId = asientoReversionId;
            nota.FechaReversionUtc = ahora;
            nota.MotivoReversion = motivoLimpio;
            nota.FechaModificacion = ahora;
            nota.ModificadoPorUsuarioId = usuarioId;
            AvanzarRowVersionSiEnMemoria(nota);

            await _context.SaveChangesAsync(cancellationToken);
            if (tx is not null) await tx.CommitAsync(cancellationToken);
        });

        var notaFinal = (await ObtenerPorIdAsync(notaId, cancellationToken))!;
        return new RevertirNotaRespuestaDto(accionAsiento, "Nota revertida y saldos de CxC/CxP restaurados correctamente.", asientoReversionId, notaFinal);
    }

    // =========================================================
    // HELPERS PRIVADOS DE APLICACIÓN, ASIENTOS Y VALIDACIONES
    // =========================================================

    private async Task AplicarSobreCxcAsync(
        NotaCreditoDebito nota,
        long cxcId,
        long? cuotaId,
        byte[]? rvCuentaEsperado,
        decimal importeAplicar,
        DateOnly fechaAplicacion,
        string? observacion,
        int usuarioId,
        DateTime ahora,
        CancellationToken cancellationToken)
    {
        var cxc = await _context.CuentaPorCobrar
            .Include(c => c.Cuotas)
            .FirstOrDefaultAsync(c => c.CuentaPorCobrarId == cxcId && c.Habilitado, cancellationToken)
            ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe la Cuenta por Cobrar {cxcId}.");

        await ValidarOperacionSucursalAsync(cxc.SucursalId, cancellationToken);
        if (rvCuentaEsperado is not null)
            ValidarRowVersion(cxc.RowVersion, rvCuentaEsperado, $"La Cuenta por Cobrar {cxc.Codigo} fue modificada concurrentemente.");

        if (cxc.ClienteId != nota.ClienteId)
            throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, "La Cuenta por Cobrar no corresponde al cliente de la nota.");
        if (!string.Equals(cxc.MonedaCodigo, nota.MonedaCodigo, StringComparison.OrdinalIgnoreCase))
            throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"La moneda de la CxC ({cxc.MonedaCodigo}) difiere de la nota ({nota.MonedaCodigo}).");
        if (cxc.Estado == EstadoCuentaPorCobrar.Anulada)
            throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, "La Cuenta por Cobrar está anulada.");

        var docRef = $"{nota.TipoComprobanteCodigo} {nota.Serie}-{nota.Numero}";
        var saldoAnterior = cxc.SaldoPendiente;

        if (nota.TipoNota == NotasCreditoDebitoConstantes.TipoNotaCredito)
        {
            if (importeAplicar > cxc.SaldoPendiente)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.NoProcesable,
                    $"El importe de la nota de crédito ({importeAplicar:F2}) supera el saldo pendiente de la CxC {cxc.Codigo} ({cxc.SaldoPendiente:F2}).");
            }

            if (cuotaId.HasValue)
            {
                var cuota = cxc.Cuotas.FirstOrDefault(q => q.CuotaCuentaPorCobrarId == cuotaId.Value && q.Habilitado)
                    ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, "Cuota de CxC no encontrada.");
                if (importeAplicar > cuota.SaldoCuota)
                    throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"El importe ({importeAplicar:F2}) supera el saldo de la cuota #{cuota.NumeroCuota} ({cuota.SaldoCuota:F2}).");

                DescontarCuotaCxc(cuota, importeAplicar, ahora, usuarioId);
                RegistrarAplicacionCxc(nota, cxc.CuentaPorCobrarId, cuota.CuotaCuentaPorCobrarId, fechaAplicacion, importeAplicar, saldoAnterior, decimal.Round(saldoAnterior - importeAplicar, 2), observacion, ahora, usuarioId);
            }
            else
            {
                var restante = importeAplicar;
                var cuotasPend = cxc.Cuotas.Where(q => q.Habilitado && q.SaldoCuota > 0m).OrderBy(q => q.NumeroCuota).ToList();
                if (cuotasPend.Count == 0)
                {
                    RegistrarAplicacionCxc(nota, cxc.CuentaPorCobrarId, null, fechaAplicacion, importeAplicar, saldoAnterior, decimal.Round(saldoAnterior - importeAplicar, 2), observacion, ahora, usuarioId);
                }
                else
                {
                    var saldoCorrido = saldoAnterior;
                    foreach (var q in cuotasPend)
                    {
                        if (restante <= 0m) break;
                        var abono = Math.Min(restante, q.SaldoCuota);
                        DescontarCuotaCxc(q, abono, ahora, usuarioId);
                        var saldoPost = decimal.Round(saldoCorrido - abono, 2);
                        RegistrarAplicacionCxc(nota, cxc.CuentaPorCobrarId, q.CuotaCuentaPorCobrarId, fechaAplicacion, abono, saldoCorrido, saldoPost, observacion, ahora, usuarioId);
                        saldoCorrido = saldoPost;
                        restante = decimal.Round(restante - abono, 2);
                    }
                    if (restante > 0m)
                        throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, "El saldo de cuotas disponibles no cubre la nota de crédito.");
                }
            }

            cxc.SaldoPendiente = decimal.Round(cxc.SaldoPendiente - importeAplicar, 2);
            cxc.Estado = cxc.SaldoPendiente == 0m ? EstadoCuentaPorCobrar.Cobrada
                : cxc.SaldoPendiente < cxc.ImporteOriginal ? EstadoCuentaPorCobrar.ParcialmenteCobrada
                : EstadoCuentaPorCobrar.Pendiente;

            _context.MovimientoCuentaPorCobrar.Add(new MovimientoCuentaPorCobrar
            {
                CuentaPorCobrarId = cxc.CuentaPorCobrarId,
                CuotaCuentaPorCobrarId = cuotaId,
                TipoMovimiento = TipoMovimientoCuentaPorCobrar.NotaCredito,
                Importe = importeAplicar,
                SaldoAnterior = saldoAnterior,
                SaldoPosterior = cxc.SaldoPendiente,
                Referencia = docRef,
                DocumentoOrigen = $"NOTA_CREDITO_DEBITO:{nota.NotaCreditoDebitoId}",
                FechaCreacion = ahora,
                CreadoPorUsuarioId = usuarioId,
                Habilitado = true,
                RowVersion = NuevoRowVersionSiEnMemoria()
            });
        }
        else // NOTA_DEBITO -> incrementa derecho de cobro respetando CHECK SaldoPendiente <= ImporteOriginal
        {
            var cuotaDestino = cuotaId.HasValue
                ? cxc.Cuotas.FirstOrDefault(q => q.CuotaCuentaPorCobrarId == cuotaId.Value && q.Habilitado)
                    ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, "Cuota de CxC no encontrada.")
                : cxc.Cuotas.Where(q => q.Habilitado && q.Estado != EstadoCuotaCuentaPorCobrar.Anulada)
                    .OrderByDescending(q => q.NumeroCuota).FirstOrDefault();

            cxc.ImporteOriginal = decimal.Round(cxc.ImporteOriginal + importeAplicar, 2);
            cxc.ImporteMonedaBase = decimal.Round(cxc.ImporteOriginal * (cxc.TipoCambio > 0m ? cxc.TipoCambio : nota.TipoCambio), 2);
            cxc.SaldoPendiente = decimal.Round(cxc.SaldoPendiente + importeAplicar, 2);
            cxc.Estado = cxc.SaldoPendiente < cxc.ImporteOriginal
                ? EstadoCuentaPorCobrar.ParcialmenteCobrada
                : EstadoCuentaPorCobrar.Pendiente;

            if (cuotaDestino is not null)
            {
                cuotaDestino.ImporteCuota = decimal.Round(cuotaDestino.ImporteCuota + importeAplicar, 2);
                cuotaDestino.SaldoCuota = decimal.Round(cuotaDestino.SaldoCuota + importeAplicar, 2);
                cuotaDestino.Estado = cuotaDestino.SaldoCuota < cuotaDestino.ImporteCuota
                    ? EstadoCuotaCuentaPorCobrar.ParcialmenteCobrada
                    : EstadoCuotaCuentaPorCobrar.Pendiente;
                cuotaDestino.FechaModificacion = ahora;
                cuotaDestino.ModificadoPorUsuarioId = usuarioId;
                AvanzarRowVersionSiEnMemoria(cuotaDestino);
            }

            RegistrarAplicacionCxc(nota, cxc.CuentaPorCobrarId, cuotaDestino?.CuotaCuentaPorCobrarId, fechaAplicacion, importeAplicar, saldoAnterior, cxc.SaldoPendiente, observacion, ahora, usuarioId);

            _context.MovimientoCuentaPorCobrar.Add(new MovimientoCuentaPorCobrar
            {
                CuentaPorCobrarId = cxc.CuentaPorCobrarId,
                CuotaCuentaPorCobrarId = cuotaDestino?.CuotaCuentaPorCobrarId,
                TipoMovimiento = TipoMovimientoCuentaPorCobrar.NotaDebito,
                Importe = importeAplicar,
                SaldoAnterior = saldoAnterior,
                SaldoPosterior = cxc.SaldoPendiente,
                Referencia = docRef,
                DocumentoOrigen = $"NOTA_CREDITO_DEBITO:{nota.NotaCreditoDebitoId}",
                FechaCreacion = ahora,
                CreadoPorUsuarioId = usuarioId,
                Habilitado = true,
                RowVersion = NuevoRowVersionSiEnMemoria()
            });
        }

        cxc.FechaModificacion = ahora;
        cxc.ModificadoPorUsuarioId = usuarioId;
        AvanzarRowVersionSiEnMemoria(cxc);

        nota.ImporteAplicado = decimal.Round(nota.ImporteAplicado + importeAplicar, 2);
        nota.SaldoDisponible = decimal.Round(nota.ImporteTotal - nota.ImporteAplicado, 2);
        if (nota.SaldoDisponible == 0m && nota.Estado == NotasCreditoDebitoConstantes.EstadoEmitida)
            nota.Estado = NotasCreditoDebitoConstantes.EstadoAplicada;
        nota.FechaModificacion = ahora;
        nota.ModificadoPorUsuarioId = usuarioId;
        AvanzarRowVersionSiEnMemoria(nota);
    }

    private async Task AplicarSobreCxpAsync(
        NotaCreditoDebito nota,
        long cxpId,
        long? cuotaId,
        byte[]? rvCuentaEsperado,
        decimal importeAplicar,
        DateOnly fechaAplicacion,
        string? observacion,
        int usuarioId,
        DateTime ahora,
        CancellationToken cancellationToken)
    {
        var cxp = await _context.CuentaPorPagar
            .Include(c => c.Cuotas)
            .Include(c => c.ComprobanteProveedor).ThenInclude(cp => cp.Recepcion)
            .Include(c => c.ComprobanteProveedor).ThenInclude(cp => cp.OrdenCompra)
            .FirstOrDefaultAsync(c => c.CuentaPorPagarId == cxpId && c.Habilitado, cancellationToken)
            ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe la Cuenta por Pagar {cxpId}.");

        var sucCxp = cxp.ComprobanteProveedor?.Recepcion?.SucursalId ?? cxp.ComprobanteProveedor?.OrdenCompra?.SucursalId ?? nota.SucursalId;
        await ValidarOperacionSucursalAsync(sucCxp, cancellationToken);
        if (rvCuentaEsperado is not null)
            ValidarRowVersion(cxp.RowVersion, rvCuentaEsperado, $"La Cuenta por Pagar {cxp.Codigo} fue modificada concurrentemente.");

        if (cxp.ProveedorId != nota.ProveedorId)
            throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, "La Cuenta por Pagar no corresponde al proveedor de la nota.");
        if (!string.Equals(cxp.MonedaCodigo, nota.MonedaCodigo, StringComparison.OrdinalIgnoreCase))
            throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"La moneda de la CxP ({cxp.MonedaCodigo}) difiere de la nota ({nota.MonedaCodigo}).");
        if (cxp.Estado == EstadoCuentaPorPagar.Anulada)
            throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, "La Cuenta por Pagar está anulada.");

        var docRef = $"{nota.TipoComprobanteCodigo} {nota.Serie}-{nota.Numero}";
        var saldoAnterior = cxp.SaldoPendiente;

        if (nota.TipoNota == NotasCreditoDebitoConstantes.TipoNotaCredito)
        {
            if (importeAplicar > cxp.SaldoPendiente)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.NoProcesable,
                    $"El importe de la nota de crédito ({importeAplicar:F2}) supera el saldo pendiente de la CxP {cxp.Codigo} ({cxp.SaldoPendiente:F2}).");
            }

            if (cuotaId.HasValue)
            {
                var cuota = cxp.Cuotas.FirstOrDefault(q => q.CuotaCuentaPorPagarId == cuotaId.Value && q.Habilitado)
                    ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, "Cuota de CxP no encontrada.");
                if (importeAplicar > cuota.SaldoCuota)
                    throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"El importe ({importeAplicar:F2}) supera el saldo de la cuota #{cuota.NumeroCuota} ({cuota.SaldoCuota:F2}).");

                DescontarCuotaCxp(cuota, importeAplicar, ahora, usuarioId);
                RegistrarAplicacionCxp(nota, cxp.CuentaPorPagarId, cuota.CuotaCuentaPorPagarId, fechaAplicacion, importeAplicar, saldoAnterior, decimal.Round(saldoAnterior - importeAplicar, 2), observacion, ahora, usuarioId);
            }
            else
            {
                var restante = importeAplicar;
                var cuotasPend = cxp.Cuotas.Where(q => q.Habilitado && q.SaldoCuota > 0m).OrderBy(q => q.NumeroCuota).ToList();
                if (cuotasPend.Count == 0)
                {
                    RegistrarAplicacionCxp(nota, cxp.CuentaPorPagarId, null, fechaAplicacion, importeAplicar, saldoAnterior, decimal.Round(saldoAnterior - importeAplicar, 2), observacion, ahora, usuarioId);
                }
                else
                {
                    var saldoCorrido = saldoAnterior;
                    foreach (var q in cuotasPend)
                    {
                        if (restante <= 0m) break;
                        var abono = Math.Min(restante, q.SaldoCuota);
                        DescontarCuotaCxp(q, abono, ahora, usuarioId);
                        var saldoPost = decimal.Round(saldoCorrido - abono, 2);
                        RegistrarAplicacionCxp(nota, cxp.CuentaPorPagarId, q.CuotaCuentaPorPagarId, fechaAplicacion, abono, saldoCorrido, saldoPost, observacion, ahora, usuarioId);
                        saldoCorrido = saldoPost;
                        restante = decimal.Round(restante - abono, 2);
                    }
                    if (restante > 0m)
                        throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, "El saldo de cuotas de CxP disponibles no cubre la nota de crédito.");
                }
            }

            cxp.SaldoPendiente = decimal.Round(cxp.SaldoPendiente - importeAplicar, 2);
            cxp.Estado = cxp.SaldoPendiente == 0m ? EstadoCuentaPorPagar.Pagada
                : cxp.SaldoPendiente < cxp.ImporteOriginal ? EstadoCuentaPorPagar.ParcialmentePagada
                : EstadoCuentaPorPagar.Pendiente;

            _context.MovimientoCuentaPorPagar.Add(new MovimientoCuentaPorPagar
            {
                CuentaPorPagarId = cxp.CuentaPorPagarId,
                TipoMovimiento = TipoMovimientoCuentaPorPagar.NotaCredito,
                FechaMovimiento = ahora,
                Importe = importeAplicar,
                SaldoAnterior = saldoAnterior,
                SaldoPosterior = cxp.SaldoPendiente,
                Descripcion = Truncar($"Aplicación Nota de Crédito {docRef}", 250),
                DocumentoReferencia = Truncar(docRef, 50),
                FechaCreacion = ahora,
                CreadoPorUsuarioId = usuarioId,
                Habilitado = true,
                RowVersion = NuevoRowVersionSiEnMemoria()
            });
        }
        else // NOTA_DEBITO -> incrementa obligación
        {
            var cuotaDestino = cuotaId.HasValue
                ? cxp.Cuotas.FirstOrDefault(q => q.CuotaCuentaPorPagarId == cuotaId.Value && q.Habilitado)
                    ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, "Cuota de CxP no encontrada.")
                : cxp.Cuotas.Where(q => q.Habilitado).OrderByDescending(q => q.NumeroCuota).FirstOrDefault();

            cxp.ImporteOriginal = decimal.Round(cxp.ImporteOriginal + importeAplicar, 2);
            cxp.ImporteMonedaBase = decimal.Round(cxp.ImporteOriginal * (cxp.TipoCambio > 0m ? cxp.TipoCambio : nota.TipoCambio), 2);
            cxp.SaldoPendiente = decimal.Round(cxp.SaldoPendiente + importeAplicar, 2);
            cxp.Estado = cxp.SaldoPendiente < cxp.ImporteOriginal
                ? EstadoCuentaPorPagar.ParcialmentePagada
                : EstadoCuentaPorPagar.Pendiente;

            if (cuotaDestino is not null)
            {
                cuotaDestino.ImporteCuota = decimal.Round(cuotaDestino.ImporteCuota + importeAplicar, 2);
                cuotaDestino.SaldoCuota = decimal.Round(cuotaDestino.SaldoCuota + importeAplicar, 2);
                cuotaDestino.FechaModificacion = ahora;
                cuotaDestino.ModificadoPorUsuarioId = usuarioId;
                AvanzarRowVersionSiEnMemoria(cuotaDestino);
            }

            RegistrarAplicacionCxp(nota, cxp.CuentaPorPagarId, cuotaDestino?.CuotaCuentaPorPagarId, fechaAplicacion, importeAplicar, saldoAnterior, cxp.SaldoPendiente, observacion, ahora, usuarioId);

            _context.MovimientoCuentaPorPagar.Add(new MovimientoCuentaPorPagar
            {
                CuentaPorPagarId = cxp.CuentaPorPagarId,
                TipoMovimiento = TipoMovimientoCuentaPorPagar.NotaDebito,
                FechaMovimiento = ahora,
                Importe = importeAplicar,
                SaldoAnterior = saldoAnterior,
                SaldoPosterior = cxp.SaldoPendiente,
                Descripcion = Truncar($"Aplicación Nota de Débito {docRef}", 250),
                DocumentoReferencia = Truncar(docRef, 50),
                FechaCreacion = ahora,
                CreadoPorUsuarioId = usuarioId,
                Habilitado = true,
                RowVersion = NuevoRowVersionSiEnMemoria()
            });
        }

        cxp.FechaModificacion = ahora;
        cxp.ModificadoPorUsuarioId = usuarioId;
        AvanzarRowVersionSiEnMemoria(cxp);

        nota.ImporteAplicado = decimal.Round(nota.ImporteAplicado + importeAplicar, 2);
        nota.SaldoDisponible = decimal.Round(nota.ImporteTotal - nota.ImporteAplicado, 2);
        if (nota.SaldoDisponible == 0m && nota.Estado == NotasCreditoDebitoConstantes.EstadoEmitida)
            nota.Estado = NotasCreditoDebitoConstantes.EstadoAplicada;
        nota.FechaModificacion = ahora;
        nota.ModificadoPorUsuarioId = usuarioId;
        AvanzarRowVersionSiEnMemoria(nota);
    }

    private async Task RevertirAplicacionAsync(
        NotaCreditoDebito nota,
        AplicacionNotaCreditoDebito app,
        string motivo,
        int usuarioId,
        DateTime ahora,
        CancellationToken cancellationToken)
    {
        var docRef = $"{nota.TipoComprobanteCodigo} {nota.Serie}-{nota.Numero}";
        if (app.CuentaPorCobrarId.HasValue)
        {
            var cxc = await _context.CuentaPorCobrar.Include(c => c.Cuotas)
                .FirstAsync(c => c.CuentaPorCobrarId == app.CuentaPorCobrarId.Value, cancellationToken);
            var saldoAnt = cxc.SaldoPendiente;

            if (nota.TipoNota == NotasCreditoDebitoConstantes.TipoNotaCredito)
            {
                if (decimal.Round(cxc.SaldoPendiente + app.ImporteAplicado, 2) > cxc.ImporteOriginal)
                    throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, "No es posible revertir la NC porque la CxC excedería su importe original.");

                cxc.SaldoPendiente = decimal.Round(cxc.SaldoPendiente + app.ImporteAplicado, 2);
                if (app.CuotaCuentaPorCobrarId.HasValue)
                {
                    var q = cxc.Cuotas.First(x => x.CuotaCuentaPorCobrarId == app.CuotaCuentaPorCobrarId.Value);
                    q.SaldoCuota = decimal.Round(q.SaldoCuota + app.ImporteAplicado, 2);
                    q.Estado = q.SaldoCuota >= q.ImporteCuota ? EstadoCuotaCuentaPorCobrar.Pendiente : EstadoCuotaCuentaPorCobrar.ParcialmenteCobrada;
                    q.FechaModificacion = ahora;
                    q.ModificadoPorUsuarioId = usuarioId;
                    AvanzarRowVersionSiEnMemoria(q);
                }
            }
            else
            {
                if (cxc.SaldoPendiente < app.ImporteAplicado)
                    throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, "No es posible revertir la Nota de Débito porque el saldo pendiente actual es menor al importe aplicado (ya fue cobrado).");

                cxc.ImporteOriginal = decimal.Round(cxc.ImporteOriginal - app.ImporteAplicado, 2);
                cxc.ImporteMonedaBase = decimal.Round(cxc.ImporteOriginal * (cxc.TipoCambio > 0m ? cxc.TipoCambio : nota.TipoCambio), 2);
                cxc.SaldoPendiente = decimal.Round(cxc.SaldoPendiente - app.ImporteAplicado, 2);

                if (app.CuotaCuentaPorCobrarId.HasValue)
                {
                    var q = cxc.Cuotas.First(x => x.CuotaCuentaPorCobrarId == app.CuotaCuentaPorCobrarId.Value);
                    q.ImporteCuota = decimal.Round(q.ImporteCuota - app.ImporteAplicado, 2);
                    q.SaldoCuota = decimal.Round(q.SaldoCuota - app.ImporteAplicado, 2);
                    q.Estado = q.SaldoCuota == 0m ? EstadoCuotaCuentaPorCobrar.Cobrada : q.SaldoCuota < q.ImporteCuota ? EstadoCuotaCuentaPorCobrar.ParcialmenteCobrada : EstadoCuotaCuentaPorCobrar.Pendiente;
                    q.FechaModificacion = ahora;
                    q.ModificadoPorUsuarioId = usuarioId;
                    AvanzarRowVersionSiEnMemoria(q);
                }
            }

            cxc.Estado = cxc.SaldoPendiente == 0m ? EstadoCuentaPorCobrar.Cobrada
                : cxc.SaldoPendiente < cxc.ImporteOriginal ? EstadoCuentaPorCobrar.ParcialmenteCobrada
                : EstadoCuentaPorCobrar.Pendiente;
            cxc.FechaModificacion = ahora;
            cxc.ModificadoPorUsuarioId = usuarioId;
            AvanzarRowVersionSiEnMemoria(cxc);

            _context.MovimientoCuentaPorCobrar.Add(new MovimientoCuentaPorCobrar
            {
                CuentaPorCobrarId = cxc.CuentaPorCobrarId,
                CuotaCuentaPorCobrarId = app.CuotaCuentaPorCobrarId,
                TipoMovimiento = TipoMovimientoCuentaPorCobrar.ReversionNota,
                Importe = app.ImporteAplicado,
                SaldoAnterior = saldoAnt,
                SaldoPosterior = cxc.SaldoPendiente,
                Referencia = Truncar($"REV {docRef} - {motivo}", 120),
                DocumentoOrigen = $"NOTA_CREDITO_DEBITO:{nota.NotaCreditoDebitoId}",
                FechaCreacion = ahora,
                CreadoPorUsuarioId = usuarioId,
                Habilitado = true,
                RowVersion = NuevoRowVersionSiEnMemoria()
            });
        }
        else if (app.CuentaPorPagarId.HasValue)
        {
            var cxp = await _context.CuentaPorPagar.Include(c => c.Cuotas)
                .FirstAsync(c => c.CuentaPorPagarId == app.CuentaPorPagarId.Value, cancellationToken);
            var saldoAnt = cxp.SaldoPendiente;

            if (nota.TipoNota == NotasCreditoDebitoConstantes.TipoNotaCredito)
            {
                if (decimal.Round(cxp.SaldoPendiente + app.ImporteAplicado, 2) > cxp.ImporteOriginal)
                    throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, "No es posible revertir la NC porque la CxP excedería su importe original.");

                cxp.SaldoPendiente = decimal.Round(cxp.SaldoPendiente + app.ImporteAplicado, 2);
                if (app.CuotaCuentaPorPagarId.HasValue)
                {
                    var q = cxp.Cuotas.First(x => x.CuotaCuentaPorPagarId == app.CuotaCuentaPorPagarId.Value);
                    q.SaldoCuota = decimal.Round(q.SaldoCuota + app.ImporteAplicado, 2);
                    q.FechaModificacion = ahora;
                    q.ModificadoPorUsuarioId = usuarioId;
                    AvanzarRowVersionSiEnMemoria(q);
                }
            }
            else
            {
                if (cxp.SaldoPendiente < app.ImporteAplicado)
                    throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, "No es posible revertir la Nota de Débito porque el saldo pendiente actual es menor al importe aplicado (ya fue pagado).");

                cxp.ImporteOriginal = decimal.Round(cxp.ImporteOriginal - app.ImporteAplicado, 2);
                cxp.ImporteMonedaBase = decimal.Round(cxp.ImporteOriginal * (cxp.TipoCambio > 0m ? cxp.TipoCambio : nota.TipoCambio), 2);
                cxp.SaldoPendiente = decimal.Round(cxp.SaldoPendiente - app.ImporteAplicado, 2);

                if (app.CuotaCuentaPorPagarId.HasValue)
                {
                    var q = cxp.Cuotas.First(x => x.CuotaCuentaPorPagarId == app.CuotaCuentaPorPagarId.Value);
                    q.ImporteCuota = decimal.Round(q.ImporteCuota - app.ImporteAplicado, 2);
                    q.SaldoCuota = decimal.Round(q.SaldoCuota - app.ImporteAplicado, 2);
                    q.FechaModificacion = ahora;
                    q.ModificadoPorUsuarioId = usuarioId;
                    AvanzarRowVersionSiEnMemoria(q);
                }
            }

            cxp.Estado = cxp.SaldoPendiente == 0m ? EstadoCuentaPorPagar.Pagada
                : cxp.SaldoPendiente < cxp.ImporteOriginal ? EstadoCuentaPorPagar.ParcialmentePagada
                : EstadoCuentaPorPagar.Pendiente;
            cxp.FechaModificacion = ahora;
            cxp.ModificadoPorUsuarioId = usuarioId;
            AvanzarRowVersionSiEnMemoria(cxp);

            _context.MovimientoCuentaPorPagar.Add(new MovimientoCuentaPorPagar
            {
                CuentaPorPagarId = cxp.CuentaPorPagarId,
                TipoMovimiento = TipoMovimientoCuentaPorPagar.ReversionNota,
                FechaMovimiento = ahora,
                Importe = app.ImporteAplicado,
                SaldoAnterior = saldoAnt,
                SaldoPosterior = cxp.SaldoPendiente,
                Descripcion = Truncar($"Reversión {docRef} - {motivo}", 250),
                DocumentoReferencia = Truncar(docRef, 50),
                FechaCreacion = ahora,
                CreadoPorUsuarioId = usuarioId,
                Habilitado = true,
                RowVersion = NuevoRowVersionSiEnMemoria()
            });
        }
    }

    private async Task<List<AsientoContableDetalle>> ConstruirLineasAsientoNotaAsync(
        NotaCreditoDebito nota,
        CancellationToken cancellationToken)
    {
        var esVenta = nota.Ambito == NotasCreditoDebitoConstantes.AmbitoVenta;
        var esNC = nota.TipoNota == NotasCreditoDebitoConstantes.TipoNotaCredito;

        // 1. Buscar asiento original vinculado para conservar cuentas, IGV y centros de costo
        long? asientoOrigenId = null;
        if (esVenta)
        {
            asientoOrigenId = nota.ComprobanteVentaOrigen?.AsientoReconocimientoId
                ?? (nota.CuentaPorCobrarOrigenId.HasValue
                    ? (await _context.CuentaPorCobrar.AsNoTracking().FirstOrDefaultAsync(c => c.CuentaPorCobrarId == nota.CuentaPorCobrarOrigenId.Value, cancellationToken))?.AsientoReconocimientoId
                    : null);
        }
        else if (nota.CuentaPorPagarOrigenId.HasValue)
        {
            asientoOrigenId = (await _context.CuentaPorPagar.AsNoTracking()
                .FirstOrDefaultAsync(c => c.CuentaPorPagarId == nota.CuentaPorPagarOrigenId.Value, cancellationToken))?.AsientoReconocimientoId;
        }

        if (!asientoOrigenId.HasValue)
        {
            var tipoOpOrig = esVenta ? DAParametrizacionContable.VentaMercaderia : DAParametrizacionContable.ReconocimientoFacturaProveedor;
            var docTipoOrig = esVenta ? "COMPROBANTE_VENTA" : "COMPROBANTE_PROVEEDOR";
            var docIdOrig = esVenta ? nota.ComprobanteVentaOrigenId!.Value : nota.ComprobanteProveedorOrigenId!.Value;
            asientoOrigenId = await _context.AsientoContable.AsNoTracking()
                .Where(a => a.Habilitado && a.TipoOperacionCodigo == tipoOpOrig && a.TipoDocumentoOrigen == docTipoOrig && a.DocumentoOrigenId == docIdOrig && a.Estado != EstadoAsientoContable.Anulado)
                .Select(a => (long?)a.AsientoContableId)
                .FirstOrDefaultAsync(cancellationToken);
        }

        int cuentaCxId = 0;
        int cuentaIgvId = 0;
        var baseDistOriginal = new List<(int CuentaId, int? CentroCostoId, decimal Proporcion)>();

        if (asientoOrigenId.HasValue)
        {
            var dets = await _context.AsientoContableDetalle
                .AsNoTracking()
                .Include(d => d.CuentaContable)
                .Where(d => d.AsientoContableId == asientoOrigenId.Value)
                .ToListAsync(cancellationToken);

            var lineaTotal = esVenta
                ? dets.FirstOrDefault(d => string.Equals(d.Concepto, "TOTAL", StringComparison.OrdinalIgnoreCase) && d.Debe > 0) ?? dets.FirstOrDefault(d => d.Debe > 0)
                : dets.FirstOrDefault(d => string.Equals(d.Concepto, "TOTAL", StringComparison.OrdinalIgnoreCase) && d.Haber > 0) ?? dets.FirstOrDefault(d => d.Haber > 0);
            if (lineaTotal is not null) cuentaCxId = lineaTotal.CuentaContableId;

            var lineaIgv = dets.FirstOrDefault(d => string.Equals(d.Concepto, "IMPUESTO", StringComparison.OrdinalIgnoreCase)
                || (d.CuentaContable?.Codigo.StartsWith("4011", StringComparison.Ordinal) ?? false));
            if (lineaIgv is not null) cuentaIgvId = lineaIgv.CuentaContableId;

            var lineasBase = dets
                .Where(d => d.CuentaContableId != cuentaCxId && d.CuentaContableId != cuentaIgvId)
                .ToList();
            var sumaBaseOrig = lineasBase.Sum(d => Math.Max(d.Debe, d.Haber));
            if (sumaBaseOrig > 0m)
            {
                foreach (var lb in lineasBase)
                {
                    var imp = Math.Max(lb.Debe, lb.Haber);
                    baseDistOriginal.Add((lb.CuentaContableId, lb.CentroCostoId, imp / sumaBaseOrig));
                }
            }
        }

        // 2. Complementar desde ParametrizacionContable si faltara alguna cuenta
        if (cuentaCxId == 0 || cuentaIgvId == 0 || baseDistOriginal.Count == 0)
        {
            var tipoOpParam = esVenta ? DAParametrizacionContable.VentaMercaderia : DAParametrizacionContable.ReconocimientoFacturaProveedor;
            var paramsVig = await _context.ParametrizacionContable
                .AsNoTracking()
                .Include(p => p.Detalles)
                .Where(p => p.Habilitado && p.TipoOperacionCodigo == tipoOpParam && p.MonedaCodigo == nota.MonedaCodigo
                    && p.FechaInicio <= nota.FechaContable && (p.FechaFin == null || p.FechaFin >= nota.FechaContable))
                .OrderByDescending(p => p.SucursalId == nota.SucursalId)
                .ThenByDescending(p => p.FechaInicio)
                .FirstOrDefaultAsync(cancellationToken);

            if (paramsVig is not null)
            {
                var dTotal = paramsVig.Detalles.FirstOrDefault(d => d.Habilitado && string.Equals(d.Concepto, "TOTAL", StringComparison.OrdinalIgnoreCase));
                var dImp = paramsVig.Detalles.FirstOrDefault(d => d.Habilitado && string.Equals(d.Concepto, "IMPUESTO", StringComparison.OrdinalIgnoreCase));
                var dBase = paramsVig.Detalles.FirstOrDefault(d => d.Habilitado && string.Equals(d.Concepto, "BASE", StringComparison.OrdinalIgnoreCase));

                if (cuentaCxId == 0) cuentaCxId = dTotal?.CuentaContableId ?? (esVenta ? paramsVig.CuentaDebeId : paramsVig.CuentaHaberId);
                if (cuentaIgvId == 0 && dImp is not null) cuentaIgvId = dImp.CuentaContableId;
                if (baseDistOriginal.Count == 0)
                {
                    var ctaBaseId = dBase?.CuentaContableId ?? (esVenta ? paramsVig.CuentaHaberId : paramsVig.CuentaDebeId);
                    baseDistOriginal.Add((ctaBaseId, paramsVig.CentroCostoId, 1m));
                }
            }
        }

        if (nota.Igv > 0m && cuentaIgvId == 0)
        {
            var ctaIgvFallback = await _context.CuentaContable.AsNoTracking()
                .FirstOrDefaultAsync(c => c.Habilitado && c.PermiteMovimiento && (c.Codigo == "40111" || c.Codigo.StartsWith("4011")), cancellationToken);
            if (ctaIgvFallback is not null) cuentaIgvId = ctaIgvFallback.CuentaContableId;
        }

        if (cuentaCxId == 0)
            throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, "No existe parametrización contable o asiento origen para resolver la cuenta por cobrar/pagar.");
        if (nota.Igv > 0m && cuentaIgvId == 0)
            throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, "No existe cuenta contable configurada para el IGV de la nota.");

        // 3. Resolver líneas de BASE (priorizar CuentaContableId explícita en líneas de la nota si fue indicada)
        var lineasBaseAsiento = new List<(int CuentaId, int? CentroCostoId, decimal Importe)>();
        var detallesConCuenta = nota.Detalles.Where(d => d.Habilitado && d.CuentaContableId.HasValue && d.BaseImponible > 0m).ToList();
        if (detallesConCuenta.Count == nota.Detalles.Count(d => d.Habilitado && d.BaseImponible > 0m) && detallesConCuenta.Count > 0)
        {
            foreach (var grp in detallesConCuenta.GroupBy(d => new { CuentaId = d.CuentaContableId!.Value, d.CentroCostoId }))
                lineasBaseAsiento.Add((grp.Key.CuentaId, grp.Key.CentroCostoId, decimal.Round(grp.Sum(x => x.BaseImponible), 2)));
        }
        else
        {
            if (baseDistOriginal.Count == 0)
                throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, "No se pudo resolver la cuenta de ingresos/gastos para la base imponible de la nota.");

            var ccOverride = nota.Detalles.FirstOrDefault(d => d.Habilitado && d.CentroCostoId.HasValue)?.CentroCostoId;
            var acumulado = 0m;
            for (var i = 0; i < baseDistOriginal.Count; i++)
            {
                var item = baseDistOriginal[i];
                var imp = i == baseDistOriginal.Count - 1
                    ? decimal.Round(nota.BaseImponible - acumulado, 2)
                    : decimal.Round(nota.BaseImponible * item.Proporcion, 2);
                acumulado = decimal.Round(acumulado + imp, 2);
                if (imp > 0m)
                    lineasBaseAsiento.Add((item.CuentaId, ccOverride ?? item.CentroCostoId, imp));
            }
        }

        // Validar cuentas activas y con movimiento + centro de costo obligatorio si aplica
        var allCtaIds = lineasBaseAsiento.Select(x => x.CuentaId).Append(cuentaCxId).ToList();
        if (nota.Igv > 0m) allCtaIds.Add(cuentaIgvId);
        var cuentasDict = await _context.CuentaContable.AsNoTracking()
            .Where(c => allCtaIds.Contains(c.CuentaContableId))
            .ToDictionaryAsync(c => c.CuentaContableId, cancellationToken);

        foreach (var cid in allCtaIds.Distinct())
        {
            if (!cuentasDict.TryGetValue(cid, out var cta) || !cta.Habilitado || !cta.PermiteMovimiento)
                throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"La cuenta contable {cid} está inhabilitada o no permite movimiento.");
        }

        // Dirección contable:
        // NC Venta:  Debe BASE + Debe IGV / Haber CxC
        // ND Venta:  Debe CxC  / Haber BASE + Haber IGV
        // NC Compra: Debe CxP  / Haber BASE + Haber IGV
        // ND Compra: Debe BASE + Debe IGV / Haber CxP
        var cxEnHaber = (esVenta && esNC) || (!esVenta && !esNC);
        var resultado = new List<AsientoContableDetalle>
        {
            new()
            {
                CuentaContableId = cuentaCxId,
                Concepto = "TOTAL",
                Debe = cxEnHaber ? 0m : nota.ImporteTotal,
                Haber = cxEnHaber ? nota.ImporteTotal : 0m
            }
        };

        foreach (var lb in lineasBaseAsiento)
        {
            var cta = cuentasDict[lb.CuentaId];
            if (cta.RequiereCentroCosto && !lb.CentroCostoId.HasValue)
                throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"La cuenta '{cta.Codigo}' requiere centro de costo.");

            resultado.Add(new AsientoContableDetalle
            {
                CuentaContableId = lb.CuentaId,
                CentroCostoId = lb.CentroCostoId,
                Concepto = "BASE",
                Debe = cxEnHaber ? lb.Importe : 0m,
                Haber = cxEnHaber ? 0m : lb.Importe
            });
        }

        if (nota.Igv > 0m)
        {
            resultado.Add(new AsientoContableDetalle
            {
                CuentaContableId = cuentaIgvId,
                Concepto = "IMPUESTO",
                Debe = cxEnHaber ? nota.Igv : 0m,
                Haber = cxEnHaber ? 0m : nota.Igv
            });
        }

        return resultado;
    }

    private sealed record OrigenComprobanteInfo(
        int SucursalId,
        int? ClienteId,
        int? ProveedorId,
        long? ComprobanteVentaId,
        long? ComprobanteProveedorId,
        long? CuentaPorCobrarId,
        long? CuentaPorPagarId,
        decimal Subtotal,
        decimal Impuesto,
        decimal ImporteTotal,
        decimal? SaldoCuentaPendiente,
        string Referencia);

    private async Task<OrigenComprobanteInfo> ResolverYValidarOrigenAsync(
        string ambito,
        string tipoNota,
        long comprobanteOrigenId,
        DateOnly fechaEmisionNota,
        string monedaCodigo,
        CancellationToken cancellationToken)
    {
        if (ambito == NotasCreditoDebitoConstantes.AmbitoVenta)
        {
            var cv = await _context.ComprobanteVenta.AsNoTracking()
                .Include(c => c.Venta)
                .FirstOrDefaultAsync(c => c.ComprobanteVentaId == comprobanteOrigenId && c.Habilitado, cancellationToken)
                ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe el comprobante de venta {comprobanteOrigenId}.");

            if (cv.Estado == EstadoComprobanteVenta.Anulado || cv.Venta.Estado == EstadoVenta.Anulada)
                throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, "No se puede emitir una nota sobre un comprobante de venta anulado.");
            if (fechaEmisionNota < cv.FechaEmision)
                throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"La fecha de la nota ({fechaEmisionNota:yyyy-MM-dd}) no puede ser anterior al comprobante origen ({cv.FechaEmision:yyyy-MM-dd}).");
            if (!string.Equals(cv.MonedaCodigo, monedaCodigo, StringComparison.OrdinalIgnoreCase))
                throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"La moneda de la nota ({monedaCodigo}) debe coincidir con el comprobante origen ({cv.MonedaCodigo}).");

            var cxc = await _context.CuentaPorCobrar.AsNoTracking()
                .FirstOrDefaultAsync(c => c.ComprobanteVentaId == cv.ComprobanteVentaId && c.Habilitado && c.Estado != EstadoCuentaPorCobrar.Anulada, cancellationToken);

            return new OrigenComprobanteInfo(
                cv.SucursalId, cv.ClienteId, null, cv.ComprobanteVentaId, null,
                cxc?.CuentaPorCobrarId, null, cv.Subtotal, cv.Impuesto, cv.ImporteTotal,
                cxc?.SaldoPendiente, $"{cv.TipoComprobanteCodigo} {cv.Serie}-{cv.Numero}");
        }
        else
        {
            var cp = await _context.ComprobanteProveedor.AsNoTracking()
                .Include(c => c.Recepcion)
                .Include(c => c.OrdenCompra)
                .FirstOrDefaultAsync(c => c.ComprobanteProveedorId == comprobanteOrigenId && c.Habilitado, cancellationToken)
                ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe el comprobante de proveedor {comprobanteOrigenId}.");

            if (fechaEmisionNota < cp.FechaEmision)
                throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"La fecha de la nota ({fechaEmisionNota:yyyy-MM-dd}) no puede ser anterior al comprobante origen ({cp.FechaEmision:yyyy-MM-dd}).");
            if (!string.Equals(cp.MonedaCodigo, monedaCodigo, StringComparison.OrdinalIgnoreCase))
                throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"La moneda de la nota ({monedaCodigo}) debe coincidir con el comprobante origen ({cp.MonedaCodigo}).");

            var cxp = await _context.CuentaPorPagar.AsNoTracking()
                .FirstOrDefaultAsync(c => c.ComprobanteProveedorId == cp.ComprobanteProveedorId && c.Habilitado && c.Estado != EstadoCuentaPorPagar.Anulada, cancellationToken);

            var sucursalId = cp.Recepcion?.SucursalId ?? cp.OrdenCompra?.SucursalId
                ?? (await _context.Sucursal.AsNoTracking().Where(s => s.Habilitado && s.Activo).OrderBy(s => s.Id).Select(s => s.Id).FirstAsync(cancellationToken));

            return new OrigenComprobanteInfo(
                sucursalId, null, cp.ProveedorId, null, cp.ComprobanteProveedorId,
                null, cxp?.CuentaPorPagarId, cp.Subtotal, cp.Impuesto, cp.ImporteTotal,
                cxp?.SaldoPendiente, $"{cp.TipoComprobanteCodigo} {cp.Serie}-{cp.Numero}");
        }
    }

    private async Task ValidarSaldoDisponibleOrigenAsync(
        string ambito,
        string tipoNota,
        OrigenComprobanteInfo origen,
        decimal importeNota,
        long? excluirNotaId,
        CancellationToken cancellationToken)
    {
        if (tipoNota != NotasCreditoDebitoConstantes.TipoNotaCredito)
            return;

        decimal totalNcPrevias;
        if (ambito == NotasCreditoDebitoConstantes.AmbitoVenta)
        {
            totalNcPrevias = await _context.NotaCreditoDebito.AsNoTracking()
                .Where(n => n.Habilitado
                    && n.ComprobanteVentaOrigenId == origen.ComprobanteVentaId
                    && n.TipoNota == NotasCreditoDebitoConstantes.TipoNotaCredito
                    && n.Estado != NotasCreditoDebitoConstantes.EstadoAnulada
                    && n.Estado != NotasCreditoDebitoConstantes.EstadoRevertida
                    && (!excluirNotaId.HasValue || n.NotaCreditoDebitoId != excluirNotaId.Value))
                .SumAsync(n => (decimal?)n.ImporteTotal, cancellationToken) ?? 0m;
        }
        else
        {
            totalNcPrevias = await _context.NotaCreditoDebito.AsNoTracking()
                .Where(n => n.Habilitado
                    && n.ComprobanteProveedorOrigenId == origen.ComprobanteProveedorId
                    && n.TipoNota == NotasCreditoDebitoConstantes.TipoNotaCredito
                    && n.Estado != NotasCreditoDebitoConstantes.EstadoAnulada
                    && n.Estado != NotasCreditoDebitoConstantes.EstadoRevertida
                    && (!excluirNotaId.HasValue || n.NotaCreditoDebitoId != excluirNotaId.Value))
                .SumAsync(n => (decimal?)n.ImporteTotal, cancellationToken) ?? 0m;
        }

        var disponibleComprobante = decimal.Round(origen.ImporteTotal - totalNcPrevias, 2);
        if (importeNota > disponibleComprobante)
        {
            throw new AsientoContableException(
                TipoErrorAsientoContable.NoProcesable,
                $"La nota de crédito ({importeNota:F2}) supera el importe disponible del comprobante {origen.Referencia} ({disponibleComprobante:F2}, considerando {totalNcPrevias:F2} en notas previas).");
        }

        if (origen.SaldoCuentaPendiente.HasValue && importeNota > origen.SaldoCuentaPendiente.Value)
        {
            throw new AsientoContableException(
                TipoErrorAsientoContable.NoProcesable,
                $"La nota de crédito ({importeNota:F2}) excede el saldo pendiente actual en {(ambito == NotasCreditoDebitoConstantes.AmbitoVenta ? "CxC" : "CxP")} ({origen.SaldoCuentaPendiente.Value:F2}).");
        }
    }

    private async Task ValidarNoDuplicadoAsync(
        string ambito,
        int? proveedorId,
        string tipoNota,
        string serie,
        string numero,
        long? excluirNotaId,
        CancellationToken cancellationToken)
    {
        var duplicado = ambito == NotasCreditoDebitoConstantes.AmbitoVenta
            ? await _context.NotaCreditoDebito.AsNoTracking().AnyAsync(n =>
                n.Habilitado && n.Ambito == ambito && n.TipoNota == tipoNota && n.Serie == serie && n.Numero == numero
                && n.Estado != NotasCreditoDebitoConstantes.EstadoAnulada
                && (!excluirNotaId.HasValue || n.NotaCreditoDebitoId != excluirNotaId.Value), cancellationToken)
            : await _context.NotaCreditoDebito.AsNoTracking().AnyAsync(n =>
                n.Habilitado && n.Ambito == ambito && n.ProveedorId == proveedorId && n.TipoNota == tipoNota && n.Serie == serie && n.Numero == numero
                && n.Estado != NotasCreditoDebitoConstantes.EstadoAnulada
                && (!excluirNotaId.HasValue || n.NotaCreditoDebitoId != excluirNotaId.Value), cancellationToken);

        if (duplicado)
        {
            throw new AsientoContableException(
                TipoErrorAsientoContable.Conflicto,
                $"Ya existe una {tipoNota} activa con serie y correlativo {serie}-{numero}.");
        }
    }

    private async Task<(List<NotaCreditoDebitoDetalle> Lineas, decimal TotalBase, decimal TotalIgv, decimal TotalNota)> ConstruirYValidarLineasAsync(
        List<NotaCreditoDebitoLineaInputDto> entradas,
        decimal tasaIgv,
        CancellationToken cancellationToken)
    {
        if (tasaIgv < 0m || tasaIgv > 100m)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El porcentaje de IGV debe estar entre 0 y 100.");

        var prodIds = entradas.Where(x => x.ProductoId.HasValue).Select(x => x.ProductoId!.Value).Distinct().ToList();
        if (prodIds.Count > 0)
        {
            var countProd = await _context.Producto.AsNoTracking().CountAsync(p => prodIds.Contains(p.Id) && p.Habilitado, cancellationToken);
            if (countProd != prodIds.Count)
                throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, "Uno o más productos indicados no existen.");
        }

        var ctaIds = entradas.Where(x => x.CuentaContableId.HasValue).Select(x => x.CuentaContableId!.Value).Distinct().ToList();
        if (ctaIds.Count > 0)
        {
            var countCta = await _context.CuentaContable.AsNoTracking().CountAsync(c => ctaIds.Contains(c.CuentaContableId) && c.Habilitado && c.PermiteMovimiento, cancellationToken);
            if (countCta != ctaIds.Count)
                throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, "Una o más cuentas contables de detalle no existen o no permiten movimiento.");
        }

        var ccIds = entradas.Where(x => x.CentroCostoId.HasValue).Select(x => x.CentroCostoId!.Value).Distinct().ToList();
        if (ccIds.Count > 0)
        {
            var countCc = await _context.CentroCosto.AsNoTracking().CountAsync(c => ccIds.Contains(c.CentroCostoId), cancellationToken);
            if (countCc != ccIds.Count)
                throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, "Uno o más centros de costo no existen.");
        }

        var lineas = new List<NotaCreditoDebitoDetalle>();
        decimal totalBase = 0m, totalIgv = 0m;
        var num = 1;

        foreach (var item in entradas)
        {
            if (item.Cantidad <= 0m || item.ValorUnitario < 0m)
                throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "La cantidad debe ser mayor que cero y el valor unitario no puede ser negativo.");

            var baseLinea = decimal.Round(item.Cantidad * item.ValorUnitario, 2);
            var igvLinea = item.AfectoIgv ? decimal.Round(baseLinea * (tasaIgv / 100m), 2) : 0m;
            var totalLinea = decimal.Round(baseLinea + igvLinea, 2);
            if (totalLinea <= 0m)
                throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Cada línea de la nota debe tener un importe total mayor que cero.");

            lineas.Add(new NotaCreditoDebitoDetalle
            {
                NumeroLinea = num++,
                ProductoId = item.ProductoId,
                CuentaContableId = item.CuentaContableId,
                CentroCostoId = item.CentroCostoId,
                Descripcion = Truncar(item.Descripcion.Trim(), 300),
                Cantidad = item.Cantidad,
                ValorUnitario = item.ValorUnitario,
                BaseImponible = baseLinea,
                AfectoIgv = item.AfectoIgv,
                PorcentajeIgv = item.AfectoIgv ? tasaIgv : 0m,
                Igv = igvLinea,
                ImporteTotal = totalLinea
            });

            totalBase = decimal.Round(totalBase + baseLinea, 2);
            totalIgv = decimal.Round(totalIgv + igvLinea, 2);
        }

        var totalNota = decimal.Round(totalBase + totalIgv, 2);
        if (totalNota <= 0m)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El importe total de la nota debe ser mayor que cero.");

        return (lineas, totalBase, totalIgv, totalNota);
    }

    private async Task<string> AsegurarTipoComprobanteNotaAsync(string tipoCodigoDefault, string sunatCodigo, bool incrementa, CancellationToken cancellationToken)
    {
        var existente = await _context.TipoComprobante.AsNoTracking()
            .Where(t => t.Habilitado && t.CodigoSunat == sunatCodigo)
            .OrderBy(t => t.TipoComprobanteCodigo)
            .Select(t => t.TipoComprobanteCodigo)
            .FirstOrDefaultAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(existente))
            return existente;

        var codigo = tipoCodigoDefault.Length <= 10 ? tipoCodigoDefault : tipoCodigoDefault[..10];
        var yaExisteCodigo = await _context.TipoComprobante.AnyAsync(t => t.TipoComprobanteCodigo == codigo, cancellationToken);
        if (!yaExisteCodigo)
        {
            _context.TipoComprobante.Add(new TipoComprobante
            {
                TipoComprobanteCodigo = codigo,
                Nombre = incrementa ? "Nota de Débito" : "Nota de Crédito",
                CodigoSunat = sunatCodigo,
                IncrementaDeuda = incrementa,
                DisminuyeDeuda = !incrementa,
                RequiereSerie = true,
                Habilitado = true
            });
            await _context.SaveChangesAsync(cancellationToken);
        }
        return codigo;
    }

    private static (string Ambito, string TipoNota, string TipoComprobanteCodigo, string CodigoSunatDoc, string CodigoMotivo, string DescMotivo) NormalizarYValidarCatalogos(
        string? ambitoInput, string? tipoNotaInput, string? codigoMotivoInput)
    {
        var amb = (ambitoInput ?? string.Empty).Trim().ToUpperInvariant();
        if (amb is not (NotasCreditoDebitoConstantes.AmbitoVenta or NotasCreditoDebitoConstantes.AmbitoCompra))
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Ambito debe ser VENTA o COMPRA.");

        var tn = (tipoNotaInput ?? string.Empty).Trim().ToUpperInvariant();
        if (tn is not (NotasCreditoDebitoConstantes.TipoNotaCredito or NotasCreditoDebitoConstantes.TipoNotaDebito))
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "TipoNota debe ser NOTA_CREDITO o NOTA_DEBITO.");

        var mot = (codigoMotivoInput ?? string.Empty).Trim().PadLeft(2, '0');
        var catalogo = tn == NotasCreditoDebitoConstantes.TipoNotaCredito
            ? NotasCreditoDebitoConstantes.Catalogo09MotivosNotaCredito
            : NotasCreditoDebitoConstantes.Catalogo10MotivosNotaDebito;

        if (!catalogo.TryGetValue(mot, out var desc))
        {
            throw new AsientoContableException(
                TipoErrorAsientoContable.DatosInvalidos,
                $"Código de motivo SUNAT '{codigoMotivoInput}' inválido para {tn}.");
        }

        var sunatDoc = tn == NotasCreditoDebitoConstantes.TipoNotaCredito
            ? NotasCreditoDebitoConstantes.SunatTipoNotaCredito
            : NotasCreditoDebitoConstantes.SunatTipoNotaDebito;

        var tipoCompDefault = tn == NotasCreditoDebitoConstantes.TipoNotaCredito
            ? "NOTA_CRED"
            : "NOTA_DEB";

        return (amb, tn, tipoCompDefault, sunatDoc, mot, desc);
    }

    private async Task<decimal> ResolverTipoCambioAsync(Moneda moneda, decimal? tcInput, DateOnly fecha, CancellationToken cancellationToken)
    {
        if (moneda.EsMonedaBase)
            return 1m;

        if (tcInput.HasValue && tcInput.Value > 0m)
            return decimal.Round(tcInput.Value, 6);

        var tcDb = await _context.TipoCambio.AsNoTracking()
            .Where(t => t.MonedaOrigenCodigo == moneda.MonedaCodigo && t.MonedaDestinoCodigo == "PEN" && t.Fecha <= fecha)
            .OrderByDescending(t => t.Fecha)
            .FirstOrDefaultAsync(cancellationToken);

        if (tcDb is null || tcDb.TasaVenta <= 0m)
        {
            throw new AsientoContableException(
                TipoErrorAsientoContable.NoProcesable,
                $"Debe indicar un TipoCambio válido para la moneda extranjera {moneda.MonedaCodigo}.");
        }

        return tcDb.TasaVenta;
    }

    private async Task<PeriodoContable> ValidarPeriodoAbiertoAsync(DateOnly fecha, CancellationToken cancellationToken)
    {
        var p = await _context.PeriodoContable.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Habilitado && x.Anio == fecha.Year && x.Mes == fecha.Month, cancellationToken);
        if (p is null || p.Estado != EstadoPeriodoContable.Abierto)
            throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"El período contable {fecha:yyyy-MM} no existe o está cerrado.");
        return p;
    }

    private async Task<int?> ObtenerPeriodoIdAsync(DateOnly fecha, CancellationToken cancellationToken) =>
        await _context.PeriodoContable.AsNoTracking()
            .Where(x => x.Habilitado && x.Anio == fecha.Year && x.Mes == fecha.Month)
            .Select(x => (int?)x.PeriodoContableId)
            .FirstOrDefaultAsync(cancellationToken);

    private static decimal InferirTasaIgv(decimal subtotal, decimal impuesto)
    {
        if (subtotal > 0m && impuesto > 0m)
            return decimal.Round(impuesto / subtotal * 100m, 2);
        return impuesto == 0m ? 0m : 18m;
    }

    private static string ResolverTipoOperacionNota(string ambito, string tipoNota) =>
        (ambito, tipoNota) switch
        {
            (NotasCreditoDebitoConstantes.AmbitoVenta, NotasCreditoDebitoConstantes.TipoNotaCredito) => DAParametrizacionContable.NotaCreditoVenta,
            (NotasCreditoDebitoConstantes.AmbitoVenta, NotasCreditoDebitoConstantes.TipoNotaDebito) => DAParametrizacionContable.NotaDebitoVenta,
            (NotasCreditoDebitoConstantes.AmbitoCompra, NotasCreditoDebitoConstantes.TipoNotaCredito) => DAParametrizacionContable.NotaCreditoCompra,
            _ => DAParametrizacionContable.NotaDebitoCompra
        };

    private static void DescontarCuotaCxc(CuotaCuentaPorCobrar q, decimal importe, DateTime ahora, int usuarioId)
    {
        q.SaldoCuota = decimal.Round(q.SaldoCuota - importe, 2);
        q.Estado = q.SaldoCuota == 0m ? EstadoCuotaCuentaPorCobrar.Cobrada : EstadoCuotaCuentaPorCobrar.ParcialmenteCobrada;
        q.FechaModificacion = ahora;
        q.ModificadoPorUsuarioId = usuarioId;
        AvanzarRowVersionSiEnMemoria(q);
    }

    private static void DescontarCuotaCxp(CuotaCuentaPorPagar q, decimal importe, DateTime ahora, int usuarioId)
    {
        q.SaldoCuota = decimal.Round(q.SaldoCuota - importe, 2);
        q.FechaModificacion = ahora;
        q.ModificadoPorUsuarioId = usuarioId;
        AvanzarRowVersionSiEnMemoria(q);
    }

    private void RegistrarAplicacionCxc(NotaCreditoDebito nota, long cxcId, long? cuotaId, DateOnly fecha, decimal importe, decimal saldoAnt, decimal saldoPost, string? obs, DateTime ahora, int usuarioId)
    {
        _context.AplicacionNotaCreditoDebito.Add(new AplicacionNotaCreditoDebito
        {
            NotaCreditoDebitoId = nota.NotaCreditoDebitoId,
            CuentaPorCobrarId = cxcId,
            CuotaCuentaPorCobrarId = cuotaId,
            FechaAplicacion = fecha,
            ImporteAplicado = importe,
            SaldoAnterior = saldoAnt,
            SaldoPosterior = saldoPost,
            Estado = NotasCreditoDebitoConstantes.EstadoAplicacionAplicada,
            Observacion = string.IsNullOrWhiteSpace(obs) ? null : Truncar(obs.Trim(), 300),
            FechaCreacion = ahora,
            CreadoPorUsuarioId = usuarioId,
            Habilitado = true,
            RowVersion = NuevoRowVersionSiEnMemoria()
        });
    }

    private void RegistrarAplicacionCxp(NotaCreditoDebito nota, long cxpId, long? cuotaId, DateOnly fecha, decimal importe, decimal saldoAnt, decimal saldoPost, string? obs, DateTime ahora, int usuarioId)
    {
        _context.AplicacionNotaCreditoDebito.Add(new AplicacionNotaCreditoDebito
        {
            NotaCreditoDebitoId = nota.NotaCreditoDebitoId,
            CuentaPorPagarId = cxpId,
            CuotaCuentaPorPagarId = cuotaId,
            FechaAplicacion = fecha,
            ImporteAplicado = importe,
            SaldoAnterior = saldoAnt,
            SaldoPosterior = saldoPost,
            Estado = NotasCreditoDebitoConstantes.EstadoAplicacionAplicada,
            Observacion = string.IsNullOrWhiteSpace(obs) ? null : Truncar(obs.Trim(), 300),
            FechaCreacion = ahora,
            CreadoPorUsuarioId = usuarioId,
            Habilitado = true,
            RowVersion = NuevoRowVersionSiEnMemoria()
        });
    }

    private Task<NotaCreditoDebito?> CargarNotaCompletaAsync(long id, bool asNoTracking, CancellationToken cancellationToken)
    {
        IQueryable<NotaCreditoDebito> q = _context.NotaCreditoDebito;
        if (asNoTracking) q = q.AsNoTracking();
        return q
            .Include(n => n.Sucursal)
            .Include(n => n.Cliente)
            .Include(n => n.Proveedor)
            .Include(n => n.ComprobanteVentaOrigen)
            .Include(n => n.ComprobanteProveedorOrigen)
            .Include(n => n.AsientoContable)
            .Include(n => n.Detalles).ThenInclude(d => d.Producto)
            .Include(n => n.Detalles).ThenInclude(d => d.CuentaContable)
            .Include(n => n.Detalles).ThenInclude(d => d.CentroCosto)
            .Include(n => n.Aplicaciones)
            .FirstOrDefaultAsync(n => n.NotaCreditoDebitoId == id && n.Habilitado, cancellationToken);
    }

    private static NotaCreditoDebitoDto MapearDto(NotaCreditoDebito n)
    {
        var docOrigRef = n.ComprobanteVentaOrigen is not null
            ? $"{n.ComprobanteVentaOrigen.TipoComprobanteCodigo} {n.ComprobanteVentaOrigen.Serie}-{n.ComprobanteVentaOrigen.Numero}"
            : n.ComprobanteProveedorOrigen is not null
                ? $"{n.ComprobanteProveedorOrigen.TipoComprobanteCodigo} {n.ComprobanteProveedorOrigen.Serie}-{n.ComprobanteProveedorOrigen.Numero}"
                : string.Empty;

        return new NotaCreditoDebitoDto(
            n.NotaCreditoDebitoId, n.Codigo, n.Ambito, n.TipoNota, n.TipoComprobanteCodigo, n.CodigoSunatTipoDocumento,
            n.CodigoMotivoSunat, n.DescripcionMotivoSunat, n.Serie, n.Numero, n.FechaEmision, n.FechaContable,
            n.SucursalId, n.Sucursal?.Codigo ?? string.Empty,
            n.ClienteId, n.Cliente?.RazonSocial,
            n.ProveedorId, n.Proveedor?.RazonSocial,
            n.ComprobanteVentaOrigenId, n.ComprobanteProveedorOrigenId, docOrigRef,
            n.CuentaPorCobrarOrigenId, n.CuentaPorPagarOrigenId,
            n.MotivoSustento, n.MonedaCodigo, n.TipoCambio, n.PorcentajeIgv,
            n.BaseImponible, n.Igv, n.ImporteTotal, n.ImporteAplicado, n.SaldoDisponible,
            n.Estado, n.AsientoContableId, n.AsientoContable?.NumeroAsiento,
            n.AsientoReversionId, n.FechaReversionUtc, n.MotivoReversion,
            n.FechaCreacion, n.CreadoPorUsuarioId, Convert.ToBase64String(n.RowVersion),
            n.Detalles.Where(d => d.Habilitado).OrderBy(d => d.NumeroLinea).Select(d => new NotaCreditoDebitoDetalleDto(
                d.NotaCreditoDebitoDetalleId, d.NumeroLinea, d.ProductoId, d.Producto?.Nombre,
                d.CuentaContableId, d.CuentaContable?.Codigo, d.CentroCostoId, d.CentroCosto?.Codigo,
                d.Descripcion, d.Cantidad, d.ValorUnitario, d.BaseImponible, d.AfectoIgv, d.PorcentajeIgv, d.Igv, d.ImporteTotal)).ToList(),
            n.Aplicaciones.Where(a => a.Habilitado).OrderBy(a => a.AplicacionNotaCreditoDebitoId).Select(MapearAplicacion).ToList());
    }

    private static AplicacionNotaCreditoDebitoDto MapearAplicacion(AplicacionNotaCreditoDebito a) => new(
        a.AplicacionNotaCreditoDebitoId, a.NotaCreditoDebitoId,
        a.CuentaPorCobrarId, a.CuotaCuentaPorCobrarId,
        a.CuentaPorPagarId, a.CuotaCuentaPorPagarId,
        a.FechaAplicacion, a.ImporteAplicado, a.SaldoAnterior, a.SaldoPosterior,
        a.Estado, a.Observacion, a.FechaCreacion);

    private async Task ValidarOperacionSucursalAsync(int sucursalId, CancellationToken cancellationToken)
    {
        try
        {
            await _sucursalScope.ValidarOperacionSucursalAsync(sucursalId, cancellationToken);
        }
        catch (AlcanceSucursalException ex)
        {
            throw new AsientoContableException(TipoErrorAsientoContable.NoAutorizado, ex.Message);
        }
    }

    private async Task<IDbContextTransaction?> IniciarTransaccionSiRelacionalAsync(CancellationToken cancellationToken) =>
        _context.Database.IsRelational() && _context.Database.CurrentTransaction is null
            ? await _context.Database.BeginTransactionAsync(cancellationToken)
            : null;

    private static string NormalizarSerieNumero(string? valor, string campo)
    {
        var s = (valor ?? string.Empty).Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(s))
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, $"El campo {campo} es obligatorio.");
        return s;
    }

    private static string NormalizarTextoObligatorio(string? valor, int max, string campo)
    {
        var s = string.Join(" ", (valor ?? string.Empty).Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (string.IsNullOrWhiteSpace(s))
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, $"El campo {campo} es obligatorio.");
        return Truncar(s, max);
    }

    private static string Truncar(string s, int max) => s.Length <= max ? s : s[..max];
    private static string GenerarNumeroTemporal() => $"TMP-{Guid.NewGuid():N}"[..28];
    private static byte[] NuevoRowVersionSiEnMemoria() => [1, 0, 0, 0, 0, 0, 0, 1];
    private static void AvanzarRowVersionSiEnMemoria(Models.Entidades.Base.EntidadAuditable e)
    {
        if (e.RowVersion is { Length: 8 })
            e.RowVersion = [(byte)(e.RowVersion[0] + 1), e.RowVersion[1], e.RowVersion[2], e.RowVersion[3], e.RowVersion[4], e.RowVersion[5], e.RowVersion[6], e.RowVersion[7]];
    }

    private static byte[] DecodificarRowVersionObligatorio(string? rvBase64, string campo)
    {
        if (string.IsNullOrWhiteSpace(rvBase64))
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, $"El campo {campo} es obligatorio.");
        try
        {
            var bytes = Convert.FromBase64String(rvBase64);
            if (bytes.Length != 8)
                throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, $"El campo {campo} es inválido.");
            return bytes;
        }
        catch (FormatException)
        {
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, $"El campo {campo} no tiene formato Base64 válido.");
        }
    }

    private static void ValidarRowVersion(byte[] actual, byte[] solicitado, string mensaje)
    {
        if (!CryptographicOperations.FixedTimeEquals(actual, solicitado))
            throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, mensaje);
    }
}

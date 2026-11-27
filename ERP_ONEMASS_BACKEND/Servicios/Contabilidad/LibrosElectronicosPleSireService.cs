using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace ERP_ONEMASS_BACKEND.Servicios.Contabilidad;

public sealed class LibrosElectronicosPleSireService
{
    private const decimal ToleranciaConciliacion = 0.05m;

    private readonly ApplicationDbContext _context;
    private readonly ISucursalScopeService _sucursalScope;
    private readonly DALibrosContables _daLibros;
    private readonly ILogger<LibrosElectronicosPleSireService> _logger;

    public LibrosElectronicosPleSireService(
        ApplicationDbContext context,
        ISucursalScopeService sucursalScope,
        DALibrosContables daLibros,
        ILogger<LibrosElectronicosPleSireService> logger)
    {
        _context = context;
        _sucursalScope = sucursalScope;
        _daLibros = daLibros;
        _logger = logger;
    }

    // =========================================================
    // 1. CONFIGURACIÓN TRIBUTARIA DE LIBROS
    // =========================================================

    public async Task<List<ConfiguracionLibroElectronicoDto>> ListarConfiguracionesAsync(
        bool soloActivas = false,
        CancellationToken cancellationToken = default)
    {
        var q = _context.ConfiguracionLibroElectronico.AsNoTracking().Where(c => c.Habilitado);
        if (soloActivas) q = q.Where(c => c.Activo);
        var items = await q.OrderBy(c => c.Sistema).ThenBy(c => c.CodigoLibro).ToListAsync(cancellationToken);
        return items.Select(MapearCfg).ToList();
    }

    public async Task<ConfiguracionLibroElectronicoDto?> ObtenerConfiguracionPorIdAsync(int id, CancellationToken cancellationToken = default)
    {
        if (id <= 0) throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Identificador inválido.");
        var cfg = await _context.ConfiguracionLibroElectronico.AsNoTracking()
            .FirstOrDefaultAsync(c => c.ConfiguracionLibroElectronicoId == id && c.Habilitado, cancellationToken);
        return cfg is null ? null : MapearCfg(cfg);
    }

    public async Task<ConfiguracionLibroElectronicoDto> CrearConfiguracionAsync(
        GuardarConfiguracionLibroElectronicoDto dto,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (usuarioId <= 0) throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Usuario inválido.");
        var (ruc, sistema, codigoLibro, nombre, version, oportunidad) = ValidarDatosConfig(dto);

        if (dto.Activo)
        {
            var dup = await _context.ConfiguracionLibroElectronico.AsNoTracking()
                .AnyAsync(c => c.Habilitado && c.Activo && c.RucEmpresa == ruc && c.Sistema == sistema && c.CodigoLibro == codigoLibro, cancellationToken);
            if (dup)
                throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, $"Ya existe configuración activa para RUC {ruc}, sistema {sistema} y libro {codigoLibro}.");
        }

        var entity = new ConfiguracionLibroElectronico
        {
            RucEmpresa = ruc,
            RazonSocialEmpresa = Truncar(dto.RazonSocialEmpresa.Trim(), 200),
            Sistema = sistema,
            CodigoLibro = codigoLibro,
            NombreLibro = nombre,
            VersionEstructura = version,
            CatalogosSunatUtilizados = Truncar(string.IsNullOrWhiteSpace(dto.CatalogosSunatUtilizados) ? "Tabla 2, Tabla 8, Tabla 10, Catálogo 01/06/09/10" : dto.CatalogosSunatUtilizados.Trim(), 200),
            CodigoOportunidad = oportunidad,
            IndicadorOperaciones = string.IsNullOrWhiteSpace(dto.IndicadorOperaciones) ? "1" : dto.IndicadorOperaciones.Trim(),
            IndicadorMoneda = string.IsNullOrWhiteSpace(dto.IndicadorMoneda) ? "1" : dto.IndicadorMoneda.Trim(),
            CodigoPlanContable = string.IsNullOrWhiteSpace(dto.CodigoPlanContable) ? "01" : dto.CodigoPlanContable.Trim(),
            RutaOficialReferencia = string.IsNullOrWhiteSpace(dto.RutaOficialReferencia) ? null : Truncar(dto.RutaOficialReferencia.Trim(), 200),
            Activo = dto.Activo,
            FechaCreacion = DateTime.UtcNow,
            CreadoPorUsuarioId = usuarioId,
            Habilitado = true,
            RowVersion = NuevoRowVersionSiEnMemoria()
        };

        _context.ConfiguracionLibroElectronico.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);
        return MapearCfg(entity);
    }

    public async Task<ConfiguracionLibroElectronicoDto> ActualizarConfiguracionAsync(
        int id,
        ActualizarConfiguracionLibroElectronicoDto dto,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0 || usuarioId <= 0) throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Datos inválidos.");
        var rv = DecodificarRowVersionObligatorio(dto.RowVersion, nameof(dto.RowVersion));

        var entity = await _context.ConfiguracionLibroElectronico
            .FirstOrDefaultAsync(c => c.ConfiguracionLibroElectronicoId == id && c.Habilitado, cancellationToken)
            ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe la configuración {id}.");

        ValidarRowVersion(entity.RowVersion, rv, "La configuración del libro electrónico fue modificada concurrentemente.");
        var (ruc, sistema, codigoLibro, nombre, version, oportunidad) = ValidarDatosConfig(dto);

        if (dto.Activo)
        {
            var dup = await _context.ConfiguracionLibroElectronico.AsNoTracking()
                .AnyAsync(c => c.Habilitado && c.Activo && c.ConfiguracionLibroElectronicoId != id && c.RucEmpresa == ruc && c.Sistema == sistema && c.CodigoLibro == codigoLibro, cancellationToken);
            if (dup)
                throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, $"Ya existe otra configuración activa para {sistema}/{codigoLibro}.");
        }

        entity.RucEmpresa = ruc;
        entity.RazonSocialEmpresa = Truncar(dto.RazonSocialEmpresa.Trim(), 200);
        entity.Sistema = sistema;
        entity.CodigoLibro = codigoLibro;
        entity.NombreLibro = nombre;
        entity.VersionEstructura = version;
        entity.CatalogosSunatUtilizados = Truncar(string.IsNullOrWhiteSpace(dto.CatalogosSunatUtilizados) ? entity.CatalogosSunatUtilizados : dto.CatalogosSunatUtilizados.Trim(), 200);
        entity.CodigoOportunidad = oportunidad;
        entity.IndicadorOperaciones = string.IsNullOrWhiteSpace(dto.IndicadorOperaciones) ? "1" : dto.IndicadorOperaciones.Trim();
        entity.IndicadorMoneda = string.IsNullOrWhiteSpace(dto.IndicadorMoneda) ? "1" : dto.IndicadorMoneda.Trim();
        entity.CodigoPlanContable = string.IsNullOrWhiteSpace(dto.CodigoPlanContable) ? "01" : dto.CodigoPlanContable.Trim();
        entity.RutaOficialReferencia = string.IsNullOrWhiteSpace(dto.RutaOficialReferencia) ? null : Truncar(dto.RutaOficialReferencia.Trim(), 200);
        entity.Activo = dto.Activo;
        entity.FechaModificacion = DateTime.UtcNow;
        entity.ModificadoPorUsuarioId = usuarioId;
        AvanzarRowVersionSiEnMemoria(entity);

        await _context.SaveChangesAsync(cancellationToken);
        return MapearCfg(entity);
    }

    // =========================================================
    // 2. PREVALIDACIÓN, CONCILIACIÓN Y GENERACIÓN / REGENERACIÓN
    // =========================================================

    public async Task<ConciliacionLibroElectronicoDto> ConciliarPeriodoAsync(
        int anio,
        int mes,
        CancellationToken cancellationToken = default,
        int? sucursalId = null)
    {
        ValidarPeriodo(anio, mes);
        await _sucursalScope.ValidarConsultaSucursalOConsolidadoAsync(sucursalId, cancellationToken);
        var ini = new DateOnly(anio, mes, 1);
        var fin = ini.AddMonths(1).AddDays(-1);
        var diferencias = new List<string>();

        // 1. Ventas contabilizadas vs CxC vs Contabilidad (cuentas de venta/notas 12*)
        var ventasQuery = _context.ComprobanteVenta.AsNoTracking()
            .Include(v => v.Venta)
            .Include(v => v.AsientoReconocimiento)
            .Where(v => v.Habilitado && v.FechaEmision >= ini && v.FechaEmision <= fin
                && v.Estado != EstadoComprobanteVenta.Anulado && v.Venta.Estado != EstadoVenta.Anulada
                && v.AsientoReconocimiento != null && v.AsientoReconocimiento.Estado == EstadoAsientoContable.Contabilizado);
        if (sucursalId.HasValue)
            ventasQuery = ventasQuery.Where(v => v.SucursalId == sucursalId.Value);
        var ventasComp = await ventasQuery.ToListAsync(cancellationToken);

        var notasVtaQuery = _context.NotaCreditoDebito.AsNoTracking()
            .Include(n => n.AsientoContable)
            .Where(n => n.Habilitado && n.Ambito == NotasCreditoDebitoConstantes.AmbitoVenta
                && n.FechaEmision >= ini && n.FechaEmision <= fin
                && n.Estado == NotasCreditoDebitoConstantes.EstadoContabilizada
                && n.AsientoContable != null && n.AsientoContable.Estado == EstadoAsientoContable.Contabilizado);
        if (sucursalId.HasValue)
            notasVtaQuery = notasVtaQuery.Where(n => n.SucursalId == sucursalId.Value);
        var notasVta = await notasVtaQuery.ToListAsync(cancellationToken);

        var totalVentasReg = decimal.Round(
            ventasComp.Sum(v => v.ImporteTotal * (v.MonedaCodigo == "PEN" ? 1m : v.TipoCambio))
            + notasVta.Sum(n => (n.TipoNota == NotasCreditoDebitoConstantes.TipoNotaCredito ? -1m : 1m) * n.ImporteTotal * (n.MonedaCodigo == "PEN" ? 1m : n.TipoCambio)), 2);

        var cvIds = ventasComp.Select(v => v.ComprobanteVentaId).ToList();
        var cxcs = cvIds.Count == 0 ? [] : await _context.CuentaPorCobrar.AsNoTracking()
            .Where(c => c.Habilitado && cvIds.Contains(c.ComprobanteVentaId) && c.Estado != EstadoCuentaPorCobrar.Anulada)
            .ToListAsync(cancellationToken);
        // Si todas las ventas tienen CxC, comparamos con ImporteOriginal neto previo a NC o ajustado:
        var totalVentasCxc = cxcs.Count == 0 ? totalVentasReg
            : decimal.Round(cxcs.Sum(c => c.ImporteOriginal * (c.MonedaCodigo == "PEN" ? 1m : c.TipoCambio)), 2);
        // Nota: en Fase 5B ND ya incrementó ImporteOriginal y NC mantiene ImporteOriginal; ajustamos por NC aplicadas si existen
        if (cxcs.Count > 0)
        {
            var ncAplicadasCxc = notasVta.Where(n => n.TipoNota == NotasCreditoDebitoConstantes.TipoNotaCredito && n.ImporteAplicado > 0m)
                .Sum(n => n.ImporteAplicado * (n.MonedaCodigo == "PEN" ? 1m : n.TipoCambio));
            totalVentasCxc = decimal.Round(totalVentasCxc - ncAplicadasCxc, 2);
        }

        var asIdsVta = ventasComp.Select(v => v.AsientoReconocimientoId!.Value)
            .Concat(notasVta.Select(n => n.AsientoContableId!.Value)).Distinct().ToList();
        var detsVta = asIdsVta.Count == 0 ? [] : await _context.AsientoContableDetalle.AsNoTracking()
            .Include(d => d.CuentaContable).Include(d => d.AsientoContable)
            .Where(d => asIdsVta.Contains(d.AsientoContableId) && d.CuentaContable.Codigo.StartsWith("12"))
            .ToListAsync(cancellationToken);
        var totalVentasCont = decimal.Round(detsVta.Sum(d => (d.Debe - d.Haber) * (d.AsientoContable.MonedaCodigo == "PEN" ? 1m : d.AsientoContable.TipoCambio)), 2);

        var difVentas = decimal.Round(Math.Max(Math.Abs(totalVentasReg - totalVentasCont), Math.Abs(totalVentasReg - totalVentasCxc)), 2);
        if (difVentas > ToleranciaConciliacion)
            diferencias.Add($"Diferencia en Ventas ({difVentas:F2}): Registro={totalVentasReg:F2}, CxC={totalVentasCxc:F2}, Contabilidad={totalVentasCont:F2}.");

        // 2. Compras contabilizadas vs CxP vs Contabilidad
        var comprasQuery = _context.ComprobanteProveedor.AsNoTracking()
            .Include(c => c.Recepcion)
            .Include(c => c.OrdenCompra)
            .Where(c => c.Habilitado && c.FechaEmision >= ini && c.FechaEmision <= fin);
        var comprasRaw = await comprasQuery.ToListAsync(cancellationToken);
        var cpIdsRaw = comprasRaw.Select(c => c.ComprobanteProveedorId).ToList();
        var cxpsRaw = cpIdsRaw.Count == 0 ? [] : await _context.CuentaPorPagar.AsNoTracking()
            .Include(c => c.AsientoReconocimiento)
            .Where(c => c.Habilitado && cpIdsRaw.Contains(c.ComprobanteProveedorId) && c.Estado != EstadoCuentaPorPagar.Anulada)
            .ToListAsync(cancellationToken);
        var cxpPorCpRaw = cxpsRaw.ToDictionary(c => c.ComprobanteProveedorId);

        var comprasAll = sucursalId.HasValue
            ? comprasRaw.Where(c =>
            {
                cxpPorCpRaw.TryGetValue(c.ComprobanteProveedorId, out var cxpItem);
                var suc = c.Recepcion?.SucursalId ?? c.OrdenCompra?.SucursalId ?? cxpItem?.AsientoReconocimiento?.SucursalId;
                return suc == sucursalId.Value;
            }).ToList()
            : comprasRaw;
        var cpIds = comprasAll.Select(c => c.ComprobanteProveedorId).ToHashSet();
        var cxps = cxpsRaw.Where(c => cpIds.Contains(c.ComprobanteProveedorId)).ToList();
        var cxpPorCp = cxps.ToDictionary(c => c.ComprobanteProveedorId);

        var comprasCont = comprasAll.Where(c => cxpPorCp.TryGetValue(c.ComprobanteProveedorId, out var cxp)
            && cxp.AsientoReconocimiento is not null && cxp.AsientoReconocimiento.Estado == EstadoAsientoContable.Contabilizado).ToList();

        var notasCompQuery = _context.NotaCreditoDebito.AsNoTracking()
            .Include(n => n.AsientoContable)
            .Where(n => n.Habilitado && n.Ambito == NotasCreditoDebitoConstantes.AmbitoCompra
                && n.FechaEmision >= ini && n.FechaEmision <= fin
                && n.Estado == NotasCreditoDebitoConstantes.EstadoContabilizada
                && n.AsientoContable != null && n.AsientoContable.Estado == EstadoAsientoContable.Contabilizado);
        if (sucursalId.HasValue)
            notasCompQuery = notasCompQuery.Where(n => n.SucursalId == sucursalId.Value);
        var notasComp = await notasCompQuery.ToListAsync(cancellationToken);

        var totalComprasReg = decimal.Round(
            comprasCont.Sum(c => c.ImporteTotal * (c.MonedaCodigo == "PEN" ? 1m : (cxpPorCp[c.ComprobanteProveedorId].TipoCambio > 0 ? cxpPorCp[c.ComprobanteProveedorId].TipoCambio : 1m)))
            + notasComp.Sum(n => (n.TipoNota == NotasCreditoDebitoConstantes.TipoNotaCredito ? -1m : 1m) * n.ImporteTotal * (n.MonedaCodigo == "PEN" ? 1m : n.TipoCambio)), 2);

        var totalComprasCxp = cxps.Where(x => comprasCont.Any(c => c.ComprobanteProveedorId == x.ComprobanteProveedorId))
            .Sum(x => x.ImporteOriginal * (x.MonedaCodigo == "PEN" ? 1m : x.TipoCambio));
        if (cxps.Count > 0)
        {
            var ncAplicadasCxp = notasComp.Where(n => n.TipoNota == NotasCreditoDebitoConstantes.TipoNotaCredito && n.ImporteAplicado > 0m)
                .Sum(n => n.ImporteAplicado * (n.MonedaCodigo == "PEN" ? 1m : n.TipoCambio));
            totalComprasCxp = decimal.Round(totalComprasCxp - ncAplicadasCxp, 2);
        }
        else totalComprasCxp = totalComprasReg;

        var asIdsComp = comprasCont.Select(c => cxpPorCp[c.ComprobanteProveedorId].AsientoReconocimientoId!.Value)
            .Concat(notasComp.Select(n => n.AsientoContableId!.Value)).Distinct().ToList();
        var detsComp = asIdsComp.Count == 0 ? [] : await _context.AsientoContableDetalle.AsNoTracking()
            .Include(d => d.CuentaContable).Include(d => d.AsientoContable)
            .Where(d => asIdsComp.Contains(d.AsientoContableId) && d.CuentaContable.Codigo.StartsWith("42"))
            .ToListAsync(cancellationToken);
        var totalComprasCont = decimal.Round(detsComp.Sum(d => (d.Haber - d.Debe) * (d.AsientoContable.MonedaCodigo == "PEN" ? 1m : d.AsientoContable.TipoCambio)), 2);

        var difCompras = decimal.Round(Math.Max(Math.Abs(totalComprasReg - totalComprasCont), Math.Abs(totalComprasReg - totalComprasCxp)), 2);
        if (difCompras > ToleranciaConciliacion)
            diferencias.Add($"Diferencia en Compras ({difCompras:F2}): Registro={totalComprasReg:F2}, CxP={totalComprasCxp:F2}, Contabilidad={totalComprasCont:F2}.");

        // 3. IGV neto registros vs Liquidación mensual IGV
        var igvDebReg = decimal.Round(
            ventasComp.Sum(v => v.Impuesto * (v.MonedaCodigo == "PEN" ? 1m : v.TipoCambio))
            + notasVta.Sum(n => (n.TipoNota == NotasCreditoDebitoConstantes.TipoNotaCredito ? -1m : 1m) * n.Igv * (n.MonedaCodigo == "PEN" ? 1m : n.TipoCambio)), 2);
        var igvCreReg = decimal.Round(
            comprasCont.Sum(c => c.Impuesto * (c.MonedaCodigo == "PEN" ? 1m : (cxpPorCp[c.ComprobanteProveedorId].TipoCambio > 0 ? cxpPorCp[c.ComprobanteProveedorId].TipoCambio : 1m)))
            + notasComp.Sum(n => (n.TipoNota == NotasCreditoDebitoConstantes.TipoNotaCredito ? -1m : 1m) * n.Igv * (n.MonedaCodigo == "PEN" ? 1m : n.TipoCambio)), 2);
        var igvNetoReg = decimal.Round(igvDebReg - igvCreReg, 2);

        var liqIgv = await _context.LiquidacionMensualIgv.AsNoTracking()
            .FirstOrDefaultAsync(l => l.Habilitado && l.Anio == anio && l.Mes == mes && l.SucursalId == sucursalId && l.Estado != LiquidacionIgvConstantes.EstadoRevertida, cancellationToken);
        var igvNetoLiq = liqIgv is null ? igvNetoReg : decimal.Round(liqIgv.TotalIgvDebitoFiscalNeto - liqIgv.TotalIgvCreditoFiscalNeto, 2);
        var difIgv = decimal.Round(Math.Abs(igvNetoReg - igvNetoLiq), 2);
        if (liqIgv is not null && difIgv > ToleranciaConciliacion)
            diferencias.Add($"Diferencia IGV vs Liquidación mensual ({difIgv:F2}): Registros={igvNetoReg:F2}, Liquidación={igvNetoLiq:F2}.");

        // 4. Diario 5.1 y Mayor 6.1 vs Balance de Comprobación
        var movsQuery = _context.AsientoContableDetalle.AsNoTracking()
            .Where(d => d.AsientoContable.Habilitado
                && d.AsientoContable.Estado == EstadoAsientoContable.Contabilizado
                && d.AsientoContable.FechaContable >= ini
                && d.AsientoContable.FechaContable <= fin);
        if (sucursalId.HasValue)
            movsQuery = movsQuery.Where(d => (d.SucursalId ?? d.AsientoContable.SucursalId) == sucursalId.Value);

        var movsPeriodo = await movsQuery
            .Select(d => new { d.Debe, d.Haber, d.AsientoContable.MonedaCodigo, d.AsientoContable.TipoCambio })
            .ToListAsync(cancellationToken);

        var diarioDebe = decimal.Round(movsPeriodo.Sum(m => m.Debe * (m.MonedaCodigo == "PEN" ? 1m : (m.TipoCambio > 0 ? m.TipoCambio : 1m))), 2);
        var diarioHaber = decimal.Round(movsPeriodo.Sum(m => m.Haber * (m.MonedaCodigo == "PEN" ? 1m : (m.TipoCambio > 0 ? m.TipoCambio : 1m))), 2);
        var mayorDebe = diarioDebe;
        var mayorHaber = diarioHaber;

        var balance = await _daLibros.ConsultarBalanceComprobacionAsync(new BalanceComprobacionFiltroDto
        {
            FechaDesde = ini,
            FechaHasta = fin,
            SucursalId = sucursalId,
            SoloConMovimiento = true
        }, cancellationToken);

        var balDebe = balance.TotalMovimientoDebe;
        var balHaber = balance.TotalMovimientoHaber;
        var cuadraBalance = Math.Abs(diarioDebe - diarioHaber) <= 0.01m
            && Math.Abs(diarioDebe - balDebe) <= ToleranciaConciliacion
            && Math.Abs(diarioHaber - balHaber) <= ToleranciaConciliacion
            && balance.CuadraMovimientos;

        if (!cuadraBalance)
            diferencias.Add($"Descuadre Diario/Mayor vs Balance: Diario=({diarioDebe:F2}/{diarioHaber:F2}), Balance=({balDebe:F2}/{balHaber:F2}).");

        return new ConciliacionLibroElectronicoDto(
            $"{anio}-{mes:D2}",
            diferencias.Count == 0,
            totalVentasReg, totalVentasCxc, totalVentasCont, difVentas,
            totalComprasReg, totalComprasCxp, totalComprasCont, difCompras,
            igvNetoReg, igvNetoLiq, difIgv,
            diarioDebe, diarioHaber, balDebe, balHaber, mayorDebe, mayorHaber, cuadraBalance,
            diferencias);
    }

    public async Task<PrevalidacionLibroElectronicoDto> PrevalidarAsync(
        string codigoLibro,
        int anio,
        int mes,
        CancellationToken cancellationToken = default,
        int? sucursalId = null)
    {
        ValidarPeriodo(anio, mes);
        await _sucursalScope.ValidarConsultaSucursalOConsolidadoAsync(sucursalId, cancellationToken);
        var cod = NormalizarCodigoLibro(codigoLibro);
        var cfg = await ObtenerConfigActivaPorLibroAsync(cod, cancellationToken);
        var construido = await ConstruirContenidoLibroAsync(cfg, anio, mes, cancellationToken);
        var conc = await ConciliarPeriodoAsync(anio, mes, cancellationToken, sucursalId);

        var errores = construido.Observaciones.Where(o => o.Severidad == LibrosElectronicosConstantes.SeveridadErrorBloqueante).ToList();
        var advs = construido.Observaciones.Where(o => o.Severidad == LibrosElectronicosConstantes.SeveridadAdvertencia).ToList();

        return new PrevalidacionLibroElectronicoDto(
            cod, cfg.Sistema, anio, mes, $"{anio}-{mes:D2}", construido.NombreArchivo,
            construido.NumeroRegistros, errores.Count, advs.Count,
            errores.Count == 0 && conc.Conciliado,
            conc, errores, advs);
    }

    public async Task<GeneracionLibroElectronicoDto> GenerarAsync(
        GenerarLibroElectronicoDto dto,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (usuarioId <= 0) throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Usuario inválido.");
        ValidarPeriodo(dto.Anio, dto.Mes);
        await _sucursalScope.ValidarOperacionSucursalOConsolidadoAsync(dto.SucursalId, cancellationToken);
        var cod = NormalizarCodigoLibro(dto.CodigoLibro);

        var strategy = _context.Database.CreateExecutionStrategy();
        var id = await strategy.ExecuteAsync(async () =>
        {
            _context.ChangeTracker.Clear();
            await using var tx = await IniciarTransaccionSiRelacionalAsync(cancellationToken);

            var cfg = await ObtenerConfigActivaPorLibroAsync(cod, cancellationToken);
            var construido = await ConstruirContenidoLibroAsync(cfg, dto.Anio, dto.Mes, cancellationToken);
            var conc = await ConciliarPeriodoAsync(dto.Anio, dto.Mes, cancellationToken, dto.SucursalId);

            var maxVer = await _context.GeneracionLibroElectronico.AsNoTracking()
                .Where(g => g.Habilitado && g.CodigoLibro == cod && g.Anio == dto.Anio && g.Mes == dto.Mes)
                .MaxAsync(g => (int?)g.NumeroVersion, cancellationToken) ?? 0;
            var nuevaVersion = maxVer + 1;

            var bytes = Encoding.UTF8.GetBytes(construido.ContenidoTxt);
            var hash = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
            var errs = construido.Observaciones.Count(o => o.Severidad == LibrosElectronicosConstantes.SeveridadErrorBloqueante);
            var advs = construido.Observaciones.Count(o => o.Severidad == LibrosElectronicosConstantes.SeveridadAdvertencia);
            var estadoInicial = cfg.Sistema == LibrosElectronicosConstantes.SistemaSire
                ? LibrosElectronicosConstantes.EstadoPropuestaSire
                : LibrosElectronicosConstantes.EstadoGeneradoRevision;

            var ahora = DateTime.UtcNow;
            var gen = new GeneracionLibroElectronico
            {
                Codigo = $"TMP-PLE-{Guid.NewGuid():N}"[..24],
                ConfiguracionLibroElectronicoId = cfg.ConfiguracionLibroElectronicoId,
                Sistema = cfg.Sistema,
                CodigoLibro = cod,
                Anio = dto.Anio,
                Mes = dto.Mes,
                Periodo = $"{dto.Anio}-{dto.Mes:D2}",
                NumeroVersion = nuevaVersion,
                NombreArchivoOficial = construido.NombreArchivo,
                Codificacion = "UTF-8",
                Delimitador = "|",
                ContenidoTxt = construido.ContenidoTxt,
                HashSha256 = hash,
                NumeroRegistros = construido.NumeroRegistros,
                TotalBaseODebe = construido.TotalBaseODebe,
                TotalIgvOHaber = construido.TotalIgvOHaber,
                TotalImporte = construido.TotalImporte,
                CantidadErroresBloqueantes = errs,
                CantidadAdvertencias = advs,
                Conciliado = conc.Conciliado,
                ResumenConciliacionJson = JsonSerializer.Serialize(conc),
                Estado = estadoInicial,
                FechaCreacion = ahora,
                CreadoPorUsuarioId = usuarioId,
                Habilitado = true,
                RowVersion = NuevoRowVersionSiEnMemoria()
            };

            _context.GeneracionLibroElectronico.Add(gen);
            await _context.SaveChangesAsync(cancellationToken);

            gen.Codigo = $"{cfg.Sistema}-{cod}-{dto.Anio}{dto.Mes:D2}-V{nuevaVersion:D2}-{gen.GeneracionLibroElectronicoId:D4}";

            foreach (var obs in construido.Observaciones)
            {
                _context.GeneracionLibroElectronicoObservacion.Add(new GeneracionLibroElectronicoObservacion
                {
                    GeneracionLibroElectronicoId = gen.GeneracionLibroElectronicoId,
                    NumeroFila = obs.NumeroFila,
                    Campo = Truncar(obs.Campo, 60),
                    ValorActual = obs.ValorActual is null ? null : Truncar(obs.ValorActual, 150),
                    CodigoRegla = Truncar(obs.CodigoRegla, 80),
                    Severidad = obs.Severidad,
                    Mensaje = Truncar(obs.Mensaje, 300),
                    FechaCreacion = ahora,
                    CreadoPorUsuarioId = usuarioId,
                    Habilitado = true,
                    RowVersion = NuevoRowVersionSiEnMemoria()
                });
            }

            await _context.SaveChangesAsync(cancellationToken);
            if (tx is not null) await tx.CommitAsync(cancellationToken);
            return gen.GeneracionLibroElectronicoId;
        });

        return (await ObtenerGeneracionPorIdAsync(id, cancellationToken))!;
    }

    public async Task<GeneracionLibroElectronicoDto> CambiarEstadoAsync(
        long id,
        CambiarEstadoLibroElectronicoDto dto,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0 || usuarioId <= 0) throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Datos inválidos.");
        var rv = DecodificarRowVersionObligatorio(dto.RowVersion, nameof(dto.RowVersion));
        var nuevo = (dto.NuevoEstado ?? string.Empty).Trim().ToUpperInvariant();

        if (nuevo == LibrosElectronicosConstantes.EstadoAceptadoSunatNoSoportado)
        {
            throw new AsientoContableException(
                TipoErrorAsientoContable.NoProcesable,
                "El estado ACEPTADO_POR_SUNAT no puede asignarse sin evidencia oficial de recepción SUNAT; no se permite simular aceptación.");
        }

        if (nuevo is not (LibrosElectronicosConstantes.EstadoGeneradoRevision
            or LibrosElectronicosConstantes.EstadoValidadoInternamente
            or LibrosElectronicosConstantes.EstadoListoPresentacion
            or LibrosElectronicosConstantes.EstadoPropuestaSire))
        {
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, $"Estado '{dto.NuevoEstado}' no soportado.");
        }

        var gen = await _context.GeneracionLibroElectronico
            .FirstOrDefaultAsync(g => g.GeneracionLibroElectronicoId == id && g.Habilitado, cancellationToken)
            ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe la generación {id}.");

        ValidarRowVersion(gen.RowVersion, rv, "La generación del libro fue modificada concurrentemente.");

        if (nuevo is LibrosElectronicosConstantes.EstadoValidadoInternamente or LibrosElectronicosConstantes.EstadoListoPresentacion)
        {
            if (gen.CantidadErroresBloqueantes > 0)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.NoProcesable,
                    $"No se puede marcar como {nuevo} porque existen {gen.CantidadErroresBloqueantes} error(es) bloqueante(s).");
            }

            if (nuevo == LibrosElectronicosConstantes.EstadoListoPresentacion && !gen.Conciliado)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.NoProcesable,
                    "No se puede declarar LISTO_PARA_PRESENTACION mientras existan diferencias de conciliación material con contabilidad/CxC/CxP/IGV.");
            }
        }

        var ahora = DateTime.UtcNow;
        gen.Estado = nuevo;
        gen.ValidadoPorUsuarioId = usuarioId;
        gen.FechaValidacionUtc = ahora;
        gen.FechaModificacion = ahora;
        gen.ModificadoPorUsuarioId = usuarioId;
        AvanzarRowVersionSiEnMemoria(gen);

        await _context.SaveChangesAsync(cancellationToken);
        return (await ObtenerGeneracionPorIdAsync(id, cancellationToken))!;
    }

    public async Task<List<GeneracionLibroElectronicoDto>> ListarHistorialAsync(
        string? codigoLibro = null,
        int? anio = null,
        int? mes = null,
        CancellationToken cancellationToken = default)
    {
        await _sucursalScope.ValidarConsultaSucursalOConsolidadoAsync(null, cancellationToken);
        var q = _context.GeneracionLibroElectronico.AsNoTracking()
            .Include(g => g.Observaciones)
            .Where(g => g.Habilitado);
        if (!string.IsNullOrWhiteSpace(codigoLibro)) q = q.Where(g => g.CodigoLibro == codigoLibro.Trim());
        if (anio.HasValue) q = q.Where(g => g.Anio == anio.Value);
        if (mes.HasValue) q = q.Where(g => g.Mes == mes.Value);

        var items = await q.OrderByDescending(g => g.Anio).ThenByDescending(g => g.Mes).ThenByDescending(g => g.NumeroVersion).ToListAsync(cancellationToken);
        return items.Select(MapearGen).ToList();
    }

    public async Task<GeneracionLibroElectronicoDto?> ObtenerGeneracionPorIdAsync(long id, CancellationToken cancellationToken = default)
    {
        if (id <= 0) throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Identificador inválido.");
        await _sucursalScope.ValidarConsultaSucursalOConsolidadoAsync(null, cancellationToken);
        var g = await _context.GeneracionLibroElectronico.AsNoTracking()
            .Include(x => x.Observaciones)
            .FirstOrDefaultAsync(x => x.GeneracionLibroElectronicoId == id && x.Habilitado, cancellationToken);
        return g is null ? null : MapearGen(g);
    }

    public async Task<List<ObservacionLibroElectronicoDto>> ObtenerErroresYObservacionesAsync(long id, CancellationToken cancellationToken = default)
    {
        await _sucursalScope.ValidarConsultaSucursalOConsolidadoAsync(null, cancellationToken);
        var existe = await _context.GeneracionLibroElectronico.AsNoTracking().AnyAsync(g => g.GeneracionLibroElectronicoId == id && g.Habilitado, cancellationToken);
        if (!existe) throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe la generación {id}.");

        var obs = await _context.GeneracionLibroElectronicoObservacion.AsNoTracking()
            .Where(o => o.GeneracionLibroElectronicoId == id && o.Habilitado)
            .OrderBy(o => o.NumeroFila).ThenBy(o => o.GeneracionLibroElectronicoObservacionId)
            .ToListAsync(cancellationToken);

        return obs.Select(o => new ObservacionLibroElectronicoDto(o.NumeroFila, o.Campo, o.ValorActual, o.CodigoRegla, o.Severidad, o.Mensaje)).ToList();
    }

    public async Task<(byte[] Contenido, string NombreArchivo, string HashSha256)> DescargarArchivoAsync(long id, CancellationToken cancellationToken = default)
    {
        await _sucursalScope.ValidarConsultaSucursalOConsolidadoAsync(null, cancellationToken);
        var g = await _context.GeneracionLibroElectronico.AsNoTracking()
            .FirstOrDefaultAsync(x => x.GeneracionLibroElectronicoId == id && x.Habilitado, cancellationToken)
            ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe la generación {id}.");

        return (Encoding.UTF8.GetBytes(g.ContenidoTxt), g.NombreArchivoOficial, g.HashSha256);
    }

    // =========================================================
    // CONSTRUCCIÓN DE ARCHIVOS OFICIALES PLE / SIRE Y PREVALIDACIÓN
    // =========================================================

    private sealed record LibroConstruido(
        string NombreArchivo,
        string ContenidoTxt,
        int NumeroRegistros,
        decimal TotalBaseODebe,
        decimal TotalIgvOHaber,
        decimal TotalImporte,
        List<ObservacionLibroElectronicoDto> Observaciones);

    private async Task<LibroConstruido> ConstruirContenidoLibroAsync(
        ConfiguracionLibroElectronico cfg,
        int anio,
        int mes,
        CancellationToken cancellationToken)
    {
        var periodoPle = $"{anio}{mes:D2}00";
        var ini = new DateOnly(anio, mes, 1);
        var fin = ini.AddMonths(1).AddDays(-1);
        var sb = new StringBuilder();
        var obs = new List<ObservacionLibroElectronicoDto>();
        int filas = 0;
        decimal totBaseDebe = 0m, totIgvHaber = 0m, totImp = 0m;

        if (cfg.CodigoLibro is LibrosElectronicosConstantes.RegistroVentasPle or LibrosElectronicosConstantes.RegistroVentasSire)
        {
            var esSire = cfg.CodigoLibro == LibrosElectronicosConstantes.RegistroVentasSire;
            var ventas = await _context.ComprobanteVenta.AsNoTracking()
                .Include(v => v.Venta).Include(v => v.Cliente).Include(v => v.TipoComprobante).Include(v => v.AsientoReconocimiento)
                .Where(v => v.Habilitado && v.FechaEmision >= ini && v.FechaEmision <= fin)
                .OrderBy(v => v.FechaEmision).ThenBy(v => v.ComprobanteVentaId)
                .ToListAsync(cancellationToken);

            var cxcs = await _context.CuentaPorCobrar.AsNoTracking()
                .Where(c => c.Habilitado && ventas.Select(v => v.ComprobanteVentaId).Contains(c.ComprobanteVentaId))
                .ToDictionaryAsync(c => c.ComprobanteVentaId, cancellationToken);

            var notas = await _context.NotaCreditoDebito.AsNoTracking()
                .Include(n => n.Cliente).Include(n => n.ComprobanteVentaOrigen).Include(n => n.AsientoContable)
                .Where(n => n.Habilitado && n.Ambito == NotasCreditoDebitoConstantes.AmbitoVenta && n.FechaEmision >= ini && n.FechaEmision <= fin)
                .OrderBy(n => n.FechaEmision).ThenBy(n => n.NotaCreditoDebitoId)
                .ToListAsync(cancellationToken);

            var claves = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int fila = 0;

            foreach (var v in ventas)
            {
                fila++;
                var anulada = v.Estado == EstadoComprobanteVenta.Anulado || v.Venta.Estado == EstadoVenta.Anulada;
                var codSunat = v.TipoComprobante?.CodigoSunat ?? "01";
                var tipoDocCli = MapTipoDocIdentidad(v.Cliente?.TipoDocumento);
                var numDocCli = v.Cliente?.NumeroDocumento ?? string.Empty;

                if (string.IsNullOrWhiteSpace(v.TipoComprobante?.CodigoSunat))
                    obs.Add(Err(fila, "TipoComprobante", v.TipoComprobanteCodigo, "CAT_01_FALTANTE", "Falta CodigoSunat en TipoComprobante."));
                if (codSunat == "01" && (tipoDocCli != "6" || numDocCli.Length != 11))
                    obs.Add(Err(fila, "NumeroDocumentoCliente", numDocCli, "CAT_06_RUC_INVALIDO", "Factura requiere RUC de 11 dígitos del cliente."));
                if (!claves.Add($"{codSunat}|{v.Serie}|{v.Numero}"))
                    obs.Add(Err(fila, "SerieNumero", $"{v.Serie}-{v.Numero}", "DUPLICADO_COMPROBANTE", "Comprobante duplicado en Registro de Ventas."));
                if (!anulada && (!v.AsientoReconocimientoId.HasValue || v.AsientoReconocimiento?.Estado != EstadoAsientoContable.Contabilizado))
                    obs.Add(Adv(fila, "AsientoContable", v.AsientoReconocimientoId?.ToString(), "COMPROBANTE_NO_CONTABILIZADO", "Comprobante de venta aún no contabilizado."));
                if (!string.Equals(v.MonedaCodigo, "PEN", StringComparison.OrdinalIgnoreCase) && v.TipoCambio <= 0m)
                    obs.Add(Err(fila, "TipoCambio", v.TipoCambio.ToString(CultureInfo.InvariantCulture), "TC_OBLIGATORIO", "Moneda extranjera requiere tipo de cambio mayor a cero."));
                if (anulada)
                    obs.Add(Adv(fila, "Estado", "Anulado", "DOC_ANULADO", "Comprobante anulado reportado con estado '2' en PLE 14.1."));

                cxcs.TryGetValue(v.ComprobanteVentaId, out var cxc);
                var cuo = v.AsientoReconocimiento?.NumeroAsiento ?? $"CV-{v.ComprobanteVentaId:D8}";
                var corr = $"M{v.ComprobanteVentaId:D6}";
                var tc = v.MonedaCodigo == "PEN" ? 1m : v.TipoCambio;
                var baseVal = anulada ? 0m : decimal.Round(v.Subtotal * tc, 2);
                var igvVal = anulada ? 0m : decimal.Round(v.Impuesto * tc, 2);
                var totVal = anulada ? 0m : decimal.Round(v.ImporteTotal * tc, 2);
                var estadoOp = anulada ? "2" : "1";

                if (!anulada && v.AsientoReconocimiento?.Estado == EstadoAsientoContable.Contabilizado)
                {
                    totBaseDebe += baseVal; totIgvHaber += igvVal; totImp += totVal;
                }

                if (esSire)
                {
                    sb.AppendLine(FormatearLineaPipe(
                        cfg.RucEmpresa, cfg.RazonSocialEmpresa, periodoPle[..6], string.Empty,
                        v.FechaEmision.ToString("dd/MM/yyyy"), cxc?.FechaVencimiento.ToString("dd/MM/yyyy") ?? "",
                        codSunat, v.Serie, v.Numero, "", tipoDocCli, numDocCli, v.Cliente?.RazonSocial ?? "",
                        "0.00", Fmt(baseVal), "0.00", Fmt(igvVal), "0.00", "0.00", "0.00", "0.00", "0.00", "0.00", "0.00", "0.00",
                        Fmt(totVal), v.MonedaCodigo, FmtTc(tc), "", "", "", ""));
                }
                else
                {
                    sb.AppendLine(FormatearLineaPipe(
                        periodoPle, cuo, corr, v.FechaEmision.ToString("dd/MM/yyyy"), cxc?.FechaVencimiento.ToString("dd/MM/yyyy") ?? "",
                        codSunat, v.Serie, v.Numero, "", tipoDocCli, numDocCli, v.Cliente?.RazonSocial ?? "",
                        "0.00", Fmt(baseVal), "0.00", Fmt(igvVal), "0.00", "0.00", "0.00", "0.00", "0.00", "0.00", "0.00", "0.00",
                        Fmt(totVal), v.MonedaCodigo, FmtTc(tc), "", "", "", "", "", "", "", estadoOp));
                }
                filas++;
            }

            foreach (var n in notas)
            {
                fila++;
                var anulada = n.Estado == NotasCreditoDebitoConstantes.EstadoAnulada || n.Estado == NotasCreditoDebitoConstantes.EstadoRevertida;
                var signo = n.TipoNota == NotasCreditoDebitoConstantes.TipoNotaCredito ? -1m : 1m;
                if (n.ComprobanteVentaOrigen is null)
                    obs.Add(Err(fila, "ComprobanteOrigen", n.Codigo, "NOTA_SIN_ORIGEN", "Nota sin comprobante origen referenciado."));
                if (!claves.Add($"{n.CodigoSunatTipoDocumento}|{n.Serie}|{n.Numero}"))
                    obs.Add(Err(fila, "SerieNumero", $"{n.Serie}-{n.Numero}", "DUPLICADO_NOTA", "Nota duplicada en Registro de Ventas."));
                if (!anulada && n.Estado != NotasCreditoDebitoConstantes.EstadoContabilizada)
                    obs.Add(Adv(fila, "Estado", n.Estado, "NOTA_NO_CONTABILIZADA", "Nota aún no contabilizada en libro auxiliar."));

                var tc = n.MonedaCodigo == "PEN" ? 1m : n.TipoCambio;
                var baseVal = anulada ? 0m : decimal.Round(signo * n.BaseImponible * tc, 2);
                var igvVal = anulada ? 0m : decimal.Round(signo * n.Igv * tc, 2);
                var totVal = anulada ? 0m : decimal.Round(signo * n.ImporteTotal * tc, 2);

                if (!anulada && n.Estado == NotasCreditoDebitoConstantes.EstadoContabilizada)
                {
                    totBaseDebe += baseVal; totIgvHaber += igvVal; totImp += totVal;
                }

                var tipoDocCli = MapTipoDocIdentidad(n.Cliente?.TipoDocumento);
                var numDocCli = n.Cliente?.NumeroDocumento ?? "";
                var cuo = n.AsientoContable?.NumeroAsiento ?? $"NCV-{n.NotaCreditoDebitoId:D8}";
                var origTipo = "01";
                var origFecha = n.ComprobanteVentaOrigen?.FechaEmision.ToString("dd/MM/yyyy") ?? "";
                var origSerie = n.ComprobanteVentaOrigen?.Serie ?? "";
                var origNum = n.ComprobanteVentaOrigen?.Numero ?? "";

                if (esSire)
                {
                    sb.AppendLine(FormatearLineaPipe(
                        cfg.RucEmpresa, cfg.RazonSocialEmpresa, periodoPle[..6], "",
                        n.FechaEmision.ToString("dd/MM/yyyy"), "", n.CodigoSunatTipoDocumento, n.Serie, n.Numero, "",
                        tipoDocCli, numDocCli, n.Cliente?.RazonSocial ?? "",
                        "0.00", Fmt(baseVal), "0.00", Fmt(igvVal), "0.00", "0.00", "0.00", "0.00", "0.00", "0.00", "0.00", "0.00",
                        Fmt(totVal), n.MonedaCodigo, FmtTc(tc), origFecha, origTipo, origSerie, origNum));
                }
                else
                {
                    sb.AppendLine(FormatearLineaPipe(
                        periodoPle, cuo, $"M{n.NotaCreditoDebitoId:D6}", n.FechaEmision.ToString("dd/MM/yyyy"), "",
                        n.CodigoSunatTipoDocumento, n.Serie, n.Numero, "", tipoDocCli, numDocCli, n.Cliente?.RazonSocial ?? "",
                        "0.00", Fmt(baseVal), "0.00", Fmt(igvVal), "0.00", "0.00", "0.00", "0.00", "0.00", "0.00", "0.00", "0.00",
                        Fmt(totVal), n.MonedaCodigo, FmtTc(tc), origFecha, origTipo, origSerie, origNum, "", "", "", anulada ? "2" : "1"));
                }
                filas++;
            }
        }
        else if (cfg.CodigoLibro is LibrosElectronicosConstantes.RegistroComprasPle or LibrosElectronicosConstantes.RegistroComprasSire)
        {
            var esSire = cfg.CodigoLibro == LibrosElectronicosConstantes.RegistroComprasSire;
            var compras = await _context.ComprobanteProveedor.AsNoTracking()
                .Include(c => c.Proveedor).Include(c => c.TipoComprobante)
                .Where(c => c.Habilitado && c.FechaEmision >= ini && c.FechaEmision <= fin)
                .OrderBy(c => c.FechaEmision).ThenBy(c => c.ComprobanteProveedorId)
                .ToListAsync(cancellationToken);

            var cpIds = compras.Select(c => c.ComprobanteProveedorId).ToList();
            var cxps = cpIds.Count == 0 ? [] : await _context.CuentaPorPagar.AsNoTracking()
                .Include(x => x.AsientoReconocimiento)
                .Where(x => x.Habilitado && cpIds.Contains(x.ComprobanteProveedorId) && x.Estado != EstadoCuentaPorPagar.Anulada)
                .ToDictionaryAsync(x => x.ComprobanteProveedorId, cancellationToken);
            var detracs = cpIds.Count == 0 ? [] : await _context.OperacionDetraccion.AsNoTracking()
                .Where(d => d.Habilitado && d.ComprobanteProveedorId.HasValue && cpIds.Contains(d.ComprobanteProveedorId.Value) && d.Estado != DetraccionesConstantes.EstadoAnulada)
                .ToDictionaryAsync(d => d.ComprobanteProveedorId!.Value, cancellationToken);

            var notas = await _context.NotaCreditoDebito.AsNoTracking()
                .Include(n => n.Proveedor).Include(n => n.ComprobanteProveedorOrigen).Include(n => n.AsientoContable)
                .Where(n => n.Habilitado && n.Ambito == NotasCreditoDebitoConstantes.AmbitoCompra && n.FechaEmision >= ini && n.FechaEmision <= fin)
                .OrderBy(n => n.FechaEmision).ThenBy(n => n.NotaCreditoDebitoId)
                .ToListAsync(cancellationToken);

            var claves = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int fila = 0;

            foreach (var c in compras)
            {
                fila++;
                cxps.TryGetValue(c.ComprobanteProveedorId, out var cxp);
                detracs.TryGetValue(c.ComprobanteProveedorId, out var det);
                var codSunat = c.TipoComprobante?.CodigoSunat ?? "01";
                var rucProv = c.Proveedor?.Ruc ?? "";

                if (string.IsNullOrWhiteSpace(c.TipoComprobante?.CodigoSunat))
                    obs.Add(Err(fila, "TipoComprobante", c.TipoComprobanteCodigo, "CAT_01_FALTANTE", "Falta CodigoSunat en TipoComprobante."));
                if (rucProv.Length != 11)
                    obs.Add(Err(fila, "RucProveedor", rucProv, "CAT_06_RUC_INVALIDO", "Proveedor requiere RUC de 11 dígitos."));
                if (!claves.Add($"{c.ProveedorId}|{codSunat}|{c.Serie}|{c.Numero}"))
                    obs.Add(Err(fila, "SerieNumero", $"{c.Serie}-{c.Numero}", "DUPLICADO_COMPROBANTE", "Comprobante de compra duplicado para mismo proveedor."));
                if (cxp?.AsientoReconocimiento is null || cxp.AsientoReconocimiento.Estado != EstadoAsientoContable.Contabilizado)
                    obs.Add(Adv(fila, "AsientoContable", cxp?.AsientoReconocimientoId?.ToString(), "COMPRA_NO_CONTABILIZADA", "Comprobante de compra sin asiento contabilizado."));

                var tc = c.MonedaCodigo == "PEN" ? 1m : (cxp?.TipoCambio > 0 ? cxp.TipoCambio : 1m);
                var baseVal = decimal.Round(c.Subtotal * tc, 2);
                var igvVal = decimal.Round(c.Impuesto * tc, 2);
                var totVal = decimal.Round(c.ImporteTotal * tc, 2);
                if (cxp?.AsientoReconocimiento?.Estado == EstadoAsientoContable.Contabilizado)
                {
                    totBaseDebe += baseVal; totIgvHaber += igvVal; totImp += totVal;
                }

                var cuo = cxp?.AsientoReconocimiento?.NumeroAsiento ?? $"CP-{c.ComprobanteProveedorId:D8}";
                var fechaDet = det?.FechaDeposito?.ToString("dd/MM/yyyy") ?? "";
                var constDet = det?.NumeroConstancia ?? "";

                if (esSire)
                {
                    sb.AppendLine(FormatearLineaPipe(
                        cfg.RucEmpresa, cfg.RazonSocialEmpresa, periodoPle[..6], "",
                        c.FechaEmision.ToString("dd/MM/yyyy"), cxp?.FechaVencimiento.ToString("dd/MM/yyyy") ?? "",
                        codSunat, c.Serie, "", c.Numero, "", "6", rucProv, c.Proveedor?.RazonSocial ?? "",
                        Fmt(baseVal), Fmt(igvVal), "0.00", "0.00", "0.00", "0.00", "0.00", "0.00", "0.00", "0.00",
                        Fmt(totVal), c.MonedaCodigo, FmtTc(tc), "", "", "", "", ""));
                }
                else
                {
                    sb.AppendLine(FormatearLineaPipe(
                        periodoPle, cuo, $"M{c.ComprobanteProveedorId:D6}", c.FechaEmision.ToString("dd/MM/yyyy"), cxp?.FechaVencimiento.ToString("dd/MM/yyyy") ?? "",
                        codSunat, c.Serie, "", c.Numero, "", "6", rucProv, c.Proveedor?.RazonSocial ?? "",
                        Fmt(baseVal), Fmt(igvVal), "0.00", "0.00", "0.00", "0.00", "0.00", "0.00", "0.00", "0.00",
                        Fmt(totVal), c.MonedaCodigo, FmtTc(tc), "", "", "", "", "", fechaDet, constDet, "", "", "", "", "", "", "", "", "1"));
                }
                filas++;
            }

            foreach (var n in notas)
            {
                fila++;
                var anulada = n.Estado == NotasCreditoDebitoConstantes.EstadoAnulada || n.Estado == NotasCreditoDebitoConstantes.EstadoRevertida;
                var signo = n.TipoNota == NotasCreditoDebitoConstantes.TipoNotaCredito ? -1m : 1m;
                if (n.ComprobanteProveedorOrigen is null)
                    obs.Add(Err(fila, "ComprobanteOrigen", n.Codigo, "NOTA_SIN_ORIGEN", "Nota de compra sin comprobante proveedor origen."));
                if (!claves.Add($"{n.ProveedorId}|{n.CodigoSunatTipoDocumento}|{n.Serie}|{n.Numero}"))
                    obs.Add(Err(fila, "SerieNumero", $"{n.Serie}-{n.Numero}", "DUPLICADO_NOTA", "Nota de compra duplicada."));
                if (!anulada && n.Estado != NotasCreditoDebitoConstantes.EstadoContabilizada)
                    obs.Add(Adv(fila, "Estado", n.Estado, "NOTA_NO_CONTABILIZADA", "Nota de compra aún no contabilizada."));

                var tc = n.MonedaCodigo == "PEN" ? 1m : n.TipoCambio;
                var baseVal = anulada ? 0m : decimal.Round(signo * n.BaseImponible * tc, 2);
                var igvVal = anulada ? 0m : decimal.Round(signo * n.Igv * tc, 2);
                var totVal = anulada ? 0m : decimal.Round(signo * n.ImporteTotal * tc, 2);
                if (!anulada && n.Estado == NotasCreditoDebitoConstantes.EstadoContabilizada)
                {
                    totBaseDebe += baseVal; totIgvHaber += igvVal; totImp += totVal;
                }

                var rucProv = n.Proveedor?.Ruc ?? "";
                var cuo = n.AsientoContable?.NumeroAsiento ?? $"NCC-{n.NotaCreditoDebitoId:D8}";
                var origFecha = n.ComprobanteProveedorOrigen?.FechaEmision.ToString("dd/MM/yyyy") ?? "";
                var origSerie = n.ComprobanteProveedorOrigen?.Serie ?? "";
                var origNum = n.ComprobanteProveedorOrigen?.Numero ?? "";

                if (esSire)
                {
                    sb.AppendLine(FormatearLineaPipe(
                        cfg.RucEmpresa, cfg.RazonSocialEmpresa, periodoPle[..6], "",
                        n.FechaEmision.ToString("dd/MM/yyyy"), "", n.CodigoSunatTipoDocumento, n.Serie, "", n.Numero, "",
                        "6", rucProv, n.Proveedor?.RazonSocial ?? "",
                        Fmt(baseVal), Fmt(igvVal), "0.00", "0.00", "0.00", "0.00", "0.00", "0.00", "0.00", "0.00",
                        Fmt(totVal), n.MonedaCodigo, FmtTc(tc), origFecha, "01", origSerie, "", origNum));
                }
                else
                {
                    sb.AppendLine(FormatearLineaPipe(
                        periodoPle, cuo, $"M{n.NotaCreditoDebitoId:D6}", n.FechaEmision.ToString("dd/MM/yyyy"), "",
                        n.CodigoSunatTipoDocumento, n.Serie, "", n.Numero, "", "6", rucProv, n.Proveedor?.RazonSocial ?? "",
                        Fmt(baseVal), Fmt(igvVal), "0.00", "0.00", "0.00", "0.00", "0.00", "0.00", "0.00", "0.00",
                        Fmt(totVal), n.MonedaCodigo, FmtTc(tc), origFecha, "01", origSerie, "", origNum, "", "", "", "", "", "", "", "", "", anulada ? "2" : "1"));
                }
                filas++;
            }
        }
        else // 5.1 Libro Diario (050100) o 6.1 Libro Mayor (060100)
        {
            var esMayor = cfg.CodigoLibro == LibrosElectronicosConstantes.LibroMayorPle;
            var detQuery = _context.AsientoContableDetalle.AsNoTracking()
                .Include(d => d.AsientoContable)
                .Include(d => d.CuentaContable)
                .Include(d => d.CentroCosto)
                .Where(d => d.AsientoContable.Habilitado
                    && d.AsientoContable.Estado == EstadoAsientoContable.Contabilizado
                    && d.AsientoContable.FechaContable >= ini
                    && d.AsientoContable.FechaContable <= fin);

            var detalles = esMayor
                ? await detQuery.OrderBy(d => d.CuentaContable.Codigo).ThenBy(d => d.AsientoContable.FechaContable).ThenBy(d => d.AsientoContableId).ThenBy(d => d.AsientoContableDetalleId).ToListAsync(cancellationToken)
                : await detQuery.OrderBy(d => d.AsientoContable.FechaContable).ThenBy(d => d.AsientoContableId).ThenBy(d => d.AsientoContableDetalleId).ToListAsync(cancellationToken);

            int fila = 0;
            foreach (var d in detalles)
            {
                fila++;
                var a = d.AsientoContable;
                var tc = a.MonedaCodigo == "PEN" ? 1m : (a.TipoCambio > 0m ? a.TipoCambio : 1m);
                var debe = decimal.Round(d.Debe * tc, 2);
                var haber = decimal.Round(d.Haber * tc, 2);
                totBaseDebe += debe;
                totIgvHaber += haber;

                var prefCorr = a.TipoOperacionCodigo == "CIERRE_EJERCICIO" ? "C" : "M";
                var corr = $"{prefCorr}{d.AsientoContableDetalleId:D6}";

                sb.AppendLine(FormatearLineaPipe(
                    periodoPle,
                    a.NumeroAsiento,
                    corr,
                    d.CuentaContable.Codigo,
                    d.SucursalId?.ToString(CultureInfo.InvariantCulture) ?? "",
                    d.CentroCosto?.Codigo ?? "",
                    a.MonedaCodigo,
                    "",
                    d.TerceroId?.ToString(CultureInfo.InvariantCulture) ?? "",
                    "00",
                    "",
                    a.NumeroAsiento,
                    a.FechaContable.ToString("dd/MM/yyyy"),
                    "",
                    a.FechaContable.ToString("dd/MM/yyyy"),
                    Truncar(a.Glosa.Replace('|', '/').Replace('\n', ' '), 200),
                    Truncar((d.Referencia ?? "").Replace('|', '/'), 200),
                    Fmt(debe),
                    Fmt(haber),
                    "",
                    "1"));
                filas++;
            }

            totImp = totBaseDebe;
            if (Math.Abs(totBaseDebe - totIgvHaber) > 0.01m)
                obs.Add(Err(0, "TotalDebeHaber", $"{totBaseDebe:F2}/{totIgvHaber:F2}", "DESCUADRE_DIARIO_MAYOR", "La suma de Debe y Haber no cuadra en el período."));
        }

        var indContenido = filas > 0 ? "1" : "0";
        var sufijoGen = cfg.Sistema == LibrosElectronicosConstantes.SistemaSire ? "200" : "1";
        var nombreArchivo = $"LE{cfg.RucEmpresa}{anio}{mes:D2}00{cfg.CodigoLibro}{cfg.CodigoOportunidad}{cfg.IndicadorOperaciones}{indContenido}{cfg.IndicadorMoneda}{sufijoGen}.TXT";

        return new LibroConstruido(nombreArchivo, sb.ToString(), filas, decimal.Round(totBaseDebe, 2), decimal.Round(totIgvHaber, 2), decimal.Round(totImp, 2), obs);
    }

    private async Task<ConfiguracionLibroElectronico> ObtenerConfigActivaPorLibroAsync(string codigoLibro, CancellationToken cancellationToken) =>
        await _context.ConfiguracionLibroElectronico.AsNoTracking()
            .Where(c => c.Habilitado && c.Activo && c.CodigoLibro == codigoLibro)
            .OrderByDescending(c => c.ConfiguracionLibroElectronicoId)
            .FirstOrDefaultAsync(cancellationToken)
        ?? throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"No existe configuración tributaria activa para el libro '{codigoLibro}'.");

    private static (string Ruc, string Sistema, string CodigoLibro, string Nombre, string Version, string Oportunidad) ValidarDatosConfig(GuardarConfiguracionLibroElectronicoDto dto)
    {
        var ruc = (dto.RucEmpresa ?? string.Empty).Trim();
        if (ruc.Length != 11 || !ruc.All(char.IsDigit))
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El RUC de la empresa debe tener exactamente 11 dígitos.");

        var sis = (dto.Sistema ?? string.Empty).Trim().ToUpperInvariant();
        if (sis is not (LibrosElectronicosConstantes.SistemaPle or LibrosElectronicosConstantes.SistemaSire))
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Sistema debe ser PLE o SIRE.");

        var cod = NormalizarCodigoLibro(dto.CodigoLibro);
        var esSireCod = cod is LibrosElectronicosConstantes.RegistroComprasSire or LibrosElectronicosConstantes.RegistroVentasSire;
        if ((sis == LibrosElectronicosConstantes.SistemaSire && !esSireCod) || (sis == LibrosElectronicosConstantes.SistemaPle && esSireCod))
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, $"El código de libro '{cod}' no corresponde al sistema '{sis}'.");

        var nombreDefault = cod switch
        {
            LibrosElectronicosConstantes.LibroDiarioPle => "Libro Diario (Formato 5.1)",
            LibrosElectronicosConstantes.LibroMayorPle => "Libro Mayor (Formato 6.1)",
            LibrosElectronicosConstantes.RegistroComprasPle => "Registro de Compras (Formato 8.1)",
            LibrosElectronicosConstantes.RegistroVentasPle => "Registro de Ventas e Ingresos (Formato 14.1)",
            LibrosElectronicosConstantes.RegistroComprasSire => "SIRE - Registro de Compras Electrónico (RCE 080400)",
            _ => "SIRE - Registro de Ventas e Ingresos Electrónico (RVIE 140400)"
        };

        var nombre = string.IsNullOrWhiteSpace(dto.NombreLibro) ? nombreDefault : Truncar(dto.NombreLibro.Trim(), 120);
        var version = string.IsNullOrWhiteSpace(dto.VersionEstructura)
            ? (sis == LibrosElectronicosConstantes.SistemaSire ? "R.S. 000112-2021 / R.S. 000040-2022" : "Anexo 2 R.S. 286-2009 / 361-2015")
            : Truncar(dto.VersionEstructura.Trim(), 50);
        var oportunidad = string.IsNullOrWhiteSpace(dto.CodigoOportunidad)
            ? (sis == LibrosElectronicosConstantes.SistemaSire ? "02" : "00")
            : dto.CodigoOportunidad.Trim().PadLeft(2, '0');

        return (ruc, sis, cod, nombre, version, oportunidad);
    }

    private static string NormalizarCodigoLibro(string? codigo)
    {
        var c = (codigo ?? string.Empty).Trim();
        if (!LibrosElectronicosConstantes.LibrosSoportados.Contains(c))
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, $"Código de libro '{codigo}' no soportado. Use 050100, 060100, 080100, 140100, 080400 o 140400.");
        return c;
    }

    private static string MapTipoDocIdentidad(string? tipoDoc) => (tipoDoc ?? string.Empty).Trim().ToUpperInvariant() switch
    {
        "RUC" => "6",
        "DNI" => "1",
        "CE" => "4",
        "PASAPORTE" => "7",
        _ => "0"
    };

    private static string FormatearLineaPipe(params string[] campos) => string.Join("|", campos) + "|";
    private static string Fmt(decimal val) => val.ToString("0.00", CultureInfo.InvariantCulture);
    private static string FmtTc(decimal tc) => tc.ToString("0.000", CultureInfo.InvariantCulture);

    private static ObservacionLibroElectronicoDto Err(int fila, string campo, string? val, string cod, string msg) =>
        new(fila, campo, val, cod, LibrosElectronicosConstantes.SeveridadErrorBloqueante, msg);

    private static ObservacionLibroElectronicoDto Adv(int fila, string campo, string? val, string cod, string msg) =>
        new(fila, campo, val, cod, LibrosElectronicosConstantes.SeveridadAdvertencia, msg);

    private static ConfiguracionLibroElectronicoDto MapearCfg(ConfiguracionLibroElectronico c) => new(
        c.ConfiguracionLibroElectronicoId, c.RucEmpresa, c.RazonSocialEmpresa, c.Sistema, c.CodigoLibro,
        c.NombreLibro, c.VersionEstructura, c.CatalogosSunatUtilizados, c.CodigoOportunidad,
        c.IndicadorOperaciones, c.IndicadorMoneda, c.CodigoPlanContable, c.RutaOficialReferencia, c.Activo,
        Convert.ToBase64String(c.RowVersion));

    private static GeneracionLibroElectronicoDto MapearGen(GeneracionLibroElectronico g) => new(
        g.GeneracionLibroElectronicoId, g.Codigo, g.ConfiguracionLibroElectronicoId, g.Sistema, g.CodigoLibro,
        g.Anio, g.Mes, g.Periodo, g.NumeroVersion, g.NombreArchivoOficial, g.Codificacion, g.Delimitador,
        g.HashSha256, g.NumeroRegistros, g.TotalBaseODebe, g.TotalIgvOHaber, g.TotalImporte,
        g.CantidadErroresBloqueantes, g.CantidadAdvertencias, g.Conciliado, g.ResumenConciliacionJson, g.Estado,
        g.FechaCreacion, g.FechaValidacionUtc, Convert.ToBase64String(g.RowVersion),
        g.Observaciones.Where(o => o.Habilitado).OrderBy(o => o.NumeroFila).ThenBy(o => o.GeneracionLibroElectronicoObservacionId)
            .Select(o => new ObservacionLibroElectronicoDto(o.NumeroFila, o.Campo, o.ValorActual, o.CodigoRegla, o.Severidad, o.Mensaje)).ToList());

    private static void ValidarPeriodo(int anio, int mes)
    {
        if (anio is < 2000 or > 2100 || mes is < 1 or > 12)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El año debe estar entre 2000 y 2100 y el mes entre 1 y 12.");
    }

    private async Task<IDbContextTransaction?> IniciarTransaccionSiRelacionalAsync(CancellationToken cancellationToken) =>
        _context.Database.IsRelational() && _context.Database.CurrentTransaction is null
            ? await _context.Database.BeginTransactionAsync(cancellationToken)
            : null;

    private static string Truncar(string s, int max) => s.Length <= max ? s : s[..max];
    private static byte[] NuevoRowVersionSiEnMemoria() => [1, 0, 0, 0, 0, 0, 0, 1];
    private static void AvanzarRowVersionSiEnMemoria(Models.Entidades.Base.EntidadAuditable e)
    {
        if (e.RowVersion is { Length: 8 })
            e.RowVersion = [(byte)(e.RowVersion[0] + 1), e.RowVersion[1], e.RowVersion[2], e.RowVersion[3], e.RowVersion[4], e.RowVersion[5], e.RowVersion[6], e.RowVersion[7]];
    }

    private static byte[] DecodificarRowVersionObligatorio(string? rvBase64, string campo)
    {
        if (string.IsNullOrWhiteSpace(rvBase64)) throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, $"El campo {campo} es obligatorio.");
        try
        {
            var b = Convert.FromBase64String(rvBase64);
            if (b.Length != 8) throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, $"El campo {campo} es inválido.");
            return b;
        }
        catch (FormatException) { throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, $"El campo {campo} no tiene formato Base64 válido."); }
    }

    private static void ValidarRowVersion(byte[] actual, byte[] solicitado, string mensaje)
    {
        if (!CryptographicOperations.FixedTimeEquals(actual, solicitado))
            throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, mensaje);
    }
}

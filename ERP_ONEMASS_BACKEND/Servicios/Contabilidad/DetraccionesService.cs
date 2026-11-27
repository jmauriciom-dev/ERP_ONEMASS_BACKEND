using System.Globalization;
using System.Security.Cryptography;
using System.Text;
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

public sealed class DetraccionesService
{
    private readonly ApplicationDbContext _context;
    private readonly ISucursalScopeService _sucursalScope;
    private readonly DAAsientoContable _daAsiento;
    private readonly AsientoManualReversionService _manualReversion;
    private readonly ILogger<DetraccionesService> _logger;

    public DetraccionesService(
        ApplicationDbContext context,
        ISucursalScopeService sucursalScope,
        DAAsientoContable daAsiento,
        AsientoManualReversionService manualReversion,
        ILogger<DetraccionesService> logger)
    {
        _context = context;
        _sucursalScope = sucursalScope;
        _daAsiento = daAsiento;
        _manualReversion = manualReversion;
        _logger = logger;
    }

    // =========================================================
    // 1. PARAMETRIZACIÓN POR VIGENCIA
    // =========================================================

    public async Task<List<ParametrizacionDetraccionDto>> ListarParametrizacionesAsync(
        bool soloActivas = false,
        CancellationToken cancellationToken = default)
    {
        var q = _context.ParametrizacionDetraccion
            .AsNoTracking()
            .Include(p => p.CuentaDetraccionPorCobrar)
            .Include(p => p.CuentaDetraccionPorPagar)
            .Include(p => p.CuentaBancariaDetracciones)
            .Where(p => p.Habilitado);
        if (soloActivas) q = q.Where(p => p.Activo);

        var items = await q.OrderBy(p => p.CodigoBienServicioSunat).ThenByDescending(p => p.FechaInicioVigencia).ToListAsync(cancellationToken);
        return items.Select(MapearParamDto).ToList();
    }

    public async Task<ParametrizacionDetraccionDto?> ObtenerParametrizacionPorIdAsync(int id, CancellationToken cancellationToken = default)
    {
        if (id <= 0) throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Identificador inválido.");
        var p = await _context.ParametrizacionDetraccion.AsNoTracking()
            .Include(x => x.CuentaDetraccionPorCobrar)
            .Include(x => x.CuentaDetraccionPorPagar)
            .Include(x => x.CuentaBancariaDetracciones)
            .FirstOrDefaultAsync(x => x.ParametrizacionDetraccionId == id && x.Habilitado, cancellationToken);
        return p is null ? null : MapearParamDto(p);
    }

    public async Task<ParametrizacionDetraccionDto> CrearParametrizacionAsync(
        GuardarParametrizacionDetraccionDto dto,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (usuarioId <= 0) throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Usuario inválido.");
        var (codigo, baseCalc) = await ValidarParametrizacionAsync(dto, null, cancellationToken);

        var entity = new ParametrizacionDetraccion
        {
            CodigoBienServicioSunat = codigo,
            Descripcion = Truncar(dto.Descripcion.Trim(), 200),
            Porcentaje = decimal.Round(dto.Porcentaje, 2),
            ImporteMinimoSoles = decimal.Round(dto.ImporteMinimoSoles, 2),
            BaseCalculo = baseCalc,
            RedondearAEntero = dto.RedondearAEntero,
            CuentaDetraccionPorCobrarId = dto.CuentaDetraccionPorCobrarId,
            CuentaDetraccionPorPagarId = dto.CuentaDetraccionPorPagarId,
            CuentaBancariaDetraccionesId = dto.CuentaBancariaDetraccionesId,
            FechaInicioVigencia = dto.FechaInicioVigencia,
            FechaFinVigencia = dto.FechaFinVigencia,
            Activo = dto.Activo,
            FechaCreacion = DateTime.UtcNow,
            CreadoPorUsuarioId = usuarioId,
            Habilitado = true,
            RowVersion = NuevoRowVersionSiEnMemoria()
        };

        _context.ParametrizacionDetraccion.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);
        return (await ObtenerParametrizacionPorIdAsync(entity.ParametrizacionDetraccionId, cancellationToken))!;
    }

    public async Task<ParametrizacionDetraccionDto> ActualizarParametrizacionAsync(
        int id,
        ActualizarParametrizacionDetraccionDto dto,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0 || usuarioId <= 0) throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Datos inválidos.");
        var rv = DecodificarRowVersionObligatorio(dto.RowVersion, nameof(dto.RowVersion));

        var entity = await _context.ParametrizacionDetraccion.FirstOrDefaultAsync(p => p.ParametrizacionDetraccionId == id && p.Habilitado, cancellationToken)
            ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe la parametrización de detracción {id}.");

        ValidarRowVersion(entity.RowVersion, rv, "La parametrización de detracción fue modificada concurrentemente.");
        var (codigo, baseCalc) = await ValidarParametrizacionAsync(dto, id, cancellationToken);

        entity.CodigoBienServicioSunat = codigo;
        entity.Descripcion = Truncar(dto.Descripcion.Trim(), 200);
        entity.Porcentaje = decimal.Round(dto.Porcentaje, 2);
        entity.ImporteMinimoSoles = decimal.Round(dto.ImporteMinimoSoles, 2);
        entity.BaseCalculo = baseCalc;
        entity.RedondearAEntero = dto.RedondearAEntero;
        entity.CuentaDetraccionPorCobrarId = dto.CuentaDetraccionPorCobrarId;
        entity.CuentaDetraccionPorPagarId = dto.CuentaDetraccionPorPagarId;
        entity.CuentaBancariaDetraccionesId = dto.CuentaBancariaDetraccionesId;
        entity.FechaInicioVigencia = dto.FechaInicioVigencia;
        entity.FechaFinVigencia = dto.FechaFinVigencia;
        entity.Activo = dto.Activo;
        entity.FechaModificacion = DateTime.UtcNow;
        entity.ModificadoPorUsuarioId = usuarioId;
        AvanzarRowVersionSiEnMemoria(entity);

        await _context.SaveChangesAsync(cancellationToken);
        return (await ObtenerParametrizacionPorIdAsync(id, cancellationToken))!;
    }

    // =========================================================
    // 2. OPERACIONES SUJETAS, SIMULACIÓN Y CÁLCULO
    // =========================================================

    public async Task<List<OperacionSujetaDetraccionDto>> ListarOperacionesSujetasAsync(
        int? anio = null,
        int? mes = null,
        string? ambito = null,
        decimal? importeMinimo = null,
        int? sucursalId = null,
        CancellationToken cancellationToken = default)
    {
        var alcance = await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
        if (sucursalId.HasValue)
            await _sucursalScope.ValidarConsultaSucursalAsync(sucursalId.Value, cancellationToken);

        DateOnly? ini = anio.HasValue && mes.HasValue ? new DateOnly(anio.Value, mes.Value, 1) : null;
        DateOnly? fin = ini?.AddMonths(1).AddDays(-1);
        var ambNorm = string.IsNullOrWhiteSpace(ambito) ? null : ambito.Trim().ToUpperInvariant();
        var minSoles = importeMinimo ?? 0m;

        var res = new List<OperacionSujetaDetraccionDto>();

        if (ambNorm is null or DetraccionesConstantes.AmbitoCompra)
        {
            var cpQ = _context.ComprobanteProveedor.AsNoTracking()
                .Include(c => c.Proveedor).Include(c => c.Recepcion).Include(c => c.OrdenCompra)
                .Where(c => c.Habilitado);
            if (ini.HasValue && fin.HasValue) cpQ = cpQ.Where(c => c.FechaEmision >= ini.Value && c.FechaEmision <= fin.Value);

            var cps = await cpQ.ToListAsync(cancellationToken);
            var cpIds = cps.Select(c => c.ComprobanteProveedorId).ToList();
            var cxps = cpIds.Count == 0 ? [] : await _context.CuentaPorPagar.AsNoTracking()
                .Where(x => cpIds.Contains(x.ComprobanteProveedorId) && x.Habilitado && x.Estado != EstadoCuentaPorPagar.Anulada)
                .ToDictionaryAsync(x => x.ComprobanteProveedorId, cancellationToken);
            var dets = cpIds.Count == 0 ? [] : await _context.OperacionDetraccion.AsNoTracking()
                .Where(d => d.Habilitado && d.ComprobanteProveedorId.HasValue && cpIds.Contains(d.ComprobanteProveedorId.Value) && d.Estado != DetraccionesConstantes.EstadoAnulada)
                .ToDictionaryAsync(d => d.ComprobanteProveedorId!.Value, cancellationToken);

            foreach (var cp in cps)
            {
                var suc = cp.Recepcion?.SucursalId ?? cp.OrdenCompra?.SucursalId ?? 1;
                if (sucursalId.HasValue && suc != sucursalId.Value) continue;
                if (!alcance.AlcanceGlobalConsulta && !alcance.SucursalesConsultaIds.Contains(suc)) continue;

                cxps.TryGetValue(cp.ComprobanteProveedorId, out var cxp);
                var tc = string.Equals(cp.MonedaCodigo, "PEN", StringComparison.OrdinalIgnoreCase) ? 1m : (cxp?.TipoCambio > 0 ? cxp.TipoCambio : 1m);
                var baseSoles = decimal.Round(cp.ImporteTotal * tc, 2);
                if (baseSoles <= minSoles && minSoles > 0m) continue;

                dets.TryGetValue(cp.ComprobanteProveedorId, out var det);
                res.Add(new OperacionSujetaDetraccionDto(
                    DetraccionesConstantes.AmbitoCompra, cp.ComprobanteProveedorId,
                    $"{cp.TipoComprobanteCodigo} {cp.Serie}-{cp.Numero}", cp.FechaEmision,
                    cp.ProveedorId, cp.Proveedor?.RazonSocial ?? string.Empty, suc,
                    cp.MonedaCodigo, tc, cp.Subtotal, cp.ImporteTotal, baseSoles,
                    det is not null, det?.OperacionDetraccionId));
            }
        }

        if (ambNorm is null or DetraccionesConstantes.AmbitoVenta)
        {
            var cvQ = _context.ComprobanteVenta.AsNoTracking()
                .Include(v => v.Venta).Include(v => v.Cliente)
                .Where(v => v.Habilitado && v.Estado != EstadoComprobanteVenta.Anulado && v.Venta.Estado != EstadoVenta.Anulada);
            if (ini.HasValue && fin.HasValue) cvQ = cvQ.Where(v => v.FechaEmision >= ini.Value && v.FechaEmision <= fin.Value);
            if (sucursalId.HasValue) cvQ = cvQ.Where(v => v.SucursalId == sucursalId.Value);
            else if (!alcance.AlcanceGlobalConsulta) cvQ = cvQ.Where(v => alcance.SucursalesConsultaIds.Contains(v.SucursalId));

            var cvs = await cvQ.ToListAsync(cancellationToken);
            var cvIds = cvs.Select(c => c.ComprobanteVentaId).ToList();
            var dets = cvIds.Count == 0 ? [] : await _context.OperacionDetraccion.AsNoTracking()
                .Where(d => d.Habilitado && d.ComprobanteVentaId.HasValue && cvIds.Contains(d.ComprobanteVentaId.Value) && d.Estado != DetraccionesConstantes.EstadoAnulada)
                .ToDictionaryAsync(d => d.ComprobanteVentaId!.Value, cancellationToken);

            foreach (var cv in cvs)
            {
                var tc = string.Equals(cv.MonedaCodigo, "PEN", StringComparison.OrdinalIgnoreCase) ? 1m : cv.TipoCambio;
                var baseSoles = decimal.Round(cv.ImporteTotal * tc, 2);
                if (baseSoles <= minSoles && minSoles > 0m) continue;

                dets.TryGetValue(cv.ComprobanteVentaId, out var det);
                res.Add(new OperacionSujetaDetraccionDto(
                    DetraccionesConstantes.AmbitoVenta, cv.ComprobanteVentaId,
                    $"{cv.TipoComprobanteCodigo} {cv.Serie}-{cv.Numero}", cv.FechaEmision,
                    cv.ClienteId, cv.Cliente?.RazonSocial ?? string.Empty, cv.SucursalId,
                    cv.MonedaCodigo, tc, cv.Subtotal, cv.ImporteTotal, baseSoles,
                    det is not null, det?.OperacionDetraccionId));
            }
        }

        return res.OrderByDescending(r => r.FechaEmision).ToList();
    }

    public async Task<SimulacionDetraccionRespuestaDto> SimularAsync(
        SimularDetraccionDto dto,
        CancellationToken cancellationToken = default)
    {
        var amb = NormalizarAmbito(dto.Ambito);
        var param = await _context.ParametrizacionDetraccion.AsNoTracking()
            .FirstOrDefaultAsync(p => p.ParametrizacionDetraccionId == dto.ParametrizacionDetraccionId && p.Habilitado && p.Activo, cancellationToken)
            ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe parametrización de detracción activa {dto.ParametrizacionDetraccionId}.");

        var doc = await CargarComprobanteDetraccionAsync(amb, dto.ComprobanteId, cancellationToken);
        await _sucursalScope.ValidarConsultaSucursalAsync(doc.SucursalId, cancellationToken);

        var (sujeta, motivo, baseSoles, importeDetraccion) = EvaluarCalculoDetraccion(param, doc);
        return new SimulacionDetraccionRespuestaDto(
            amb, dto.ComprobanteId, doc.Referencia, sujeta, motivo,
            param.CodigoBienServicioSunat, param.Porcentaje, param.ImporteMinimoSoles,
            param.BaseCalculo, baseSoles, importeDetraccion);
    }

    public async Task<OperacionDetraccionDto> CalcularIndividualAsync(
        GenerarDetraccionIndividualDto dto,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (usuarioId <= 0) throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Usuario inválido.");
        var amb = NormalizarAmbito(dto.Ambito);

        var strategy = _context.Database.CreateExecutionStrategy();
        var id = await strategy.ExecuteAsync(async () =>
        {
            _context.ChangeTracker.Clear();
            await using var tx = await IniciarTransaccionSiRelacionalAsync(cancellationToken);

            var param = await _context.ParametrizacionDetraccion.AsNoTracking()
                .FirstOrDefaultAsync(p => p.ParametrizacionDetraccionId == dto.ParametrizacionDetraccionId && p.Habilitado && p.Activo, cancellationToken)
                ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe parametrización de detracción activa {dto.ParametrizacionDetraccionId}.");

            var doc = await CargarComprobanteDetraccionAsync(amb, dto.ComprobanteId, cancellationToken);
            await ValidarOperacionSucursalAsync(doc.SucursalId, cancellationToken);

            var fechaOp = dto.FechaOperacion ?? doc.FechaEmision;
            await ValidarPeriodoAbiertoAsync(fechaOp, cancellationToken);
            ValidarVigenciaParametrizacion(param, doc.FechaEmision);

            var dup = amb == DetraccionesConstantes.AmbitoCompra
                ? await _context.OperacionDetraccion.AsNoTracking().AnyAsync(o => o.Habilitado && o.ComprobanteProveedorId == dto.ComprobanteId && o.Estado != DetraccionesConstantes.EstadoAnulada, cancellationToken)
                : await _context.OperacionDetraccion.AsNoTracking().AnyAsync(o => o.Habilitado && o.ComprobanteVentaId == dto.ComprobanteId && o.Estado != DetraccionesConstantes.EstadoAnulada, cancellationToken);

            if (dup)
                throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, $"El comprobante {doc.Referencia} ya tiene una operación de detracción activa.");

            var (sujeta, motivo, baseSoles, importeDetraccion) = EvaluarCalculoDetraccion(param, doc);
            if (!sujeta)
                throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, motivo);

            var ahora = DateTime.UtcNow;
            var op = CrearEntidadDetraccion(amb, param, doc, fechaOp, baseSoles, importeDetraccion, dto.Observacion, usuarioId, ahora);
            _context.OperacionDetraccion.Add(op);
            await _context.SaveChangesAsync(cancellationToken);

            op.Codigo = $"DET-{amb[0]}-{fechaOp.Year}-{op.OperacionDetraccionId:D6}";
            await _context.SaveChangesAsync(cancellationToken);
            if (tx is not null) await tx.CommitAsync(cancellationToken);
            return op.OperacionDetraccionId;
        });

        return (await ObtenerPorIdAsync(id, cancellationToken))!;
    }

    public async Task<DetraccionMasivaRespuestaDto> CalcularMasivoAsync(
        GenerarDetraccionMasivaDto dto,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (usuarioId <= 0) throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Usuario inválido.");
        if (dto.Anio is < 2000 or > 2100 || dto.Mes is < 1 or > 12)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Período inválido.");

        var param = await _context.ParametrizacionDetraccion.AsNoTracking()
            .FirstOrDefaultAsync(p => p.ParametrizacionDetraccionId == dto.ParametrizacionDetraccionId && p.Habilitado && p.Activo, cancellationToken)
            ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe parametrización de detracción activa {dto.ParametrizacionDetraccionId}.");

        await ValidarPeriodoAbiertoAsync(new DateOnly(dto.Anio, dto.Mes, 1), cancellationToken);

        var sujetas = await ListarOperacionesSujetasAsync(dto.Anio, dto.Mes, dto.Ambito, importeMinimo: 0m, sucursalId: dto.SucursalId, cancellationToken);
        var operaciones = new List<OperacionDetraccionDto>();
        int generados = 0, existentes = 0, omitidos = 0;
        decimal total = 0m;

        foreach (var item in sujetas)
        {
            if (item.YaTieneDetraccion && item.OperacionDetraccionId.HasValue)
            {
                existentes++;
                var ex = await ObtenerPorIdAsync(item.OperacionDetraccionId.Value, cancellationToken);
                if (ex is not null)
                {
                    operaciones.Add(ex);
                    total = decimal.Round(total + ex.ImporteDetraccion, 2);
                }
                continue;
            }

            try
            {
                var creada = await CalcularIndividualAsync(new GenerarDetraccionIndividualDto
                {
                    Ambito = item.Ambito,
                    ComprobanteId = item.ComprobanteId,
                    ParametrizacionDetraccionId = dto.ParametrizacionDetraccionId
                }, usuarioId, cancellationToken);
                generados++;
                total = decimal.Round(total + creada.ImporteDetraccion, 2);
                operaciones.Add(creada);
            }
            catch (AsientoContableException)
            {
                omitidos++;
            }
        }

        return new DetraccionMasivaRespuestaDto($"{dto.Anio}-{dto.Mes:D2}", sujetas.Count, generados, existentes, omitidos, total, operaciones);
    }

    // =========================================================
    // 3. DEPÓSITO, CONSTANCIA, APLICACIÓN, CONTABILIZACIÓN, REVERSIÓN
    // =========================================================

    public async Task<OperacionDetraccionDto> RegistrarDepositoAsync(
        long id,
        RegistrarDepositoDetraccionDto dto,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0 || usuarioId <= 0) throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Datos inválidos.");
        var rv = DecodificarRowVersionObligatorio(dto.RowVersion, nameof(dto.RowVersion));
        var constancia = (dto.NumeroConstancia ?? string.Empty).Trim().ToUpperInvariant();
        var numOp = (dto.NumeroOperacionBancaria ?? string.Empty).Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(constancia) || string.IsNullOrWhiteSpace(numOp))
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "NumeroConstancia y NumeroOperacionBancaria son obligatorios.");

        var strategy = _context.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            _context.ChangeTracker.Clear();
            await using var tx = await IniciarTransaccionSiRelacionalAsync(cancellationToken);

            var op = await _context.OperacionDetraccion.FirstOrDefaultAsync(o => o.OperacionDetraccionId == id && o.Habilitado, cancellationToken)
                ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe la operación de detracción {id}.");

            await ValidarOperacionSucursalAsync(op.SucursalId, cancellationToken);
            ValidarRowVersion(op.RowVersion, rv, "La detracción fue modificada concurrentemente.");

            if (op.Estado is DetraccionesConstantes.EstadoAnulada or DetraccionesConstantes.EstadoContabilizada)
                throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, $"No se puede registrar depósito en estado {op.Estado}.");

            await ValidarPeriodoAbiertoAsync(dto.FechaDeposito, cancellationToken);

            var dupConstancia = await _context.OperacionDetraccion.AsNoTracking()
                .AnyAsync(o => o.Habilitado && o.NumeroConstancia == constancia && o.Estado != DetraccionesConstantes.EstadoAnulada && o.OperacionDetraccionId != id, cancellationToken);
            if (dupConstancia)
                throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, $"El número de constancia '{constancia}' ya fue registrado en otra detracción.");

            var bancoOk = await _context.EntidadBancaria.AsNoTracking().AnyAsync(b => b.EntidadBancariaId == dto.EntidadBancariaId && b.Habilitado, cancellationToken);
            if (!bancoOk) throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, "La entidad bancaria indicada no existe.");

            var ctaBanco = await _context.CuentaBancaria.AsNoTracking().FirstOrDefaultAsync(b => b.CuentaBancariaId == dto.CuentaBancariaId && b.Habilitado, cancellationToken)
                ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, "La cuenta bancaria indicada no existe.");

            op.NumeroConstancia = constancia;
            op.NumeroOperacionBancaria = numOp;
            op.FechaDeposito = dto.FechaDeposito;
            op.EntidadBancariaId = dto.EntidadBancariaId;
            op.CuentaBancariaId = ctaBanco.CuentaBancariaId;
            if (op.Estado is DetraccionesConstantes.EstadoPendiente or DetraccionesConstantes.EstadoCalculada)
                op.Estado = DetraccionesConstantes.EstadoDepositada;
            if (!string.IsNullOrWhiteSpace(dto.Observacion)) op.Observacion = Truncar(dto.Observacion.Trim(), 300);
            op.FechaModificacion = DateTime.UtcNow;
            op.ModificadoPorUsuarioId = usuarioId;
            AvanzarRowVersionSiEnMemoria(op);

            await _context.SaveChangesAsync(cancellationToken);
            if (tx is not null) await tx.CommitAsync(cancellationToken);
        });

        return (await ObtenerPorIdAsync(id, cancellationToken))!;
    }

    public async Task<OperacionDetraccionDto> AplicarAsync(
        long id,
        AplicarDetraccionDto dto,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0 || usuarioId <= 0) throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Datos inválidos.");
        var rvDet = DecodificarRowVersionObligatorio(dto.RowVersionDetraccion, nameof(dto.RowVersionDetraccion));
        var rvCuenta = DecodificarRowVersionObligatorio(dto.RowVersionCuentaOrigen, nameof(dto.RowVersionCuentaOrigen));

        var strategy = _context.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            _context.ChangeTracker.Clear();
            await using var tx = await IniciarTransaccionSiRelacionalAsync(cancellationToken);

            var op = await _context.OperacionDetraccion.Include(o => o.Aplicaciones)
                .FirstOrDefaultAsync(o => o.OperacionDetraccionId == id && o.Habilitado, cancellationToken)
                ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe la operación de detracción {id}.");

            await ValidarOperacionSucursalAsync(op.SucursalId, cancellationToken);
            ValidarRowVersion(op.RowVersion, rvDet, "La detracción fue modificada concurrentemente.");

            if (op.Estado is DetraccionesConstantes.EstadoAnulada or DetraccionesConstantes.EstadoAplicada or DetraccionesConstantes.EstadoContabilizada)
            {
                if (op.SaldoPendienteAplicar <= 0m)
                    throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, $"La detracción ya no posee saldo pendiente (estado: {op.Estado}).");
            }

            if (op.SaldoPendienteAplicar <= 0m)
                throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, "La detracción ya fue aplicada en su totalidad.");

            var importeAplicarSoles = dto.ImporteAplicarSoles.HasValue ? decimal.Round(dto.ImporteAplicarSoles.Value, 2) : op.SaldoPendienteAplicar;
            if (importeAplicarSoles <= 0m || importeAplicarSoles > op.SaldoPendienteAplicar)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.NoProcesable,
                    $"El importe a aplicar ({importeAplicarSoles:F2}) debe ser mayor que cero y no superar el saldo disponible ({op.SaldoPendienteAplicar:F2}).");
            }

            var fechaApp = dto.FechaAplicacion ?? op.FechaDeposito ?? op.FechaOperacion;
            await ValidarPeriodoAbiertoAsync(fechaApp, cancellationToken);
            var ahora = DateTime.UtcNow;

            if (op.Ambito == DetraccionesConstantes.AmbitoCompra)
            {
                var cxpId = op.CuentaPorPagarId ?? throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, "La detracción no tiene una Cuenta por Pagar asociada.");
                var cxp = await _context.CuentaPorPagar.Include(c => c.Cuotas)
                    .FirstOrDefaultAsync(c => c.CuentaPorPagarId == cxpId && c.Habilitado, cancellationToken)
                    ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe la CxP {cxpId}.");

                ValidarRowVersion(cxp.RowVersion, rvCuenta, $"La CxP {cxp.Codigo} fue modificada concurrentemente.");
                var tc = string.Equals(cxp.MonedaCodigo, "PEN", StringComparison.OrdinalIgnoreCase) ? 1m : (cxp.TipoCambio > 0m ? cxp.TipoCambio : op.TipoCambio);
                var importeDoc = string.Equals(cxp.MonedaCodigo, "PEN", StringComparison.OrdinalIgnoreCase) ? importeAplicarSoles : decimal.Round(importeAplicarSoles / tc, 2);

                if (importeDoc > cxp.SaldoPendiente)
                    throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"La aplicación ({importeDoc:F2}) supera el saldo pendiente de la CxP {cxp.Codigo} ({cxp.SaldoPendiente:F2}).");

                var saldoAnt = cxp.SaldoPendiente;
                if (dto.CuotaId.HasValue)
                {
                    var q = cxp.Cuotas.FirstOrDefault(x => x.CuotaCuentaPorPagarId == dto.CuotaId.Value && x.Habilitado)
                        ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, "Cuota de CxP no encontrada.");
                    if (importeDoc > q.SaldoCuota)
                        throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"La aplicación ({importeDoc:F2}) supera el saldo de la cuota ({q.SaldoCuota:F2}).");
                    q.SaldoCuota = decimal.Round(q.SaldoCuota - importeDoc, 2);
                    q.FechaModificacion = ahora; q.ModificadoPorUsuarioId = usuarioId; AvanzarRowVersionSiEnMemoria(q);
                }
                else
                {
                    var rest = importeDoc;
                    foreach (var q in cxp.Cuotas.Where(x => x.Habilitado && x.SaldoCuota > 0m).OrderBy(x => x.NumeroCuota))
                    {
                        if (rest <= 0m) break;
                        var ab = Math.Min(rest, q.SaldoCuota);
                        q.SaldoCuota = decimal.Round(q.SaldoCuota - ab, 2);
                        q.FechaModificacion = ahora; q.ModificadoPorUsuarioId = usuarioId; AvanzarRowVersionSiEnMemoria(q);
                        rest = decimal.Round(rest - ab, 2);
                    }
                }

                cxp.SaldoPendiente = decimal.Round(cxp.SaldoPendiente - importeDoc, 2);
                cxp.Estado = cxp.SaldoPendiente == 0m ? EstadoCuentaPorPagar.Pagada
                    : cxp.SaldoPendiente < cxp.ImporteOriginal ? EstadoCuentaPorPagar.ParcialmentePagada
                    : EstadoCuentaPorPagar.Pendiente;
                cxp.FechaModificacion = ahora; cxp.ModificadoPorUsuarioId = usuarioId; AvanzarRowVersionSiEnMemoria(cxp);

                _context.MovimientoCuentaPorPagar.Add(new MovimientoCuentaPorPagar
                {
                    CuentaPorPagarId = cxp.CuentaPorPagarId,
                    TipoMovimiento = TipoMovimientoCuentaPorPagar.Detraccion,
                    FechaMovimiento = ahora,
                    Importe = importeDoc,
                    SaldoAnterior = saldoAnt,
                    SaldoPosterior = cxp.SaldoPendiente,
                    Descripcion = Truncar($"Aplicación detracción {op.Codigo} Const.{op.NumeroConstancia}", 250),
                    DocumentoReferencia = Truncar(op.NumeroConstancia ?? op.Codigo, 50),
                    FechaCreacion = ahora, CreadoPorUsuarioId = usuarioId, Habilitado = true, RowVersion = NuevoRowVersionSiEnMemoria()
                });

                _context.AplicacionDetraccion.Add(new AplicacionDetraccion
                {
                    OperacionDetraccionId = op.OperacionDetraccionId,
                    CuentaPorPagarId = cxp.CuentaPorPagarId,
                    CuotaCuentaPorPagarId = dto.CuotaId,
                    FechaAplicacion = fechaApp,
                    ImporteAplicadoSoles = importeAplicarSoles,
                    ImporteAplicadoDocumento = importeDoc,
                    SaldoAnterior = saldoAnt,
                    SaldoPosterior = cxp.SaldoPendiente,
                    Estado = DetraccionesConstantes.EstadoAplicacionAplicada,
                    Observacion = string.IsNullOrWhiteSpace(dto.Observacion) ? null : Truncar(dto.Observacion.Trim(), 300),
                    FechaCreacion = ahora, CreadoPorUsuarioId = usuarioId, Habilitado = true, RowVersion = NuevoRowVersionSiEnMemoria()
                });
            }
            else
            {
                var cxcId = op.CuentaPorCobrarId ?? throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, "La detracción no tiene una Cuenta por Cobrar asociada.");
                var cxc = await _context.CuentaPorCobrar.Include(c => c.Cuotas)
                    .FirstOrDefaultAsync(c => c.CuentaPorCobrarId == cxcId && c.Habilitado, cancellationToken)
                    ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe la CxC {cxcId}.");

                ValidarRowVersion(cxc.RowVersion, rvCuenta, $"La CxC {cxc.Codigo} fue modificada concurrentemente.");
                var tc = string.Equals(cxc.MonedaCodigo, "PEN", StringComparison.OrdinalIgnoreCase) ? 1m : (cxc.TipoCambio > 0m ? cxc.TipoCambio : op.TipoCambio);
                var importeDoc = string.Equals(cxc.MonedaCodigo, "PEN", StringComparison.OrdinalIgnoreCase) ? importeAplicarSoles : decimal.Round(importeAplicarSoles / tc, 2);

                if (importeDoc > cxc.SaldoPendiente)
                    throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"La aplicación ({importeDoc:F2}) supera el saldo pendiente de la CxC {cxc.Codigo} ({cxc.SaldoPendiente:F2}).");

                var saldoAnt = cxc.SaldoPendiente;
                if (dto.CuotaId.HasValue)
                {
                    var q = cxc.Cuotas.FirstOrDefault(x => x.CuotaCuentaPorCobrarId == dto.CuotaId.Value && x.Habilitado)
                        ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, "Cuota de CxC no encontrada.");
                    if (importeDoc > q.SaldoCuota)
                        throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"La aplicación ({importeDoc:F2}) supera el saldo de la cuota ({q.SaldoCuota:F2}).");
                    q.SaldoCuota = decimal.Round(q.SaldoCuota - importeDoc, 2);
                    q.Estado = q.SaldoCuota == 0m ? EstadoCuotaCuentaPorCobrar.Cobrada : EstadoCuotaCuentaPorCobrar.ParcialmenteCobrada;
                    q.FechaModificacion = ahora; q.ModificadoPorUsuarioId = usuarioId; AvanzarRowVersionSiEnMemoria(q);
                }
                else
                {
                    var rest = importeDoc;
                    foreach (var q in cxc.Cuotas.Where(x => x.Habilitado && x.SaldoCuota > 0m).OrderBy(x => x.NumeroCuota))
                    {
                        if (rest <= 0m) break;
                        var ab = Math.Min(rest, q.SaldoCuota);
                        q.SaldoCuota = decimal.Round(q.SaldoCuota - ab, 2);
                        q.Estado = q.SaldoCuota == 0m ? EstadoCuotaCuentaPorCobrar.Cobrada : EstadoCuotaCuentaPorCobrar.ParcialmenteCobrada;
                        q.FechaModificacion = ahora; q.ModificadoPorUsuarioId = usuarioId; AvanzarRowVersionSiEnMemoria(q);
                        rest = decimal.Round(rest - ab, 2);
                    }
                }

                cxc.SaldoPendiente = decimal.Round(cxc.SaldoPendiente - importeDoc, 2);
                cxc.Estado = cxc.SaldoPendiente == 0m ? EstadoCuentaPorCobrar.Cobrada
                    : cxc.SaldoPendiente < cxc.ImporteOriginal ? EstadoCuentaPorCobrar.ParcialmenteCobrada
                    : EstadoCuentaPorCobrar.Pendiente;
                cxc.FechaModificacion = ahora; cxc.ModificadoPorUsuarioId = usuarioId; AvanzarRowVersionSiEnMemoria(cxc);

                _context.MovimientoCuentaPorCobrar.Add(new MovimientoCuentaPorCobrar
                {
                    CuentaPorCobrarId = cxc.CuentaPorCobrarId,
                    CuotaCuentaPorCobrarId = dto.CuotaId,
                    TipoMovimiento = TipoMovimientoCuentaPorCobrar.Detraccion,
                    Importe = importeDoc,
                    SaldoAnterior = saldoAnt,
                    SaldoPosterior = cxc.SaldoPendiente,
                    Referencia = Truncar(op.NumeroConstancia ?? op.Codigo, 120),
                    DocumentoOrigen = $"DETRACCION:{op.OperacionDetraccionId}",
                    FechaCreacion = ahora, CreadoPorUsuarioId = usuarioId, Habilitado = true, RowVersion = NuevoRowVersionSiEnMemoria()
                });

                _context.AplicacionDetraccion.Add(new AplicacionDetraccion
                {
                    OperacionDetraccionId = op.OperacionDetraccionId,
                    CuentaPorCobrarId = cxc.CuentaPorCobrarId,
                    CuotaCuentaPorCobrarId = dto.CuotaId,
                    FechaAplicacion = fechaApp,
                    ImporteAplicadoSoles = importeAplicarSoles,
                    ImporteAplicadoDocumento = importeDoc,
                    SaldoAnterior = saldoAnt,
                    SaldoPosterior = cxc.SaldoPendiente,
                    Estado = DetraccionesConstantes.EstadoAplicacionAplicada,
                    Observacion = string.IsNullOrWhiteSpace(dto.Observacion) ? null : Truncar(dto.Observacion.Trim(), 300),
                    FechaCreacion = ahora, CreadoPorUsuarioId = usuarioId, Habilitado = true, RowVersion = NuevoRowVersionSiEnMemoria()
                });
            }

            op.ImporteAplicado = decimal.Round(op.ImporteAplicado + importeAplicarSoles, 2);
            op.SaldoPendienteAplicar = decimal.Round(op.ImporteDetraccion - op.ImporteAplicado, 2);
            if (op.SaldoPendienteAplicar == 0m)
                op.Estado = DetraccionesConstantes.EstadoAplicada;
            op.FechaModificacion = ahora; op.ModificadoPorUsuarioId = usuarioId; AvanzarRowVersionSiEnMemoria(op);

            await _context.SaveChangesAsync(cancellationToken);
            if (tx is not null) await tx.CommitAsync(cancellationToken);
        });

        return (await ObtenerPorIdAsync(id, cancellationToken))!;
    }

    public async Task<ContabilizarDetraccionRespuestaDto> ContabilizarAsync(
        long id,
        ContabilizarDetraccionDto dto,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0 || usuarioId <= 0) throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Datos inválidos.");
        var rv = DecodificarRowVersionObligatorio(dto.RowVersion, nameof(dto.RowVersion));

        var strategy = _context.Database.CreateExecutionStrategy();
        var res = await strategy.ExecuteAsync(async () =>
        {
            _context.ChangeTracker.Clear();
            await using var tx = await IniciarTransaccionSiRelacionalAsync(cancellationToken);

            var op = await _context.OperacionDetraccion
                .Include(o => o.ParametrizacionDetraccion).ThenInclude(p => p.CuentaBancariaDetracciones)
                .Include(o => o.CuentaBancaria)
                .Include(o => o.CuentaPorPagar)
                .Include(o => o.CuentaPorCobrar)
                .FirstOrDefaultAsync(o => o.OperacionDetraccionId == id && o.Habilitado, cancellationToken)
                ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe la operación de detracción {id}.");

            await ValidarOperacionSucursalAsync(op.SucursalId, cancellationToken);
            ValidarRowVersion(op.RowVersion, rv, "La detracción fue modificada concurrentemente.");

            if (op.AsientoContableId.HasValue)
            {
                if (tx is not null) await tx.RollbackAsync(cancellationToken);
                return (EsExistente: true, AsientoId: op.AsientoContableId.Value);
            }

            if (op.Estado == DetraccionesConstantes.EstadoAnulada)
                throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, "No se puede contabilizar una detracción anulada.");

            var fechaContable = op.FechaDeposito ?? op.FechaOperacion;
            var periodo = await ValidarPeriodoAbiertoAsync(fechaContable, cancellationToken);

            var esCompra = op.Ambito == DetraccionesConstantes.AmbitoCompra;
            var tipoOp = esCompra ? DAParametrizacionContable.DetraccionCompra : DAParametrizacionContable.DetraccionVenta;

            var cuentaCxId = await ResolverCuentaCxDetraccionAsync(op, cancellationToken);
            var cuentaContrapartidaId = op.CuentaBancaria?.CuentaContableId
                ?? (esCompra ? op.ParametrizacionDetraccion.CuentaDetraccionPorPagarId : (op.ParametrizacionDetraccion.CuentaBancariaDetracciones?.CuentaContableId ?? op.ParametrizacionDetraccion.CuentaDetraccionPorCobrarId));

            if (cuentaCxId == cuentaContrapartidaId)
                throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, "Las cuentas Debe y Haber para contabilizar la detracción deben ser distintas.");

            var ahora = DateTime.UtcNow;
            var asiento = new AsientoContable
            {
                NumeroAsiento = $"TMP-{Guid.NewGuid():N}"[..28],
                FechaContable = fechaContable,
                TipoOperacionCodigo = tipoOp,
                TipoDocumentoOrigen = tipoOp,
                DocumentoOrigenId = op.OperacionDetraccionId,
                SucursalId = op.SucursalId,
                MonedaCodigo = "PEN",
                TipoCambio = 1m,
                Glosa = Truncar($"Detracción {(esCompra ? "Compra" : "Venta")} {op.Codigo} - Constancia {op.NumeroConstancia ?? "S/N"}", 500),
                TotalDebe = op.ImporteDetraccion,
                TotalHaber = op.ImporteDetraccion,
                Estado = EstadoAsientoContable.Propuesto,
                PeriodoContableId = periodo.PeriodoContableId,
                FechaCreacion = ahora,
                CreadoPorUsuarioId = usuarioId,
                Habilitado = true,
                RowVersion = NuevoRowVersionSiEnMemoria()
            };

            _context.AsientoContable.Add(asiento);
            await _context.SaveChangesAsync(cancellationToken);

            asiento.NumeroAsiento = $"{(esCompra ? "DTC" : "DTV")}-{fechaContable.Year}-{asiento.AsientoContableId:D8}";

            var terceroTipo = esCompra ? "PROVEEDOR" : "CLIENTE";
            var terceroId = esCompra ? op.ProveedorId : op.ClienteId;
            var refLinea = Truncar(op.NumeroConstancia ?? op.Codigo, 200);

            _context.AsientoContableDetalle.AddRange(
                new AsientoContableDetalle
                {
                    AsientoContableId = asiento.AsientoContableId,
                    CuentaContableId = esCompra ? cuentaCxId : cuentaContrapartidaId,
                    SucursalId = op.SucursalId, TerceroTipo = terceroTipo, TerceroId = terceroId,
                    Concepto = "DETRACCION", Debe = op.ImporteDetraccion, Haber = 0m, Referencia = refLinea
                },
                new AsientoContableDetalle
                {
                    AsientoContableId = asiento.AsientoContableId,
                    CuentaContableId = esCompra ? cuentaContrapartidaId : cuentaCxId,
                    SucursalId = op.SucursalId, TerceroTipo = terceroTipo, TerceroId = terceroId,
                    Concepto = "DETRACCION", Debe = 0m, Haber = op.ImporteDetraccion, Referencia = refLinea
                });

            op.AsientoContableId = asiento.AsientoContableId;
            op.FechaModificacion = ahora; op.ModificadoPorUsuarioId = usuarioId; AvanzarRowVersionSiEnMemoria(op);

            await _context.SaveChangesAsync(cancellationToken);
            if (tx is not null) await tx.CommitAsync(cancellationToken);
            return (EsExistente: false, AsientoId: asiento.AsientoContableId);
        });

        return new ContabilizarDetraccionRespuestaDto(
            res.EsExistente ? "EXISTENTE" : "CREADO",
            res.EsExistente ? "La detracción ya poseía asiento contable." : "Asiento de detracción generado en estado Propuesto.",
            (await ObtenerPorIdAsync(id, cancellationToken))!,
            (await _daAsiento.ObtenerPorIdAsync(res.AsientoId, cancellationToken))!);
    }

    public async Task<RevertirDetraccionRespuestaDto> RevertirAsync(
        long id,
        RevertirDetraccionDto dto,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0 || usuarioId <= 0) throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Datos inválidos.");
        var rv = DecodificarRowVersionObligatorio(dto.RowVersion, nameof(dto.RowVersion));
        var motivo = Truncar(string.Join(" ", (dto.Motivo ?? string.Empty).Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries)), 300);

        var opPre = await _context.OperacionDetraccion.AsNoTracking()
            .FirstOrDefaultAsync(o => o.OperacionDetraccionId == id && o.Habilitado, cancellationToken)
            ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe la operación de detracción {id}.");

        await ValidarOperacionSucursalAsync(opPre.SucursalId, cancellationToken);
        ValidarRowVersion(opPre.RowVersion, rv, "La detracción fue modificada concurrentemente.");
        if (opPre.Estado == DetraccionesConstantes.EstadoAnulada)
            throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, "La detracción ya se encuentra anulada.");

        string accionAsiento = "SIN_ASIENTO";
        long? asientoReversionId = null;

        if (opPre.AsientoContableId.HasValue)
        {
            var orig = await _context.AsientoContable.AsNoTracking().FirstAsync(a => a.AsientoContableId == opPre.AsientoContableId.Value, cancellationToken);
            if (orig.Estado == EstadoAsientoContable.Contabilizado)
            {
                var fechaRev = dto.FechaReversion ?? HoraPeru.Hoy();
                var perId = dto.PeriodoReversionId
                    ?? (await _context.PeriodoContable.AsNoTracking().FirstOrDefaultAsync(p => p.Habilitado && p.Anio == fechaRev.Year && p.Mes == fechaRev.Month, cancellationToken))?.PeriodoContableId
                    ?? throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"No existe período abierto para {fechaRev:yyyy-MM}.");

                var rev = await _manualReversion.ReversarAsync(orig.AsientoContableId, new ReversarAsientoContableDto
                {
                    FechaReversion = fechaRev, PeriodoReversionId = perId, Motivo = motivo, RowVersion = Convert.ToBase64String(orig.RowVersion)
                }, usuarioId, cancellationToken);
                accionAsiento = "REVERTIDO_ESPEJO";
                asientoReversionId = rev.AsientoReversion.AsientoContableId;
            }
            else if (orig.Estado == EstadoAsientoContable.Propuesto)
            {
                await ValidarPeriodoAbiertoAsync(orig.FechaContable, cancellationToken);
                accionAsiento = "ANULADO";
            }
        }
        else
        {
            await ValidarPeriodoAbiertoAsync(opPre.FechaDeposito ?? opPre.FechaOperacion, cancellationToken);
        }

        var strategy = _context.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            _context.ChangeTracker.Clear();
            await using var tx = await IniciarTransaccionSiRelacionalAsync(cancellationToken);

            var op = await _context.OperacionDetraccion.Include(o => o.Aplicaciones)
                .FirstAsync(o => o.OperacionDetraccionId == id && o.Habilitado, cancellationToken);
            var ahora = DateTime.UtcNow;

            if (accionAsiento == "ANULADO" && op.AsientoContableId.HasValue)
            {
                var asProp = await _context.AsientoContable.FirstAsync(a => a.AsientoContableId == op.AsientoContableId.Value, cancellationToken);
                asProp.Estado = EstadoAsientoContable.Anulado;
                asProp.FechaModificacion = ahora; asProp.ModificadoPorUsuarioId = usuarioId; AvanzarRowVersionSiEnMemoria(asProp);
            }

            foreach (var app in op.Aplicaciones.Where(a => a.Habilitado && a.Estado == DetraccionesConstantes.EstadoAplicacionAplicada))
            {
                await RevertirAplicacionDetraccionAsync(op, app, motivo, usuarioId, ahora, cancellationToken);
                app.Estado = DetraccionesConstantes.EstadoAplicacionRevertida;
                app.FechaModificacion = ahora; app.ModificadoPorUsuarioId = usuarioId; AvanzarRowVersionSiEnMemoria(app);
            }

            op.Estado = DetraccionesConstantes.EstadoAnulada;
            op.ImporteAplicado = 0m;
            op.SaldoPendienteAplicar = 0m;
            op.AsientoReversionId = asientoReversionId;
            op.FechaReversionUtc = ahora;
            op.MotivoReversion = motivo;
            op.FechaModificacion = ahora; op.ModificadoPorUsuarioId = usuarioId; AvanzarRowVersionSiEnMemoria(op);

            await _context.SaveChangesAsync(cancellationToken);
            if (tx is not null) await tx.CommitAsync(cancellationToken);
        });

        return new RevertirDetraccionRespuestaDto(
            accionAsiento,
            "Detracción revertida/anulada y saldos de CxC/CxP restaurados.",
            asientoReversionId,
            (await ObtenerPorIdAsync(id, cancellationToken))!);
    }

    // =========================================================
    // 4. CONSULTAS (PENDIENTES, HISTORIAL, DETALLE, CSV)
    // =========================================================

    public async Task<List<OperacionDetraccionDto>> ListarAsync(
        bool soloPendientes = false,
        string? periodoTributario = null,
        string? ambito = null,
        string? estado = null,
        int? sucursalId = null,
        CancellationToken cancellationToken = default)
    {
        var alcance = await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
        var q = _context.OperacionDetraccion.AsNoTracking()
            .Include(o => o.ParametrizacionDetraccion)
            .Include(o => o.ComprobanteProveedor)
            .Include(o => o.ComprobanteVenta)
            .Include(o => o.Proveedor)
            .Include(o => o.Cliente)
            .Include(o => o.AsientoContable)
            .Include(o => o.Aplicaciones)
            .Where(o => o.Habilitado);

        if (sucursalId.HasValue)
        {
            await _sucursalScope.ValidarConsultaSucursalAsync(sucursalId.Value, cancellationToken);
            q = q.Where(o => o.SucursalId == sucursalId.Value);
        }
        else if (!alcance.AlcanceGlobalConsulta)
            q = q.Where(o => alcance.SucursalesConsultaIds.Contains(o.SucursalId));

        if (soloPendientes)
            q = q.Where(o => o.Estado != DetraccionesConstantes.EstadoAnulada && (o.SaldoPendienteAplicar > 0m || o.NumeroConstancia == null));
        if (!string.IsNullOrWhiteSpace(periodoTributario))
            q = q.Where(o => o.PeriodoTributario == periodoTributario.Trim());
        if (!string.IsNullOrWhiteSpace(ambito))
            q = q.Where(o => o.Ambito == ambito.Trim().ToUpperInvariant());
        if (!string.IsNullOrWhiteSpace(estado))
            q = q.Where(o => o.Estado == estado.Trim().ToUpperInvariant());

        var items = await q.OrderByDescending(o => o.FechaOperacion).ThenByDescending(o => o.OperacionDetraccionId).ToListAsync(cancellationToken);
        return items.Select(MapearDto).ToList();
    }

    public async Task<OperacionDetraccionDto?> ObtenerPorIdAsync(long id, CancellationToken cancellationToken = default)
    {
        if (id <= 0) throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Identificador inválido.");
        var op = await _context.OperacionDetraccion.AsNoTracking()
            .Include(o => o.ParametrizacionDetraccion)
            .Include(o => o.ComprobanteProveedor)
            .Include(o => o.ComprobanteVenta)
            .Include(o => o.Proveedor)
            .Include(o => o.Cliente)
            .Include(o => o.AsientoContable)
            .Include(o => o.Aplicaciones)
            .FirstOrDefaultAsync(o => o.OperacionDetraccionId == id && o.Habilitado, cancellationToken);
        if (op is null) return null;
        await _sucursalScope.ValidarConsultaSucursalAsync(op.SucursalId, cancellationToken);
        return MapearDto(op);
    }

    public async Task<(byte[] Contenido, string NombreArchivo)> ExportarCsvAsync(
        string? periodoTributario = null,
        string? ambito = null,
        int? sucursalId = null,
        CancellationToken cancellationToken = default)
    {
        var items = await ListarAsync(false, periodoTributario, ambito, null, sucursalId, cancellationToken);
        var sb = new StringBuilder();
        sb.AppendLine("Codigo;Ambito;Periodo;CodigoSunat;DocumentoReferencia;Tercero;FechaOperacion;Moneda;BaseCalculoSoles;Porcentaje;ImporteDetraccion;ImporteAplicado;SaldoPendiente;NumeroConstancia;FechaDeposito;Estado;NumeroAsiento");
        foreach (var o in items)
        {
            var tercero = (o.ProveedorRazonSocial ?? o.ClienteRazonSocial ?? string.Empty).Replace(';', ',');
            sb.AppendLine(string.Create(CultureInfo.InvariantCulture,
                $"{o.Codigo};{o.Ambito};{o.PeriodoTributario};{o.CodigoBienServicioSunat};{o.DocumentoReferencia};{tercero};{o.FechaOperacion:yyyy-MM-dd};{o.MonedaDocumento};{o.BaseCalculoSoles:F2};{o.PorcentajeAplicado:F2};{o.ImporteDetraccion:F2};{o.ImporteAplicado:F2};{o.SaldoPendienteAplicar:F2};{o.NumeroConstancia ?? ""};{(o.FechaDeposito.HasValue ? o.FechaDeposito.Value.ToString("yyyy-MM-dd") : "")};{o.Estado};{o.NumeroAsiento ?? ""}"));
        }

        return (Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray(),
            $"Detracciones_{(periodoTributario ?? "TODAS")}.csv");
    }

    // =========================================================
    // HELPERS PRIVADOS
    // =========================================================

    private sealed record ComprobanteDetraccionInfo(
        long ComprobanteId,
        long? CuentaPorPagarId,
        long? CuentaPorCobrarId,
        int? ProveedorId,
        int? ClienteId,
        int SucursalId,
        DateOnly FechaEmision,
        string MonedaCodigo,
        decimal TipoCambio,
        decimal Subtotal,
        decimal ImporteTotal,
        string Referencia);

    private async Task<ComprobanteDetraccionInfo> CargarComprobanteDetraccionAsync(string ambito, long comprobanteId, CancellationToken cancellationToken)
    {
        if (ambito == DetraccionesConstantes.AmbitoCompra)
        {
            var cp = await _context.ComprobanteProveedor.AsNoTracking()
                .Include(c => c.Recepcion).Include(c => c.OrdenCompra)
                .FirstOrDefaultAsync(c => c.ComprobanteProveedorId == comprobanteId && c.Habilitado, cancellationToken)
                ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe el comprobante de proveedor {comprobanteId}.");

            var cxp = await _context.CuentaPorPagar.AsNoTracking()
                .FirstOrDefaultAsync(x => x.ComprobanteProveedorId == cp.ComprobanteProveedorId && x.Habilitado && x.Estado != EstadoCuentaPorPagar.Anulada, cancellationToken);

            var tc = string.Equals(cp.MonedaCodigo, "PEN", StringComparison.OrdinalIgnoreCase) ? 1m : (cxp?.TipoCambio > 0 ? cxp.TipoCambio : 1m);
            var suc = cp.Recepcion?.SucursalId ?? cp.OrdenCompra?.SucursalId ?? 1;
            return new ComprobanteDetraccionInfo(cp.ComprobanteProveedorId, cxp?.CuentaPorPagarId, null, cp.ProveedorId, null, suc, cp.FechaEmision, cp.MonedaCodigo, tc, cp.Subtotal, cp.ImporteTotal, $"{cp.TipoComprobanteCodigo} {cp.Serie}-{cp.Numero}");
        }
        else
        {
            var cv = await _context.ComprobanteVenta.AsNoTracking()
                .Include(c => c.Venta)
                .FirstOrDefaultAsync(c => c.ComprobanteVentaId == comprobanteId && c.Habilitado, cancellationToken)
                ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe el comprobante de venta {comprobanteId}.");

            if (cv.Estado == EstadoComprobanteVenta.Anulado || cv.Venta.Estado == EstadoVenta.Anulada)
                throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, "No se puede calcular detracción de un comprobante anulado.");

            var cxc = await _context.CuentaPorCobrar.AsNoTracking()
                .FirstOrDefaultAsync(x => x.ComprobanteVentaId == cv.ComprobanteVentaId && x.Habilitado && x.Estado != EstadoCuentaPorCobrar.Anulada, cancellationToken);
            var tc = string.Equals(cv.MonedaCodigo, "PEN", StringComparison.OrdinalIgnoreCase) ? 1m : cv.TipoCambio;
            return new ComprobanteDetraccionInfo(cv.ComprobanteVentaId, null, cxc?.CuentaPorCobrarId, null, cv.ClienteId, cv.SucursalId, cv.FechaEmision, cv.MonedaCodigo, tc, cv.Subtotal, cv.ImporteTotal, $"{cv.TipoComprobanteCodigo} {cv.Serie}-{cv.Numero}");
        }
    }

    private static (bool Sujeta, string Motivo, decimal BaseSoles, decimal ImporteDetraccion) EvaluarCalculoDetraccion(
        ParametrizacionDetraccion param,
        ComprobanteDetraccionInfo doc)
    {
        var baseOrig = param.BaseCalculo == DetraccionesConstantes.BaseImponible ? doc.Subtotal : doc.ImporteTotal;
        var baseSoles = decimal.Round(baseOrig * doc.TipoCambio, 2);

        if (param.ImporteMinimoSoles > 0m && baseSoles <= param.ImporteMinimoSoles)
        {
            return (false, $"La operación ({baseSoles:F2} PEN) no supera el importe mínimo sujeto a detracción ({param.ImporteMinimoSoles:F2} PEN).", baseSoles, 0m);
        }

        var raw = baseSoles * (param.Porcentaje / 100m);
        var importe = param.RedondearAEntero
            ? Math.Round(raw, 0, MidpointRounding.AwayFromZero)
            : Math.Round(raw, 2, MidpointRounding.AwayFromZero);

        if (importe <= 0m)
            return (false, "El importe calculado de detracción es cero.", baseSoles, 0m);

        return (true, string.Empty, baseSoles, importe);
    }

    private static OperacionDetraccion CrearEntidadDetraccion(
        string ambito, ParametrizacionDetraccion param, ComprobanteDetraccionInfo doc,
        DateOnly fechaOp, decimal baseSoles, decimal importeDetraccion, string? obs, int usuarioId, DateTime ahora) => new()
    {
        Codigo = $"TMP-DET-{Guid.NewGuid():N}"[..24],
        Ambito = ambito,
        ParametrizacionDetraccionId = param.ParametrizacionDetraccionId,
        ComprobanteProveedorId = ambito == DetraccionesConstantes.AmbitoCompra ? doc.ComprobanteId : null,
        ComprobanteVentaId = ambito == DetraccionesConstantes.AmbitoVenta ? doc.ComprobanteId : null,
        CuentaPorPagarId = doc.CuentaPorPagarId,
        CuentaPorCobrarId = doc.CuentaPorCobrarId,
        ProveedorId = doc.ProveedorId,
        ClienteId = doc.ClienteId,
        SucursalId = doc.SucursalId,
        PeriodoTributario = $"{doc.FechaEmision.Year}-{doc.FechaEmision.Month:D2}",
        FechaOperacion = fechaOp,
        MonedaDocumento = doc.MonedaCodigo,
        TipoCambio = doc.TipoCambio,
        BaseCalculoTipo = param.BaseCalculo,
        BaseCalculoSoles = baseSoles,
        PorcentajeAplicado = param.Porcentaje,
        ImporteDetraccion = importeDetraccion,
        ImporteAplicado = 0m,
        SaldoPendienteAplicar = importeDetraccion,
        Estado = DetraccionesConstantes.EstadoCalculada,
        Observacion = string.IsNullOrWhiteSpace(obs) ? null : Truncar(obs.Trim(), 300),
        FechaCreacion = ahora,
        CreadoPorUsuarioId = usuarioId,
        Habilitado = true,
        RowVersion = NuevoRowVersionSiEnMemoria()
    };

    private async Task<int> ResolverCuentaCxDetraccionAsync(OperacionDetraccion op, CancellationToken cancellationToken)
    {
        if (op.Ambito == DetraccionesConstantes.AmbitoCompra)
        {
            var asientoId = op.CuentaPorPagar?.AsientoReconocimientoId;
            if (asientoId.HasValue)
            {
                var d = await _context.AsientoContableDetalle.AsNoTracking()
                    .FirstOrDefaultAsync(x => x.AsientoContableId == asientoId.Value && x.Haber > 0m, cancellationToken);
                if (d is not null) return d.CuentaContableId;
            }
            var paramCxp = await _context.ParametrizacionContable.AsNoTracking()
                .FirstOrDefaultAsync(p => p.Habilitado && p.TipoOperacionCodigo == DAParametrizacionContable.ReconocimientoFacturaProveedor, cancellationToken);
            if (paramCxp is not null) return paramCxp.CuentaHaberId;
            var cta42 = await _context.CuentaContable.AsNoTracking().FirstOrDefaultAsync(c => c.Habilitado && c.PermiteMovimiento && c.Codigo.StartsWith("421"), cancellationToken);
            if (cta42 is not null) return cta42.CuentaContableId;
        }
        else
        {
            var asientoId = op.CuentaPorCobrar?.AsientoReconocimientoId;
            if (asientoId.HasValue)
            {
                var d = await _context.AsientoContableDetalle.AsNoTracking()
                    .FirstOrDefaultAsync(x => x.AsientoContableId == asientoId.Value && x.Debe > 0m, cancellationToken);
                if (d is not null) return d.CuentaContableId;
            }
            var paramCxc = await _context.ParametrizacionContable.AsNoTracking()
                .FirstOrDefaultAsync(p => p.Habilitado && p.TipoOperacionCodigo == DAParametrizacionContable.VentaMercaderia, cancellationToken);
            if (paramCxc is not null) return paramCxc.CuentaDebeId;
            var cta12 = await _context.CuentaContable.AsNoTracking().FirstOrDefaultAsync(c => c.Habilitado && c.PermiteMovimiento && c.Codigo.StartsWith("121"), cancellationToken);
            if (cta12 is not null) return cta12.CuentaContableId;
        }

        throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, "No se pudo resolver la cuenta contable de CxC/CxP para la detracción.");
    }

    private async Task RevertirAplicacionDetraccionAsync(
        OperacionDetraccion op, AplicacionDetraccion app, string motivo, int usuarioId, DateTime ahora, CancellationToken cancellationToken)
    {
        if (app.CuentaPorPagarId.HasValue)
        {
            var cxp = await _context.CuentaPorPagar.Include(c => c.Cuotas).FirstAsync(c => c.CuentaPorPagarId == app.CuentaPorPagarId.Value, cancellationToken);
            var saldoAnt = cxp.SaldoPendiente;
            cxp.SaldoPendiente = Math.Min(cxp.ImporteOriginal, decimal.Round(cxp.SaldoPendiente + app.ImporteAplicadoDocumento, 2));
            if (app.CuotaCuentaPorPagarId.HasValue)
            {
                var q = cxp.Cuotas.First(x => x.CuotaCuentaPorPagarId == app.CuotaCuentaPorPagarId.Value);
                q.SaldoCuota = Math.Min(q.ImporteCuota, decimal.Round(q.SaldoCuota + app.ImporteAplicadoDocumento, 2));
                q.FechaModificacion = ahora; q.ModificadoPorUsuarioId = usuarioId; AvanzarRowVersionSiEnMemoria(q);
            }
            cxp.Estado = cxp.SaldoPendiente < cxp.ImporteOriginal ? EstadoCuentaPorPagar.ParcialmentePagada : EstadoCuentaPorPagar.Pendiente;
            cxp.FechaModificacion = ahora; cxp.ModificadoPorUsuarioId = usuarioId; AvanzarRowVersionSiEnMemoria(cxp);
            _context.MovimientoCuentaPorPagar.Add(new MovimientoCuentaPorPagar
            {
                CuentaPorPagarId = cxp.CuentaPorPagarId, TipoMovimiento = TipoMovimientoCuentaPorPagar.ReversionDetraccion, FechaMovimiento = ahora,
                Importe = app.ImporteAplicadoDocumento, SaldoAnterior = saldoAnt, SaldoPosterior = cxp.SaldoPendiente,
                Descripcion = Truncar($"Reversión detracción {op.Codigo} - {motivo}", 250), DocumentoReferencia = op.Codigo,
                FechaCreacion = ahora, CreadoPorUsuarioId = usuarioId, Habilitado = true, RowVersion = NuevoRowVersionSiEnMemoria()
            });
        }
        else if (app.CuentaPorCobrarId.HasValue)
        {
            var cxc = await _context.CuentaPorCobrar.Include(c => c.Cuotas).FirstAsync(c => c.CuentaPorCobrarId == app.CuentaPorCobrarId.Value, cancellationToken);
            var saldoAnt = cxc.SaldoPendiente;
            cxc.SaldoPendiente = Math.Min(cxc.ImporteOriginal, decimal.Round(cxc.SaldoPendiente + app.ImporteAplicadoDocumento, 2));
            if (app.CuotaCuentaPorCobrarId.HasValue)
            {
                var q = cxc.Cuotas.First(x => x.CuotaCuentaPorCobrarId == app.CuotaCuentaPorCobrarId.Value);
                q.SaldoCuota = Math.Min(q.ImporteCuota, decimal.Round(q.SaldoCuota + app.ImporteAplicadoDocumento, 2));
                q.Estado = q.SaldoCuota >= q.ImporteCuota ? EstadoCuotaCuentaPorCobrar.Pendiente : EstadoCuotaCuentaPorCobrar.ParcialmenteCobrada;
                q.FechaModificacion = ahora; q.ModificadoPorUsuarioId = usuarioId; AvanzarRowVersionSiEnMemoria(q);
            }
            cxc.Estado = cxc.SaldoPendiente < cxc.ImporteOriginal ? EstadoCuentaPorCobrar.ParcialmenteCobrada : EstadoCuentaPorCobrar.Pendiente;
            cxc.FechaModificacion = ahora; cxc.ModificadoPorUsuarioId = usuarioId; AvanzarRowVersionSiEnMemoria(cxc);
            _context.MovimientoCuentaPorCobrar.Add(new MovimientoCuentaPorCobrar
            {
                CuentaPorCobrarId = cxc.CuentaPorCobrarId, CuotaCuentaPorCobrarId = app.CuotaCuentaPorCobrarId,
                TipoMovimiento = TipoMovimientoCuentaPorCobrar.ReversionDetraccion, Importe = app.ImporteAplicadoDocumento,
                SaldoAnterior = saldoAnt, SaldoPosterior = cxc.SaldoPendiente,
                Referencia = Truncar($"REV {op.Codigo} - {motivo}", 120), DocumentoOrigen = $"DETRACCION:{op.OperacionDetraccionId}",
                FechaCreacion = ahora, CreadoPorUsuarioId = usuarioId, Habilitado = true, RowVersion = NuevoRowVersionSiEnMemoria()
            });
        }
    }

    private async Task<(string Codigo, string BaseCalculo)> ValidarParametrizacionAsync(GuardarParametrizacionDetraccionDto dto, int? excluirId, CancellationToken cancellationToken)
    {
        var cod = (dto.CodigoBienServicioSunat ?? string.Empty).Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(cod)) throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "CodigoBienServicioSunat es obligatorio.");
        var baseCalc = (dto.BaseCalculo ?? string.Empty).Trim().ToUpperInvariant();
        if (baseCalc is not (DetraccionesConstantes.BaseImporteTotal or DetraccionesConstantes.BaseImponible))
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "BaseCalculo debe ser IMPORTE_TOTAL o BASE_IMPONIBLE.");
        if (dto.Porcentaje <= 0m || dto.Porcentaje > 100m || dto.ImporteMinimoSoles < 0m)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Porcentaje o importe mínimo inválido.");
        if (dto.FechaFinVigencia.HasValue && dto.FechaFinVigencia.Value < dto.FechaInicioVigencia)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "FechaFinVigencia no puede ser anterior a FechaInicioVigencia.");

        var cIds = new[] { dto.CuentaDetraccionPorCobrarId, dto.CuentaDetraccionPorPagarId }.Distinct().ToList();
        var cuentas = await _context.CuentaContable.AsNoTracking().Where(c => cIds.Contains(c.CuentaContableId)).ToDictionaryAsync(c => c.CuentaContableId, cancellationToken);
        foreach (var cid in cIds)
            if (!cuentas.TryGetValue(cid, out var c) || !c.Habilitado || !c.PermiteMovimiento)
                throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"La cuenta contable {cid} está inactiva o no permite movimiento.");

        var bancoOk = await _context.CuentaBancaria.AsNoTracking().AnyAsync(b => b.CuentaBancariaId == dto.CuentaBancariaDetraccionesId && b.Habilitado, cancellationToken);
        if (!bancoOk) throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, "La cuenta bancaria de detracciones no existe.");

        if (dto.Activo)
        {
            var finN = dto.FechaFinVigencia ?? DateOnly.MaxValue;
            var solapa = await _context.ParametrizacionDetraccion.AsNoTracking()
                .AnyAsync(p => p.Habilitado && p.Activo && p.CodigoBienServicioSunat == cod
                    && (!excluirId.HasValue || p.ParametrizacionDetraccionId != excluirId.Value)
                    && p.FechaInicioVigencia <= finN && (p.FechaFinVigencia == null || p.FechaFinVigencia >= dto.FechaInicioVigencia), cancellationToken);
            if (solapa)
                throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, $"Ya existe una parametrización activa con vigencia superpuesta para el código SUNAT '{cod}'.");
        }

        return (cod, baseCalc);
    }

    private static void ValidarVigenciaParametrizacion(ParametrizacionDetraccion param, DateOnly fecha)
    {
        if (fecha < param.FechaInicioVigencia || (param.FechaFinVigencia.HasValue && fecha > param.FechaFinVigencia.Value))
            throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"La parametrización {param.CodigoBienServicioSunat} no está vigente para la fecha {fecha:yyyy-MM-dd}.");
    }

    private static string NormalizarAmbito(string? amb)
    {
        var s = (amb ?? string.Empty).Trim().ToUpperInvariant();
        if (s is not (DetraccionesConstantes.AmbitoCompra or DetraccionesConstantes.AmbitoVenta))
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Ambito debe ser COMPRA o VENTA.");
        return s;
    }

    private static ParametrizacionDetraccionDto MapearParamDto(ParametrizacionDetraccion p) => new(
        p.ParametrizacionDetraccionId, p.CodigoBienServicioSunat, p.Descripcion, p.Porcentaje, p.ImporteMinimoSoles,
        p.BaseCalculo, p.RedondearAEntero, p.CuentaDetraccionPorCobrarId, p.CuentaDetraccionPorCobrar?.Codigo ?? string.Empty,
        p.CuentaDetraccionPorPagarId, p.CuentaDetraccionPorPagar?.Codigo ?? string.Empty,
        p.CuentaBancariaDetraccionesId, p.CuentaBancariaDetracciones?.NumeroCuenta ?? string.Empty,
        p.FechaInicioVigencia, p.FechaFinVigencia, p.Activo, Convert.ToBase64String(p.RowVersion));

    private static OperacionDetraccionDto MapearDto(OperacionDetraccion o)
    {
        var docRef = o.ComprobanteProveedor is not null
            ? $"{o.ComprobanteProveedor.TipoComprobanteCodigo} {o.ComprobanteProveedor.Serie}-{o.ComprobanteProveedor.Numero}"
            : o.ComprobanteVenta is not null
                ? $"{o.ComprobanteVenta.TipoComprobanteCodigo} {o.ComprobanteVenta.Serie}-{o.ComprobanteVenta.Numero}"
                : string.Empty;

        return new OperacionDetraccionDto(
            o.OperacionDetraccionId, o.Codigo, o.Ambito, o.ParametrizacionDetraccionId, o.ParametrizacionDetraccion?.CodigoBienServicioSunat ?? string.Empty,
            o.ComprobanteProveedorId, o.ComprobanteVentaId, docRef, o.CuentaPorPagarId, o.CuentaPorCobrarId,
            o.ProveedorId, o.Proveedor?.RazonSocial, o.ClienteId, o.Cliente?.RazonSocial, o.SucursalId,
            o.PeriodoTributario, o.FechaOperacion, o.MonedaDocumento, o.TipoCambio, o.BaseCalculoTipo, o.BaseCalculoSoles,
            o.PorcentajeAplicado, o.ImporteDetraccion, o.ImporteAplicado, o.SaldoPendienteAplicar,
            o.NumeroConstancia, o.NumeroOperacionBancaria, o.FechaDeposito, o.EntidadBancariaId, o.CuentaBancariaId,
            o.Estado, o.AsientoContableId, o.AsientoContable?.NumeroAsiento, o.AsientoReversionId,
            o.FechaReversionUtc, o.MotivoReversion, o.Observacion, o.FechaCreacion, Convert.ToBase64String(o.RowVersion),
            o.Aplicaciones.Where(a => a.Habilitado).OrderBy(a => a.AplicacionDetraccionId).Select(a => new AplicacionDetraccionDto(
                a.AplicacionDetraccionId, a.OperacionDetraccionId, a.CuentaPorPagarId, a.CuotaCuentaPorPagarId,
                a.CuentaPorCobrarId, a.CuotaCuentaPorCobrarId, a.FechaAplicacion, a.ImporteAplicadoSoles,
                a.ImporteAplicadoDocumento, a.SaldoAnterior, a.SaldoPosterior, a.Estado, a.Observacion)).ToList());
    }

    private async Task<PeriodoContable> ValidarPeriodoAbiertoAsync(DateOnly fecha, CancellationToken cancellationToken)
    {
        var p = await _context.PeriodoContable.AsNoTracking().FirstOrDefaultAsync(x => x.Habilitado && x.Anio == fecha.Year && x.Mes == fecha.Month, cancellationToken);
        if (p is null || p.Estado != EstadoPeriodoContable.Abierto)
            throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"El período contable {fecha:yyyy-MM} no existe o está cerrado.");
        return p;
    }

    private async Task ValidarOperacionSucursalAsync(int sucursalId, CancellationToken cancellationToken)
    {
        try { await _sucursalScope.ValidarOperacionSucursalAsync(sucursalId, cancellationToken); }
        catch (AlcanceSucursalException ex) { throw new AsientoContableException(TipoErrorAsientoContable.NoAutorizado, ex.Message); }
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

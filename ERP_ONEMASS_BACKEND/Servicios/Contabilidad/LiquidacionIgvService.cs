using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace ERP_ONEMASS_BACKEND.Servicios.Contabilidad;

public sealed class LiquidacionIgvService
{
    private const decimal ToleranciaIgv = 0.05m;

    private readonly ApplicationDbContext _context;
    private readonly ISucursalScopeService _sucursalScope;
    private readonly DAAsientoContable _daAsiento;
    private readonly AsientoManualReversionService _manualReversion;
    private readonly ILogger<LiquidacionIgvService> _logger;

    public LiquidacionIgvService(
        ApplicationDbContext context,
        ISucursalScopeService sucursalScope,
        DAAsientoContable daAsiento,
        AsientoManualReversionService manualReversion,
        ILogger<LiquidacionIgvService> logger)
    {
        _context = context;
        _sucursalScope = sucursalScope;
        _daAsiento = daAsiento;
        _manualReversion = manualReversion;
        _logger = logger;
    }

    // =========================================================
    // 1. PARAMETRIZACIÓN TRIBUTARIA IGV POR VIGENCIA
    // =========================================================

    public async Task<List<ParametrizacionTributariaIgvDto>> ListarParametrizacionesAsync(
        bool soloActivas = false,
        CancellationToken cancellationToken = default)
    {
        var query = _context.ParametrizacionTributariaIgv
            .AsNoTracking()
            .Include(p => p.CuentaIgvDebitoFiscal)
            .Include(p => p.CuentaIgvCreditoFiscal)
            .Include(p => p.CuentaIgvPorPagar)
            .Include(p => p.CuentaSaldoFavorIgv)
            .Where(p => p.Habilitado);

        if (soloActivas)
            query = query.Where(p => p.Activo);

        var items = await query.OrderByDescending(p => p.FechaInicioVigencia).ToListAsync(cancellationToken);
        return items.Select(MapearParamDto).ToList();
    }

    public async Task<ParametrizacionTributariaIgvDto?> ObtenerParametrizacionPorIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El identificador es inválido.");

        var item = await _context.ParametrizacionTributariaIgv
            .AsNoTracking()
            .Include(p => p.CuentaIgvDebitoFiscal)
            .Include(p => p.CuentaIgvCreditoFiscal)
            .Include(p => p.CuentaIgvPorPagar)
            .Include(p => p.CuentaSaldoFavorIgv)
            .FirstOrDefaultAsync(p => p.ParametrizacionTributariaIgvId == id && p.Habilitado, cancellationToken);

        return item is null ? null : MapearParamDto(item);
    }

    public async Task<ParametrizacionTributariaIgvDto> CrearParametrizacionAsync(
        GuardarParametrizacionIgvDto dto,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (usuarioId <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Usuario autenticado inválido.");

        await ValidarParametrizacionAsync(dto, excluirId: null, cancellationToken);

        var entity = new ParametrizacionTributariaIgv
        {
            TasaIgvPorcentaje = decimal.Round(dto.TasaIgvPorcentaje, 2),
            CuentaIgvDebitoFiscalId = dto.CuentaIgvDebitoFiscalId,
            CuentaIgvCreditoFiscalId = dto.CuentaIgvCreditoFiscalId,
            CuentaIgvPorPagarId = dto.CuentaIgvPorPagarId,
            CuentaSaldoFavorIgvId = dto.CuentaSaldoFavorIgvId,
            FechaInicioVigencia = dto.FechaInicioVigencia,
            FechaFinVigencia = dto.FechaFinVigencia,
            Activo = dto.Activo,
            Observacion = string.IsNullOrWhiteSpace(dto.Observacion) ? null : Truncar(dto.Observacion.Trim(), 300),
            FechaCreacion = DateTime.UtcNow,
            CreadoPorUsuarioId = usuarioId,
            Habilitado = true,
            RowVersion = NuevoRowVersionSiEnMemoria()
        };

        _context.ParametrizacionTributariaIgv.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);

        return (await ObtenerParametrizacionPorIdAsync(entity.ParametrizacionTributariaIgvId, cancellationToken))!;
    }

    public async Task<ParametrizacionTributariaIgvDto> ActualizarParametrizacionAsync(
        int id,
        ActualizarParametrizacionIgvDto dto,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0 || usuarioId <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Datos inválidos.");

        var rv = DecodificarRowVersionObligatorio(dto.RowVersion, nameof(dto.RowVersion));

        var entity = await _context.ParametrizacionTributariaIgv
            .FirstOrDefaultAsync(p => p.ParametrizacionTributariaIgvId == id && p.Habilitado, cancellationToken)
            ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe la parametrización IGV {id}.");

        ValidarRowVersion(entity.RowVersion, rv, "La parametrización IGV fue modificada concurrentemente.");
        await ValidarParametrizacionAsync(dto, id, cancellationToken);

        entity.TasaIgvPorcentaje = decimal.Round(dto.TasaIgvPorcentaje, 2);
        entity.CuentaIgvDebitoFiscalId = dto.CuentaIgvDebitoFiscalId;
        entity.CuentaIgvCreditoFiscalId = dto.CuentaIgvCreditoFiscalId;
        entity.CuentaIgvPorPagarId = dto.CuentaIgvPorPagarId;
        entity.CuentaSaldoFavorIgvId = dto.CuentaSaldoFavorIgvId;
        entity.FechaInicioVigencia = dto.FechaInicioVigencia;
        entity.FechaFinVigencia = dto.FechaFinVigencia;
        entity.Activo = dto.Activo;
        entity.Observacion = string.IsNullOrWhiteSpace(dto.Observacion) ? null : Truncar(dto.Observacion.Trim(), 300);
        entity.FechaModificacion = DateTime.UtcNow;
        entity.ModificadoPorUsuarioId = usuarioId;
        AvanzarRowVersionSiEnMemoria(entity);

        await _context.SaveChangesAsync(cancellationToken);
        return (await ObtenerParametrizacionPorIdAsync(id, cancellationToken))!;
    }

    // =========================================================
    // 2. PREVALIDACIÓN Y SIMULACIÓN MENSUAL
    // =========================================================

    public async Task<PrevalidacionLiquidacionIgvDto> PrevalidarAsync(
        int anio,
        int mes,
        int? sucursalId = null,
        CancellationToken cancellationToken = default)
    {
        ValidarPeriodoParams(anio, mes);
        await _sucursalScope.ValidarConsultaSucursalOConsolidadoAsync(sucursalId, cancellationToken);

        var calc = await CalcularPeriodoAsync(anio, mes, sucursalId, saldoFavorInicialManual: null, exigirParam: false, cancellationToken);
        var bloqueos = new List<string>();
        var advertencias = new List<string>();

        if (!calc.PeriodoContableAbierto)
            bloqueos.Add($"El período contable {anio}-{mes:D2} no existe o está cerrado.");
        if (calc.Parametrizacion is null)
            bloqueos.Add($"No existe una parametrización tributaria IGV vigente para {anio}-{mes:D2}.");
        if (calc.Observados.Count > 0)
            advertencias.Add($"Existen {calc.Observados.Count} documento(s) observados excluidos del cálculo tributario.");
        if (calc.DiferenciaContabilidad != 0m)
            advertencias.Add($"Existe una diferencia de {calc.DiferenciaContabilidad:F2} entre el IGV tributario neto y los saldos contables del período.");

        return new PrevalidacionLiquidacionIgvDto(
            anio, mes, $"{anio}-{mes:D2}", sucursalId,
            calc.PeriodoContableAbierto,
            calc.Parametrizacion is not null,
            calc.Parametrizacion?.TasaIgvPorcentaje,
            calc.Incluidos.Count,
            calc.Observados.Count,
            calc.TotalDebitoNeto,
            calc.TotalCreditoNeto,
            calc.IgvContableNeto,
            calc.DiferenciaContabilidad,
            bloqueos.Count == 0,
            bloqueos,
            advertencias,
            calc.Incluidos,
            calc.Observados);
    }

    public async Task<SimulacionLiquidacionIgvDto> SimularAsync(
        GenerarLiquidacionIgvDto dto,
        CancellationToken cancellationToken = default)
    {
        ValidarPeriodoParams(dto.Anio, dto.Mes);
        await _sucursalScope.ValidarConsultaSucursalOConsolidadoAsync(dto.SucursalId, cancellationToken);

        var calc = await CalcularPeriodoAsync(dto.Anio, dto.Mes, dto.SucursalId, dto.SaldoFavorInicialManual, exigirParam: true, cancellationToken);

        return new SimulacionLiquidacionIgvDto(
            dto.Anio, dto.Mes, $"{dto.Anio}-{dto.Mes:D2}", dto.SucursalId,
            calc.Parametrizacion!.TasaIgvPorcentaje,
            calc.BaseVentas, calc.IgvVentas, calc.AjusteNcVentas, calc.AjusteNdVentas, calc.TotalDebitoNeto,
            calc.BaseCompras, calc.IgvCompras, calc.AjusteNcCompras, calc.AjusteNdCompras, calc.TotalCreditoNeto,
            calc.SaldoFavorAnterior, calc.CreditoUtilizado, calc.IgvPorPagar, calc.SaldoFavorResultante,
            calc.IgvContableNeto, calc.DiferenciaContabilidad,
            calc.Incluidos.Count, calc.Observados.Count,
            calc.Incluidos, calc.Observados);
    }

    // =========================================================
    // 3. GENERACIÓN, CONSULTAS, CIERRE, REAPERTURA, ASIENTO, REVERSIÓN Y CSV
    // =========================================================

    public async Task<List<LiquidacionMensualIgvDto>> ListarAsync(
        int? anio = null,
        int? sucursalId = null,
        string? estado = null,
        CancellationToken cancellationToken = default)
    {
        var alcance = await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
        var query = _context.LiquidacionMensualIgv
            .AsNoTracking()
            .Include(l => l.AsientoContable)
            .Where(l => l.Habilitado);

        if (sucursalId.HasValue)
        {
            await _sucursalScope.ValidarConsultaSucursalAsync(sucursalId.Value, cancellationToken);
            query = query.Where(l => l.SucursalId == sucursalId.Value);
        }
        else if (!alcance.AlcanceGlobalConsulta)
        {
            var permitidas = alcance.SucursalesConsultaIds;
            query = query.Where(l => l.SucursalId.HasValue && permitidas.Contains(l.SucursalId.Value));
        }

        if (anio.HasValue) query = query.Where(l => l.Anio == anio.Value);
        if (!string.IsNullOrWhiteSpace(estado))
        {
            var est = estado.Trim().ToUpperInvariant();
            query = query.Where(l => l.Estado == est);
        }

        var items = await query.OrderByDescending(l => l.Anio).ThenByDescending(l => l.Mes).ThenByDescending(l => l.LiquidacionMensualIgvId).ToListAsync(cancellationToken);
        return items.Select(MapearLiqDto).ToList();
    }

    public async Task<LiquidacionMensualIgvDto?> ObtenerPorIdAsync(
        long id,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Identificador inválido.");

        var item = await _context.LiquidacionMensualIgv
            .AsNoTracking()
            .Include(l => l.AsientoContable)
            .FirstOrDefaultAsync(l => l.LiquidacionMensualIgvId == id && l.Habilitado, cancellationToken);

        if (item is null) return null;
        await _sucursalScope.ValidarConsultaSucursalOConsolidadoAsync(item.SucursalId, cancellationToken);

        return MapearLiqDto(item);
    }

    public async Task<List<LiquidacionIgvDocumentoDto>> ListarDocumentosAsync(
        long liquidacionId,
        bool incluidos,
        CancellationToken cancellationToken = default)
    {
        var liq = await _context.LiquidacionMensualIgv.AsNoTracking()
            .FirstOrDefaultAsync(l => l.LiquidacionMensualIgvId == liquidacionId && l.Habilitado, cancellationToken)
            ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe la liquidación IGV {liquidacionId}.");

        await _sucursalScope.ValidarConsultaSucursalOConsolidadoAsync(liq.SucursalId, cancellationToken);

        var docs = await _context.LiquidacionMensualIgvDocumento
            .AsNoTracking()
            .Where(d => d.LiquidacionMensualIgvId == liquidacionId && d.Habilitado && d.Incluido == incluidos)
            .OrderBy(d => d.FechaEmision).ThenBy(d => d.LiquidacionMensualIgvDocumentoId)
            .ToListAsync(cancellationToken);

        return docs.Select(d => new LiquidacionIgvDocumentoDto(
            d.TipoOrigen, d.DocumentoId, d.SerieNumero, d.FechaEmision, d.MonedaCodigo, d.TipoCambio,
            d.BaseImponiblePen, d.IgvPen, d.ImporteTotalPen, d.SignoTributario, d.Incluido,
            d.CodigoObservacion, d.DetalleObservacion, d.AsientoContableId)).ToList();
    }

    public async Task<LiquidacionMensualIgvDto> GenerarAsync(
        GenerarLiquidacionIgvDto dto,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (usuarioId <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Usuario autenticado inválido.");
        ValidarPeriodoParams(dto.Anio, dto.Mes);

        await ValidarOperacionSucursalOConsolidadoAsync(dto.SucursalId, cancellationToken);

        var strategy = _context.Database.CreateExecutionStrategy();
        var id = await strategy.ExecuteAsync(async () =>
        {
            _context.ChangeTracker.Clear();
            await using var tx = await IniciarTransaccionSiRelacionalAsync(cancellationToken);

            var dup = await _context.LiquidacionMensualIgv.AsNoTracking()
                .AnyAsync(l => l.Habilitado && l.Anio == dto.Anio && l.Mes == dto.Mes
                    && l.SucursalId == dto.SucursalId
                    && l.Estado != LiquidacionIgvConstantes.EstadoRevertida, cancellationToken);
            if (dup)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.Conflicto,
                    $"Ya existe una liquidación mensual IGV activa para el período {dto.Anio}-{dto.Mes:D2}.");
            }

            var calc = await CalcularPeriodoAsync(dto.Anio, dto.Mes, dto.SucursalId, dto.SaldoFavorInicialManual, exigirParam: true, cancellationToken);
            if (!calc.PeriodoContableAbierto)
                throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"El período contable {dto.Anio}-{dto.Mes:D2} no existe o está cerrado.");

            var ahora = DateTime.UtcNow;
            var liq = new LiquidacionMensualIgv
            {
                Codigo = $"TMP-IGV-{Guid.NewGuid():N}"[..24],
                Anio = dto.Anio,
                Mes = dto.Mes,
                Periodo = $"{dto.Anio}-{dto.Mes:D2}",
                SucursalId = dto.SucursalId,
                ParametrizacionTributariaIgvId = calc.Parametrizacion!.ParametrizacionTributariaIgvId,
                TasaIgvAplicada = calc.Parametrizacion.TasaIgvPorcentaje,
                BaseImponibleVentas = calc.BaseVentas,
                IgvDebitoFiscalVentas = calc.IgvVentas,
                AjusteIgvNotasCreditoVentas = calc.AjusteNcVentas,
                AjusteIgvNotasDebitoVentas = calc.AjusteNdVentas,
                TotalIgvDebitoFiscalNeto = calc.TotalDebitoNeto,
                BaseImponibleCompras = calc.BaseCompras,
                IgvCreditoFiscalCompras = calc.IgvCompras,
                AjusteIgvNotasCreditoCompras = calc.AjusteNcCompras,
                AjusteIgvNotasDebitoCompras = calc.AjusteNdCompras,
                TotalIgvCreditoFiscalNeto = calc.TotalCreditoNeto,
                SaldoFavorPeriodoAnterior = calc.SaldoFavorAnterior,
                CreditoFiscalUtilizado = calc.CreditoUtilizado,
                IgvPorPagarResultante = calc.IgvPorPagar,
                SaldoFavorResultante = calc.SaldoFavorResultante,
                IgvContableNeto = calc.IgvContableNeto,
                DiferenciaContabilidad = calc.DiferenciaContabilidad,
                CantidadDocumentosIncluidos = calc.Incluidos.Count,
                CantidadDocumentosObservados = calc.Observados.Count,
                Estado = LiquidacionIgvConstantes.EstadoGenerada,
                Observacion = string.IsNullOrWhiteSpace(dto.Observacion) ? null : Truncar(dto.Observacion.Trim(), 300),
                FechaCreacion = ahora,
                CreadoPorUsuarioId = usuarioId,
                Habilitado = true,
                RowVersion = NuevoRowVersionSiEnMemoria()
            };

            _context.LiquidacionMensualIgv.Add(liq);
            await _context.SaveChangesAsync(cancellationToken);

            liq.Codigo = dto.SucursalId.HasValue
                ? $"IGV-{dto.Anio}{dto.Mes:D2}-S{dto.SucursalId.Value}-{liq.LiquidacionMensualIgvId:D4}"
                : $"IGV-{dto.Anio}{dto.Mes:D2}-{liq.LiquidacionMensualIgvId:D6}";

            foreach (var doc in calc.Incluidos.Concat(calc.Observados))
            {
                _context.LiquidacionMensualIgvDocumento.Add(new LiquidacionMensualIgvDocumento
                {
                    LiquidacionMensualIgvId = liq.LiquidacionMensualIgvId,
                    TipoOrigen = doc.TipoOrigen,
                    DocumentoId = doc.DocumentoId,
                    SerieNumero = Truncar(doc.SerieNumero, 40),
                    FechaEmision = doc.FechaEmision,
                    MonedaCodigo = doc.MonedaCodigo,
                    TipoCambio = doc.TipoCambio,
                    BaseImponiblePen = doc.BaseImponiblePen,
                    IgvPen = doc.IgvPen,
                    ImporteTotalPen = doc.ImporteTotalPen,
                    SignoTributario = doc.SignoTributario,
                    Incluido = doc.Incluido,
                    CodigoObservacion = doc.CodigoObservacion,
                    DetalleObservacion = doc.DetalleObservacion is null ? null : Truncar(doc.DetalleObservacion, 300),
                    AsientoContableId = doc.AsientoContableId,
                    FechaCreacion = ahora,
                    CreadoPorUsuarioId = usuarioId,
                    Habilitado = true,
                    RowVersion = NuevoRowVersionSiEnMemoria()
                });
            }

            await _context.SaveChangesAsync(cancellationToken);
            if (tx is not null) await tx.CommitAsync(cancellationToken);
            return liq.LiquidacionMensualIgvId;
        });

        return (await ObtenerPorIdAsync(id, cancellationToken))!;
    }

    public async Task<LiquidacionMensualIgvDto> CerrarAsync(
        long liquidacionId,
        AccionRowVersionLiquidacionIgvDto dto,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (liquidacionId <= 0 || usuarioId <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Datos inválidos.");
        var rv = DecodificarRowVersionObligatorio(dto.RowVersion, nameof(dto.RowVersion));

        var liq = await _context.LiquidacionMensualIgv
            .FirstOrDefaultAsync(l => l.LiquidacionMensualIgvId == liquidacionId && l.Habilitado, cancellationToken)
            ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe la liquidación IGV {liquidacionId}.");

        await ValidarOperacionSucursalOConsolidadoAsync(liq.SucursalId, cancellationToken);
        ValidarRowVersion(liq.RowVersion, rv, "La liquidación IGV fue modificada concurrentemente.");

        if (liq.Estado is not (LiquidacionIgvConstantes.EstadoGenerada or LiquidacionIgvConstantes.EstadoReabierta))
            throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, $"No se puede cerrar una liquidación en estado {liq.Estado}.");

        var ahora = DateTime.UtcNow;
        liq.Estado = LiquidacionIgvConstantes.EstadoCerrada;
        liq.FechaCierreUtc = ahora;
        liq.CerradoPorUsuarioId = usuarioId;
        if (!string.IsNullOrWhiteSpace(dto.Observacion)) liq.Observacion = Truncar(dto.Observacion.Trim(), 300);
        liq.FechaModificacion = ahora;
        liq.ModificadoPorUsuarioId = usuarioId;
        AvanzarRowVersionSiEnMemoria(liq);

        await _context.SaveChangesAsync(cancellationToken);
        return (await ObtenerPorIdAsync(liquidacionId, cancellationToken))!;
    }

    public async Task<LiquidacionMensualIgvDto> ReabrirAsync(
        long liquidacionId,
        ReabrirLiquidacionIgvDto dto,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (liquidacionId <= 0 || usuarioId <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Datos inválidos.");
        var rv = DecodificarRowVersionObligatorio(dto.RowVersion, nameof(dto.RowVersion));
        var motivo = string.Join(" ", (dto.Motivo ?? string.Empty).Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (motivo.Length < 5)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El motivo de reapertura debe tener al menos 5 caracteres.");

        var liq = await _context.LiquidacionMensualIgv
            .FirstOrDefaultAsync(l => l.LiquidacionMensualIgvId == liquidacionId && l.Habilitado, cancellationToken)
            ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe la liquidación IGV {liquidacionId}.");

        await ValidarOperacionSucursalOConsolidadoAsync(liq.SucursalId, cancellationToken);
        ValidarRowVersion(liq.RowVersion, rv, "La liquidación IGV fue modificada concurrentemente.");

        if (liq.Estado != LiquidacionIgvConstantes.EstadoCerrada)
            throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, $"Solo se puede reabrir una liquidación en estado CERRADA (actual: {liq.Estado}).");

        if (liq.AsientoContableId.HasValue)
            throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, "La liquidación ya tiene un asiento contable asociado; utilice reversión controlada.");

        var ahora = DateTime.UtcNow;
        liq.Estado = LiquidacionIgvConstantes.EstadoReabierta;
        liq.FechaReaperturaUtc = ahora;
        liq.ReabiertoPorUsuarioId = usuarioId;
        liq.MotivoReapertura = Truncar(motivo, 300);
        liq.FechaModificacion = ahora;
        liq.ModificadoPorUsuarioId = usuarioId;
        AvanzarRowVersionSiEnMemoria(liq);

        await _context.SaveChangesAsync(cancellationToken);
        return (await ObtenerPorIdAsync(liquidacionId, cancellationToken))!;
    }

    public async Task<GenerarAsientoLiquidacionIgvRespuestaDto> GenerarAsientoAsync(
        long liquidacionId,
        AccionRowVersionLiquidacionIgvDto dto,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (liquidacionId <= 0 || usuarioId <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Datos inválidos.");
        var rv = DecodificarRowVersionObligatorio(dto.RowVersion, nameof(dto.RowVersion));

        var strategy = _context.Database.CreateExecutionStrategy();
        var res = await strategy.ExecuteAsync(async () =>
        {
            _context.ChangeTracker.Clear();
            await using var tx = await IniciarTransaccionSiRelacionalAsync(cancellationToken);

            var liq = await _context.LiquidacionMensualIgv
                .Include(l => l.ParametrizacionTributariaIgv)
                .FirstOrDefaultAsync(l => l.LiquidacionMensualIgvId == liquidacionId && l.Habilitado, cancellationToken)
                ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe la liquidación IGV {liquidacionId}.");

            await ValidarOperacionSucursalOConsolidadoAsync(liq.SucursalId, cancellationToken);
            ValidarRowVersion(liq.RowVersion, rv, "La liquidación IGV fue modificada concurrentemente.");

            if (liq.AsientoContableId.HasValue)
            {
                if (tx is not null) await tx.RollbackAsync(cancellationToken);
                return (EsExistente: true, AsientoId: liq.AsientoContableId.Value);
            }

            if (liq.Estado == LiquidacionIgvConstantes.EstadoRevertida)
                throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, "No se puede contabilizar una liquidación revertida.");

            var fechaContable = new DateOnly(liq.Anio, liq.Mes, DateTime.DaysInMonth(liq.Anio, liq.Mes));
            var periodo = await ValidarPeriodoAbiertoAsync(fechaContable, cancellationToken);

            var param = liq.ParametrizacionTributariaIgv;
            var saldoMovs = new Dictionary<int, decimal>(); // + = Debe, - = Haber

            void Acum(int cuentaId, decimal debeMenosHaber)
            {
                if (debeMenosHaber == 0m) return;
                saldoMovs[cuentaId] = decimal.Round(saldoMovs.GetValueOrDefault(cuentaId) + debeMenosHaber, 2);
            }

            // Cierra Débito Fiscal (Debe) y Crédito Fiscal (Haber)
            Acum(param.CuentaIgvDebitoFiscalId, liq.TotalIgvDebitoFiscalNeto);
            Acum(param.CuentaIgvCreditoFiscalId, -liq.TotalIgvCreditoFiscalNeto);

            // Saldo a favor anterior utilizado (-) vs saldo a favor generado en el mes (+)
            var deltaSaldoFavor = decimal.Round(liq.SaldoFavorResultante - liq.SaldoFavorPeriodoAnterior, 2);
            Acum(param.CuentaSaldoFavorIgvId, deltaSaldoFavor);
            Acum(param.CuentaIgvPorPagarId, -liq.IgvPorPagarResultante);

            var lineas = new List<AsientoContableDetalle>();
            foreach (var kv in saldoMovs.Where(k => k.Value != 0m))
            {
                lineas.Add(new AsientoContableDetalle
                {
                    CuentaContableId = kv.Key,
                    SucursalId = liq.SucursalId,
                    Concepto = "LIQUIDACION_IGV",
                    Debe = kv.Value > 0m ? kv.Value : 0m,
                    Haber = kv.Value < 0m ? -kv.Value : 0m,
                    Referencia = $"IGV {liq.Periodo}"
                });
            }

            var totalDebe = decimal.Round(lineas.Sum(l => l.Debe), 2);
            var totalHaber = decimal.Round(lineas.Sum(l => l.Haber), 2);
            if (lineas.Count < 2 || totalDebe <= 0m || totalDebe != totalHaber)
                throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, "No existen movimientos compensables suficientes para generar el asiento de liquidación IGV.");

            var ahora = DateTime.UtcNow;
            var asiento = new AsientoContable
            {
                NumeroAsiento = $"TMP-{Guid.NewGuid():N}"[..28],
                FechaContable = fechaContable,
                TipoOperacionCodigo = DAParametrizacionContable.LiquidacionMensualIgv,
                TipoDocumentoOrigen = DAParametrizacionContable.LiquidacionMensualIgv,
                DocumentoOrigenId = liq.LiquidacionMensualIgvId,
                SucursalId = liq.SucursalId,
                MonedaCodigo = "PEN",
                TipoCambio = 1m,
                Glosa = Truncar($"Liquidación mensual IGV período {liq.Periodo} - {liq.Codigo}", 500),
                TotalDebe = totalDebe,
                TotalHaber = totalHaber,
                Estado = EstadoAsientoContable.Propuesto,
                PeriodoContableId = periodo.PeriodoContableId,
                FechaCreacion = ahora,
                CreadoPorUsuarioId = usuarioId,
                Habilitado = true,
                RowVersion = NuevoRowVersionSiEnMemoria()
            };

            _context.AsientoContable.Add(asiento);
            await _context.SaveChangesAsync(cancellationToken);

            asiento.NumeroAsiento = $"IGV-{liq.Anio}-{asiento.AsientoContableId:D8}";
            foreach (var l in lineas)
            {
                l.AsientoContableId = asiento.AsientoContableId;
                _context.AsientoContableDetalle.Add(l);
            }

            liq.AsientoContableId = asiento.AsientoContableId;
            liq.FechaModificacion = ahora;
            liq.ModificadoPorUsuarioId = usuarioId;
            AvanzarRowVersionSiEnMemoria(liq);

            await _context.SaveChangesAsync(cancellationToken);
            if (tx is not null) await tx.CommitAsync(cancellationToken);
            return (EsExistente: false, AsientoId: asiento.AsientoContableId);
        });

        var liqDto = (await ObtenerPorIdAsync(liquidacionId, cancellationToken))!;
        var asientoDto = (await _daAsiento.ObtenerPorIdAsync(res.AsientoId, cancellationToken))!;
        return new GenerarAsientoLiquidacionIgvRespuestaDto(
            res.EsExistente ? "EXISTENTE" : "CREADO",
            res.EsExistente ? "La liquidación ya poseía un asiento contable." : "Asiento de liquidación mensual IGV generado en estado Propuesto.",
            liqDto, asientoDto);
    }

    public async Task<RevertirLiquidacionIgvRespuestaDto> RevertirAsync(
        long liquidacionId,
        RevertirLiquidacionIgvDto dto,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (liquidacionId <= 0 || usuarioId <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Datos inválidos.");

        var rv = DecodificarRowVersionObligatorio(dto.RowVersion, nameof(dto.RowVersion));
        var motivo = Truncar(string.Join(" ", (dto.Motivo ?? string.Empty).Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries)), 300);

        var liqPre = await _context.LiquidacionMensualIgv.AsNoTracking()
            .FirstOrDefaultAsync(l => l.LiquidacionMensualIgvId == liquidacionId && l.Habilitado, cancellationToken)
            ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe la liquidación IGV {liquidacionId}.");

        await ValidarOperacionSucursalOConsolidadoAsync(liqPre.SucursalId, cancellationToken);
        ValidarRowVersion(liqPre.RowVersion, rv, "La liquidación IGV fue modificada concurrentemente.");

        if (liqPre.Estado == LiquidacionIgvConstantes.EstadoRevertida)
            throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, "La liquidación ya se encuentra revertida.");

        string accionAsiento = "SIN_ASIENTO";
        long? asientoReversionId = null;

        if (liqPre.AsientoContableId.HasValue)
        {
            var orig = await _context.AsientoContable.AsNoTracking().FirstAsync(a => a.AsientoContableId == liqPre.AsientoContableId.Value, cancellationToken);
            if (orig.Estado == EstadoAsientoContable.Contabilizado)
            {
                var fechaRev = dto.FechaReversion ?? HoraPeru.Hoy();
                var perId = dto.PeriodoReversionId
                    ?? (await _context.PeriodoContable.AsNoTracking().FirstOrDefaultAsync(p => p.Habilitado && p.Anio == fechaRev.Year && p.Mes == fechaRev.Month, cancellationToken))?.PeriodoContableId
                    ?? throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"No existe período contable abierto para {fechaRev:yyyy-MM}.");

                var rev = await _manualReversion.ReversarAsync(orig.AsientoContableId, new ReversarAsientoContableDto
                {
                    FechaReversion = fechaRev,
                    PeriodoReversionId = perId,
                    Motivo = motivo,
                    RowVersion = Convert.ToBase64String(orig.RowVersion)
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
            await ValidarPeriodoAbiertoAsync(new DateOnly(liqPre.Anio, liqPre.Mes, 1), cancellationToken);
        }

        var strategy = _context.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            _context.ChangeTracker.Clear();
            await using var tx = await IniciarTransaccionSiRelacionalAsync(cancellationToken);

            var liq = await _context.LiquidacionMensualIgv.FirstAsync(l => l.LiquidacionMensualIgvId == liquidacionId && l.Habilitado, cancellationToken);
            var ahora = DateTime.UtcNow;

            if (accionAsiento == "ANULADO" && liq.AsientoContableId.HasValue)
            {
                var asProp = await _context.AsientoContable.FirstAsync(a => a.AsientoContableId == liq.AsientoContableId.Value, cancellationToken);
                asProp.Estado = EstadoAsientoContable.Anulado;
                asProp.FechaModificacion = ahora;
                asProp.ModificadoPorUsuarioId = usuarioId;
                AvanzarRowVersionSiEnMemoria(asProp);
            }

            liq.Estado = LiquidacionIgvConstantes.EstadoRevertida;
            liq.AsientoReversionId = asientoReversionId;
            liq.FechaReversionUtc = ahora;
            liq.MotivoReversion = motivo;
            liq.FechaModificacion = ahora;
            liq.ModificadoPorUsuarioId = usuarioId;
            AvanzarRowVersionSiEnMemoria(liq);

            await _context.SaveChangesAsync(cancellationToken);
            if (tx is not null) await tx.CommitAsync(cancellationToken);
        });

        return new RevertirLiquidacionIgvRespuestaDto(
            accionAsiento,
            "Liquidación mensual IGV revertida correctamente.",
            asientoReversionId,
            (await ObtenerPorIdAsync(liquidacionId, cancellationToken))!);
    }

    public async Task<(byte[] Contenido, string NombreArchivo)> ExportarCsvAsync(
        long liquidacionId,
        CancellationToken cancellationToken = default)
    {
        var liq = await ObtenerPorIdAsync(liquidacionId, cancellationToken)
            ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe la liquidación IGV {liquidacionId}.");

        var docs = await _context.LiquidacionMensualIgvDocumento
            .AsNoTracking()
            .Where(d => d.LiquidacionMensualIgvId == liquidacionId && d.Habilitado)
            .OrderByDescending(d => d.Incluido)
            .ThenBy(d => d.FechaEmision)
            .ToListAsync(cancellationToken);

        var sb = new StringBuilder();
        sb.AppendLine("CodigoLiquidacion;Periodo;Estado;TasaIgv;DebitoFiscalNeto;CreditoFiscalNeto;SaldoFavorAnterior;CreditoUtilizado;IgvPorPagar;SaldoFavorResultante;IgvContableNeto;DiferenciaContabilidad");
        sb.AppendLine(string.Create(CultureInfo.InvariantCulture,
            $"{liq.Codigo};{liq.Periodo};{liq.Estado};{liq.TasaIgvAplicada:F2};{liq.TotalIgvDebitoFiscalNeto:F2};{liq.TotalIgvCreditoFiscalNeto:F2};{liq.SaldoFavorPeriodoAnterior:F2};{liq.CreditoFiscalUtilizado:F2};{liq.IgvPorPagarResultante:F2};{liq.SaldoFavorResultante:F2};{liq.IgvContableNeto:F2};{liq.DiferenciaContabilidad:F2}"));
        sb.AppendLine();
        sb.AppendLine("Incluido;TipoOrigen;DocumentoId;SerieNumero;FechaEmision;Moneda;TipoCambio;BaseImponiblePEN;IgvPEN;ImporteTotalPEN;Signo;CodigoObservacion;DetalleObservacion");
        foreach (var d in docs)
        {
            var obs = (d.DetalleObservacion ?? string.Empty).Replace(';', ',').Replace('\n', ' ');
            sb.AppendLine(string.Create(CultureInfo.InvariantCulture,
                $"{(d.Incluido ? "SI" : "NO")};{d.TipoOrigen};{d.DocumentoId};{d.SerieNumero};{d.FechaEmision:yyyy-MM-dd};{d.MonedaCodigo};{d.TipoCambio:F6};{d.BaseImponiblePen:F2};{d.IgvPen:F2};{d.ImporteTotalPen:F2};{d.SignoTributario};{d.CodigoObservacion ?? string.Empty};{obs}"));
        }

        return (Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray(),
            $"Liquidacion_IGV_{liq.Periodo}_{liq.LiquidacionMensualIgvId}.csv");
    }

    // =========================================================
    // MOTOR DE CÁLCULO Y VALIDACIONES INTERNAS
    // =========================================================

    private sealed record CalculoPeriodoIgv(
        bool PeriodoContableAbierto,
        ParametrizacionTributariaIgv? Parametrizacion,
        decimal BaseVentas,
        decimal IgvVentas,
        decimal AjusteNcVentas,
        decimal AjusteNdVentas,
        decimal TotalDebitoNeto,
        decimal BaseCompras,
        decimal IgvCompras,
        decimal AjusteNcCompras,
        decimal AjusteNdCompras,
        decimal TotalCreditoNeto,
        decimal SaldoFavorAnterior,
        decimal CreditoUtilizado,
        decimal IgvPorPagar,
        decimal SaldoFavorResultante,
        decimal IgvContableNeto,
        decimal DiferenciaContabilidad,
        List<LiquidacionIgvDocumentoDto> Incluidos,
        List<LiquidacionIgvDocumentoDto> Observados);

    private async Task<CalculoPeriodoIgv> CalcularPeriodoAsync(
        int anio,
        int mes,
        int? sucursalId,
        decimal? saldoFavorInicialManual,
        bool exigirParam,
        CancellationToken cancellationToken)
    {
        var ini = new DateOnly(anio, mes, 1);
        var fin = ini.AddMonths(1).AddDays(-1);

        var periodo = await _context.PeriodoContable.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Habilitado && p.Anio == anio && p.Mes == mes, cancellationToken);
        var periodoAbierto = periodo is not null && periodo.Estado == EstadoPeriodoContable.Abierto;

        var param = await _context.ParametrizacionTributariaIgv.AsNoTracking()
            .Where(p => p.Habilitado && p.Activo && p.FechaInicioVigencia <= fin && (p.FechaFinVigencia == null || p.FechaFinVigencia >= ini))
            .OrderByDescending(p => p.FechaInicioVigencia)
            .FirstOrDefaultAsync(cancellationToken);

        if (exigirParam && param is null)
        {
            throw new AsientoContableException(
                TipoErrorAsientoContable.NoProcesable,
                $"No existe parametrización tributaria de IGV vigente para {anio}-{mes:D2}.");
        }

        var tasa = param?.TasaIgvPorcentaje ?? 18m;
        var incluidos = new List<LiquidacionIgvDocumentoDto>();
        var observados = new List<LiquidacionIgvDocumentoDto>();

        decimal baseVentas = 0m, igvVentas = 0m, ncVentas = 0m, ndVentas = 0m;
        decimal baseCompras = 0m, igvCompras = 0m, ncCompras = 0m, ndCompras = 0m;

        // 1. Comprobantes de venta del período
        var ventasQuery = _context.ComprobanteVenta.AsNoTracking()
            .Include(v => v.Venta)
            .Include(v => v.AsientoReconocimiento)
            .Where(v => v.Habilitado && v.FechaEmision >= ini && v.FechaEmision <= fin && v.Estado != EstadoComprobanteVenta.Anulado && v.Venta.Estado != EstadoVenta.Anulada);
        if (sucursalId.HasValue) ventasQuery = ventasQuery.Where(v => v.SucursalId == sucursalId.Value);

        foreach (var v in await ventasQuery.ToListAsync(cancellationToken))
        {
            var refDoc = $"{v.TipoComprobanteCodigo} {v.Serie}-{v.Numero}";
            if (!v.AsientoReconocimientoId.HasValue || v.AsientoReconocimiento is null || v.AsientoReconocimiento.Estado != EstadoAsientoContable.Contabilizado)
            {
                observados.Add(ObsDoc(LiquidacionIgvConstantes.OrigenVenta, v.ComprobanteVentaId, refDoc, v.FechaEmision, v.MonedaCodigo, v.TipoCambio,
                    v.Subtotal, v.Impuesto, v.ImporteTotal, 1, LiquidacionIgvConstantes.ObsComprobanteSinContabilizar, "Comprobante de venta sin asiento contabilizado.", v.AsientoReconocimientoId));
                continue;
            }
            if (!string.Equals(v.MonedaCodigo, "PEN", StringComparison.OrdinalIgnoreCase) && v.TipoCambio <= 0m)
            {
                observados.Add(ObsDoc(LiquidacionIgvConstantes.OrigenVenta, v.ComprobanteVentaId, refDoc, v.FechaEmision, v.MonedaCodigo, v.TipoCambio,
                    v.Subtotal, v.Impuesto, v.ImporteTotal, 1, LiquidacionIgvConstantes.ObsTipoCambioFaltante, "Falta tipo de cambio válido.", v.AsientoReconocimientoId));
                continue;
            }
            var tc = string.Equals(v.MonedaCodigo, "PEN", StringComparison.OrdinalIgnoreCase) ? 1m : v.TipoCambio;
            var basePen = decimal.Round(v.Subtotal * tc, 2);
            var igvPen = decimal.Round(v.Impuesto * tc, 2);
            var totPen = decimal.Round(v.ImporteTotal * tc, 2);

            if (igvPen > 0m && param is not null)
            {
                var esperado = decimal.Round(basePen * (tasa / 100m), 2);
                if (Math.Abs(igvPen - esperado) > ToleranciaIgv)
                {
                    observados.Add(ObsDoc(LiquidacionIgvConstantes.OrigenVenta, v.ComprobanteVentaId, refDoc, v.FechaEmision, v.MonedaCodigo, tc,
                        basePen, igvPen, totPen, 1, LiquidacionIgvConstantes.ObsDiferenciaBaseIgv, $"IGV ({igvPen:F2}) difiere de {tasa:F2}% ({esperado:F2}).", v.AsientoReconocimientoId));
                    continue;
                }
            }

            incluidos.Add(IncDoc(LiquidacionIgvConstantes.OrigenVenta, v.ComprobanteVentaId, refDoc, v.FechaEmision, v.MonedaCodigo, tc, basePen, igvPen, totPen, 1, v.AsientoReconocimientoId));
            baseVentas = decimal.Round(baseVentas + basePen, 2);
            igvVentas = decimal.Round(igvVentas + igvPen, 2);
        }

        // 2. Comprobantes de compra del período
        var comprasList = await _context.ComprobanteProveedor.AsNoTracking()
            .Include(c => c.Recepcion)
            .Include(c => c.OrdenCompra)
            .Where(c => c.Habilitado && c.FechaEmision >= ini && c.FechaEmision <= fin)
            .ToListAsync(cancellationToken);

        var cpIds = comprasList.Select(c => c.ComprobanteProveedorId).ToList();
        var cxpPorCp = cpIds.Count == 0
            ? new Dictionary<long, CuentaPorPagar>()
            : await _context.CuentaPorPagar.AsNoTracking()
                .Include(x => x.AsientoReconocimiento)
                .Where(x => cpIds.Contains(x.ComprobanteProveedorId) && x.Habilitado && x.Estado != EstadoCuentaPorPagar.Anulada)
                .ToDictionaryAsync(x => x.ComprobanteProveedorId, cancellationToken);

        foreach (var c in comprasList)
        {
            var refDoc = $"{c.TipoComprobanteCodigo} {c.Serie}-{c.Numero}";
            cxpPorCp.TryGetValue(c.ComprobanteProveedorId, out var cxp);
            var asientoComp = cxp?.AsientoReconocimiento;
            if (asientoComp is null)
            {
                asientoComp = await _context.AsientoContable.AsNoTracking()
                    .FirstOrDefaultAsync(a => a.Habilitado && a.TipoOperacionCodigo == DAParametrizacionContable.ReconocimientoFacturaProveedor
                        && a.TipoDocumentoOrigen == "COMPROBANTE_PROVEEDOR" && a.DocumentoOrigenId == c.ComprobanteProveedorId && a.Estado != EstadoAsientoContable.Anulado, cancellationToken);
            }

            if (sucursalId.HasValue)
            {
                var sucCompra = c.Recepcion?.SucursalId ?? c.OrdenCompra?.SucursalId ?? asientoComp?.SucursalId;
                if (sucCompra != sucursalId.Value)
                    continue;
            }

            if (asientoComp is null || asientoComp.Estado != EstadoAsientoContable.Contabilizado)
            {
                observados.Add(ObsDoc(LiquidacionIgvConstantes.OrigenCompra, c.ComprobanteProveedorId, refDoc, c.FechaEmision, c.MonedaCodigo, cxp?.TipoCambio ?? 1m,
                    c.Subtotal, c.Impuesto, c.ImporteTotal, 1, LiquidacionIgvConstantes.ObsComprobanteSinContabilizar, "Comprobante de proveedor sin asiento contabilizado.", asientoComp?.AsientoContableId));
                continue;
            }

            var tc = string.Equals(c.MonedaCodigo, "PEN", StringComparison.OrdinalIgnoreCase) ? 1m : (cxp?.TipoCambio > 0 ? cxp.TipoCambio : asientoComp.TipoCambio);
            if (!string.Equals(c.MonedaCodigo, "PEN", StringComparison.OrdinalIgnoreCase) && tc <= 0m)
            {
                observados.Add(ObsDoc(LiquidacionIgvConstantes.OrigenCompra, c.ComprobanteProveedorId, refDoc, c.FechaEmision, c.MonedaCodigo, tc,
                    c.Subtotal, c.Impuesto, c.ImporteTotal, 1, LiquidacionIgvConstantes.ObsTipoCambioFaltante, "Falta tipo de cambio válido.", asientoComp.AsientoContableId));
                continue;
            }

            var basePen = decimal.Round(c.Subtotal * tc, 2);
            var igvPen = decimal.Round(c.Impuesto * tc, 2);
            var totPen = decimal.Round(c.ImporteTotal * tc, 2);

            if (igvPen > 0m && param is not null)
            {
                var esperado = decimal.Round(basePen * (tasa / 100m), 2);
                if (Math.Abs(igvPen - esperado) > ToleranciaIgv)
                {
                    observados.Add(ObsDoc(LiquidacionIgvConstantes.OrigenCompra, c.ComprobanteProveedorId, refDoc, c.FechaEmision, c.MonedaCodigo, tc,
                        basePen, igvPen, totPen, 1, LiquidacionIgvConstantes.ObsDiferenciaBaseIgv, $"IGV compra ({igvPen:F2}) difiere de {tasa:F2}% ({esperado:F2}).", asientoComp.AsientoContableId));
                    continue;
                }
            }

            incluidos.Add(IncDoc(LiquidacionIgvConstantes.OrigenCompra, c.ComprobanteProveedorId, refDoc, c.FechaEmision, c.MonedaCodigo, tc, basePen, igvPen, totPen, 1, asientoComp.AsientoContableId));
            baseCompras = decimal.Round(baseCompras + basePen, 2);
            igvCompras = decimal.Round(igvCompras + igvPen, 2);
        }

        // 3. Notas de Crédito y Débito del período
        var notasQuery = _context.NotaCreditoDebito.AsNoTracking()
            .Include(n => n.AsientoContable)
            .Where(n => n.Habilitado && n.FechaEmision >= ini && n.FechaEmision <= fin
                && n.Estado != NotasCreditoDebitoConstantes.EstadoAnulada
                && n.Estado != NotasCreditoDebitoConstantes.EstadoRevertida);
        if (sucursalId.HasValue) notasQuery = notasQuery.Where(n => n.SucursalId == sucursalId.Value);

        foreach (var n in await notasQuery.ToListAsync(cancellationToken))
        {
            var origenTipo = (n.Ambito, n.TipoNota) switch
            {
                (NotasCreditoDebitoConstantes.AmbitoVenta, NotasCreditoDebitoConstantes.TipoNotaCredito) => LiquidacionIgvConstantes.OrigenNotaCreditoVenta,
                (NotasCreditoDebitoConstantes.AmbitoVenta, _) => LiquidacionIgvConstantes.OrigenNotaDebitoVenta,
                (_, NotasCreditoDebitoConstantes.TipoNotaCredito) => LiquidacionIgvConstantes.OrigenNotaCreditoCompra,
                _ => LiquidacionIgvConstantes.OrigenNotaDebitoCompra
            };
            var refDoc = $"{n.TipoComprobanteCodigo} {n.Serie}-{n.Numero}";
            var signo = n.TipoNota == NotasCreditoDebitoConstantes.TipoNotaCredito ? -1 : 1;

            if (!n.ComprobanteVentaOrigenId.HasValue && !n.ComprobanteProveedorOrigenId.HasValue)
            {
                observados.Add(ObsDoc(origenTipo, n.NotaCreditoDebitoId, refDoc, n.FechaEmision, n.MonedaCodigo, n.TipoCambio,
                    n.BaseImponible, n.Igv, n.ImporteTotal, signo, LiquidacionIgvConstantes.ObsNotaSinReferencia, "Nota sin comprobante de referencia.", n.AsientoContableId));
                continue;
            }
            if (n.Estado != NotasCreditoDebitoConstantes.EstadoContabilizada || n.AsientoContable is null || n.AsientoContable.Estado != EstadoAsientoContable.Contabilizado)
            {
                observados.Add(ObsDoc(origenTipo, n.NotaCreditoDebitoId, refDoc, n.FechaEmision, n.MonedaCodigo, n.TipoCambio,
                    n.BaseImponible, n.Igv, n.ImporteTotal, signo, LiquidacionIgvConstantes.ObsNotaSinContabilizar, $"Nota en estado {n.Estado} sin asiento contabilizado.", n.AsientoContableId));
                continue;
            }

            var tc = string.Equals(n.MonedaCodigo, "PEN", StringComparison.OrdinalIgnoreCase) ? 1m : n.TipoCambio;
            var basePen = decimal.Round(n.BaseImponible * tc, 2);
            var igvPen = decimal.Round(n.Igv * tc, 2);
            var totPen = decimal.Round(n.ImporteTotal * tc, 2);

            incluidos.Add(IncDoc(origenTipo, n.NotaCreditoDebitoId, refDoc, n.FechaEmision, n.MonedaCodigo, tc, basePen, igvPen, totPen, signo, n.AsientoContableId));

            if (n.Ambito == NotasCreditoDebitoConstantes.AmbitoVenta)
            {
                baseVentas = decimal.Round(baseVentas + (signo * basePen), 2);
                if (signo < 0) ncVentas = decimal.Round(ncVentas + igvPen, 2);
                else ndVentas = decimal.Round(ndVentas + igvPen, 2);
            }
            else
            {
                baseCompras = decimal.Round(baseCompras + (signo * basePen), 2);
                if (signo < 0) ncCompras = decimal.Round(ncCompras + igvPen, 2);
                else ndCompras = decimal.Round(ndCompras + igvPen, 2);
            }
        }

        var totalDebito = decimal.Round(igvVentas - ncVentas + ndVentas, 2);
        var totalCredito = decimal.Round(igvCompras - ncCompras + ndCompras, 2);

        // 4. Arrastre de saldo a favor de período anterior
        var claveActual = anio * 12 + mes;
        var liqAnterior = await _context.LiquidacionMensualIgv.AsNoTracking()
            .Where(l => l.Habilitado && l.SucursalId == sucursalId
                && l.Estado != LiquidacionIgvConstantes.EstadoRevertida
                && (l.Anio * 12 + l.Mes) < claveActual)
            .OrderByDescending(l => l.Anio).ThenByDescending(l => l.Mes)
            .FirstOrDefaultAsync(cancellationToken);

        var saldoFavorAnt = liqAnterior?.SaldoFavorResultante ?? (saldoFavorInicialManual ?? 0m);
        var totalCreditoDisponible = decimal.Round(totalCredito + saldoFavorAnt, 2);
        var creditoUtilizado = Math.Min(Math.Max(0m, totalDebito), Math.Max(0m, totalCreditoDisponible));
        var igvPorPagar = totalDebito > totalCreditoDisponible ? decimal.Round(totalDebito - totalCreditoDisponible, 2) : 0m;
        var saldoFavorRes = totalCreditoDisponible > totalDebito ? decimal.Round(totalCreditoDisponible - totalDebito, 2) : 0m;

        // 5. Conciliación con cuentas contables de IGV (asientos Contabilizado excluyendo liquidación IGV)
        var idsIgv = new HashSet<int>();
        if (param is not null)
        {
            idsIgv.Add(param.CuentaIgvDebitoFiscalId);
            idsIgv.Add(param.CuentaIgvCreditoFiscalId);
        }
        var ids4011 = await _context.CuentaContable.AsNoTracking()
            .Where(c => c.Habilitado && c.Codigo.StartsWith("4011"))
            .Select(c => c.CuentaContableId)
            .ToListAsync(cancellationToken);
        foreach (var cid in ids4011) idsIgv.Add(cid);

        var detallesContabQuery = _context.AsientoContableDetalle.AsNoTracking()
            .Where(d => idsIgv.Contains(d.CuentaContableId)
                && d.AsientoContable.Habilitado
                && d.AsientoContable.Estado == EstadoAsientoContable.Contabilizado
                && d.AsientoContable.FechaContable >= ini
                && d.AsientoContable.FechaContable <= fin
                && d.AsientoContable.TipoOperacionCodigo != DAParametrizacionContable.LiquidacionMensualIgv);
        if (sucursalId.HasValue)
            detallesContabQuery = detallesContabQuery.Where(d => (d.SucursalId ?? d.AsientoContable.SucursalId) == sucursalId.Value);

        var movsContab = await detallesContabQuery
            .Select(d => new { d.Debe, d.Haber, d.AsientoContable.MonedaCodigo, d.AsientoContable.TipoCambio })
            .ToListAsync(cancellationToken);

        var igvContableNeto = decimal.Round(movsContab.Sum(m =>
        {
            var tcM = string.Equals(m.MonedaCodigo, "PEN", StringComparison.OrdinalIgnoreCase) ? 1m : (m.TipoCambio > 0m ? m.TipoCambio : 1m);
            return (m.Haber - m.Debe) * tcM;
        }), 2);

        var diferencia = decimal.Round((totalDebito - totalCredito) - igvContableNeto, 2);

        return new CalculoPeriodoIgv(
            periodoAbierto, param,
            baseVentas, igvVentas, ncVentas, ndVentas, totalDebito,
            baseCompras, igvCompras, ncCompras, ndCompras, totalCredito,
            saldoFavorAnt, creditoUtilizado, igvPorPagar, saldoFavorRes,
            igvContableNeto, diferencia, incluidos, observados);
    }

    private async Task ValidarParametrizacionAsync(GuardarParametrizacionIgvDto dto, int? excluirId, CancellationToken cancellationToken)
    {
        if (dto.TasaIgvPorcentaje < 0m || dto.TasaIgvPorcentaje > 100m)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "La tasa de IGV debe estar entre 0 y 100.");
        if (dto.FechaFinVigencia.HasValue && dto.FechaFinVigencia.Value < dto.FechaInicioVigencia)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "FechaFinVigencia no puede ser anterior a FechaInicioVigencia.");

        var ids = new[] { dto.CuentaIgvDebitoFiscalId, dto.CuentaIgvCreditoFiscalId, dto.CuentaIgvPorPagarId, dto.CuentaSaldoFavorIgvId }.Distinct().ToList();
        var cuentas = await _context.CuentaContable.AsNoTracking()
            .Where(c => ids.Contains(c.CuentaContableId))
            .ToDictionaryAsync(c => c.CuentaContableId, cancellationToken);

        foreach (var id in ids)
        {
            if (!cuentas.TryGetValue(id, out var cta) || !cta.Habilitado || !string.Equals(cta.Estado, "ACTIVA", StringComparison.OrdinalIgnoreCase) || !cta.PermiteMovimiento)
                throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"La cuenta contable {id} no existe, está inactiva o no permite movimiento.");
        }

        if (dto.Activo)
        {
            var finNueva = dto.FechaFinVigencia ?? DateOnly.MaxValue;
            var solapa = await _context.ParametrizacionTributariaIgv.AsNoTracking()
                .AnyAsync(p => p.Habilitado && p.Activo
                    && (!excluirId.HasValue || p.ParametrizacionTributariaIgvId != excluirId.Value)
                    && p.FechaInicioVigencia <= finNueva
                    && (p.FechaFinVigencia == null || p.FechaFinVigencia >= dto.FechaInicioVigencia), cancellationToken);
            if (solapa)
                throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, "Ya existe una parametrización tributaria de IGV activa con vigencia superpuesta.");
        }
    }

    private static LiquidacionIgvDocumentoDto IncDoc(string tipo, long id, string refDoc, DateOnly fecha, string mon, decimal tc, decimal b, decimal igv, decimal tot, int signo, long? aid) =>
        new(tipo, id, refDoc, fecha, mon, tc, b, igv, tot, signo, true, null, null, aid);

    private static LiquidacionIgvDocumentoDto ObsDoc(string tipo, long id, string refDoc, DateOnly fecha, string mon, decimal tc, decimal b, decimal igv, decimal tot, int signo, string cod, string det, long? aid) =>
        new(tipo, id, refDoc, fecha, mon, tc, b, igv, tot, signo, false, cod, det, aid);

    private static ParametrizacionTributariaIgvDto MapearParamDto(ParametrizacionTributariaIgv p) => new(
        p.ParametrizacionTributariaIgvId, p.TasaIgvPorcentaje,
        p.CuentaIgvDebitoFiscalId, p.CuentaIgvDebitoFiscal?.Codigo ?? string.Empty,
        p.CuentaIgvCreditoFiscalId, p.CuentaIgvCreditoFiscal?.Codigo ?? string.Empty,
        p.CuentaIgvPorPagarId, p.CuentaIgvPorPagar?.Codigo ?? string.Empty,
        p.CuentaSaldoFavorIgvId, p.CuentaSaldoFavorIgv?.Codigo ?? string.Empty,
        p.FechaInicioVigencia, p.FechaFinVigencia, p.Activo, p.Observacion, Convert.ToBase64String(p.RowVersion));

    private static LiquidacionMensualIgvDto MapearLiqDto(LiquidacionMensualIgv l) => new(
        l.LiquidacionMensualIgvId, l.Codigo, l.Anio, l.Mes, l.Periodo, l.SucursalId,
        l.ParametrizacionTributariaIgvId, l.TasaIgvAplicada,
        l.BaseImponibleVentas, l.IgvDebitoFiscalVentas, l.AjusteIgvNotasCreditoVentas, l.AjusteIgvNotasDebitoVentas, l.TotalIgvDebitoFiscalNeto,
        l.BaseImponibleCompras, l.IgvCreditoFiscalCompras, l.AjusteIgvNotasCreditoCompras, l.AjusteIgvNotasDebitoCompras, l.TotalIgvCreditoFiscalNeto,
        l.SaldoFavorPeriodoAnterior, l.CreditoFiscalUtilizado, l.IgvPorPagarResultante, l.SaldoFavorResultante,
        l.IgvContableNeto, l.DiferenciaContabilidad, l.CantidadDocumentosIncluidos, l.CantidadDocumentosObservados,
        l.Estado, l.AsientoContableId, l.AsientoContable?.NumeroAsiento, l.AsientoReversionId,
        l.FechaCierreUtc, l.FechaReaperturaUtc, l.MotivoReapertura, l.FechaReversionUtc, l.MotivoReversion,
        l.Observacion, l.FechaCreacion, Convert.ToBase64String(l.RowVersion));

    private static void ValidarPeriodoParams(int anio, int mes)
    {
        if (anio is < 2000 or > 2100 || mes is < 1 or > 12)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El año debe estar entre 2000 y 2100 y el mes entre 1 y 12.");
    }

    private async Task<PeriodoContable> ValidarPeriodoAbiertoAsync(DateOnly fecha, CancellationToken cancellationToken)
    {
        var p = await _context.PeriodoContable.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Habilitado && x.Anio == fecha.Year && x.Mes == fecha.Month, cancellationToken);
        if (p is null || p.Estado != EstadoPeriodoContable.Abierto)
            throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"El período contable {fecha:yyyy-MM} no existe o está cerrado.");
        return p;
    }

    private async Task ValidarOperacionSucursalAsync(int sucursalId, CancellationToken cancellationToken)
    {
        try { await _sucursalScope.ValidarOperacionSucursalAsync(sucursalId, cancellationToken); }
        catch (AlcanceSucursalException ex) { throw new AsientoContableException(TipoErrorAsientoContable.NoAutorizado, ex.Message); }
    }

    private async Task ValidarOperacionSucursalOConsolidadoAsync(int? sucursalId, CancellationToken cancellationToken)
    {
        try { await _sucursalScope.ValidarOperacionSucursalOConsolidadoAsync(sucursalId, cancellationToken); }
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
        if (string.IsNullOrWhiteSpace(rvBase64))
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, $"El campo {campo} es obligatorio.");
        try
        {
            var b = Convert.FromBase64String(rvBase64);
            if (b.Length != 8) throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, $"El campo {campo} es inválido.");
            return b;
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

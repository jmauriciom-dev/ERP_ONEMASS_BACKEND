using System.Security.Cryptography;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.DTOs.ActivosFijos;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.ActivosFijos;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace ERP_ONEMASS_BACKEND.Servicios.Contabilidad;

public sealed class ActivosFijosContabilidadService
{
    private const string DocOrigenActivoFijo = "ACTIVO_FIJO";
    private const string DocOrigenMejoraActivo = "MEJORA_ACTIVO_FIJO";
    private const string DocOrigenDepreciacionActivo = "DEPRECIACION_ACTIVO";
    private static readonly string[] NaturalezasDeudoras = ["DEUDORA", "D", "ACTIVO", "GASTO", "COSTO"];
    private static readonly string[] NaturalezasAcreedoras = ["ACREEDORA", "A", "PASIVO", "PATRIMONIO", "INGRESO"];

    private readonly ApplicationDbContext _context;
    private readonly ISucursalScopeService _sucursalScope;
    private readonly DAAsientoContable _daAsiento;
    private readonly AsientoManualReversionService _manualReversionService;
    private readonly ILogger<ActivosFijosContabilidadService> _logger;

    public ActivosFijosContabilidadService(
        ApplicationDbContext context,
        ISucursalScopeService sucursalScope,
        DAAsientoContable daAsiento,
        AsientoManualReversionService manualReversionService,
        ILogger<ActivosFijosContabilidadService> logger)
    {
        _context = context;
        _sucursalScope = sucursalScope;
        _daAsiento = daAsiento;
        _manualReversionService = manualReversionService;
        _logger = logger;
    }

    // =========================================================
    // 1. PARAMETRIZACIÓN CONTABLE POR CATEGORÍA DE ACTIVO
    // =========================================================

    public async Task<List<ParametrizacionActivoFijoDto>> ListarParametrizacionesAsync(
        int? claseActivoId = null,
        bool soloActivas = false,
        CancellationToken cancellationToken = default)
    {
        var query = _context.ParametrizacionContableActivoFijo
            .AsNoTracking()
            .Include(p => p.ClaseActivo)
            .Include(p => p.CuentaActivo)
            .Include(p => p.CuentaDepreciacionAcumulada)
            .Include(p => p.CuentaGastoDepreciacion)
            .Include(p => p.CuentaOrigenCapitalizacionPorDefecto)
            .Include(p => p.CentroCosto)
            .Where(p => p.Habilitado);

        if (claseActivoId.HasValue)
            query = query.Where(p => p.ClaseActivoId == claseActivoId.Value);
        if (soloActivas)
            query = query.Where(p => p.Activo);

        var items = await query
            .OrderBy(p => p.ClaseActivo!.Codigo)
            .ThenByDescending(p => p.FechaInicioVigencia)
            .ToListAsync(cancellationToken);

        return items.Select(MapearParametrizacion).ToList();
    }

    public async Task<ParametrizacionActivoFijoDto?> ObtenerParametrizacionPorIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El identificador de parametrización debe ser mayor que cero.");

        var item = await _context.ParametrizacionContableActivoFijo
            .AsNoTracking()
            .Include(p => p.ClaseActivo)
            .Include(p => p.CuentaActivo)
            .Include(p => p.CuentaDepreciacionAcumulada)
            .Include(p => p.CuentaGastoDepreciacion)
            .Include(p => p.CuentaOrigenCapitalizacionPorDefecto)
            .Include(p => p.CentroCosto)
            .FirstOrDefaultAsync(p => p.ParametrizacionContableActivoFijoId == id && p.Habilitado, cancellationToken);

        return item is null ? null : MapearParametrizacion(item);
    }

    public async Task<ParametrizacionActivoFijoDto> CrearParametrizacionAsync(
        GuardarParametrizacionActivoFijoDto dto,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (usuarioId <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Usuario autenticado inválido.");

        var validado = await ValidarParametrizacionAsync(dto, excluirId: null, cancellationToken);

        var strategy = _context.Database.CreateExecutionStrategy();
        var idCreado = await strategy.ExecuteAsync(async () =>
        {
            _context.ChangeTracker.Clear();
            await using var tx = await IniciarTransaccionSiRelacionalAsync(cancellationToken);

            var entidad = new ParametrizacionContableActivoFijo
            {
                ClaseActivoId = dto.ClaseActivoId,
                CuentaActivoId = dto.CuentaActivoId,
                CuentaDepreciacionAcumuladaId = dto.CuentaDepreciacionAcumuladaId,
                CuentaGastoDepreciacionId = dto.CuentaGastoDepreciacionId,
                CuentaOrigenCapitalizacionPorDefectoId = dto.CuentaOrigenCapitalizacionPorDefectoId,
                CentroCostoId = dto.CentroCostoId,
                VidaUtilMeses = dto.VidaUtilMeses,
                MetodoDepreciacion = validado.Metodo,
                PoliticaInicioDepreciacion = validado.Politica,
                ValorResidualPorDefecto = decimal.Round(dto.ValorResidualPorDefecto, 2),
                PorcentajeValorResidual = dto.PorcentajeValorResidual.HasValue ? decimal.Round(dto.PorcentajeValorResidual.Value, 2) : null,
                FechaInicioVigencia = dto.FechaInicioVigencia,
                FechaFinVigencia = dto.FechaFinVigencia,
                Activo = dto.Activo,
                FechaCreacion = DateTime.UtcNow,
                CreadoPorUsuarioId = usuarioId,
                Habilitado = true,
                RowVersion = NuevoRowVersionSiEnMemoria()
            };

            _context.ParametrizacionContableActivoFijo.Add(entidad);
            await _context.SaveChangesAsync(cancellationToken);
            if (tx is not null) await tx.CommitAsync(cancellationToken);
            return entidad.ParametrizacionContableActivoFijoId;
        });

        _logger.LogInformation("Parametrización de activo fijo {Id} creada para ClaseActivo {ClaseId} por Usuario {UsuarioId}.",
            idCreado, dto.ClaseActivoId, usuarioId);

        return (await ObtenerParametrizacionPorIdAsync(idCreado, cancellationToken))!;
    }

    public async Task<ParametrizacionActivoFijoDto> ActualizarParametrizacionAsync(
        int id,
        ActualizarParametrizacionActivoFijoDto dto,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El identificador de parametrización debe ser mayor que cero.");
        if (usuarioId <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Usuario autenticado inválido.");

        var rvSolicitado = DecodificarRowVersionObligatorio(dto.RowVersion, nameof(ActualizarParametrizacionActivoFijoDto.RowVersion));
        var validado = await ValidarParametrizacionAsync(dto, excluirId: id, cancellationToken);

        var strategy = _context.Database.CreateExecutionStrategy();
        try
        {
            await strategy.ExecuteAsync(async () =>
            {
                _context.ChangeTracker.Clear();
                await using var tx = await IniciarTransaccionSiRelacionalAsync(cancellationToken);

                var entidad = await _context.ParametrizacionContableActivoFijo
                    .FirstOrDefaultAsync(p => p.ParametrizacionContableActivoFijoId == id && p.Habilitado, cancellationToken)
                    ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe la parametrización de activo fijo {id}.");

                ValidarRowVersion(entidad.RowVersion, rvSolicitado, "La parametrización fue modificada concurrentemente. Recargue antes de guardar.");

                entidad.ClaseActivoId = dto.ClaseActivoId;
                entidad.CuentaActivoId = dto.CuentaActivoId;
                entidad.CuentaDepreciacionAcumuladaId = dto.CuentaDepreciacionAcumuladaId;
                entidad.CuentaGastoDepreciacionId = dto.CuentaGastoDepreciacionId;
                entidad.CuentaOrigenCapitalizacionPorDefectoId = dto.CuentaOrigenCapitalizacionPorDefectoId;
                entidad.CentroCostoId = dto.CentroCostoId;
                entidad.VidaUtilMeses = dto.VidaUtilMeses;
                entidad.MetodoDepreciacion = validado.Metodo;
                entidad.PoliticaInicioDepreciacion = validado.Politica;
                entidad.ValorResidualPorDefecto = decimal.Round(dto.ValorResidualPorDefecto, 2);
                entidad.PorcentajeValorResidual = dto.PorcentajeValorResidual.HasValue ? decimal.Round(dto.PorcentajeValorResidual.Value, 2) : null;
                entidad.FechaInicioVigencia = dto.FechaInicioVigencia;
                entidad.FechaFinVigencia = dto.FechaFinVigencia;
                entidad.Activo = dto.Activo;
                entidad.FechaModificacion = DateTime.UtcNow;
                entidad.ModificadoPorUsuarioId = usuarioId;
                AvanzarRowVersionSiEnMemoria(entidad);

                await _context.SaveChangesAsync(cancellationToken);
                if (tx is not null) await tx.CommitAsync(cancellationToken);
                return true;
            });
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, "La parametrización fue modificada concurrentemente.");
        }

        return (await ObtenerParametrizacionPorIdAsync(id, cancellationToken))!;
    }

    // =========================================================
    // 2. ACTIVOS PENDIENTES DE CAPITALIZACIÓN
    // =========================================================

    public async Task<List<ActivoPendienteCapitalizacionDto>> ListarPendientesCapitalizacionAsync(
        int? claseActivoId = null,
        CancellationToken cancellationToken = default,
        int? sucursalId = null)
    {
        var alcance = await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
        if (sucursalId.HasValue)
            await _sucursalScope.ValidarConsultaSucursalAsync(sucursalId.Value, cancellationToken);

        var query = _context.ActivoFijo
            .AsNoTracking()
            .Include(a => a.ClaseActivo)
            .Include(a => a.Almacen)
            .Where(a => a.Habilitado && a.Estado == ActivosFijosContabilidadConstantes.EstadoActivoPendienteCapitalizar);

        if (claseActivoId.HasValue)
            query = query.Where(a => a.ClaseActivoId == claseActivoId.Value);

        if (sucursalId.HasValue)
        {
            query = query.Where(a => a.Almacen != null && a.Almacen.SucursalId == sucursalId.Value);
        }
        else if (!alcance.AlcanceGlobalConsulta)
        {
            var permitidas = alcance.SucursalesConsultaIds;
            query = query.Where(a => a.Almacen != null && a.Almacen.SucursalId.HasValue && permitidas.Contains(a.Almacen.SucursalId.Value));
        }

        var activos = await query.OrderBy(a => a.Id).ToListAsync(cancellationToken);
        var hoy = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-5));

        var claseIds = activos.Select(a => a.ClaseActivoId).Distinct().ToList();
        var paramsVigentes = claseIds.Count == 0
            ? new List<ParametrizacionContableActivoFijo>()
            : await _context.ParametrizacionContableActivoFijo
                .AsNoTracking()
                .Where(p => p.Habilitado && p.Activo && claseIds.Contains(p.ClaseActivoId)
                    && p.FechaInicioVigencia <= hoy
                    && (p.FechaFinVigencia == null || p.FechaFinVigencia >= hoy))
                .OrderByDescending(p => p.FechaInicioVigencia)
                .ToListAsync(cancellationToken);

        return activos.Select(a =>
        {
            var param = paramsVigentes.FirstOrDefault(p => p.ClaseActivoId == a.ClaseActivoId);
            return new ActivoPendienteCapitalizacionDto(
                ActivoFijoId: a.Id,
                CodigoPatrimonial: a.CodigoPatrimonial,
                Nombre: a.Nombre,
                ClaseActivoId: a.ClaseActivoId,
                ClaseActivoCodigo: a.ClaseActivo?.Codigo ?? string.Empty,
                ClaseActivoNombre: a.ClaseActivo?.Nombre ?? string.Empty,
                AlmacenId: a.AlmacenId,
                SucursalId: a.Almacen?.SucursalId ?? 0,
                CentroCostoId: a.CentroCostoId ?? param?.CentroCostoId,
                FechaAdquisicion: DateOnly.FromDateTime(a.FechaAdquisicion),
                ValorAdquisicion: a.ValorAdquisicion,
                ValorResidual: a.ValorResidual,
                DocumentoOrigen: a.DocumentoOrigen,
                TieneParametrizacionVigente: param is not null,
                ParametrizacionContableActivoFijoId: param?.ParametrizacionContableActivoFijoId,
                Estado: a.Estado,
                RowVersion: Convert.ToBase64String(a.RowVersion));
        }).ToList();
    }

    // =========================================================
    // 3. CAPITALIZACIÓN CONTABLE CONTROLADA
    // =========================================================

    public async Task<CapitalizacionActivoRespuestaDto> CapitalizarAsync(
        int activoFijoId,
        CapitalizarActivoContableDto dto,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (activoFijoId <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El identificador del activo fijo es inválido.");
        if (usuarioId <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Usuario autenticado inválido.");
        if (dto.CostosAdicionalesCapitalizables < 0m)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Los costos adicionales capitalizables no pueden ser negativos.");

        var rvSolicitado = DecodificarRowVersionObligatorio(dto.RowVersion, nameof(CapitalizarActivoContableDto.RowVersion));

        var strategy = _context.Database.CreateExecutionStrategy();
        try
        {
            var outcome = await strategy.ExecuteAsync(async () =>
            {
                _context.ChangeTracker.Clear();
                await using var tx = await IniciarTransaccionSiRelacionalAsync(cancellationToken);

                var activo = await _context.ActivoFijo
                    .Include(a => a.ClaseActivo)
                    .Include(a => a.Almacen)
                    .FirstOrDefaultAsync(a => a.Id == activoFijoId && a.Habilitado, cancellationToken)
                    ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe el activo fijo {activoFijoId}.");

                var sucursalId = activo.Almacen?.SucursalId
                    ?? throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, "El activo fijo no tiene un almacén/sucursal válido.");
                await ValidarOperacionSucursalAsync(sucursalId, cancellationToken);

                // Verificación de idempotencia o rechazo por doble capitalización
                if (activo.AsientoCapitalizacionId.HasValue)
                {
                    ValidarRowVersion(activo.RowVersion, rvSolicitado,
                        $"El activo '{activo.CodigoPatrimonial}' ya fue capitalizado o modificado concurrentemente.");

                    var esMismaFecha = activo.FechaCapitalizacion.HasValue
                        && DateOnly.FromDateTime(activo.FechaCapitalizacion.Value) == dto.FechaCapitalizacion;
                    if (!esMismaFecha || dto.CostosAdicionalesCapitalizables != 0m)
                    {
                        throw new AsientoContableException(
                            TipoErrorAsientoContable.Conflicto,
                            $"El activo '{activo.CodigoPatrimonial}' ya cuenta con capitalización contable registrada (AsientoId={activo.AsientoCapitalizacionId}).");
                    }

                    if (tx is not null) await tx.RollbackAsync(cancellationToken);
                    return (
                        EsExistente: true,
                        AsientoId: activo.AsientoCapitalizacionId.Value,
                        ValorCapitalizado: activo.ValorAdquisicion,
                        ValorResidual: activo.ValorResidual,
                        FechaCap: DateOnly.FromDateTime(activo.FechaCapitalizacion!.Value),
                        FechaIniDep: activo.FechaInicioDepreciacion ?? DateOnly.FromDateTime(activo.FechaCapitalizacion.Value),
                        EstadoActivo: activo.Estado,
                        Codigo: activo.CodigoPatrimonial,
                        RowVersionActivo: Convert.ToBase64String(activo.RowVersion));
                }

                ValidarRowVersion(activo.RowVersion, rvSolicitado,
                    "El activo fijo fue modificado concurrentemente. Recargue los datos antes de capitalizar.");

                if (activo.Estado == ActivosFijosContabilidadConstantes.EstadoActivoDadoDeBaja)
                    throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, "No se puede capitalizar un activo dado de baja.");

                if (activo.Estado != ActivosFijosContabilidadConstantes.EstadoActivoPendienteCapitalizar)
                {
                    throw new AsientoContableException(
                        TipoErrorAsientoContable.Conflicto,
                        $"Solo se puede capitalizar un activo en estado {ActivosFijosContabilidadConstantes.EstadoActivoPendienteCapitalizar} (actual: {activo.Estado}).");
                }

                var periodo = await ValidarPeriodoAbiertoAsync(dto.FechaCapitalizacion, cancellationToken);
                var param = await ResolverParametrizacionVigenteAsync(activo.ClaseActivoId, dto.FechaCapitalizacion, cancellationToken);

                var metodo = NormalizarMetodo(dto.MetodoDepreciacion ?? param.MetodoDepreciacion);
                var politica = NormalizarPoliticaInicio(dto.PoliticaInicioDepreciacion ?? param.PoliticaInicioDepreciacion);

                var cuentaActivo = await ValidarCuentaActivaMovimientoAsync(param.CuentaActivoId, "Activo Fijo", cancellationToken);
                var cuentaOrigenId = dto.CuentaOrigenId ?? param.CuentaOrigenCapitalizacionPorDefectoId
                    ?? throw new AsientoContableException(
                        TipoErrorAsientoContable.NoProcesable,
                        "Debe especificar una CuentaOrigenId o configurar CuentaOrigenCapitalizacionPorDefectoId en la parametrización.");
                var cuentaOrigen = await ValidarCuentaActivaMovimientoAsync(cuentaOrigenId, "Origen Capitalización", cancellationToken);
                if (cuentaActivo.CuentaContableId == cuentaOrigen.CuentaContableId)
                {
                    throw new AsientoContableException(
                        TipoErrorAsientoContable.NoProcesable,
                        "La cuenta contable del activo y la cuenta de origen de capitalización deben ser distintas.");
                }

                var centroCostoId = dto.CentroCostoId ?? activo.CentroCostoId ?? param.CentroCostoId;
                if (centroCostoId.HasValue)
                    await ValidarCentroCostoExisteAsync(centroCostoId.Value, cancellationToken);
                if (cuentaActivo.RequiereCentroCosto && !centroCostoId.HasValue)
                    throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"La cuenta '{cuentaActivo.Codigo}' exige indicar un centro de costo.");

                var costosAdicionales = decimal.Round(dto.CostosAdicionalesCapitalizables, 2);
                var valorCapitalizado = decimal.Round(activo.ValorAdquisicion + costosAdicionales, 2);
                if (valorCapitalizado <= 0m)
                    throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, "El valor a capitalizar debe ser mayor que cero.");

                decimal valorResidual;
                if (dto.ValorResidual.HasValue)
                    valorResidual = decimal.Round(dto.ValorResidual.Value, 2);
                else if (activo.ValorResidual > 0m)
                    valorResidual = decimal.Round(activo.ValorResidual, 2);
                else if (param.PorcentajeValorResidual.HasValue && param.PorcentajeValorResidual.Value > 0m)
                    valorResidual = decimal.Round(valorCapitalizado * param.PorcentajeValorResidual.Value / 100m, 2);
                else
                    valorResidual = decimal.Round(param.ValorResidualPorDefecto, 2);

                if (valorResidual < 0m || valorResidual >= valorCapitalizado)
                    throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, "El valor residual debe ser mayor o igual a cero y estrictamente menor que el valor capitalizado.");

                var vidaUtil = dto.VidaUtilMeses ?? param.VidaUtilMeses;
                if (vidaUtil <= 0)
                    throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "La vida útil en meses debe ser mayor que cero.");

                var fechaInicioDep = dto.FechaInicioDepreciacion ?? CalcularFechaInicioPorPolitica(dto.FechaCapitalizacion, politica);
                var docSustento = string.IsNullOrWhiteSpace(dto.DocumentoOrigen)
                    ? (string.IsNullOrWhiteSpace(activo.DocumentoOrigen) ? activo.CodigoPatrimonial : activo.DocumentoOrigen)
                    : Truncar(dto.DocumentoOrigen.Trim(), 50);

                var ahora = DateTime.UtcNow;
                var asiento = new AsientoContable
                {
                    NumeroAsiento = $"TMP-{Guid.NewGuid():N}"[..24],
                    FechaContable = dto.FechaCapitalizacion,
                    TipoOperacionCodigo = DAParametrizacionContable.CapitalizacionActivoFijo,
                    MonedaCodigo = "PEN",
                    TipoCambio = 1m,
                    PeriodoContableId = periodo.PeriodoContableId,
                    SucursalId = sucursalId,
                    TipoDocumentoOrigen = DocOrigenActivoFijo,
                    DocumentoOrigenId = activo.Id,
                    Glosa = Truncar($"Capitalización de activo fijo {activo.CodigoPatrimonial} - {activo.Nombre}", 500),
                    TotalDebe = valorCapitalizado,
                    TotalHaber = valorCapitalizado,
                    Estado = EstadoAsientoContable.Propuesto,
                    FechaCreacion = ahora,
                    CreadoPorUsuarioId = usuarioId,
                    Habilitado = true,
                    RowVersion = NuevoRowVersionSiEnMemoria()
                };

                _context.AsientoContable.Add(asiento);
                await _context.SaveChangesAsync(cancellationToken);

                asiento.NumeroAsiento = $"CAF-{dto.FechaCapitalizacion.Year}-{asiento.AsientoContableId:D8}";
                _context.AsientoContableDetalle.AddRange(
                    new AsientoContableDetalle
                    {
                        AsientoContableId = asiento.AsientoContableId,
                        CuentaContableId = cuentaActivo.CuentaContableId,
                        CentroCostoId = centroCostoId,
                        SucursalId = sucursalId,
                        Concepto = "ACTIVO",
                        Debe = valorCapitalizado,
                        Haber = 0m,
                        Referencia = Truncar(docSustento, 200)
                    },
                    new AsientoContableDetalle
                    {
                        AsientoContableId = asiento.AsientoContableId,
                        CuentaContableId = cuentaOrigen.CuentaContableId,
                        CentroCostoId = null,
                        SucursalId = sucursalId,
                        Concepto = "ORIGEN_CAPITALIZACION",
                        Debe = 0m,
                        Haber = valorCapitalizado,
                        Referencia = Truncar(docSustento, 200)
                    });

                activo.ValorAdquisicion = valorCapitalizado;
                activo.ValorResidual = valorResidual;
                activo.DepreciacionAcumulada = 0m;
                activo.ValorNetoLibros = valorCapitalizado;
                activo.FechaCapitalizacion = dto.FechaCapitalizacion.ToDateTime(TimeOnly.MinValue);
                activo.FechaInicioDepreciacion = fechaInicioDep;
                activo.VidaUtilMesesPersonalizada = vidaUtil;
                activo.MetodoDepreciacion = metodo;
                activo.PoliticaInicioDepreciacion = politica;
                activo.CentroCostoId = centroCostoId;
                activo.CuentaOrigenCapitalizacionId = cuentaOrigen.CuentaContableId;
                activo.AsientoCapitalizacionId = asiento.AsientoContableId;
                activo.Estado = ActivosFijosContabilidadConstantes.EstadoActivoActivo;
                activo.FechaModificacion = ahora;
                activo.ModificadoPorUsuarioId = usuarioId;
                AvanzarRowVersionSiEnMemoria(activo);

                _context.MovimientoActivoFijo.Add(new MovimientoActivoFijo
                {
                    ActivoFijoId = activo.Id,
                    TipoMovimiento = "CAPITALIZACION",
                    FechaMovimiento = ahora,
                    AlmacenDestinoId = activo.AlmacenId,
                    CentroCostoDestinoId = centroCostoId,
                    CustodioDestino = activo.CustodioResponsable,
                    Importe = valorCapitalizado,
                    AsientoContableId = asiento.AsientoContableId,
                    MotivoObservacion = Truncar(string.IsNullOrWhiteSpace(dto.Observacion)
                        ? (costosAdicionales > 0 ? $"Capitalización con adicionales {costosAdicionales:F2}" : "Capitalización contable")
                        : dto.Observacion.Trim(), 300),
                    DocumentoSustento = docSustento,
                    FechaCreacion = ahora,
                    CreadoPorUsuarioId = usuarioId,
                    Habilitado = true,
                    RowVersion = NuevoRowVersionSiEnMemoria()
                });

                AvanzarRowVersionSiEnMemoria(asiento);
                await _context.SaveChangesAsync(cancellationToken);
                if (tx is not null) await tx.CommitAsync(cancellationToken);

                return (
                    EsExistente: false,
                    AsientoId: asiento.AsientoContableId,
                    ValorCapitalizado: valorCapitalizado,
                    ValorResidual: valorResidual,
                    FechaCap: dto.FechaCapitalizacion,
                    FechaIniDep: fechaInicioDep,
                    EstadoActivo: activo.Estado,
                    Codigo: activo.CodigoPatrimonial,
                    RowVersionActivo: Convert.ToBase64String(activo.RowVersion));
            });

            var asientoDto = (await _daAsiento.ObtenerPorIdAsync(outcome.AsientoId, cancellationToken))!;
            return new CapitalizacionActivoRespuestaDto(
                TipoResultado: outcome.EsExistente ? "EXISTENTE" : "CREADO",
                Mensaje: outcome.EsExistente
                    ? $"El activo {outcome.Codigo} ya fue capitalizado; se devuelve el asiento existente de forma idempotente."
                    : $"Activo {outcome.Codigo} capitalizado y asiento {asientoDto.NumeroAsiento} generado en estado Propuesto.",
                ActivoFijoId: activoFijoId,
                CodigoPatrimonial: outcome.Codigo,
                EstadoActivo: outcome.EstadoActivo,
                ValorCapitalizado: outcome.ValorCapitalizado,
                ValorResidual: outcome.ValorResidual,
                BaseDepreciable: decimal.Round(outcome.ValorCapitalizado - outcome.ValorResidual, 2),
                FechaCapitalizacion: outcome.FechaCap,
                FechaInicioDepreciacion: outcome.FechaIniDep,
                RowVersionActivo: outcome.RowVersionActivo,
                Asiento: asientoDto);
        }
        catch (DbUpdateException ex) when (EsErrorDuplicadoUnico(ex))
        {
            throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, "El activo ya tiene un asiento de capitalización registrado.");
        }
    }

    // =========================================================
    // 4. MEJORAS POSTERIORES, TRANSFERENCIA CC, SUSPENSIÓN
    // =========================================================

    public async Task<MejoraActivoRespuestaDto> RegistrarMejoraAsync(
        int activoFijoId,
        RegistrarMejoraActivoFijoDto dto,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (activoFijoId <= 0 || usuarioId <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Datos inválidos para registrar mejora.");
        if (dto.ImporteMejora <= 0m)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El importe de la mejora debe ser mayor que cero.");

        var rvSolicitado = DecodificarRowVersionObligatorio(dto.RowVersion, nameof(RegistrarMejoraActivoFijoDto.RowVersion));
        var importe = decimal.Round(dto.ImporteMejora, 2);

        var strategy = _context.Database.CreateExecutionStrategy();
        var res = await strategy.ExecuteAsync(async () =>
        {
            _context.ChangeTracker.Clear();
            await using var tx = await IniciarTransaccionSiRelacionalAsync(cancellationToken);

            var activo = await _context.ActivoFijo
                .Include(a => a.Almacen)
                .FirstOrDefaultAsync(a => a.Id == activoFijoId && a.Habilitado, cancellationToken)
                ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe el activo fijo {activoFijoId}.");

            var sucursalId = activo.Almacen?.SucursalId
                ?? throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, "El activo no posee almacén/sucursal asignado.");
            await ValidarOperacionSucursalAsync(sucursalId, cancellationToken);

            ValidarRowVersion(activo.RowVersion, rvSolicitado, "El activo fijo fue modificado concurrentemente.");

            if (activo.Estado is not (ActivosFijosContabilidadConstantes.EstadoActivoActivo or ActivosFijosContabilidadConstantes.EstadoActivoDepreciadoTotal))
                throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"Solo se pueden capitalizar mejoras sobre activos en estado ACTIVO o DEPRECIADO_TOTAL (actual: {activo.Estado}).");

            var periodo = await ValidarPeriodoAbiertoAsync(dto.FechaMejora, cancellationToken);
            var param = await ResolverParametrizacionVigenteAsync(activo.ClaseActivoId, dto.FechaMejora, cancellationToken);
            var cuentaActivo = await ValidarCuentaActivaMovimientoAsync(param.CuentaActivoId, "Activo Fijo", cancellationToken);
            var cuentaOrigenId = dto.CuentaOrigenId ?? activo.CuentaOrigenCapitalizacionId ?? param.CuentaOrigenCapitalizacionPorDefectoId
                ?? throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, "Debe indicar CuentaOrigenId para contabilizar la mejora.");
            var cuentaOrigen = await ValidarCuentaActivaMovimientoAsync(cuentaOrigenId, "Origen Mejora", cancellationToken);
            if (cuentaActivo.CuentaContableId == cuentaOrigen.CuentaContableId)
                throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, "La cuenta del activo y la cuenta de origen deben ser distintas.");

            var doc = string.IsNullOrWhiteSpace(dto.DocumentoSustento) ? activo.CodigoPatrimonial : Truncar(dto.DocumentoSustento.Trim(), 50);
            var ahora = DateTime.UtcNow;

            var asiento = new AsientoContable
            {
                NumeroAsiento = $"TMP-{Guid.NewGuid():N}"[..24],
                FechaContable = dto.FechaMejora,
                TipoOperacionCodigo = DAParametrizacionContable.MejoraActivoFijo,
                MonedaCodigo = "PEN",
                TipoCambio = 1m,
                PeriodoContableId = periodo.PeriodoContableId,
                SucursalId = sucursalId,
                TipoDocumentoOrigen = DocOrigenMejoraActivo,
                Glosa = Truncar($"Mejora capitalizable de activo {activo.CodigoPatrimonial} - {dto.Motivo.Trim()}", 500),
                TotalDebe = importe,
                TotalHaber = importe,
                Estado = EstadoAsientoContable.Propuesto,
                FechaCreacion = ahora,
                CreadoPorUsuarioId = usuarioId,
                Habilitado = true,
                RowVersion = NuevoRowVersionSiEnMemoria()
            };
            _context.AsientoContable.Add(asiento);
            await _context.SaveChangesAsync(cancellationToken);

            var mov = new MovimientoActivoFijo
            {
                ActivoFijoId = activo.Id,
                TipoMovimiento = "MEJORA_CAPITALIZABLE",
                FechaMovimiento = ahora,
                CentroCostoDestinoId = activo.CentroCostoId,
                Importe = importe,
                AsientoContableId = asiento.AsientoContableId,
                MotivoObservacion = Truncar(dto.Motivo.Trim(), 300),
                DocumentoSustento = doc,
                FechaCreacion = ahora,
                CreadoPorUsuarioId = usuarioId,
                Habilitado = true,
                RowVersion = NuevoRowVersionSiEnMemoria()
            };
            _context.MovimientoActivoFijo.Add(mov);
            await _context.SaveChangesAsync(cancellationToken);

            asiento.NumeroAsiento = $"MAF-{dto.FechaMejora.Year}-{asiento.AsientoContableId:D8}";
            asiento.DocumentoOrigenId = mov.Id;

            _context.AsientoContableDetalle.AddRange(
                new AsientoContableDetalle
                {
                    AsientoContableId = asiento.AsientoContableId,
                    CuentaContableId = cuentaActivo.CuentaContableId,
                    CentroCostoId = activo.CentroCostoId,
                    SucursalId = sucursalId,
                    Concepto = "MEJORA",
                    Debe = importe,
                    Haber = 0m,
                    Referencia = Truncar(doc, 200)
                },
                new AsientoContableDetalle
                {
                    AsientoContableId = asiento.AsientoContableId,
                    CuentaContableId = cuentaOrigen.CuentaContableId,
                    SucursalId = sucursalId,
                    Concepto = "ORIGEN_MEJORA",
                    Debe = 0m,
                    Haber = importe,
                    Referencia = Truncar(doc, 200)
                });

            activo.ValorAdquisicion = decimal.Round(activo.ValorAdquisicion + importe, 2);
            activo.TotalMejorasCapitalizadas = decimal.Round(activo.TotalMejorasCapitalizadas + importe, 2);
            activo.ValorNetoLibros = decimal.Round(activo.ValorAdquisicion - activo.DepreciacionAcumulada, 2);
            if (dto.ExtensionVidaUtilMeses.HasValue && dto.ExtensionVidaUtilMeses.Value > 0)
                activo.VidaUtilMesesPersonalizada = (activo.VidaUtilMesesPersonalizada ?? param.VidaUtilMeses) + dto.ExtensionVidaUtilMeses.Value;
            if (activo.Estado == ActivosFijosContabilidadConstantes.EstadoActivoDepreciadoTotal && activo.ValorNetoLibros > activo.ValorResidual)
                activo.Estado = ActivosFijosContabilidadConstantes.EstadoActivoActivo;
            activo.FechaModificacion = ahora;
            activo.ModificadoPorUsuarioId = usuarioId;
            AvanzarRowVersionSiEnMemoria(activo);
            AvanzarRowVersionSiEnMemoria(asiento);

            await _context.SaveChangesAsync(cancellationToken);
            if (tx is not null) await tx.CommitAsync(cancellationToken);

            return (
                AsientoId: asiento.AsientoContableId,
                Codigo: activo.CodigoPatrimonial,
                NuevoValor: activo.ValorAdquisicion,
                TotalMejoras: activo.TotalMejorasCapitalizadas,
                NuevoNeto: activo.ValorNetoLibros,
                VidaUtil: activo.VidaUtilMesesPersonalizada ?? param.VidaUtilMeses,
                Estado: activo.Estado,
                RowVersionActivo: Convert.ToBase64String(activo.RowVersion));
        });

        var asientoDto = (await _daAsiento.ObtenerPorIdAsync(res.AsientoId, cancellationToken))!;
        return new MejoraActivoRespuestaDto(
            "CREADO",
            $"Mejora capitalizable registrada para {res.Codigo} con asiento {asientoDto.NumeroAsiento} en estado Propuesto.",
            activoFijoId, res.Codigo, importe, res.NuevoValor, res.TotalMejoras, res.NuevoNeto, res.VidaUtil, res.Estado, res.RowVersionActivo, asientoDto);
    }

    public async Task<TransferenciaCentroCostoActivoRespuestaDto> TransferirCentroCostoAsync(
        int activoFijoId,
        TransferirCentroCostoActivoDto dto,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (activoFijoId <= 0 || usuarioId <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Datos inválidos para transferir centro de costo.");

        var rvSolicitado = DecodificarRowVersionObligatorio(dto.RowVersion, nameof(TransferirCentroCostoActivoDto.RowVersion));

        var strategy = _context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            _context.ChangeTracker.Clear();
            await using var tx = await IniciarTransaccionSiRelacionalAsync(cancellationToken);

            var activo = await _context.ActivoFijo
                .Include(a => a.Almacen)
                .FirstOrDefaultAsync(a => a.Id == activoFijoId && a.Habilitado, cancellationToken)
                ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe el activo fijo {activoFijoId}.");

            var sucursalId = ResolverSucursalActivo(activo);
            await ValidarOperacionSucursalAsync(sucursalId, cancellationToken);
            ValidarRowVersion(activo.RowVersion, rvSolicitado, "El activo fijo fue modificado concurrentemente.");

            if (activo.Estado == ActivosFijosContabilidadConstantes.EstadoActivoDadoDeBaja)
                throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, "No se puede transferir el centro de costo de un activo dado de baja.");

            var cc = await _context.CentroCosto.AsNoTracking()
                .FirstOrDefaultAsync(c => c.CentroCostoId == dto.NuevoCentroCostoId, cancellationToken)
                ?? throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"El centro de costo {dto.NuevoCentroCostoId} no existe.");

            if (activo.CentroCostoId == cc.CentroCostoId)
                throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, "El activo fijo ya pertenece al centro de costo indicado.");

            var anteriorId = activo.CentroCostoId;
            var ahora = DateTime.UtcNow;
            activo.CentroCostoId = cc.CentroCostoId;
            activo.FechaModificacion = ahora;
            activo.ModificadoPorUsuarioId = usuarioId;
            AvanzarRowVersionSiEnMemoria(activo);

            _context.MovimientoActivoFijo.Add(new MovimientoActivoFijo
            {
                ActivoFijoId = activo.Id,
                TipoMovimiento = "TRANSFERENCIA_CENTRO_COSTO",
                FechaMovimiento = ahora,
                CentroCostoOrigenId = anteriorId,
                CentroCostoDestinoId = cc.CentroCostoId,
                MotivoObservacion = Truncar(dto.Motivo.Trim(), 300),
                DocumentoSustento = activo.CodigoPatrimonial,
                FechaCreacion = ahora,
                CreadoPorUsuarioId = usuarioId,
                Habilitado = true,
                RowVersion = NuevoRowVersionSiEnMemoria()
            });

            await _context.SaveChangesAsync(cancellationToken);
            if (tx is not null) await tx.CommitAsync(cancellationToken);

            return new TransferenciaCentroCostoActivoRespuestaDto(
                activo.Id, activo.CodigoPatrimonial, anteriorId, cc.CentroCostoId, cc.Codigo, Convert.ToBase64String(activo.RowVersion));
        });
    }

    public Task<EstadoSuspensionDepreciacionRespuestaDto> SuspenderDepreciacionAsync(
        int activoFijoId,
        SuspenderDepreciacionActivoDto dto,
        int usuarioId,
        CancellationToken cancellationToken = default) =>
        CambiarSuspensionDepreciacionAsync(activoFijoId, dto.RowVersion, suspender: true, dto.FechaSuspension, dto.Motivo, usuarioId, cancellationToken);

    public Task<EstadoSuspensionDepreciacionRespuestaDto> ReanudarDepreciacionAsync(
        int activoFijoId,
        ReanudarDepreciacionActivoDto dto,
        int usuarioId,
        CancellationToken cancellationToken = default) =>
        CambiarSuspensionDepreciacionAsync(activoFijoId, dto.RowVersion, suspender: false, null, dto.Observacion, usuarioId, cancellationToken);

    private async Task<EstadoSuspensionDepreciacionRespuestaDto> CambiarSuspensionDepreciacionAsync(
        int activoFijoId,
        string rowVersionBase64,
        bool suspender,
        DateOnly? fechaSuspension,
        string? motivo,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        if (activoFijoId <= 0 || usuarioId <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Datos inválidos.");
        var rvSolicitado = DecodificarRowVersionObligatorio(rowVersionBase64, "RowVersion");

        var strategy = _context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            _context.ChangeTracker.Clear();
            await using var tx = await IniciarTransaccionSiRelacionalAsync(cancellationToken);

            var activo = await _context.ActivoFijo
                .Include(a => a.Almacen)
                .FirstOrDefaultAsync(a => a.Id == activoFijoId && a.Habilitado, cancellationToken)
                ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe el activo fijo {activoFijoId}.");

            var sucursalId = ResolverSucursalActivo(activo);
            await ValidarOperacionSucursalAsync(sucursalId, cancellationToken);
            ValidarRowVersion(activo.RowVersion, rvSolicitado, "El activo fijo fue modificado concurrentemente.");

            if (activo.Estado != ActivosFijosContabilidadConstantes.EstadoActivoActivo)
                throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"Solo se puede modificar la suspensión en activos en estado ACTIVO (actual: {activo.Estado}).");

            if (activo.DepreciacionSuspendida == suspender)
                throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, suspender ? "La depreciación ya está suspendida." : "La depreciación no se encuentra suspendida.");

            var ahora = DateTime.UtcNow;
            var motivoLimpio = string.IsNullOrWhiteSpace(motivo) ? (suspender ? "Suspensión temporal" : "Reanudación de depreciación") : Truncar(motivo.Trim(), 300);

            activo.DepreciacionSuspendida = suspender;
            activo.FechaSuspensionDepreciacion = suspender ? fechaSuspension : null;
            activo.MotivoSuspensionDepreciacion = suspender ? motivoLimpio : null;
            activo.FechaModificacion = ahora;
            activo.ModificadoPorUsuarioId = usuarioId;
            AvanzarRowVersionSiEnMemoria(activo);

            _context.MovimientoActivoFijo.Add(new MovimientoActivoFijo
            {
                ActivoFijoId = activo.Id,
                TipoMovimiento = suspender ? "SUSPENSION_DEPRECIACION" : "REANUDACION_DEPRECIACION",
                FechaMovimiento = ahora,
                MotivoObservacion = motivoLimpio,
                DocumentoSustento = activo.CodigoPatrimonial,
                FechaCreacion = ahora,
                CreadoPorUsuarioId = usuarioId,
                Habilitado = true,
                RowVersion = NuevoRowVersionSiEnMemoria()
            });

            await _context.SaveChangesAsync(cancellationToken);
            if (tx is not null) await tx.CommitAsync(cancellationToken);

            return new EstadoSuspensionDepreciacionRespuestaDto(
                activo.Id,
                activo.CodigoPatrimonial,
                activo.DepreciacionSuspendida,
                activo.FechaSuspensionDepreciacion,
                activo.MotivoSuspensionDepreciacion,
                Convert.ToBase64String(activo.RowVersion));
        });
    }

    // =========================================================
    // 5. SIMULACIÓN, DEPRECIACIÓN INDIVIDUAL, MASIVA Y REVERSIÓN
    // =========================================================

    public async Task<SimulacionDepreciacionRespuestaDto> SimularDepreciacionAsync(
        SimularDepreciacionDto dto,
        CancellationToken cancellationToken = default)
    {
        ValidarAnioMes(dto.Anio, dto.Mes);
        var alcance = await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);

        var query = _context.ActivoFijo
            .AsNoTracking()
            .Include(a => a.ClaseActivo)
            .Include(a => a.Almacen)
            .Where(a => a.Habilitado);

        if (dto.ActivoFijoId.HasValue)
            query = query.Where(a => a.Id == dto.ActivoFijoId.Value);
        if (dto.ClaseActivoId.HasValue)
            query = query.Where(a => a.ClaseActivoId == dto.ClaseActivoId.Value);

        if (!alcance.AlcanceGlobalConsulta)
        {
            var permitidas = alcance.SucursalesConsultaIds;
            query = query.Where(a => a.Almacen != null && a.Almacen.SucursalId.HasValue && permitidas.Contains(a.Almacen.SucursalId.Value));
        }

        var activos = await query.OrderBy(a => a.Id).ToListAsync(cancellationToken);
        var finMes = new DateOnly(dto.Anio, dto.Mes, DateTime.DaysInMonth(dto.Anio, dto.Mes));

        var items = new List<SimulacionDepreciacionItemDto>();
        var omitidos = new List<SimulacionDepreciacionOmitidoDto>();

        foreach (var activo in activos)
        {
            var evaluacion = await EvaluarActivoParaPeriodoAsync(activo, dto.Anio, dto.Mes, finMes, cancellationToken);
            if (!evaluacion.EsElegible)
            {
                omitidos.Add(new SimulacionDepreciacionOmitidoDto(
                    activo.Id, activo.CodigoPatrimonial, activo.Nombre, evaluacion.CodigoMotivo!, evaluacion.Motivo!));
                continue;
            }

            var acumProy = decimal.Round(activo.DepreciacionAcumulada + evaluacion.Cuota, 2);
            var netoProy = decimal.Round(activo.ValorAdquisicion - acumProy, 2);

            items.Add(new SimulacionDepreciacionItemDto(
                activo.Id,
                activo.CodigoPatrimonial,
                activo.Nombre,
                activo.ClaseActivoId,
                evaluacion.Metodo,
                evaluacion.PoliticaInicio,
                evaluacion.VidaUtilMeses,
                evaluacion.MesesDepreciadosPrevios,
                evaluacion.DiasDepreciados,
                activo.ValorAdquisicion,
                activo.ValorResidual,
                evaluacion.BaseDepreciable,
                activo.DepreciacionAcumulada,
                evaluacion.Cuota,
                acumProy,
                netoProy,
                evaluacion.EsUltimaCuotaAjuste));
        }

        return new SimulacionDepreciacionRespuestaDto(
            Periodo: $"{dto.Anio}-{dto.Mes:D2}",
            Anio: dto.Anio,
            Mes: dto.Mes,
            TotalCuotaSimulada: decimal.Round(items.Sum(i => i.CuotaSimulada), 2),
            ActivosEvaluados: activos.Count,
            ActivosElegibles: items.Count,
            ActivosOmitidos: omitidos.Count,
            Items: items,
            Omitidos: omitidos);
    }

    public async Task<DepreciacionActivoRespuestaDto> DepreciarIndividualAsync(
        int activoFijoId,
        GenerarDepreciacionIndividualDto dto,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (activoFijoId <= 0 || usuarioId <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Datos inválidos para depreciar.");
        ValidarAnioMes(dto.Anio, dto.Mes);

        var rvSolicitado = DecodificarRowVersionObligatorio(dto.RowVersion, nameof(GenerarDepreciacionIndividualDto.RowVersion));
        var finMes = new DateOnly(dto.Anio, dto.Mes, DateTime.DaysInMonth(dto.Anio, dto.Mes));

        var strategy = _context.Database.CreateExecutionStrategy();
        try
        {
            var outcome = await strategy.ExecuteAsync(async () =>
            {
                _context.ChangeTracker.Clear();
                await using var tx = await IniciarTransaccionSiRelacionalAsync(cancellationToken);

                var activo = await _context.ActivoFijo
                    .Include(a => a.ClaseActivo)
                    .Include(a => a.Almacen)
                    .FirstOrDefaultAsync(a => a.Id == activoFijoId && a.Habilitado, cancellationToken)
                    ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe el activo fijo {activoFijoId}.");

                var sucursalId = activo.Almacen?.SucursalId
                    ?? throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, "El activo no tiene almacén/sucursal asignado.");
                await ValidarOperacionSucursalAsync(sucursalId, cancellationToken);

                var depExistente = await _context.DepreciacionActivo
                    .AsNoTracking()
                    .FirstOrDefaultAsync(d => d.Habilitado
                        && d.ActivoFijoId == activo.Id
                        && d.Anio == dto.Anio
                        && d.Mes == dto.Mes
                        && d.Estado != ActivosFijosContabilidadConstantes.EstadoDepreciacionRevertida, cancellationToken);

                if (depExistente is not null)
                {
                    ValidarRowVersion(activo.RowVersion, rvSolicitado,
                        $"El activo '{activo.CodigoPatrimonial}' ya registró depreciación para el período {dto.Anio}-{dto.Mes:D2}.");

                    if (tx is not null) await tx.RollbackAsync(cancellationToken);
                    return (
                        EsExistente: true,
                        DepId: depExistente.Id,
                        AsientoId: depExistente.AsientoContableId!.Value,
                        BaseDepreciable: depExistente.BaseDepreciableAplicada,
                        Dias: depExistente.DiasDepreciados ?? DateTime.DaysInMonth(dto.Anio, dto.Mes),
                        Cuota: depExistente.CuotaDepreciacionMes,
                        AcumNueva: depExistente.DepreciacionAcumuladaNueva,
                        NetoNuevo: depExistente.ValorLibrosNuevo,
                        Metodo: depExistente.MetodoDepreciacion,
                        EstadoDep: depExistente.Estado,
                        EstadoActivo: activo.Estado,
                        Codigo: activo.CodigoPatrimonial,
                        RowVersionActivo: Convert.ToBase64String(activo.RowVersion),
                        RowVersionDep: Convert.ToBase64String(depExistente.RowVersion));
                }

                ValidarRowVersion(activo.RowVersion, rvSolicitado, "El activo fijo fue modificado concurrentemente. Recargue los datos.");

                var periodo = await ValidarPeriodoAbiertoAsync(finMes, cancellationToken);
                var eval = await EvaluarActivoParaPeriodoAsync(activo, dto.Anio, dto.Mes, finMes, cancellationToken);
                if (!eval.EsElegible)
                {
                    var tipo = eval.CodigoMotivo == "YA_DEPRECIADO_PERIODO"
                        ? TipoErrorAsientoContable.Conflicto
                        : TipoErrorAsientoContable.NoProcesable;
                    throw new AsientoContableException(tipo, eval.Motivo!);
                }

                var ejecutado = await EjecutarDepreciacionActivaAsync(
                    activo, periodo, dto.Anio, dto.Mes, finMes, sucursalId, eval, usuarioId, dto.Observacion, cancellationToken);

                if (tx is not null) await tx.CommitAsync(cancellationToken);
                return ejecutado;
            });

            var asientoDto = (await _daAsiento.ObtenerPorIdAsync(outcome.AsientoId, cancellationToken))!;
            return new DepreciacionActivoRespuestaDto(
                TipoResultado: outcome.EsExistente ? "EXISTENTE" : "CREADO",
                Mensaje: outcome.EsExistente
                    ? $"La depreciación de {outcome.Codigo} para {dto.Anio}-{dto.Mes:D2} ya existía; se devuelve de forma idempotente."
                    : $"Depreciación {dto.Anio}-{dto.Mes:D2} generada para {outcome.Codigo} con asiento {asientoDto.NumeroAsiento} en estado Propuesto.",
                DepreciacionActivoId: outcome.DepId,
                ActivoFijoId: activoFijoId,
                CodigoPatrimonial: outcome.Codigo,
                Periodo: $"{dto.Anio}-{dto.Mes:D2}",
                MetodoDepreciacion: outcome.Metodo,
                BaseDepreciable: outcome.BaseDepreciable,
                DiasDepreciados: outcome.Dias,
                CuotaDepreciacionMes: outcome.Cuota,
                DepreciacionAcumulada: outcome.AcumNueva,
                ValorNetoLibros: outcome.NetoNuevo,
                EstadoActivo: outcome.EstadoActivo,
                EstadoDepreciacion: outcome.EstadoDep,
                RowVersionActivo: outcome.RowVersionActivo,
                RowVersionDepreciacion: outcome.RowVersionDep,
                Asiento: asientoDto);
        }
        catch (DbUpdateException ex) when (EsErrorDuplicadoUnico(ex))
        {
            throw new AsientoContableException(
                TipoErrorAsientoContable.Conflicto,
                $"Ya existe una depreciación activa para el activo {activoFijoId} en el período {dto.Anio}-{dto.Mes:D2}.");
        }
    }

    public async Task<DepreciacionMasivaRespuestaDto> DepreciarMasivaAsync(
        GenerarDepreciacionMasivaDto dto,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (usuarioId <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Usuario autenticado inválido.");
        ValidarAnioMes(dto.Anio, dto.Mes);

        var finMes = new DateOnly(dto.Anio, dto.Mes, DateTime.DaysInMonth(dto.Anio, dto.Mes));
        var alcance = await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);

        var strategy = _context.Database.CreateExecutionStrategy();
        var ejecutados = await strategy.ExecuteAsync(async () =>
        {
            _context.ChangeTracker.Clear();
            await using var tx = await IniciarTransaccionSiRelacionalAsync(cancellationToken);

            var periodo = await ValidarPeriodoAbiertoAsync(finMes, cancellationToken);

            var query = _context.ActivoFijo
                .Include(a => a.ClaseActivo)
                .Include(a => a.Almacen)
                .Where(a => a.Habilitado);

            if (dto.ClaseActivoId.HasValue)
                query = query.Where(a => a.ClaseActivoId == dto.ClaseActivoId.Value);

            if (!alcance.AlcanceGlobalOperacion)
            {
                var permitidas = alcance.SucursalesOperacionIds;
                query = query.Where(a => a.Almacen != null && a.Almacen.SucursalId.HasValue && permitidas.Contains(a.Almacen.SucursalId.Value));
            }

            var activos = await query.OrderBy(a => a.Id).ToListAsync(cancellationToken);
            var procesadosLista = new List<(bool EsExistente, int ActivoId, int DepId, long AsientoId, decimal BaseDep, int Dias, decimal Cuota, decimal Acum, decimal Neto, string Metodo, string EstadoDep, string EstadoActivo, string Codigo, string RvActivo, string RvDep)>();
            var omitidosLista = new List<SimulacionDepreciacionOmitidoDto>();

            foreach (var activo in activos)
            {
                var sucursalId = activo.Almacen?.SucursalId ?? 0;
                if (sucursalId <= 0)
                {
                    omitidosLista.Add(new SimulacionDepreciacionOmitidoDto(activo.Id, activo.CodigoPatrimonial, activo.Nombre, "SIN_SUCURSAL", "El activo no tiene sucursal válida."));
                    continue;
                }

                var depExistente = await _context.DepreciacionActivo
                    .AsNoTracking()
                    .FirstOrDefaultAsync(d => d.Habilitado
                        && d.ActivoFijoId == activo.Id
                        && d.Anio == dto.Anio
                        && d.Mes == dto.Mes
                        && d.Estado != ActivosFijosContabilidadConstantes.EstadoDepreciacionRevertida, cancellationToken);

                if (depExistente is not null && depExistente.AsientoContableId.HasValue)
                {
                    procesadosLista.Add((
                        true, activo.Id, depExistente.Id, depExistente.AsientoContableId.Value,
                        depExistente.BaseDepreciableAplicada, depExistente.DiasDepreciados ?? DateTime.DaysInMonth(dto.Anio, dto.Mes),
                        depExistente.CuotaDepreciacionMes, depExistente.DepreciacionAcumuladaNueva, depExistente.ValorLibrosNuevo,
                        depExistente.MetodoDepreciacion, depExistente.Estado, activo.Estado, activo.CodigoPatrimonial,
                        Convert.ToBase64String(activo.RowVersion), Convert.ToBase64String(depExistente.RowVersion)));
                    continue;
                }

                var eval = await EvaluarActivoParaPeriodoAsync(activo, dto.Anio, dto.Mes, finMes, cancellationToken);
                if (!eval.EsElegible)
                {
                    omitidosLista.Add(new SimulacionDepreciacionOmitidoDto(
                        activo.Id, activo.CodigoPatrimonial, activo.Nombre, eval.CodigoMotivo!, eval.Motivo!));
                    continue;
                }

                var resItem = await EjecutarDepreciacionActivaAsync(
                    activo, periodo, dto.Anio, dto.Mes, finMes, sucursalId, eval, usuarioId, dto.Observacion, cancellationToken);
                procesadosLista.Add((
                    false, activo.Id, resItem.DepId, resItem.AsientoId,
                    resItem.BaseDepreciable, resItem.Dias, resItem.Cuota, resItem.AcumNueva, resItem.NetoNuevo,
                    resItem.Metodo, resItem.EstadoDep, resItem.EstadoActivo, resItem.Codigo, resItem.RowVersionActivo, resItem.RowVersionDep));
            }

            await _context.SaveChangesAsync(cancellationToken);
            if (tx is not null) await tx.CommitAsync(cancellationToken);

            return (Procesados: procesadosLista, Omitidos: omitidosLista);
        });

        var resultadosDto = new List<DepreciacionActivoRespuestaDto>(ejecutados.Procesados.Count);
        foreach (var item in ejecutados.Procesados)
        {
            var asientoDto = (await _daAsiento.ObtenerPorIdAsync(item.AsientoId, cancellationToken))!;
            resultadosDto.Add(new DepreciacionActivoRespuestaDto(
                item.EsExistente ? "EXISTENTE" : "CREADO",
                item.EsExistente ? "Depreciación ya registrada previamente para este período." : "Depreciación generada en estado Propuesto.",
                item.DepId,
                item.ActivoId,
                item.Codigo,
                $"{dto.Anio}-{dto.Mes:D2}",
                item.Metodo,
                item.BaseDep,
                item.Dias,
                item.Cuota,
                item.Acum,
                item.Neto,
                item.EstadoActivo,
                item.EstadoDep,
                item.RvActivo,
                item.RvDep,
                asientoDto));
        }

        var nuevos = resultadosDto.Where(r => r.TipoResultado == "CREADO").ToList();
        return new DepreciacionMasivaRespuestaDto(
            Periodo: $"{dto.Anio}-{dto.Mes:D2}",
            TotalDepreciado: decimal.Round(nuevos.Sum(x => x.CuotaDepreciacionMes), 2),
            Procesados: nuevos.Count,
            ExistentesIdempotentes: resultadosDto.Count(r => r.TipoResultado == "EXISTENTE"),
            Omitidos: ejecutados.Omitidos.Count,
            Resultados: resultadosDto,
            DetallesOmitidos: ejecutados.Omitidos);
    }

    public async Task<ReversionDepreciacionRespuestaDto> ReversarDepreciacionAsync(
        int depreciacionActivoId,
        ReversarDepreciacionDto dto,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (depreciacionActivoId <= 0 || usuarioId <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Datos inválidos para reversar depreciación.");

        var rvSolicitado = DecodificarRowVersionObligatorio(dto.RowVersion, nameof(ReversarDepreciacionDto.RowVersion));
        var motivoLimpio = Truncar(dto.Motivo.Trim(), 300);

        // Pre-cargar depreciación y asiento fuera para decidir estrategia (Anulación vs Espejo Contabilizado)
        var depPre = await _context.DepreciacionActivo
            .AsNoTracking()
            .Include(d => d.ActivoFijo)
                .ThenInclude(a => a!.Almacen)
            .Include(d => d.AsientoContable)
            .FirstOrDefaultAsync(d => d.Id == depreciacionActivoId && d.Habilitado, cancellationToken)
            ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe la depreciación {depreciacionActivoId}.");

        await ValidarOperacionSucursalAsync(ResolverSucursalActivo(depPre.ActivoFijo!), cancellationToken);
        ValidarRowVersion(depPre.RowVersion, rvSolicitado, "La depreciación fue modificada concurrentemente.");

        if (depPre.Estado == ActivosFijosContabilidadConstantes.EstadoDepreciacionRevertida)
            throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, "La depreciación ya fue revertida.");

        var tienePosteriores = await _context.DepreciacionActivo
            .AsNoTracking()
            .AnyAsync(d => d.Habilitado
                && d.ActivoFijoId == depPre.ActivoFijoId
                && d.Estado != ActivosFijosContabilidadConstantes.EstadoDepreciacionRevertida
                && (d.Anio > depPre.Anio || (d.Anio == depPre.Anio && d.Mes > depPre.Mes)), cancellationToken);
        if (tienePosteriores)
            throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, "Solo se puede revertir la última depreciación mensual activa del activo.");

        var asientoOrig = depPre.AsientoContable
            ?? throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, "La depreciación no tiene un asiento contable asociado.");

        long? asientoReversionId = null;
        string accionAsiento;

        if (asientoOrig.Estado == EstadoAsientoContable.Contabilizado)
        {
            var fechaRev = dto.FechaReversion ?? new DateOnly(depPre.Anio, depPre.Mes, DateTime.DaysInMonth(depPre.Anio, depPre.Mes));
            int periodoRevId;
            if (dto.PeriodoReversionId.HasValue)
            {
                periodoRevId = dto.PeriodoReversionId.Value;
            }
            else
            {
                var per = await ValidarPeriodoAbiertoAsync(fechaRev, cancellationToken);
                periodoRevId = per.PeriodoContableId;
            }

            var revResp = await _manualReversionService.ReversarAsync(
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
            asientoReversionId = revResp.AsientoReversion.AsientoContableId;
            accionAsiento = "REVERTIDO_ESPEJO";
        }
        else if (asientoOrig.Estado == EstadoAsientoContable.Propuesto)
        {
            await ValidarPeriodoAbiertoAsync(asientoOrig.FechaContable, cancellationToken);
            accionAsiento = "ANULADO";
        }
        else
        {
            throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, $"Estado de asiento no reversible: {asientoOrig.Estado}.");
        }

        var strategy = _context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            _context.ChangeTracker.Clear();
            await using var tx = await IniciarTransaccionSiRelacionalAsync(cancellationToken);

            var dep = await _context.DepreciacionActivo
                .FirstOrDefaultAsync(d => d.Id == depreciacionActivoId && d.Habilitado, cancellationToken)!;
            var activo = await _context.ActivoFijo
                .FirstOrDefaultAsync(a => a.Id == dep!.ActivoFijoId && a.Habilitado, cancellationToken)!;

            var ahora = DateTime.UtcNow;
            if (accionAsiento == "ANULADO")
            {
                var asProp = await _context.AsientoContable.FirstAsync(a => a.AsientoContableId == dep!.AsientoContableId!.Value, cancellationToken);
                if (asProp.Estado != EstadoAsientoContable.Propuesto)
                    throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, "El asiento cambió de estado concurrentemente.");
                asProp.Estado = EstadoAsientoContable.Anulado;
                asProp.FechaModificacion = ahora;
                asProp.ModificadoPorUsuarioId = usuarioId;
                AvanzarRowVersionSiEnMemoria(asProp);
            }

            dep!.Estado = ActivosFijosContabilidadConstantes.EstadoDepreciacionRevertida;
            dep.AsientoReversionId = asientoReversionId;
            dep.FechaReversionUtc = ahora;
            dep.MotivoReversion = motivoLimpio;
            dep.FechaModificacion = ahora;
            dep.ModificadoPorUsuarioId = usuarioId;
            AvanzarRowVersionSiEnMemoria(dep);

            activo!.DepreciacionAcumulada = Math.Max(0m, decimal.Round(activo.DepreciacionAcumulada - dep.CuotaDepreciacionMes, 2));
            activo.ValorNetoLibros = decimal.Round(activo.ValorAdquisicion - activo.DepreciacionAcumulada, 2);
            if (activo.Estado == ActivosFijosContabilidadConstantes.EstadoActivoDepreciadoTotal && activo.ValorNetoLibros > activo.ValorResidual)
                activo.Estado = ActivosFijosContabilidadConstantes.EstadoActivoActivo;
            activo.FechaModificacion = ahora;
            activo.ModificadoPorUsuarioId = usuarioId;
            AvanzarRowVersionSiEnMemoria(activo);

            _context.MovimientoActivoFijo.Add(new MovimientoActivoFijo
            {
                ActivoFijoId = activo.Id,
                TipoMovimiento = "REVERSION_DEPRECIACION",
                FechaMovimiento = ahora,
                CentroCostoOrigenId = dep.CentroCostoId,
                Importe = dep.CuotaDepreciacionMes,
                AsientoContableId = asientoReversionId ?? dep.AsientoContableId,
                MotivoObservacion = motivoLimpio,
                DocumentoSustento = dep.Periodo,
                FechaCreacion = ahora,
                CreadoPorUsuarioId = usuarioId,
                Habilitado = true,
                RowVersion = NuevoRowVersionSiEnMemoria()
            });

            await _context.SaveChangesAsync(cancellationToken);
            if (tx is not null) await tx.CommitAsync(cancellationToken);

            return new ReversionDepreciacionRespuestaDto(
                dep.Id,
                activo.Id,
                activo.CodigoPatrimonial,
                dep.Periodo,
                accionAsiento,
                dep.AsientoContableId!.Value,
                asientoReversionId,
                activo.DepreciacionAcumulada,
                activo.ValorNetoLibros,
                activo.Estado,
                Convert.ToBase64String(activo.RowVersion));
        });
    }

    // =========================================================
    // 6. CRONOGRAMA E HISTORIAL + ASIENTOS RELACIONADOS
    // =========================================================

    public async Task<CronogramaDepreciacionDto> ConsultarCronogramaAsync(
        int activoFijoId,
        CancellationToken cancellationToken = default)
    {
        if (activoFijoId <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El identificador del activo fijo es inválido.");

        var activo = await _context.ActivoFijo
            .AsNoTracking()
            .Include(a => a.ClaseActivo)
            .Include(a => a.Almacen)
            .FirstOrDefaultAsync(a => a.Id == activoFijoId && a.Habilitado, cancellationToken)
            ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe el activo fijo {activoFijoId}.");

        var sucursalId = ResolverSucursalActivo(activo);
        await _sucursalScope.ValidarConsultaSucursalAsync(sucursalId, cancellationToken);

        var fechaRef = activo.FechaCapitalizacion.HasValue
            ? DateOnly.FromDateTime(activo.FechaCapitalizacion.Value)
            : DateOnly.FromDateTime(activo.FechaAdquisicion);
        var param = await _context.ParametrizacionContableActivoFijo
            .AsNoTracking()
            .Where(p => p.Habilitado && p.Activo && p.ClaseActivoId == activo.ClaseActivoId && p.FechaInicioVigencia <= fechaRef && (p.FechaFinVigencia == null || p.FechaFinVigencia >= fechaRef))
            .OrderByDescending(p => p.FechaInicioVigencia)
            .FirstOrDefaultAsync(cancellationToken);

        var metodo = activo.MetodoDepreciacion ?? param?.MetodoDepreciacion ?? ActivosFijosContabilidadConstantes.MetodoLineaRecta;
        var politica = activo.PoliticaInicioDepreciacion ?? param?.PoliticaInicioDepreciacion ?? ActivosFijosContabilidadConstantes.PoliticaMesCapitalizacion;
        var vidaUtil = activo.VidaUtilMesesPersonalizada ?? param?.VidaUtilMeses ?? (activo.ClaseActivo?.VidaUtilMeses > 0 ? activo.ClaseActivo.VidaUtilMeses : 60);
        var baseDep = decimal.Round(activo.ValorAdquisicion - activo.ValorResidual, 2);

        var ejecutadas = await _context.DepreciacionActivo
            .AsNoTracking()
            .Where(d => d.Habilitado && d.ActivoFijoId == activo.Id && d.Estado != ActivosFijosContabilidadConstantes.EstadoDepreciacionRevertida)
            .OrderBy(d => d.Anio)
            .ThenBy(d => d.Mes)
            .ToListAsync(cancellationToken);

        var cuotas = new List<CronogramaDepreciacionCuotaDto>();
        int num = 1;
        foreach (var d in ejecutadas)
        {
            cuotas.Add(new CronogramaDepreciacionCuotaDto(
                NumeroCuota: num++,
                Anio: d.Anio,
                Mes: d.Mes,
                Periodo: d.Periodo,
                EsEjecutada: true,
                Estado: d.Estado,
                DepreciacionActivoId: d.Id,
                AsientoContableId: d.AsientoContableId,
                DiasDepreciados: d.DiasDepreciados ?? DateTime.DaysInMonth(d.Anio, d.Mes),
                ValorLibrosInicial: d.ValorLibrosAnterior,
                Cuota: d.CuotaDepreciacionMes,
                DepreciacionAcumulada: d.DepreciacionAcumuladaNueva,
                ValorLibrosFinal: d.ValorLibrosNuevo,
                EsAjusteFinal: d.ValorLibrosNuevo <= activo.ValorResidual));
        }

        if (activo.Estado != ActivosFijosContabilidadConstantes.EstadoActivoDadoDeBaja && baseDep > 0m)
        {
            var saldoRestante = decimal.Round(baseDep - activo.DepreciacionAcumulada, 2);
            var acumSim = activo.DepreciacionAcumulada;
            var netoSim = activo.ValorNetoLibros;

            DateOnly cursorMes;
            if (ejecutadas.Count > 0)
            {
                var ultima = ejecutadas[^1];
                cursorMes = new DateOnly(ultima.Anio, ultima.Mes, 1).AddMonths(1);
            }
            else
            {
                var iniBase = activo.FechaInicioDepreciacion
                    ?? (activo.FechaCapitalizacion.HasValue ? DateOnly.FromDateTime(activo.FechaCapitalizacion.Value) : DateOnly.FromDateTime(activo.FechaAdquisicion));
                var primerMes = politica == ActivosFijosContabilidadConstantes.PoliticaMesSiguiente
                    ? new DateOnly(iniBase.Year, iniBase.Month, 1).AddMonths(1)
                    : new DateOnly(iniBase.Year, iniBase.Month, 1);
                cursorMes = primerMes;
            }

            var fechaInicioReal = activo.FechaInicioDepreciacion
                ?? (activo.FechaCapitalizacion.HasValue ? DateOnly.FromDateTime(activo.FechaCapitalizacion.Value) : DateOnly.FromDateTime(activo.FechaAdquisicion));
            var cuotaBase = decimal.Round(baseDep / vidaUtil, 2, MidpointRounding.AwayFromZero);

            int iter = ejecutadas.Count;
            while (saldoRestante > 0m && iter < vidaUtil + 12)
            {
                int diasMes = DateTime.DaysInMonth(cursorMes.Year, cursorMes.Month);
                int diasDep = (politica == ActivosFijosContabilidadConstantes.PoliticaProrrataDiaria
                               && cursorMes.Year == fechaInicioReal.Year
                               && cursorMes.Month == fechaInicioReal.Month
                               && fechaInicioReal.Day > 1)
                    ? diasMes - fechaInicioReal.Day + 1
                    : diasMes;

                bool esUltimoMesVida = iter >= vidaUtil - 1;
                bool esAjuste = esUltimoMesVida || saldoRestante <= cuotaBase;
                decimal cuota;
                if (esUltimoMesVida || saldoRestante <= cuotaBase)
                {
                    cuota = saldoRestante;
                }
                else if (diasDep < diasMes)
                {
                    cuota = decimal.Round(cuotaBase * diasDep / diasMes, 2, MidpointRounding.AwayFromZero);
                }
                else if (activo.TotalMejorasCapitalizadas > 0m)
                {
                    int restantes = Math.Max(1, vidaUtil - iter);
                    cuota = decimal.Round(saldoRestante / restantes, 2, MidpointRounding.AwayFromZero);
                }
                else
                {
                    cuota = cuotaBase;
                }

                cuota = Math.Min(cuota, saldoRestante);
                if (cuota <= 0m) break;

                var iniLibros = netoSim;
                acumSim = decimal.Round(acumSim + cuota, 2);
                netoSim = decimal.Round(activo.ValorAdquisicion - acumSim, 2);
                saldoRestante = decimal.Round(baseDep - acumSim, 2);

                cuotas.Add(new CronogramaDepreciacionCuotaDto(
                    NumeroCuota: num++,
                    Anio: cursorMes.Year,
                    Mes: cursorMes.Month,
                    Periodo: $"{cursorMes.Year}-{cursorMes.Month:D2}",
                    EsEjecutada: false,
                    Estado: "PROYECTADA",
                    DepreciacionActivoId: null,
                    AsientoContableId: null,
                    DiasDepreciados: diasDep,
                    ValorLibrosInicial: iniLibros,
                    Cuota: cuota,
                    DepreciacionAcumulada: acumSim,
                    ValorLibrosFinal: netoSim,
                    EsAjusteFinal: esAjuste && saldoRestante == 0m));

                cursorMes = cursorMes.AddMonths(1);
                iter++;
            }
        }

        return new CronogramaDepreciacionDto(
            activo.Id,
            activo.CodigoPatrimonial,
            activo.Nombre,
            activo.Estado,
            metodo,
            politica,
            activo.FechaCapitalizacion.HasValue ? DateOnly.FromDateTime(activo.FechaCapitalizacion.Value) : null,
            activo.FechaInicioDepreciacion,
            vidaUtil,
            activo.ValorAdquisicion,
            activo.ValorResidual,
            baseDep,
            activo.DepreciacionAcumulada,
            activo.ValorNetoLibros,
            cuotas);
    }

    public async Task<HistorialActivoContableDto> ConsultarHistorialAsync(
        int activoFijoId,
        CancellationToken cancellationToken = default)
    {
        if (activoFijoId <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El identificador del activo fijo es inválido.");

        var activo = await _context.ActivoFijo
            .AsNoTracking()
            .Include(a => a.ClaseActivo)
            .Include(a => a.Almacen)
            .FirstOrDefaultAsync(a => a.Id == activoFijoId && a.Habilitado, cancellationToken)
            ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe el activo fijo {activoFijoId}.");

        var sucursalId = ResolverSucursalActivo(activo);
        await _sucursalScope.ValidarConsultaSucursalAsync(sucursalId, cancellationToken);

        var fechaRef = activo.FechaCapitalizacion.HasValue
            ? DateOnly.FromDateTime(activo.FechaCapitalizacion.Value)
            : DateOnly.FromDateTime(activo.FechaAdquisicion);

        var param = await _context.ParametrizacionContableActivoFijo
            .AsNoTracking()
            .Include(p => p.ClaseActivo)
            .Include(p => p.CuentaActivo)
            .Include(p => p.CuentaDepreciacionAcumulada)
            .Include(p => p.CuentaGastoDepreciacion)
            .Include(p => p.CuentaOrigenCapitalizacionPorDefecto)
            .Include(p => p.CentroCosto)
            .Where(p => p.Habilitado && p.Activo && p.ClaseActivoId == activo.ClaseActivoId
                && p.FechaInicioVigencia <= fechaRef && (p.FechaFinVigencia == null || p.FechaFinVigencia >= fechaRef))
            .OrderByDescending(p => p.FechaInicioVigencia)
            .FirstOrDefaultAsync(cancellationToken);

        var movimientos = await _context.MovimientoActivoFijo
            .AsNoTracking()
            .Where(m => m.Habilitado && m.ActivoFijoId == activo.Id)
            .OrderBy(m => m.FechaMovimiento)
            .ThenBy(m => m.Id)
            .ToListAsync(cancellationToken);

        var depreciaciones = await _context.DepreciacionActivo
            .AsNoTracking()
            .Where(d => d.Habilitado && d.ActivoFijoId == activo.Id)
            .OrderBy(d => d.Anio)
            .ThenBy(d => d.Mes)
            .ThenBy(d => d.Id)
            .ToListAsync(cancellationToken);

        var asientoIds = new HashSet<long>();
        if (activo.AsientoCapitalizacionId.HasValue) asientoIds.Add(activo.AsientoCapitalizacionId.Value);
        foreach (var m in movimientos)
            if (m.AsientoContableId.HasValue) asientoIds.Add(m.AsientoContableId.Value);
        foreach (var d in depreciaciones)
        {
            if (d.AsientoContableId.HasValue) asientoIds.Add(d.AsientoContableId.Value);
            if (d.AsientoReversionId.HasValue) asientoIds.Add(d.AsientoReversionId.Value);
        }

        var asientos = new List<AsientoContableConsultaDto>();
        foreach (var aid in asientoIds.OrderBy(x => x))
        {
            var dtoAsiento = await _daAsiento.ObtenerPorIdAsync(aid, cancellationToken);
            if (dtoAsiento is not null) asientos.Add(dtoAsiento);
        }

        return new HistorialActivoContableDto(
            ActivoFijoId: activo.Id,
            CodigoPatrimonial: activo.CodigoPatrimonial,
            Nombre: activo.Nombre,
            ClaseActivoId: activo.ClaseActivoId,
            ClaseActivoNombre: activo.ClaseActivo?.Nombre ?? string.Empty,
            AlmacenId: activo.AlmacenId,
            SucursalId: sucursalId,
            CentroCostoId: activo.CentroCostoId,
            FechaAdquisicion: DateOnly.FromDateTime(activo.FechaAdquisicion),
            FechaCapitalizacion: activo.FechaCapitalizacion.HasValue ? DateOnly.FromDateTime(activo.FechaCapitalizacion.Value) : null,
            FechaInicioDepreciacion: activo.FechaInicioDepreciacion,
            FechaBaja: activo.FechaBaja.HasValue ? DateOnly.FromDateTime(activo.FechaBaja.Value) : null,
            ValorAdquisicion: activo.ValorAdquisicion,
            TotalMejorasCapitalizadas: activo.TotalMejorasCapitalizadas,
            ValorResidual: activo.ValorResidual,
            BaseDepreciable: decimal.Round(activo.ValorAdquisicion - activo.ValorResidual, 2),
            DepreciacionAcumulada: activo.DepreciacionAcumulada,
            ValorNetoLibros: activo.ValorNetoLibros,
            Estado: activo.Estado,
            DepreciacionSuspendida: activo.DepreciacionSuspendida,
            FechaSuspensionDepreciacion: activo.FechaSuspensionDepreciacion,
            MotivoSuspensionDepreciacion: activo.MotivoSuspensionDepreciacion,
            AsientoCapitalizacionId: activo.AsientoCapitalizacionId,
            RowVersion: Convert.ToBase64String(activo.RowVersion),
            ParametrizacionVigente: param is null ? null : MapearParametrizacion(param),
            Movimientos: movimientos.Select(m => new MovimientoActivoFijoHistorialDto(
                m.Id, m.TipoMovimiento, m.FechaMovimiento, m.AlmacenOrigenId, m.AlmacenDestinoId,
                m.CentroCostoOrigenId, m.CentroCostoDestinoId, m.CustodioOrigen, m.CustodioDestino,
                m.Importe, m.MotivoObservacion, m.DocumentoSustento, m.AsientoContableId)).ToList(),
            Depreciaciones: depreciaciones.Select(d => new DepreciacionActivoHistorialDto(
                d.Id, d.Anio, d.Mes, d.Periodo, d.FechaCalculo, d.MetodoDepreciacion, d.BaseDepreciableAplicada,
                d.DiasDepreciados, d.ValorLibrosAnterior, d.CuotaDepreciacionMes, d.DepreciacionAcumuladaNueva,
                d.ValorLibrosNuevo, d.Estado, d.Contabilizado, d.AsientoContableId, d.AsientoReversionId,
                d.FechaReversionUtc, d.MotivoReversion, Convert.ToBase64String(d.RowVersion))).ToList(),
            AsientosRelacionados: asientos);
    }

    // =========================================================
    // HELPERS PRIVADOS DE CÁLCULO, VALIDACIÓN Y CONTABILIDAD
    // =========================================================

    private sealed record EvaluacionDepreciacion(
        bool EsElegible,
        string? CodigoMotivo,
        string? Motivo,
        decimal Cuota,
        decimal BaseDepreciable,
        int VidaUtilMeses,
        int MesesDepreciadosPrevios,
        int DiasDepreciados,
        bool EsUltimaCuotaAjuste,
        string Metodo,
        string PoliticaInicio,
        ParametrizacionContableActivoFijo? Parametrizacion,
        CuentaContable? CuentaGasto,
        CuentaContable? CuentaAcumulada,
        int? CentroCostoId);

    private async Task<EvaluacionDepreciacion> EvaluarActivoParaPeriodoAsync(
        ActivoFijo activo,
        int anio,
        int mes,
        DateOnly finMes,
        CancellationToken cancellationToken)
    {
        static EvaluacionDepreciacion Omitido(string codigo, string motivo) =>
            new(false, codigo, motivo, 0m, 0m, 0, 0, 0, false, ActivosFijosContabilidadConstantes.MetodoLineaRecta, ActivosFijosContabilidadConstantes.PoliticaMesCapitalizacion, null, null, null, null);

        if (activo.Estado == ActivosFijosContabilidadConstantes.EstadoActivoDadoDeBaja)
            return Omitido("DADO_DE_BAJA", $"El activo {activo.CodigoPatrimonial} se encuentra dado de baja.");

        if (activo.Estado == ActivosFijosContabilidadConstantes.EstadoActivoPendienteCapitalizar)
            return Omitido("PENDIENTE_CAPITALIZAR", $"El activo {activo.CodigoPatrimonial} aún no ha sido capitalizado.");

        if (activo.Estado == ActivosFijosContabilidadConstantes.EstadoActivoDepreciadoTotal)
            return Omitido("TOTALMENTE_DEPRECIADO", $"El activo {activo.CodigoPatrimonial} ya se encuentra totalmente depreciado.");

        if (activo.DepreciacionSuspendida)
            return Omitido("DEPRECIACION_SUSPENDIDA", $"La depreciación del activo {activo.CodigoPatrimonial} se encuentra suspendida.");

        var yaDepreciado = await _context.DepreciacionActivo
            .AsNoTracking()
            .AnyAsync(d => d.Habilitado && d.ActivoFijoId == activo.Id && d.Anio == anio && d.Mes == mes && d.Estado != ActivosFijosContabilidadConstantes.EstadoDepreciacionRevertida, cancellationToken);
        if (yaDepreciado)
            return Omitido("YA_DEPRECIADO_PERIODO", $"El activo {activo.CodigoPatrimonial} ya fue depreciado en {anio}-{mes:D2}.");

        var param = await _context.ParametrizacionContableActivoFijo
            .AsNoTracking()
            .Where(p => p.Habilitado && p.Activo && p.ClaseActivoId == activo.ClaseActivoId
                && p.FechaInicioVigencia <= finMes
                && (p.FechaFinVigencia == null || p.FechaFinVigencia >= finMes))
            .OrderByDescending(p => p.FechaInicioVigencia)
            .FirstOrDefaultAsync(cancellationToken);

        if (param is null)
            return Omitido("SIN_PARAMETRIZACION_VIGENTE", $"La clase de activo {activo.ClaseActivoId} no tiene parametrización contable vigente para {anio}-{mes:D2}.");

        var metodo = (activo.MetodoDepreciacion ?? param.MetodoDepreciacion).Trim().ToUpperInvariant();
        if (metodo != ActivosFijosContabilidadConstantes.MetodoLineaRecta)
            return Omitido("METODO_NO_IMPLEMENTADO", $"El método '{metodo}' aún no está implementado; solo se soporta LINEA_RECTA.");

        var politica = (activo.PoliticaInicioDepreciacion ?? param.PoliticaInicioDepreciacion).Trim().ToUpperInvariant();
        var fechaInicio = activo.FechaInicioDepreciacion
            ?? (activo.FechaCapitalizacion.HasValue ? DateOnly.FromDateTime(activo.FechaCapitalizacion.Value) : (DateOnly?)null);

        if (!fechaInicio.HasValue)
            return Omitido("SIN_FECHA_INICIO", $"El activo {activo.CodigoPatrimonial} no tiene fecha de capitalización/inicio de depreciación.");

        var inicioMesEval = new DateOnly(anio, mes, 1);
        var primerMesPermitido = politica == ActivosFijosContabilidadConstantes.PoliticaMesSiguiente
            ? new DateOnly(fechaInicio.Value.Year, fechaInicio.Value.Month, 1).AddMonths(1)
            : new DateOnly(fechaInicio.Value.Year, fechaInicio.Value.Month, 1);

        if (inicioMesEval < primerMesPermitido)
            return Omitido("ANTES_DE_INICIO_DEPRECIACION", $"La depreciación del activo {activo.CodigoPatrimonial} inicia en {primerMesPermitido:yyyy-MM}.");

        var baseDepreciable = decimal.Round(activo.ValorAdquisicion - activo.ValorResidual, 2);
        var saldoPorDepreciar = decimal.Round(baseDepreciable - activo.DepreciacionAcumulada, 2);
        if (baseDepreciable <= 0m || saldoPorDepreciar <= 0m)
            return Omitido("TOTALMENTE_DEPRECIADO", $"El activo {activo.CodigoPatrimonial} no posee saldo depreciable restante.");

        var vidaUtil = activo.VidaUtilMesesPersonalizada ?? (param.VidaUtilMeses > 0 ? param.VidaUtilMeses : (activo.ClaseActivo?.VidaUtilMeses ?? 60));
        if (vidaUtil <= 0)
            return Omitido("VIDA_UTIL_INVALIDA", "La vida útil debe ser mayor que cero.");

        var mesesPrevios = await _context.DepreciacionActivo
            .AsNoTracking()
            .CountAsync(d => d.Habilitado && d.ActivoFijoId == activo.Id && d.Estado != ActivosFijosContabilidadConstantes.EstadoDepreciacionRevertida, cancellationToken);

        var diasMes = DateTime.DaysInMonth(anio, mes);
        var esPrimerMesProrrata = politica == ActivosFijosContabilidadConstantes.PoliticaProrrataDiaria
            && anio == fechaInicio.Value.Year
            && mes == fechaInicio.Value.Month
            && fechaInicio.Value.Day > 1;
        var diasDepreciados = esPrimerMesProrrata ? (diasMes - fechaInicio.Value.Day + 1) : diasMes;

        var cuotaBase = decimal.Round(baseDepreciable / vidaUtil, 2, MidpointRounding.AwayFromZero);
        bool esUltimaCuotaAjuste = mesesPrevios >= vidaUtil - 1 || saldoPorDepreciar <= cuotaBase;
        decimal cuota;

        if (esUltimaCuotaAjuste)
        {
            cuota = saldoPorDepreciar;
        }
        else if (esPrimerMesProrrata)
        {
            cuota = decimal.Round(cuotaBase * diasDepreciados / diasMes, 2, MidpointRounding.AwayFromZero);
        }
        else if (activo.TotalMejorasCapitalizadas > 0m)
        {
            var restantes = Math.Max(1, vidaUtil - mesesPrevios);
            cuota = decimal.Round(saldoPorDepreciar / restantes, 2, MidpointRounding.AwayFromZero);
        }
        else
        {
            cuota = cuotaBase;
        }

        cuota = Math.Min(decimal.Round(cuota, 2), saldoPorDepreciar);
        if (cuota <= 0m)
            return Omitido("CUOTA_CERO", "La cuota calculada para el período es cero.");

        var cuentaGasto = await _context.CuentaContable.AsNoTracking()
            .FirstOrDefaultAsync(c => c.CuentaContableId == param.CuentaGastoDepreciacionId, cancellationToken);
        var cuentaAcum = await _context.CuentaContable.AsNoTracking()
            .FirstOrDefaultAsync(c => c.CuentaContableId == param.CuentaDepreciacionAcumuladaId, cancellationToken);

        if (cuentaGasto is null || !cuentaGasto.Habilitado || !string.Equals(cuentaGasto.Estado, "ACTIVA", StringComparison.OrdinalIgnoreCase) || !cuentaGasto.PermiteMovimiento ||
            cuentaAcum is null || !cuentaAcum.Habilitado || !string.Equals(cuentaAcum.Estado, "ACTIVA", StringComparison.OrdinalIgnoreCase) || !cuentaAcum.PermiteMovimiento)
        {
            return Omitido("CUENTAS_INVALIDAS", "Las cuentas contables de gasto o depreciación acumulada no están activas o no permiten movimientos.");
        }

        var ccId = activo.CentroCostoId ?? param.CentroCostoId;
        if (cuentaGasto.RequiereCentroCosto && !ccId.HasValue)
            return Omitido("FALTA_CENTRO_COSTO", $"La cuenta de gasto '{cuentaGasto.Codigo}' exige asignar un Centro de Costo al activo o a su parametrización.");

        return new EvaluacionDepreciacion(
            true, null, null, cuota, baseDepreciable, vidaUtil, mesesPrevios, diasDepreciados,
            esUltimaCuotaAjuste, metodo, politica, param, cuentaGasto, cuentaAcum, ccId);
    }

    private async Task<(bool EsExistente, int DepId, long AsientoId, decimal BaseDepreciable, int Dias, decimal Cuota, decimal AcumNueva, decimal NetoNuevo, string Metodo, string EstadoDep, string EstadoActivo, string Codigo, string RowVersionActivo, string RowVersionDep)> EjecutarDepreciacionActivaAsync(
        ActivoFijo activo,
        PeriodoContable periodo,
        int anio,
        int mes,
        DateOnly finMes,
        int sucursalId,
        EvaluacionDepreciacion eval,
        int usuarioId,
        string? observacion,
        CancellationToken cancellationToken)
    {
        var ahora = DateTime.UtcNow;
        var anterior = activo.ValorNetoLibros;
        var nuevaAcum = decimal.Round(activo.DepreciacionAcumulada + eval.Cuota, 2);
        var nuevoNeto = decimal.Round(activo.ValorAdquisicion - nuevaAcum, 2);

        activo.DepreciacionAcumulada = nuevaAcum;
        activo.ValorNetoLibros = nuevoNeto;
        if (nuevoNeto <= activo.ValorResidual)
            activo.Estado = ActivosFijosContabilidadConstantes.EstadoActivoDepreciadoTotal;
        activo.FechaModificacion = ahora;
        activo.ModificadoPorUsuarioId = usuarioId;
        AvanzarRowVersionSiEnMemoria(activo);

        var dep = new DepreciacionActivo
        {
            ActivoFijoId = activo.Id,
            Anio = anio,
            Mes = mes,
            Periodo = $"{anio}-{mes:D2}",
            FechaCalculo = ahora,
            ValorLibrosAnterior = anterior,
            CuotaDepreciacionMes = eval.Cuota,
            DepreciacionAcumuladaNueva = nuevaAcum,
            ValorLibrosNuevo = nuevoNeto,
            Contabilizado = false,
            Estado = ActivosFijosContabilidadConstantes.EstadoDepreciacionGenerada,
            BaseDepreciableAplicada = eval.BaseDepreciable,
            DiasDepreciados = eval.DiasDepreciados,
            MetodoDepreciacion = eval.Metodo,
            CentroCostoId = eval.CentroCostoId,
            FechaCreacion = ahora,
            CreadoPorUsuarioId = usuarioId,
            Habilitado = true,
            RowVersion = NuevoRowVersionSiEnMemoria()
        };
        _context.DepreciacionActivo.Add(dep);
        await _context.SaveChangesAsync(cancellationToken);

        var asiento = new AsientoContable
        {
            NumeroAsiento = $"TMP-{Guid.NewGuid():N}"[..24],
            FechaContable = finMes,
            TipoOperacionCodigo = DAParametrizacionContable.DepreciacionActivoFijo,
            MonedaCodigo = "PEN",
            TipoCambio = 1m,
            PeriodoContableId = periodo.PeriodoContableId,
            SucursalId = sucursalId,
            TipoDocumentoOrigen = DocOrigenDepreciacionActivo,
            DocumentoOrigenId = dep.Id,
            Glosa = Truncar($"Depreciación {anio}-{mes:D2} activo {activo.CodigoPatrimonial} - {activo.Nombre}", 500),
            TotalDebe = eval.Cuota,
            TotalHaber = eval.Cuota,
            Estado = EstadoAsientoContable.Propuesto,
            FechaCreacion = ahora,
            CreadoPorUsuarioId = usuarioId,
            Habilitado = true,
            RowVersion = NuevoRowVersionSiEnMemoria()
        };
        _context.AsientoContable.Add(asiento);
        await _context.SaveChangesAsync(cancellationToken);

        asiento.NumeroAsiento = $"DAF-{anio}-{asiento.AsientoContableId:D8}";
        dep.AsientoContableId = asiento.AsientoContableId;

        _context.AsientoContableDetalle.AddRange(
            new AsientoContableDetalle
            {
                AsientoContableId = asiento.AsientoContableId,
                CuentaContableId = eval.CuentaGasto!.CuentaContableId,
                CentroCostoId = eval.CentroCostoId,
                SucursalId = sucursalId,
                Concepto = "GASTO_DEPRECIACION",
                Debe = eval.Cuota,
                Haber = 0m,
                Referencia = Truncar($"{activo.CodigoPatrimonial} {anio}-{mes:D2}", 200)
            },
            new AsientoContableDetalle
            {
                AsientoContableId = asiento.AsientoContableId,
                CuentaContableId = eval.CuentaAcumulada!.CuentaContableId,
                CentroCostoId = null,
                SucursalId = sucursalId,
                Concepto = "DEPRECIACION_ACUMULADA",
                Debe = 0m,
                Haber = eval.Cuota,
                Referencia = Truncar($"{activo.CodigoPatrimonial} {anio}-{mes:D2}", 200)
            });

        _context.MovimientoActivoFijo.Add(new MovimientoActivoFijo
        {
            ActivoFijoId = activo.Id,
            TipoMovimiento = "DEPRECIACION",
            FechaMovimiento = ahora,
            CentroCostoDestinoId = eval.CentroCostoId,
            Importe = eval.Cuota,
            AsientoContableId = asiento.AsientoContableId,
            MotivoObservacion = Truncar(string.IsNullOrWhiteSpace(observacion) ? $"Depreciación lineal {anio}-{mes:D2}" : observacion.Trim(), 300),
            DocumentoSustento = $"{anio}-{mes:D2}",
            FechaCreacion = ahora,
            CreadoPorUsuarioId = usuarioId,
            Habilitado = true,
            RowVersion = NuevoRowVersionSiEnMemoria()
        });

        AvanzarRowVersionSiEnMemoria(asiento);
        await _context.SaveChangesAsync(cancellationToken);

        return (
            EsExistente: false,
            DepId: dep.Id,
            AsientoId: asiento.AsientoContableId,
            BaseDepreciable: eval.BaseDepreciable,
            Dias: eval.DiasDepreciados,
            Cuota: eval.Cuota,
            AcumNueva: nuevaAcum,
            NetoNuevo: nuevoNeto,
            Metodo: eval.Metodo,
            EstadoDep: dep.Estado,
            EstadoActivo: activo.Estado,
            Codigo: activo.CodigoPatrimonial,
            RowVersionActivo: Convert.ToBase64String(activo.RowVersion),
            RowVersionDep: Convert.ToBase64String(dep.RowVersion));
    }

    private async Task<(string Metodo, string Politica)> ValidarParametrizacionAsync(
        GuardarParametrizacionActivoFijoDto dto,
        int? excluirId,
        CancellationToken cancellationToken)
    {
        if (dto.VidaUtilMeses <= 0 || dto.VidaUtilMeses > 1200)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "La vida útil debe estar entre 1 y 1200 meses.");
        if (dto.ValorResidualPorDefecto < 0m)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El valor residual por defecto no puede ser negativo.");
        if (dto.PorcentajeValorResidual is < 0m or >= 100m)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El porcentaje de valor residual debe estar entre 0 y 99.99.");
        if (dto.FechaFinVigencia.HasValue && dto.FechaFinVigencia.Value < dto.FechaInicioVigencia)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "FechaFinVigencia no puede ser anterior a FechaInicioVigencia.");

        var metodo = NormalizarMetodo(dto.MetodoDepreciacion);
        var politica = NormalizarPoliticaInicio(dto.PoliticaInicioDepreciacion);

        var clase = await _context.ClaseActivo.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == dto.ClaseActivoId && c.Habilitado && c.Activo, cancellationToken);
        if (clase is null)
            throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"La clase de activo {dto.ClaseActivoId} no existe o está inactiva.");

        var ctaActivo = await ValidarCuentaActivaMovimientoAsync(dto.CuentaActivoId, "Cuenta del Activo", cancellationToken);
        ValidarNaturalezaCuenta(ctaActivo, NaturalezasDeudoras, "Cuenta del Activo");

        var ctaAcum = await ValidarCuentaActivaMovimientoAsync(dto.CuentaDepreciacionAcumuladaId, "Depreciación Acumulada", cancellationToken);
        ValidarNaturalezaCuenta(ctaAcum, NaturalezasAcreedoras, "Depreciación Acumulada");

        var ctaGasto = await ValidarCuentaActivaMovimientoAsync(dto.CuentaGastoDepreciacionId, "Gasto por Depreciación", cancellationToken);
        ValidarNaturalezaCuenta(ctaGasto, NaturalezasDeudoras, "Gasto por Depreciación");

        if (ctaActivo.CuentaContableId == ctaAcum.CuentaContableId ||
            ctaActivo.CuentaContableId == ctaGasto.CuentaContableId ||
            ctaAcum.CuentaContableId == ctaGasto.CuentaContableId)
        {
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Las cuentas de activo, depreciación acumulada y gasto deben ser distintas.");
        }

        if (dto.CuentaOrigenCapitalizacionPorDefectoId.HasValue)
            await ValidarCuentaActivaMovimientoAsync(dto.CuentaOrigenCapitalizacionPorDefectoId.Value, "Origen Capitalización", cancellationToken);

        if (dto.CentroCostoId.HasValue)
            await ValidarCentroCostoExisteAsync(dto.CentroCostoId.Value, cancellationToken);
        else if (ctaGasto.RequiereCentroCosto)
            throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"La cuenta de gasto '{ctaGasto.Codigo}' exige configurar un CentroCostoId por defecto.");

        if (dto.Activo)
        {
            var finNueva = dto.FechaFinVigencia ?? DateOnly.MaxValue;
            var solapa = await _context.ParametrizacionContableActivoFijo.AsNoTracking()
                .AnyAsync(p => p.Habilitado
                    && p.Activo
                    && p.ClaseActivoId == dto.ClaseActivoId
                    && (!excluirId.HasValue || p.ParametrizacionContableActivoFijoId != excluirId.Value)
                    && p.FechaInicioVigencia <= finNueva
                    && (p.FechaFinVigencia == null || p.FechaFinVigencia >= dto.FechaInicioVigencia), cancellationToken);

            if (solapa)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.Conflicto,
                    $"Ya existe una parametrización activa con vigencia superpuesta para la clase de activo {clase.Codigo}.");
            }
        }

        return (metodo, politica);
    }

    private async Task<ParametrizacionContableActivoFijo> ResolverParametrizacionVigenteAsync(
        int claseActivoId,
        DateOnly fecha,
        CancellationToken cancellationToken)
    {
        var param = await _context.ParametrizacionContableActivoFijo
            .AsNoTracking()
            .Where(p => p.Habilitado && p.Activo && p.ClaseActivoId == claseActivoId
                && p.FechaInicioVigencia <= fecha
                && (p.FechaFinVigencia == null || p.FechaFinVigencia >= fecha))
            .OrderByDescending(p => p.FechaInicioVigencia)
            .FirstOrDefaultAsync(cancellationToken);

        return param ?? throw new AsientoContableException(
            TipoErrorAsientoContable.NoProcesable,
            $"No existe una parametrización contable vigente para la clase de activo {claseActivoId} en la fecha {fecha:yyyy-MM-dd}.");
    }

    private async Task<PeriodoContable> ValidarPeriodoAbiertoAsync(DateOnly fecha, CancellationToken cancellationToken)
    {
        var periodo = await _context.PeriodoContable.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Habilitado && p.Anio == fecha.Year && p.Mes == fecha.Month, cancellationToken);

        if (periodo is null || periodo.Estado != EstadoPeriodoContable.Abierto)
        {
            throw new AsientoContableException(
                TipoErrorAsientoContable.NoProcesable,
                $"El período contable {fecha:yyyy-MM} no existe o se encuentra cerrado.");
        }

        return periodo;
    }

    private async Task<CuentaContable> ValidarCuentaActivaMovimientoAsync(int cuentaId, string etiqueta, CancellationToken cancellationToken)
    {
        var cta = await _context.CuentaContable.AsNoTracking()
            .FirstOrDefaultAsync(c => c.CuentaContableId == cuentaId, cancellationToken)
            ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"La cuenta contable {etiqueta} ({cuentaId}) no existe.");

        if (!cta.Habilitado || !string.Equals(cta.Estado, "ACTIVA", StringComparison.OrdinalIgnoreCase))
            throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"La cuenta '{cta.Codigo}' ({etiqueta}) no está habilitada o activa.");
        if (!cta.PermiteMovimiento)
            throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"La cuenta '{cta.Codigo}' ({etiqueta}) no permite movimientos.");

        return cta;
    }

    private static void ValidarNaturalezaCuenta(CuentaContable cta, string[] permitidas, string etiqueta)
    {
        var nat = (cta.NaturalezaCodigo ?? string.Empty).Trim().ToUpperInvariant();
        if (!permitidas.Contains(nat, StringComparer.Ordinal))
            throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"La naturaleza '{cta.NaturalezaCodigo}' de la cuenta '{cta.Codigo}' no es compatible con {etiqueta}.");
    }

    private async Task ValidarCentroCostoExisteAsync(int centroCostoId, CancellationToken cancellationToken)
    {
        var existe = await _context.CentroCosto.AsNoTracking().AnyAsync(c => c.CentroCostoId == centroCostoId, cancellationToken);
        if (!existe)
            throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"El centro de costo {centroCostoId} no existe.");
    }

    private async Task ValidarOperacionSucursalAsync(int sucursalId, CancellationToken cancellationToken)
    {
        try
        {
            await _sucursalScope.ValidarOperacionSucursalAsync(sucursalId, cancellationToken);
        }
        catch (AlcanceSucursalException ex)
        {
            var tipo = ex.Tipo switch
            {
                TipoErrorAlcanceSucursal.NoEncontrado => TipoErrorAsientoContable.NoEncontrado,
                TipoErrorAlcanceSucursal.NoProcesable => TipoErrorAsientoContable.NoProcesable,
                _ => TipoErrorAsientoContable.NoAutorizado
            };
            throw new AsientoContableException(tipo, ex.Message);
        }
    }

    private static string NormalizarMetodo(string? metodo)
    {
        var m = (metodo ?? string.Empty).Trim().ToUpperInvariant();
        return m switch
        {
            ActivosFijosContabilidadConstantes.MetodoLineaRecta => m,
            ActivosFijosContabilidadConstantes.MetodoUnidadesProducidas or ActivosFijosContabilidadConstantes.MetodoSaldoDecreciente
                => throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"El método '{m}' está reservado para fases futuras; utilice LINEA_RECTA."),
            _ => throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, $"Método de depreciación no reconocido: '{metodo}'. Use LINEA_RECTA.")
        };
    }

    private static string NormalizarPoliticaInicio(string? politica)
    {
        var p = (politica ?? string.Empty).Trim().ToUpperInvariant();
        return p switch
        {
            ActivosFijosContabilidadConstantes.PoliticaMesCapitalizacion or
            ActivosFijosContabilidadConstantes.PoliticaMesSiguiente or
            ActivosFijosContabilidadConstantes.PoliticaProrrataDiaria => p,
            _ => throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, $"Política de inicio no reconocida: '{politica}'. Use MES_CAPITALIZACION, MES_SIGUIENTE o PRORRATA_DIARIA.")
        };
    }

    private static DateOnly CalcularFechaInicioPorPolitica(DateOnly fechaCapitalizacion, string politica) =>
        politica == ActivosFijosContabilidadConstantes.PoliticaMesSiguiente
            ? new DateOnly(fechaCapitalizacion.Year, fechaCapitalizacion.Month, 1).AddMonths(1)
            : fechaCapitalizacion;

    private static void ValidarAnioMes(int anio, int mes)
    {
        if (anio is < 2000 or > 2100 || mes is < 1 or > 12)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El año debe estar entre 2000 y 2100 y el mes entre 1 y 12.");
    }

    private static ParametrizacionActivoFijoDto MapearParametrizacion(ParametrizacionContableActivoFijo p) => new(
        ParametrizacionContableActivoFijoId: p.ParametrizacionContableActivoFijoId,
        ClaseActivoId: p.ClaseActivoId,
        ClaseActivoCodigo: p.ClaseActivo?.Codigo ?? string.Empty,
        ClaseActivoNombre: p.ClaseActivo?.Nombre ?? string.Empty,
        CuentaActivoId: p.CuentaActivoId,
        CuentaActivoCodigo: p.CuentaActivo?.Codigo ?? string.Empty,
        CuentaActivoNombre: p.CuentaActivo?.Nombre ?? string.Empty,
        CuentaDepreciacionAcumuladaId: p.CuentaDepreciacionAcumuladaId,
        CuentaDepreciacionAcumuladaCodigo: p.CuentaDepreciacionAcumulada?.Codigo ?? string.Empty,
        CuentaDepreciacionAcumuladaNombre: p.CuentaDepreciacionAcumulada?.Nombre ?? string.Empty,
        CuentaGastoDepreciacionId: p.CuentaGastoDepreciacionId,
        CuentaGastoDepreciacionCodigo: p.CuentaGastoDepreciacion?.Codigo ?? string.Empty,
        CuentaGastoDepreciacionNombre: p.CuentaGastoDepreciacion?.Nombre ?? string.Empty,
        CuentaOrigenCapitalizacionPorDefectoId: p.CuentaOrigenCapitalizacionPorDefectoId,
        CuentaOrigenCapitalizacionCodigo: p.CuentaOrigenCapitalizacionPorDefecto?.Codigo,
        CuentaOrigenCapitalizacionNombre: p.CuentaOrigenCapitalizacionPorDefecto?.Nombre,
        CentroCostoId: p.CentroCostoId,
        CentroCostoCodigo: p.CentroCosto?.Codigo,
        CentroCostoNombre: p.CentroCosto?.Nombre,
        VidaUtilMeses: p.VidaUtilMeses,
        MetodoDepreciacion: p.MetodoDepreciacion,
        PoliticaInicioDepreciacion: p.PoliticaInicioDepreciacion,
        ValorResidualPorDefecto: p.ValorResidualPorDefecto,
        PorcentajeValorResidual: p.PorcentajeValorResidual,
        FechaInicioVigencia: p.FechaInicioVigencia,
        FechaFinVigencia: p.FechaFinVigencia,
        Activo: p.Activo,
        Habilitado: p.Habilitado,
        RowVersion: Convert.ToBase64String(p.RowVersion));

    private async Task<IDbContextTransaction?> IniciarTransaccionSiRelacionalAsync(CancellationToken cancellationToken) =>
        _context.Database.IsRelational() && _context.Database.CurrentTransaction is null
            ? await _context.Database.BeginTransactionAsync(cancellationToken)
            : null;

    private byte[] NuevoRowVersionSiEnMemoria() =>
        _context.Database.IsRelational() ? [] : [1, 0, 0, 0, 0, 0, 0, 1];

    private void AvanzarRowVersionSiEnMemoria(Models.Entidades.Base.EntidadAuditable entidad)
    {
        if (_context.Database.IsRelational()) return;
        var copia = entidad.RowVersion is { Length: > 0 } ? entidad.RowVersion.ToArray() : new byte[] { 1, 0, 0, 0, 0, 0, 0, 1 };
        unchecked { copia[^1]++; }
        entidad.RowVersion = copia;
    }

    private static byte[] DecodificarRowVersionObligatorio(string? base64, string campo)
    {
        if (string.IsNullOrWhiteSpace(base64))
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, $"El campo {campo} es obligatorio.");
        try
        {
            var bytes = Convert.FromBase64String(base64.Trim());
            if (bytes.Length == 0)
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
        if (actual is { Length: > 0 } && !CryptographicOperations.FixedTimeEquals(actual, solicitado))
            throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, mensaje);
    }

    private static int ResolverSucursalActivo(ActivoFijo activo) =>
        activo.Almacen?.SucursalId
        ?? throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"El activo fijo {activo.CodigoPatrimonial} no tiene almacén/sucursal válido asignado.");

    private static string Truncar(string valor, int max) => valor.Length <= max ? valor : valor[..max];

    private static bool EsErrorDuplicadoUnico(DbUpdateException ex)
    {
        if (ex.GetBaseException() is SqlException { Number: 2601 or 2627 })
            return true;
        var msg = ex.InnerException?.Message ?? ex.Message;
        return msg.Contains("UNIQUE constraint failed", StringComparison.OrdinalIgnoreCase);
    }
}

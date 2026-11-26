using System.Security.Cryptography;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace ERP_ONEMASS_BACKEND.Servicios.Contabilidad;

public sealed class AsientoManualReversionService
{
    public const string TipoAsientoManual = "ASIENTO_MANUAL";
    public const string TipoAjusteContable = "AJUSTE_CONTABLE";
    public const string TipoReversionAsiento = "REVERSION_ASIENTO";
    private const string DocOrigenReversion = "ASIENTO_REVERSADO";

    private readonly ApplicationDbContext _context;
    private readonly ISucursalScopeService _sucursalScope;
    private readonly DAAsientoContable _daAsientoContable;
    private readonly ILogger<AsientoManualReversionService> _logger;

    public AsientoManualReversionService(
        ApplicationDbContext context,
        ISucursalScopeService sucursalScope,
        DAAsientoContable daAsientoContable,
        ILogger<AsientoManualReversionService> logger)
    {
        _context = context;
        _sucursalScope = sucursalScope;
        _daAsientoContable = daAsientoContable;
        _logger = logger;
    }

    // =========================================================
    // CREACIÓN DE ASIENTO MANUAL / AJUSTE CONTABLE (PROPUESTO)
    // =========================================================

    public async Task<AsientoContableConsultaDto> CrearManualAsync(
        CrearAsientoManualDto dto,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (usuarioId <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El usuario autenticado no posee un identificador válido.");

        var (tipoOp, glosaLimpia, monedaCodigo) = ValidarDatosCabecera(dto.TipoOperacionCodigo, dto.Glosa, dto.MonedaCodigo);
        var datosValidados = await ValidarReglasContablesYAlcanceAsync(
            tipoOp,
            dto.FechaContable,
            monedaCodigo,
            dto.TipoCambio,
            dto.SucursalId,
            dto.Lineas,
            cancellationToken);

        var strategy = _context.Database.CreateExecutionStrategy();
        var asientoId = await strategy.ExecuteAsync(async () =>
        {
            _context.ChangeTracker.Clear();
            await using var tx = await IniciarTransaccionSiRelacionalAsync(cancellationToken);

            var ahora = DateTime.UtcNow;
            var asiento = new AsientoContable
            {
                NumeroAsiento = $"TMP-{Guid.NewGuid():N}"[..24],
                FechaContable = dto.FechaContable,
                TipoOperacionCodigo = tipoOp,
                MonedaCodigo = monedaCodigo,
                TipoCambio = datosValidados.TipoCambioEfectivo,
                PeriodoContableId = datosValidados.PeriodoContableId,
                SucursalId = dto.SucursalId,
                TipoDocumentoOrigen = tipoOp,
                Glosa = glosaLimpia,
                TotalDebe = datosValidados.TotalDebe,
                TotalHaber = datosValidados.TotalHaber,
                Estado = EstadoAsientoContable.Propuesto,
                FechaCreacion = ahora,
                CreadoPorUsuarioId = usuarioId,
                Habilitado = true,
                RowVersion = NuevoRowVersionSiEnMemoria()
            };

            _context.AsientoContable.Add(asiento);
            await _context.SaveChangesAsync(cancellationToken);

            var prefijo = tipoOp == TipoAjusteContable ? "AJU" : "MAN";
            asiento.NumeroAsiento = $"{prefijo}-{dto.FechaContable.Year}-{asiento.AsientoContableId:D8}";
            asiento.DocumentoOrigenId = asiento.AsientoContableId;

            foreach (var l in datosValidados.LineasConstruidas)
            {
                l.AsientoContableId = asiento.AsientoContableId;
                _context.AsientoContableDetalle.Add(l);
            }

            AvanzarRowVersionSiEnMemoria(asiento);
            await _context.SaveChangesAsync(cancellationToken);
            if (tx is not null) await tx.CommitAsync(cancellationToken);
            return asiento.AsientoContableId;
        });

        _logger.LogInformation("Asiento manual {AsientoContableId} ({Tipo}) creado en estado Propuesto por Usuario {UsuarioId}.",
            asientoId, tipoOp, usuarioId);

        return (await _daAsientoContable.ObtenerPorIdAsync(asientoId, cancellationToken))!;
    }

    // =========================================================
    // EDICIÓN DE ASIENTO MANUAL / AJUSTE (SOLO PROPUESTO + ROWVERSION)
    // =========================================================

    public async Task<AsientoContableConsultaDto> EditarManualAsync(
        long asientoContableId,
        EditarAsientoManualDto dto,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (asientoContableId <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El identificador del asiento contable debe ser mayor que cero.");
        if (usuarioId <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El usuario autenticado no posee un identificador válido.");

        var rowVersionSolicitado = DecodificarRowVersionObligatorio(dto.RowVersion, nameof(EditarAsientoManualDto.RowVersion));
        var (tipoOp, glosaLimpia, monedaCodigo) = ValidarDatosCabecera(dto.TipoOperacionCodigo, dto.Glosa, dto.MonedaCodigo);
        var datosValidados = await ValidarReglasContablesYAlcanceAsync(
            tipoOp,
            dto.FechaContable,
            monedaCodigo,
            dto.TipoCambio,
            dto.SucursalId,
            dto.Lineas,
            cancellationToken);

        var strategy = _context.Database.CreateExecutionStrategy();
        try
        {
            await strategy.ExecuteAsync(async () =>
            {
                _context.ChangeTracker.Clear();
                await using var tx = await IniciarTransaccionSiRelacionalAsync(cancellationToken);

                var asiento = await _context.AsientoContable
                    .Include(a => a.Detalles)
                    .FirstOrDefaultAsync(a => a.AsientoContableId == asientoContableId && a.Habilitado, cancellationToken)
                    ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe el asiento contable {asientoContableId}.");

                if (asiento.SucursalId.HasValue)
                {
                    await ValidarOperacionSucursalAsync(asiento.SucursalId.Value, cancellationToken);
                }
                else
                {
                    var alcanceActual = await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
                    if (!alcanceActual.AlcanceGlobalOperacion)
                    {
                        throw new AsientoContableException(
                            TipoErrorAsientoContable.NoAutorizado,
                            "No tiene alcance global para editar un asiento corporativo sin sucursal asignada.");
                    }
                }

                if (asiento.TipoOperacionCodigo is not (TipoAsientoManual or TipoAjusteContable))
                {
                    throw new AsientoContableException(
                        TipoErrorAsientoContable.Conflicto,
                        $"No se permite editar asientos generados automáticamente o de reversión ('{asiento.TipoOperacionCodigo}').");
                }

                if (asiento.Estado != EstadoAsientoContable.Propuesto)
                {
                    throw new AsientoContableException(
                        TipoErrorAsientoContable.Conflicto,
                        $"Solo se pueden editar asientos manuales o ajustes en estado Propuesto (estado actual: {asiento.Estado}).");
                }

                ValidarRowVersion(
                    asiento.RowVersion,
                    rowVersionSolicitado,
                    "El asiento contable fue modificado concurrentemente. Recargue los datos antes de guardar.");

                var ahora = DateTime.UtcNow;
                asiento.FechaContable = dto.FechaContable;
                asiento.TipoOperacionCodigo = tipoOp;
                asiento.MonedaCodigo = monedaCodigo;
                asiento.TipoCambio = datosValidados.TipoCambioEfectivo;
                asiento.PeriodoContableId = datosValidados.PeriodoContableId;
                asiento.SucursalId = dto.SucursalId;
                asiento.TipoDocumentoOrigen = tipoOp;
                asiento.DocumentoOrigenId = asiento.AsientoContableId;
                asiento.Glosa = glosaLimpia;
                asiento.TotalDebe = datosValidados.TotalDebe;
                asiento.TotalHaber = datosValidados.TotalHaber;
                asiento.FechaModificacion = ahora;
                asiento.ModificadoPorUsuarioId = usuarioId;

                _context.AsientoContableDetalle.RemoveRange(asiento.Detalles);
                foreach (var l in datosValidados.LineasConstruidas)
                {
                    l.AsientoContableId = asiento.AsientoContableId;
                    _context.AsientoContableDetalle.Add(l);
                }

                AvanzarRowVersionSiEnMemoria(asiento);
                await _context.SaveChangesAsync(cancellationToken);
                if (tx is not null) await tx.CommitAsync(cancellationToken);
                return true;
            });
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new AsientoContableException(
                TipoErrorAsientoContable.Conflicto,
                "El asiento contable fue modificado concurrentemente. Recargue los datos antes de guardar.");
        }

        _logger.LogInformation("Asiento manual {AsientoContableId} editado por Usuario {UsuarioId}.", asientoContableId, usuarioId);
        return (await _daAsientoContable.ObtenerPorIdAsync(asientoContableId, cancellationToken))!;
    }

    // =========================================================
    // REVERSIÓN CONTROLADA E IDEMPOTENTE (ASIENTO ESPEJO)
    // =========================================================

    public async Task<ReversarAsientoRespuestaDto> ReversarAsync(
        long asientoContableId,
        ReversarAsientoContableDto dto,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (asientoContableId <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El identificador del asiento contable debe ser mayor que cero.");
        if (usuarioId <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El usuario autenticado no posee un identificador válido.");

        var motivoLimpio = string.Join(" ", (dto.Motivo ?? string.Empty).Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (string.IsNullOrWhiteSpace(motivoLimpio))
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El motivo de reversión es obligatorio.");
        if (motivoLimpio.Length > 300)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El motivo de reversión no puede exceder los 300 caracteres.");

        if (dto.PeriodoReversionId <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El período de reversión es obligatorio.");

        var rowVersionSolicitado = DecodificarRowVersionObligatorio(dto.RowVersion, nameof(ReversarAsientoContableDto.RowVersion));

        var strategy = _context.Database.CreateExecutionStrategy();
        try
        {
            var resultado = await strategy.ExecuteAsync(async () =>
            {
                _context.ChangeTracker.Clear();
                await using var tx = await IniciarTransaccionSiRelacionalAsync(cancellationToken);

                // AsNoTracking garantiza que el asiento original jamás sea modificado ni eliminado
                var original = await _context.AsientoContable
                    .AsNoTracking()
                    .Include(a => a.Detalles)
                    .FirstOrDefaultAsync(a => a.AsientoContableId == asientoContableId && a.Habilitado, cancellationToken)
                    ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe el asiento contable {asientoContableId}.");

                await ValidarAlcanceAsientoParaReversionAsync(original, cancellationToken);

                if (original.Estado != EstadoAsientoContable.Contabilizado)
                {
                    throw new AsientoContableException(
                        TipoErrorAsientoContable.Conflicto,
                        $"Solo se pueden reversar asientos en estado Contabilizado (estado actual: {original.Estado}).");
                }

                ValidarRowVersion(
                    original.RowVersion,
                    rowVersionSolicitado,
                    "El asiento contable fue modificado concurrentemente. Recargue los datos antes de reversar.");

                var glosaEsperada = ConstruirGlosaReversion(original.NumeroAsiento, motivoLimpio);

                // Verificar si ya existe reversión activa (idempotencia vs doble reversión)
                var reversionExistente = await _context.AsientoContable
                    .AsNoTracking()
                    .FirstOrDefaultAsync(r => r.Habilitado && r.AsientoReversadoId == original.AsientoContableId, cancellationToken);

                if (reversionExistente is not null)
                {
                    if (EsMismaSolicitudReversion(reversionExistente, dto.FechaReversion, dto.PeriodoReversionId, glosaEsperada))
                    {
                        if (tx is not null) await tx.RollbackAsync(cancellationToken);
                        return (EsExistente: true, OriginalNumero: original.NumeroAsiento, ReversionId: reversionExistente.AsientoContableId);
                    }

                    throw new AsientoContableException(
                        TipoErrorAsientoContable.Conflicto,
                        $"El asiento contable '{original.NumeroAsiento}' ya fue reversado previamente por '{reversionExistente.NumeroAsiento}'.");
                }

                // Validar período contable de reversión abierto y coherente con FechaReversion
                var periodoReversion = await _context.PeriodoContable
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.PeriodoContableId == dto.PeriodoReversionId && p.Habilitado, cancellationToken)
                    ?? throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"El período contable de reversión {dto.PeriodoReversionId} no existe o está inhabilitado.");

                if (periodoReversion.Estado != EstadoPeriodoContable.Abierto)
                {
                    throw new AsientoContableException(
                        TipoErrorAsientoContable.NoProcesable,
                        $"El período contable {periodoReversion.Anio}-{periodoReversion.Mes:D2} está cerrado y no admite reversiones.");
                }

                if (periodoReversion.Anio != dto.FechaReversion.Year || periodoReversion.Mes != dto.FechaReversion.Month)
                {
                    throw new AsientoContableException(
                        TipoErrorAsientoContable.DatosInvalidos,
                        $"La fecha de reversión ({dto.FechaReversion:yyyy-MM-dd}) no pertenece al período contable {periodoReversion.Anio}-{periodoReversion.Mes:D2}.");
                }

                var detallesOriginales = original.Detalles.OrderBy(d => d.AsientoContableDetalleId).ToList();
                if (detallesOriginales.Count < 2)
                {
                    throw new AsientoContableException(
                        TipoErrorAsientoContable.NoProcesable,
                        "El asiento original no posee líneas válidas suficientes para generar la reversión.");
                }

                var ahora = DateTime.UtcNow;
                var asientoReversion = new AsientoContable
                {
                    NumeroAsiento = $"TMP-{Guid.NewGuid():N}"[..24],
                    FechaContable = dto.FechaReversion,
                    TipoOperacionCodigo = TipoReversionAsiento,
                    MonedaCodigo = original.MonedaCodigo,
                    TipoCambio = original.TipoCambio,
                    PeriodoContableId = periodoReversion.PeriodoContableId,
                    SucursalId = original.SucursalId,
                    TipoDocumentoOrigen = DocOrigenReversion,
                    DocumentoOrigenId = original.AsientoContableId,
                    TerceroTipo = original.TerceroTipo,
                    TerceroId = original.TerceroId,
                    AsientoReversadoId = original.AsientoContableId,
                    Glosa = glosaEsperada,
                    TotalDebe = original.TotalHaber,
                    TotalHaber = original.TotalDebe,
                    Estado = EstadoAsientoContable.Contabilizado,
                    FechaCreacion = ahora,
                    CreadoPorUsuarioId = usuarioId,
                    FechaModificacion = ahora,
                    ModificadoPorUsuarioId = usuarioId,
                    Habilitado = true,
                    RowVersion = NuevoRowVersionSiEnMemoria()
                };

                _context.AsientoContable.Add(asientoReversion);
                await _context.SaveChangesAsync(cancellationToken);

                asientoReversion.NumeroAsiento = $"REV-{dto.FechaReversion.Year}-{asientoReversion.AsientoContableId:D8}";

                foreach (var origDet in detallesOriginales)
                {
                    _context.AsientoContableDetalle.Add(new AsientoContableDetalle
                    {
                        AsientoContableId = asientoReversion.AsientoContableId,
                        CuentaContableId = origDet.CuentaContableId,
                        CentroCostoId = origDet.CentroCostoId,
                        SucursalId = origDet.SucursalId,
                        TerceroTipo = origDet.TerceroTipo,
                        TerceroId = origDet.TerceroId,
                        Concepto = origDet.Concepto,
                        Debe = origDet.Haber,
                        Haber = origDet.Debe,
                        Referencia = origDet.Referencia
                    });
                }

                AvanzarRowVersionSiEnMemoria(asientoReversion);
                await _context.SaveChangesAsync(cancellationToken);
                if (tx is not null) await tx.CommitAsync(cancellationToken);

                return (EsExistente: false, OriginalNumero: original.NumeroAsiento, ReversionId: asientoReversion.AsientoContableId);
            });

            var asientoRevDto = (await _daAsientoContable.ObtenerPorIdAsync(resultado.ReversionId, cancellationToken))!;
            if (resultado.EsExistente)
            {
                return new ReversarAsientoRespuestaDto(
                    TipoResultado: "EXISTENTE",
                    Mensaje: "La reversión solicitada ya existía; se devuelve el asiento espejo de forma idempotente.",
                    AsientoOriginalId: asientoContableId,
                    NumeroAsientoOriginal: resultado.OriginalNumero,
                    AsientoReversion: asientoRevDto);
            }

            _logger.LogInformation(
                "Asiento {AsientoOriginalId} reversado mediante asiento espejo {AsientoReversionId} por Usuario {UsuarioId}.",
                asientoContableId, resultado.ReversionId, usuarioId);

            return new ReversarAsientoRespuestaDto(
                TipoResultado: "CREADO",
                Mensaje: "Reversión contable generada correctamente mediante asiento espejo.",
                AsientoOriginalId: asientoContableId,
                NumeroAsientoOriginal: resultado.OriginalNumero,
                AsientoReversion: asientoRevDto);
        }
        catch (DbUpdateException ex) when (EsErrorDuplicadoUnico(ex))
        {
            var existente = await _context.AsientoContable
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Habilitado && r.AsientoReversadoId == asientoContableId, cancellationToken);
            if (existente is not null)
            {
                var origNumero = await _context.AsientoContable.AsNoTracking()
                    .Where(a => a.AsientoContableId == asientoContableId)
                    .Select(a => a.NumeroAsiento)
                    .FirstAsync(cancellationToken);
                var glosaEsp = ConstruirGlosaReversion(origNumero, motivoLimpio);
                if (EsMismaSolicitudReversion(existente, dto.FechaReversion, dto.PeriodoReversionId, glosaEsp))
                {
                    var dtoExistente = (await _daAsientoContable.ObtenerPorIdAsync(existente.AsientoContableId, cancellationToken))!;
                    return new ReversarAsientoRespuestaDto(
                        TipoResultado: "EXISTENTE",
                        Mensaje: "La reversión solicitada ya existía; se devuelve el asiento espejo de forma idempotente.",
                        AsientoOriginalId: asientoContableId,
                        NumeroAsientoOriginal: origNumero,
                        AsientoReversion: dtoExistente);
                }
            }

            throw new AsientoContableException(
                TipoErrorAsientoContable.Conflicto,
                "El asiento contable ya fue reversado concurrentemente por otra solicitud.");
        }
    }

    // =========================================================
    // VALIDACIONES Y HELPERS PRIVADOS
    // =========================================================

    private static (string TipoOp, string Glosa, string MonedaCodigo) ValidarDatosCabecera(
        string? tipoOperacion,
        string? glosa,
        string? monedaCodigo)
    {
        var tipo = (tipoOperacion ?? string.Empty).Trim().ToUpperInvariant();
        if (tipo is not (TipoAsientoManual or TipoAjusteContable))
        {
            throw new AsientoContableException(
                TipoErrorAsientoContable.DatosInvalidos,
                "TipoOperacionCodigo solo admite ASIENTO_MANUAL o AJUSTE_CONTABLE.");
        }

        var glosaLimpia = string.Join(" ", (glosa ?? string.Empty).Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (string.IsNullOrWhiteSpace(glosaLimpia))
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "La glosa del asiento contable es obligatoria.");
        if (glosaLimpia.Length > 500)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "La glosa del asiento contable no puede exceder los 500 caracteres.");

        var moneda = (monedaCodigo ?? string.Empty).Trim().ToUpperInvariant();
        if (moneda.Length != 3)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El código de moneda debe tener exactamente 3 caracteres.");

        return (tipo, glosaLimpia, moneda);
    }

    private sealed record ResultadoValidacionContable(
        int PeriodoContableId,
        decimal TipoCambioEfectivo,
        decimal TotalDebe,
        decimal TotalHaber,
        List<AsientoContableDetalle> LineasConstruidas);

    private async Task<ResultadoValidacionContable> ValidarReglasContablesYAlcanceAsync(
        string tipoOperacion,
        DateOnly fechaContable,
        string monedaCodigo,
        decimal? tipoCambioSolicitado,
        int? sucursalCabeceraId,
        List<LineaAsientoManualDto> lineas,
        CancellationToken cancellationToken)
    {
        if (lineas is null || lineas.Count < 2)
        {
            throw new AsientoContableException(
                TipoErrorAsientoContable.DatosInvalidos,
                $"Un {tipoOperacion} requiere al menos 2 líneas de detalle.");
        }

        // Alcance territorial de sucursal
        if (sucursalCabeceraId.HasValue)
        {
            var sucursalActiva = await _context.Sucursal.AsNoTracking()
                .AnyAsync(s => s.Id == sucursalCabeceraId.Value && s.Activo && s.Habilitado, cancellationToken);
            if (!sucursalActiva)
                throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"La sucursal {sucursalCabeceraId.Value} no existe o está inactiva.");

            await ValidarOperacionSucursalAsync(sucursalCabeceraId.Value, cancellationToken);
        }
        else
        {
            var alcance = await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
            if (!alcance.AlcanceGlobalOperacion && alcance.SucursalesOperacionIds.Count == 0)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.NoAutorizado,
                    "No tiene sucursales autorizadas para registrar asientos contables.");
            }
            if (!alcance.AlcanceGlobalOperacion && alcance.SucursalesOperacionIds.Count > 0)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.DatosInvalidos,
                    "Debe especificar una SucursalId dentro de su alcance autorizado.");
            }
        }

        var sucursalesLineasIds = lineas
            .Where(l => l.SucursalId.HasValue)
            .Select(l => l.SucursalId!.Value)
            .Distinct()
            .ToList();
        foreach (var sid in sucursalesLineasIds)
        {
            var existeSuc = await _context.Sucursal.AsNoTracking()
                .AnyAsync(s => s.Id == sid && s.Activo && s.Habilitado, cancellationToken);
            if (!existeSuc)
                throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"La sucursal {sid} de la línea no existe o está inactiva.");

            await ValidarOperacionSucursalAsync(sid, cancellationToken);
        }

        // Período contable abierto
        var periodo = await _context.PeriodoContable.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Habilitado && p.Anio == fechaContable.Year && p.Mes == fechaContable.Month, cancellationToken);

        if (periodo is null || periodo.Estado != EstadoPeriodoContable.Abierto)
        {
            throw new AsientoContableException(
                TipoErrorAsientoContable.NoProcesable,
                $"El período contable {fechaContable:yyyy-MM} no existe o se encuentra cerrado.");
        }

        // Moneda y tipo de cambio
        var moneda = await _context.Moneda.AsNoTracking()
            .FirstOrDefaultAsync(m => m.MonedaCodigo == monedaCodigo && m.Habilitada, cancellationToken)
            ?? throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"La moneda '{monedaCodigo}' no existe o no está habilitada.");

        decimal tipoCambioEfectivo;
        if (!string.Equals(moneda.MonedaCodigo, "PEN", StringComparison.OrdinalIgnoreCase) && !moneda.EsMonedaBase)
        {
            if (!tipoCambioSolicitado.HasValue || tipoCambioSolicitado.Value <= 0m)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.NoProcesable,
                    $"Debe especificar un tipo de cambio mayor que cero para la moneda '{monedaCodigo}'.");
            }
            tipoCambioEfectivo = decimal.Round(tipoCambioSolicitado.Value, 6);
        }
        else
        {
            tipoCambioEfectivo = tipoCambioSolicitado ?? 1m;
            if (tipoCambioEfectivo <= 0m)
            {
                throw new AsientoContableException(
                    TipoErrorAsientoContable.DatosInvalidos,
                    "El tipo de cambio debe ser mayor que cero.");
            }
            tipoCambioEfectivo = decimal.Round(tipoCambioEfectivo, 6);
        }

        // Validación de líneas (Debe xor Haber) y cuadratura
        decimal totalDebe = 0m;
        decimal totalHaber = 0m;
        var cuentaIds = new HashSet<int>();
        var centroCostoIds = new HashSet<int>();

        for (int i = 0; i < lineas.Count; i++)
        {
            var l = lineas[i];
            int fila = i + 1;
            var debe = decimal.Round(l.Debe, 2);
            var haber = decimal.Round(l.Haber, 2);

            if (l.CuentaContableId <= 0)
                throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, $"Línea {fila}: CuentaContableId es obligatorio.");
            if (debe < 0m || haber < 0m)
                throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, $"Línea {fila}: Debe y Haber no pueden ser negativos.");
            if ((debe > 0m && haber > 0m) || (debe == 0m && haber == 0m))
                throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, $"Línea {fila}: debe informar exactamente un monto positivo en Debe o en Haber, pero no ambos.");

            totalDebe += debe;
            totalHaber += haber;
            cuentaIds.Add(l.CuentaContableId);
            if (l.CentroCostoId.HasValue)
                centroCostoIds.Add(l.CentroCostoId.Value);
        }

        if (totalDebe <= 0m || totalHaber <= 0m || totalDebe != totalHaber)
        {
            throw new AsientoContableException(
                TipoErrorAsientoContable.NoProcesable,
                $"Asiento descuadrado: TotalDebe ({totalDebe:F2}) debe ser igual a TotalHaber ({totalHaber:F2}) y mayor que cero.");
        }

        // Validación de cuentas contables y centros de costo
        var cuentasDict = await _context.CuentaContable.AsNoTracking()
            .Where(c => cuentaIds.Contains(c.CuentaContableId))
            .ToDictionaryAsync(c => c.CuentaContableId, cancellationToken);

        var centrosExistentes = centroCostoIds.Count == 0
            ? new HashSet<int>()
            : (await _context.CentroCosto.AsNoTracking()
                .Where(cc => centroCostoIds.Contains(cc.CentroCostoId))
                .Select(cc => cc.CentroCostoId)
                .ToListAsync(cancellationToken))
                .ToHashSet();

        var detalles = new List<AsientoContableDetalle>(lineas.Count);
        for (int i = 0; i < lineas.Count; i++)
        {
            var l = lineas[i];
            int fila = i + 1;

            if (!cuentasDict.TryGetValue(l.CuentaContableId, out var cta))
                throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"Línea {fila}: la cuenta contable {l.CuentaContableId} no existe.");

            if (!cta.Habilitado || !string.Equals(cta.Estado, "ACTIVA", StringComparison.OrdinalIgnoreCase))
                throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"Línea {fila}: la cuenta contable '{cta.Codigo}' no está habilitada o activa.");

            if (!cta.PermiteMovimiento)
                throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"Línea {fila}: la cuenta contable '{cta.Codigo}' no permite movimientos.");

            if (cta.RequiereCentroCosto && !l.CentroCostoId.HasValue)
                throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"Línea {fila}: la cuenta contable '{cta.Codigo}' exige indicar un centro de costo.");

            if (l.CentroCostoId.HasValue && !centrosExistentes.Contains(l.CentroCostoId.Value))
                throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, $"Línea {fila}: el centro de costo {l.CentroCostoId.Value} no existe.");

            var refLimpia = string.IsNullOrWhiteSpace(l.Referencia)
                ? null
                : (l.Referencia.Trim().Length <= 200 ? l.Referencia.Trim() : l.Referencia.Trim()[..200]);

            detalles.Add(new AsientoContableDetalle
            {
                CuentaContableId = l.CuentaContableId,
                CentroCostoId = l.CentroCostoId,
                SucursalId = l.SucursalId ?? sucursalCabeceraId,
                Debe = decimal.Round(l.Debe, 2),
                Haber = decimal.Round(l.Haber, 2),
                Referencia = refLimpia
            });
        }

        return new ResultadoValidacionContable(periodo.PeriodoContableId, tipoCambioEfectivo, totalDebe, totalHaber, detalles);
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

    private async Task ValidarAlcanceAsientoParaReversionAsync(AsientoContable original, CancellationToken cancellationToken)
    {
        if (original.SucursalId.HasValue)
        {
            await ValidarOperacionSucursalAsync(original.SucursalId.Value, cancellationToken);
            return;
        }

        if (string.Equals(original.TipoOperacionCodigo, "PAGO_PROVEEDOR", StringComparison.Ordinal))
        {
            var sucursalPago = await _context.PagoProveedor
                .AsNoTracking()
                .Where(p => p.AsientoContableId == original.AsientoContableId && p.Habilitado)
                .SelectMany(p => _context.ProgramacionPagoDetalle
                    .Where(pd => pd.ProgramacionPagoId == p.OrdenPago.ProgramacionPagoId)
                    .Select(pd => pd.CuentaPorPagar.ComprobanteProveedor.Recepcion == null
                        ? (int?)null
                        : pd.CuentaPorPagar.ComprobanteProveedor.Recepcion.SucursalId))
                .FirstOrDefaultAsync(cancellationToken);

            if (sucursalPago.HasValue)
            {
                await ValidarOperacionSucursalAsync(sucursalPago.Value, cancellationToken);
                return;
            }
        }

        var sucursalesDetalles = original.Detalles
            .Where(d => d.SucursalId.HasValue)
            .Select(d => d.SucursalId!.Value)
            .Distinct()
            .ToList();

        if (sucursalesDetalles.Count > 0)
        {
            foreach (var sid in sucursalesDetalles)
                await ValidarOperacionSucursalAsync(sid, cancellationToken);
            return;
        }

        var alcance = await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
        if (!alcance.AlcanceGlobalOperacion)
        {
            throw new AsientoContableException(
                TipoErrorAsientoContable.NoAutorizado,
                "No tiene alcance global para reversar un asiento corporativo sin sucursal asignada.");
        }
    }

    private async Task<IDbContextTransaction?> IniciarTransaccionSiRelacionalAsync(CancellationToken cancellationToken)
    {
        if (!_context.Database.IsRelational())
            return null;
        return await _context.Database.BeginTransactionAsync(cancellationToken);
    }

    private byte[] NuevoRowVersionSiEnMemoria() =>
        _context.Database.IsRelational() ? [] : [1, 0, 0, 0, 0, 0, 0, 1];

    private void AvanzarRowVersionSiEnMemoria(AsientoContable asiento)
    {
        if (_context.Database.IsRelational()) return;
        var copia = asiento.RowVersion is { Length: > 0 } ? asiento.RowVersion.ToArray() : new byte[] { 1, 0, 0, 0, 0, 0, 0, 1 };
        unchecked { copia[^1]++; }
        asiento.RowVersion = copia;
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

    private static string ConstruirGlosaReversion(string numeroOriginal, string motivo)
    {
        var texto = $"REVERSIÓN DE {numeroOriginal} - {motivo}";
        return texto.Length <= 500 ? texto : texto[..500];
    }

    private static bool EsMismaSolicitudReversion(
        AsientoContable existente,
        DateOnly fechaReversion,
        int periodoReversionId,
        string glosaEsperada) =>
        existente.FechaContable == fechaReversion
        && existente.PeriodoContableId == periodoReversionId
        && string.Equals(existente.Glosa, glosaEsperada, StringComparison.OrdinalIgnoreCase);

    private static bool EsErrorDuplicadoUnico(DbUpdateException ex)
    {
        if (ex.GetBaseException() is SqlException { Number: 2601 or 2627 })
            return true;
        var msg = ex.InnerException?.Message ?? ex.Message;
        return msg.Contains("UNIQUE constraint failed", StringComparison.OrdinalIgnoreCase);
    }
}

using System.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Enums;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;

public sealed class DAParametrizacionContable
{
    private const string PagoProveedor = "PAGO_PROVEEDOR";
    private readonly ApplicationDbContext _context;

    public DAParametrizacionContable(ApplicationDbContext context) => _context = context;

    public async Task<List<ParametrizacionContableDto>> ListarAsync(CancellationToken cancellationToken = default) =>
        await _context.ParametrizacionContable.AsNoTracking().OrderBy(x => x.TipoOperacionCodigo).ThenBy(x => x.MonedaCodigo).ThenBy(x => x.FechaInicio)
            .Select(x => Proyectar(x)).ToListAsync(cancellationToken);

    public async Task<ParametrizacionContableDto?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken = default) =>
        await _context.ParametrizacionContable.AsNoTracking().Where(x => x.ParametrizacionContableId == id)
            .Select(x => Proyectar(x)).SingleOrDefaultAsync(cancellationToken);

    public async Task<ParametrizacionContableDto> CrearAsync(ParametrizacionContableCrearDto dto, int usuarioId, CancellationToken cancellationToken = default)
    {
        var strategy = _context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            _context.ChangeTracker.Clear();
            await using var tx = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var valores = await ValidarAsync(dto, null, cancellationToken);
            await ValidarSolapamientoAsync(valores.Operacion, valores.Moneda, valores.FechaInicio, valores.FechaFin, null, cancellationToken);

            var ahora = DateTime.UtcNow;
            var entity = new ParametrizacionContable
            {
                TipoOperacionCodigo = valores.Operacion,
                TipoMovimientoCodigo = valores.Movimiento,
                CuentaDebeId = valores.CuentaDebeId,
                CuentaHaberId = valores.CuentaHaberId,
                CentroCostoId = valores.CentroCostoId,
                MonedaCodigo = valores.Moneda,
                FechaInicio = valores.FechaInicio,
                FechaFin = valores.FechaFin,
                Habilitado = true,
                FechaCreacion = ahora,
                CreadoPorUsuarioId = usuarioId
            };
            _context.ParametrizacionContable.Add(entity);
            await GuardarAsync(cancellationToken);
            var creada = await ObtenerPorIdAsync(entity.ParametrizacionContableId, cancellationToken)
                ?? throw new InvalidOperationException("No fue posible recuperar la parametrización contable creada.");
            await tx.CommitAsync(cancellationToken);
            return creada;
        });
    }

    public async Task<ParametrizacionContableDto> ActualizarAsync(int id, ParametrizacionContableEditarDto dto, int usuarioId, CancellationToken cancellationToken = default)
    {
        var rowVersion = RowVersionContabilidad.Decodificar(dto.RowVersion);
        var strategy = _context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            _context.ChangeTracker.Clear();
            await using var tx = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var entity = await _context.ParametrizacionContable.FirstOrDefaultAsync(x => x.ParametrizacionContableId == id, cancellationToken)
                ?? throw Error(TipoErrorContabilidadMantenimiento.NoEncontrado, "La parametrización contable no existe.");
            RowVersionContabilidad.Validar(entity.RowVersion, rowVersion, "La parametrización contable cambió. Recargue los datos.");
            var valores = await ValidarAsync(dto, id, cancellationToken);
            if (entity.Habilitado)
                await ValidarSolapamientoAsync(valores.Operacion, valores.Moneda, valores.FechaInicio, valores.FechaFin, id, cancellationToken);

            Aplicar(entity, valores);
            entity.FechaModificacion = DateTime.UtcNow;
            entity.ModificadoPorUsuarioId = usuarioId;
            _context.Entry(entity).Property(x => x.RowVersion).OriginalValue = rowVersion;
            await GuardarAsync(cancellationToken);
            var actualizada = await ObtenerPorIdAsync(id, cancellationToken)
                ?? throw Error(TipoErrorContabilidadMantenimiento.NoEncontrado, "La parametrización contable no existe.");
            await tx.CommitAsync(cancellationToken);
            return actualizada;
        });
    }

    public async Task<ParametrizacionContableDto> CambiarEstadoAsync(int id, EstadoMaestroContableDto dto, int usuarioId, CancellationToken cancellationToken = default)
    {
        var rowVersion = RowVersionContabilidad.Decodificar(dto.RowVersion);
        var strategy = _context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            _context.ChangeTracker.Clear();
            await using var tx = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var entity = await _context.ParametrizacionContable.FirstOrDefaultAsync(x => x.ParametrizacionContableId == id, cancellationToken)
                ?? throw Error(TipoErrorContabilidadMantenimiento.NoEncontrado, "La parametrización contable no existe.");
            RowVersionContabilidad.Validar(entity.RowVersion, rowVersion, "La parametrización contable cambió. Recargue los datos.");
            if (entity.Habilitado == dto.Habilitado)
                throw Error(TipoErrorContabilidadMantenimiento.DatosInvalidos, "La parametrización ya tiene el estado solicitado.");

            if (dto.Habilitado)
            {
                var input = new ParametrizacionContableCrearDto
                {
                    TipoOperacionCodigo = entity.TipoOperacionCodigo,
                    TipoMovimientoCodigo = entity.TipoMovimientoCodigo,
                    CuentaDebeId = entity.CuentaDebeId,
                    CuentaHaberId = entity.CuentaHaberId,
                    CentroCostoId = entity.CentroCostoId,
                    MonedaCodigo = entity.MonedaCodigo ?? string.Empty,
                    FechaInicio = entity.FechaInicio,
                    FechaFin = entity.FechaFin
                };
                var valores = await ValidarAsync(input, id, cancellationToken);
                await ValidarSolapamientoAsync(valores.Operacion, valores.Moneda, valores.FechaInicio, valores.FechaFin, id, cancellationToken);
            }
            else
            {
                var usadaPorAsientoContabilizado = await _context.AsientoContable.AnyAsync(a =>
                    a.Habilitado && a.TipoOperacionCodigo == entity.TipoOperacionCodigo &&
                    a.Estado == EstadoAsientoContable.Contabilizado && a.FechaContable >= entity.FechaInicio &&
                    (!entity.FechaFin.HasValue || a.FechaContable <= entity.FechaFin.Value) &&
                    a.Detalles.Any(d => d.CuentaContableId == entity.CuentaDebeId || d.CuentaContableId == entity.CuentaHaberId),
                    cancellationToken);
                if (usadaPorAsientoContabilizado)
                    throw Error(TipoErrorContabilidadMantenimiento.Conflicto, "No se puede desactivar una parametrización respaldada por un asiento contabilizado.");
            }

            entity.Habilitado = dto.Habilitado;
            entity.FechaModificacion = DateTime.UtcNow;
            entity.ModificadoPorUsuarioId = usuarioId;
            _context.Entry(entity).Property(x => x.RowVersion).OriginalValue = rowVersion;
            await GuardarAsync(cancellationToken);
            var actualizada = await ObtenerPorIdAsync(id, cancellationToken)
                ?? throw Error(TipoErrorContabilidadMantenimiento.NoEncontrado, "La parametrización contable no existe.");
            await tx.CommitAsync(cancellationToken);
            return actualizada;
        });
    }

    private async Task<(string Operacion, string? Movimiento, int CuentaDebeId, int CuentaHaberId, int? CentroCostoId, string Moneda, DateOnly FechaInicio, DateOnly? FechaFin)> ValidarAsync(
        ParametrizacionContableCrearDto dto, int? excluirId, CancellationToken cancellationToken)
    {
        var operacion = (dto.TipoOperacionCodigo ?? string.Empty).Trim().ToUpperInvariant();
        var movimiento = string.IsNullOrWhiteSpace(dto.TipoMovimientoCodigo) ? null : dto.TipoMovimientoCodigo.Trim().ToUpperInvariant();
        var moneda = (dto.MonedaCodigo ?? string.Empty).Trim().ToUpperInvariant();
        if (operacion != PagoProveedor || movimiento is not null)
            throw Error(TipoErrorContabilidadMantenimiento.DatosInvalidos, "Solo se admite PAGO_PROVEEDOR sin tipo de movimiento.");
        if (dto.CuentaDebeId <= 0 || dto.CuentaHaberId <= 0 || dto.CuentaDebeId == dto.CuentaHaberId ||
            dto.FechaInicio == default || (dto.FechaFin.HasValue && dto.FechaFin.Value < dto.FechaInicio) ||
            moneda.Length != 3 || (dto.CentroCostoId.HasValue && dto.CentroCostoId <= 0))
            throw Error(TipoErrorContabilidadMantenimiento.DatosInvalidos, "Los datos de vigencia, cuentas, centro de costo o moneda no son válidos.");

        var debe = await _context.CuentaContable.AsNoTracking().FirstOrDefaultAsync(x => x.CuentaContableId == dto.CuentaDebeId, cancellationToken)
            ?? throw Error(TipoErrorContabilidadMantenimiento.NoEncontrado, "La cuenta Debe no existe.");
        var haber = await _context.CuentaContable.AsNoTracking().FirstOrDefaultAsync(x => x.CuentaContableId == dto.CuentaHaberId, cancellationToken)
            ?? throw Error(TipoErrorContabilidadMantenimiento.NoEncontrado, "La cuenta Haber no existe.");
        DACuentaContable.ValidarNaturalezaUso(debe, acreedora: true, "Debe (Cuentas por Pagar)");
        DACuentaContable.ValidarNaturalezaUso(haber, acreedora: false, "Haber (Banco)");

        var monedaExistente = await _context.Moneda.AsNoTracking().AnyAsync(x => x.MonedaCodigo == moneda && x.Habilitada, cancellationToken);
        if (!monedaExistente)
            throw Error(TipoErrorContabilidadMantenimiento.Inactivo, "La moneda no existe o está deshabilitada.");
        if (dto.CentroCostoId.HasValue && !await _context.CentroCosto.AsNoTracking().AnyAsync(x => x.CentroCostoId == dto.CentroCostoId.Value, cancellationToken))
            throw Error(TipoErrorContabilidadMantenimiento.NoEncontrado, "El centro de costo no existe.");

        return (operacion, movimiento, dto.CuentaDebeId, dto.CuentaHaberId, dto.CentroCostoId, moneda, dto.FechaInicio, dto.FechaFin);
    }

    private async Task ValidarSolapamientoAsync(string operacion, string moneda, DateOnly desde, DateOnly? hasta, int? excluirId, CancellationToken cancellationToken)
    {
        var limite = hasta ?? DateOnly.MaxValue;
        var solapada = await _context.ParametrizacionContable.AnyAsync(p => p.Habilitado &&
            p.TipoOperacionCodigo == operacion && p.TipoMovimientoCodigo == null && p.MonedaCodigo == moneda &&
            (!excluirId.HasValue || p.ParametrizacionContableId != excluirId.Value) &&
            p.FechaInicio <= limite && (!p.FechaFin.HasValue || p.FechaFin.Value >= desde), cancellationToken);
        if (solapada)
            throw Error(TipoErrorContabilidadMantenimiento.Conflicto, "La vigencia se superpone con otra parametrización activa para la operación y moneda.");
    }

    private static void Aplicar(ParametrizacionContable entity, (string Operacion, string? Movimiento, int CuentaDebeId, int CuentaHaberId, int? CentroCostoId, string Moneda, DateOnly FechaInicio, DateOnly? FechaFin) v)
    {
        entity.TipoOperacionCodigo = v.Operacion;
        entity.TipoMovimientoCodigo = v.Movimiento;
        entity.CuentaDebeId = v.CuentaDebeId;
        entity.CuentaHaberId = v.CuentaHaberId;
        entity.CentroCostoId = v.CentroCostoId;
        entity.MonedaCodigo = v.Moneda;
        entity.FechaInicio = v.FechaInicio;
        entity.FechaFin = v.FechaFin;
    }

    private static ParametrizacionContableDto Proyectar(ParametrizacionContable x) => new(
        x.ParametrizacionContableId, x.TipoOperacionCodigo, x.TipoMovimientoCodigo, x.CuentaDebeId, x.CuentaHaberId,
        x.CentroCostoId, x.MonedaCodigo ?? string.Empty, x.FechaInicio, x.FechaFin, x.Habilitado, Convert.ToBase64String(x.RowVersion));

    private async Task GuardarAsync(CancellationToken cancellationToken)
    {
        try { await _context.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateConcurrencyException)
        {
            throw Error(TipoErrorContabilidadMantenimiento.Conflicto, "La parametrización contable cambió concurrentemente. Recargue los datos.");
        }
        catch (DbUpdateException ex) when (ex.GetBaseException() is SqlException { Number: 2601 or 2627 })
        {
            throw Error(TipoErrorContabilidadMantenimiento.Conflicto, "Existe una parametrización duplicada.");
        }
    }

    private static ContabilidadMantenimientoException Error(TipoErrorContabilidadMantenimiento tipo, string mensaje) => new(tipo, mensaje);
}

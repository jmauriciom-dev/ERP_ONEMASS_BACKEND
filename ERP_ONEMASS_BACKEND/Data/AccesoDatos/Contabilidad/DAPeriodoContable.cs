using System.Data;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Enums;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;

public sealed class DAPeriodoContable
{
    private readonly ApplicationDbContext _context;

    public DAPeriodoContable(ApplicationDbContext context) => _context = context;

    public async Task<List<PeriodoContableDto>> ListarAsync(CancellationToken cancellationToken = default) =>
        await _context.PeriodoContable.AsNoTracking().OrderByDescending(x => x.Anio).ThenByDescending(x => x.Mes)
            .Select(x => Proyectar(x)).ToListAsync(cancellationToken);

    public async Task<PeriodoContableDto?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken = default) =>
        await _context.PeriodoContable.AsNoTracking().Where(x => x.PeriodoContableId == id)
            .Select(x => Proyectar(x)).SingleOrDefaultAsync(cancellationToken);

    public async Task<PeriodoContableDto> CrearAsync(PeriodoContableCrearDto dto, int usuarioId, CancellationToken cancellationToken = default)
    {
        ValidarAnioMes(dto.Anio, dto.Mes);
        if (!TryParseEstado(dto.Estado, out var estado) || estado != EstadoPeriodoContable.Abierto)
            throw Error(TipoErrorContabilidadMantenimiento.DatosInvalidos, "Un período nuevo debe crearse en estado Abierto; el cierre se realiza mediante PATCH explícito.");
        if (await _context.PeriodoContable.AnyAsync(x => x.Anio == dto.Anio && x.Mes == dto.Mes, cancellationToken))
            throw Error(TipoErrorContabilidadMantenimiento.Conflicto, "Ya existe un período contable para ese año y mes.");

        var periodo = new PeriodoContable
        {
            Anio = dto.Anio,
            Mes = dto.Mes,
            Estado = EstadoPeriodoContable.Abierto,
            Habilitado = true,
            FechaCreacion = DateTime.UtcNow,
            CreadoPorUsuarioId = usuarioId
        };
        _context.PeriodoContable.Add(periodo);
        await GuardarAsync(cancellationToken);
        return (await ObtenerPorIdAsync(periodo.PeriodoContableId, cancellationToken))!;
    }

    public async Task<PeriodoContableDto> CambiarEstadoAsync(int id, PeriodoContableEstadoDto dto, int usuarioId, CancellationToken cancellationToken = default)
    {
        var solicitado = RowVersionContabilidad.Decodificar(dto.RowVersion);
        if (!TryParseEstado(dto.Estado, out var nuevoEstado))
            throw Error(TipoErrorContabilidadMantenimiento.DatosInvalidos, "El estado debe ser Abierto o Cerrado.");

        var periodo = await _context.PeriodoContable.FirstOrDefaultAsync(x => x.PeriodoContableId == id, cancellationToken)
            ?? throw Error(TipoErrorContabilidadMantenimiento.NoEncontrado, "El período contable no existe.");
        RowVersionContabilidad.Validar(periodo.RowVersion, solicitado, "El período contable cambió. Recargue los datos.");
        if (!periodo.Habilitado)
            throw Error(TipoErrorContabilidadMantenimiento.Inactivo, "El período contable está deshabilitado.");
        if (periodo.Estado == nuevoEstado)
            throw Error(TipoErrorContabilidadMantenimiento.DatosInvalidos, "El período ya tiene el estado solicitado; no se realizó ningún cambio.");

        var ahora = DateTimeOffset.UtcNow;
        if (nuevoEstado == EstadoPeriodoContable.Cerrado)
        {
            var tieneAsientosPendientes = await _context.AsientoContable.AnyAsync(a =>
                a.Habilitado && a.FechaContable.Year == periodo.Anio && a.FechaContable.Month == periodo.Mes &&
                a.Estado != EstadoAsientoContable.Contabilizado && a.Estado != EstadoAsientoContable.Anulado,
                cancellationToken);
            if (tieneAsientosPendientes)
                throw Error(TipoErrorContabilidadMantenimiento.Conflicto, "No se puede cerrar el período mientras tenga asientos pendientes de contabilizar o resolver.");

            periodo.FechaCierre = ahora;
            periodo.CerradoPorUsuarioId = usuarioId;
        }
        else
        {
            periodo.FechaReapertura = ahora;
            periodo.ReabiertoPorUsuarioId = usuarioId;
        }

        periodo.Estado = nuevoEstado;
        periodo.FechaModificacion = ahora.UtcDateTime;
        periodo.ModificadoPorUsuarioId = usuarioId;
        _context.Entry(periodo).Property(x => x.RowVersion).OriginalValue = solicitado;
        await GuardarAsync(cancellationToken);
        return (await ObtenerPorIdAsync(id, cancellationToken))!;
    }

    private static void ValidarAnioMes(int anio, int mes)
    {
        if (anio is < 2000 or > 2100 || mes is < 1 or > 12)
            throw Error(TipoErrorContabilidadMantenimiento.DatosInvalidos, "El año debe estar entre 2000 y 2100 y el mes entre 1 y 12.");
    }

    private static bool TryParseEstado(string? estado, out EstadoPeriodoContable valor) =>
        Enum.TryParse(estado?.Trim(), true, out valor) && Enum.IsDefined(valor);

    private static PeriodoContableDto Proyectar(PeriodoContable x) => new(
        x.PeriodoContableId, x.Anio, x.Mes, x.Estado.ToString(), x.FechaCierre, x.CerradoPorUsuarioId,
        x.FechaReapertura, x.ReabiertoPorUsuarioId, x.Habilitado, Convert.ToBase64String(x.RowVersion));

    private async Task GuardarAsync(CancellationToken cancellationToken)
    {
        try { await _context.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateConcurrencyException)
        {
            throw Error(TipoErrorContabilidadMantenimiento.Conflicto, "El período contable cambió concurrentemente. Recargue los datos.");
        }
        catch (DbUpdateException ex) when (ex.GetBaseException() is SqlException { Number: 2601 or 2627 })
        {
            throw Error(TipoErrorContabilidadMantenimiento.Conflicto, "Ya existe un período contable para ese año y mes.");
        }
    }

    private static ContabilidadMantenimientoException Error(TipoErrorContabilidadMantenimiento tipo, string mensaje) => new(tipo, mensaje);
}

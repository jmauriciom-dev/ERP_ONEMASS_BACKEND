using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Enums;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros;

public sealed class DACuentaContable
{
    private static readonly string[] NaturalezasAcreedoras = ["ACREEDORA", "A", "PASIVO"];
    private static readonly string[] NaturalezasDeudoras = ["DEUDORA", "D", "ACTIVO"];
    private readonly ApplicationDbContext _context;

    public DACuentaContable(ApplicationDbContext context) => _context = context;

    public async Task<List<CuentaContableDto>> ListarAsync(CancellationToken cancellationToken = default) =>
        await _context.CuentaContable.AsNoTracking().OrderBy(x => x.Codigo)
            .Select(x => Proyectar(x)).ToListAsync(cancellationToken);

    public async Task<CuentaContableDto?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken = default) =>
        await _context.CuentaContable.AsNoTracking().Where(x => x.CuentaContableId == id)
            .Select(x => Proyectar(x)).SingleOrDefaultAsync(cancellationToken);

    public async Task<CuentaContableDto> CrearAsync(CuentaContableCrearDto dto, int usuarioId, CancellationToken cancellationToken = default)
    {
        var codigo = (dto.Codigo ?? string.Empty).Trim();
        var nombre = (dto.Nombre ?? string.Empty).Trim();
        var naturaleza = NormalizarNaturaleza(dto.NaturalezaCodigo);
        ValidarDatos(codigo, nombre, naturaleza);
        if (await _context.CuentaContable.AnyAsync(x => x.Codigo == codigo, cancellationToken))
            throw Error(TipoErrorContabilidadMantenimiento.Conflicto, "El código de cuenta contable ya está registrado.");

        var ahora = DateTime.UtcNow;
        var cuenta = new CuentaContable
        {
            Codigo = codigo,
            Nombre = nombre,
            NaturalezaCodigo = naturaleza,
            PermiteMovimiento = dto.PermiteMovimiento,
            Habilitado = true,
            FechaCreacion = ahora,
            CreadoPorUsuarioId = usuarioId
        };
        _context.CuentaContable.Add(cuenta);
        await GuardarAsync(cancellationToken);
        return (await ObtenerPorIdAsync(cuenta.CuentaContableId, cancellationToken))!;
    }

    public async Task<CuentaContableDto> ActualizarAsync(int id, CuentaContableEditarDto dto, int usuarioId, CancellationToken cancellationToken = default)
    {
        var rowVersion = RowVersionContabilidad.Decodificar(dto.RowVersion);
        var cuenta = await _context.CuentaContable.FirstOrDefaultAsync(x => x.CuentaContableId == id, cancellationToken)
            ?? throw Error(TipoErrorContabilidadMantenimiento.NoEncontrado, "La cuenta contable no existe.");
        RowVersionContabilidad.Validar(cuenta.RowVersion, rowVersion, "La cuenta contable cambió. Recargue los datos.");

        var codigo = (dto.Codigo ?? string.Empty).Trim();
        var nombre = (dto.Nombre ?? string.Empty).Trim();
        var naturaleza = NormalizarNaturaleza(dto.NaturalezaCodigo);
        ValidarDatos(codigo, nombre, naturaleza);
        if (await _context.CuentaContable.AnyAsync(x => x.CuentaContableId != id && x.Codigo == codigo, cancellationToken))
            throw Error(TipoErrorContabilidadMantenimiento.Conflicto, "El código de cuenta contable ya está registrado.");
        if (cuenta.Habilitado && (naturaleza != NormalizarNaturaleza(cuenta.NaturalezaCodigo) || dto.PermiteMovimiento != cuenta.PermiteMovimiento))
        {
            var tieneVinculos = await _context.CuentaBancaria.AnyAsync(c => c.Habilitado && c.CuentaContableId == id, cancellationToken) ||
                await _context.ParametrizacionContable.AnyAsync(p => p.Habilitado && (p.CuentaDebeId == id || p.CuentaHaberId == id), cancellationToken) ||
                await _context.AsientoContableDetalle.AnyAsync(d => d.CuentaContableId == id && d.AsientoContable.Estado == EstadoAsientoContable.Contabilizado, cancellationToken);
            if (tieneVinculos && (!dto.PermiteMovimiento || naturaleza != NormalizarNaturaleza(cuenta.NaturalezaCodigo)))
                throw Error(TipoErrorContabilidadMantenimiento.Incompatible, "No se puede cambiar la naturaleza o permiso de movimiento de una cuenta utilizada por operaciones financieras.");
        }

        cuenta.Codigo = codigo;
        cuenta.Nombre = nombre;
        cuenta.NaturalezaCodigo = naturaleza;
        cuenta.PermiteMovimiento = dto.PermiteMovimiento;
        MarcarModificacion(cuenta, usuarioId, rowVersion);
        await GuardarAsync(cancellationToken);
        return (await ObtenerPorIdAsync(id, cancellationToken))!;
    }

    public async Task<CuentaContableDto> CambiarEstadoAsync(int id, EstadoMaestroContableDto dto, int usuarioId, CancellationToken cancellationToken = default)
    {
        var rowVersion = RowVersionContabilidad.Decodificar(dto.RowVersion);
        var cuenta = await _context.CuentaContable.FirstOrDefaultAsync(x => x.CuentaContableId == id, cancellationToken)
            ?? throw Error(TipoErrorContabilidadMantenimiento.NoEncontrado, "La cuenta contable no existe.");
        RowVersionContabilidad.Validar(cuenta.RowVersion, rowVersion, "La cuenta contable cambió. Recargue los datos.");

        if (!dto.Habilitado && cuenta.Habilitado)
        {
            var enUsoPorParametrizacion = await _context.ParametrizacionContable.AnyAsync(p => p.Habilitado &&
                (p.CuentaDebeId == id || p.CuentaHaberId == id), cancellationToken);
            var enUsoPorBanco = await _context.CuentaBancaria.AnyAsync(c => c.Habilitado && c.CuentaContableId == id, cancellationToken);
            var enAsientoContabilizado = await _context.AsientoContableDetalle.AnyAsync(d =>
                d.CuentaContableId == id && d.AsientoContable.Estado == EstadoAsientoContable.Contabilizado && d.AsientoContable.Habilitado,
                cancellationToken);
            if (enUsoPorParametrizacion || enUsoPorBanco || enAsientoContabilizado)
                throw Error(TipoErrorContabilidadMantenimiento.Conflicto, "La cuenta está en uso por parametrizaciones vigentes, cuentas bancarias o asientos contabilizados.");
        }

        cuenta.Habilitado = dto.Habilitado;
        MarcarModificacion(cuenta, usuarioId, rowVersion);
        await GuardarAsync(cancellationToken);
        return (await ObtenerPorIdAsync(id, cancellationToken))!;
    }

    internal static string NormalizarNaturaleza(string? valor) => (valor ?? string.Empty).Trim().ToUpperInvariant();

    internal static void ValidarDatos(string codigo, string nombre, string naturaleza)
    {
        if (string.IsNullOrWhiteSpace(codigo) || codigo.Length > 20 || string.IsNullOrWhiteSpace(nombre) || nombre.Length > 200)
            throw Error(TipoErrorContabilidadMantenimiento.DatosInvalidos, "Código y nombre son obligatorios y deben respetar sus longitudes máximas.");
        if (codigo.Any(char.IsControl) || nombre.Any(char.IsControl))
            throw Error(TipoErrorContabilidadMantenimiento.DatosInvalidos, "Código o nombre contienen caracteres no permitidos.");
        if (!NaturalezasAcreedoras.Concat(NaturalezasDeudoras).Contains(naturaleza, StringComparer.Ordinal))
            throw Error(TipoErrorContabilidadMantenimiento.DatosInvalidos, "La naturaleza debe ser ACREEDORA, A, PASIVO, DEUDORA, D o ACTIVO.");
    }

    internal static void ValidarNaturalezaUso(CuentaContable cuenta, bool acreedora, string etiqueta)
    {
        if (!cuenta.Habilitado)
            throw Error(TipoErrorContabilidadMantenimiento.Inactivo, $"La cuenta {etiqueta} está deshabilitada.");
        if (!cuenta.PermiteMovimiento)
            throw Error(TipoErrorContabilidadMantenimiento.Incompatible, $"La cuenta {etiqueta} no permite movimientos.");
        var permitidas = acreedora ? NaturalezasAcreedoras : NaturalezasDeudoras;
        if (!permitidas.Contains(NormalizarNaturaleza(cuenta.NaturalezaCodigo), StringComparer.Ordinal))
            throw Error(TipoErrorContabilidadMantenimiento.Incompatible, $"La naturaleza de la cuenta {etiqueta} no es compatible.");
    }

    private static CuentaContableDto Proyectar(CuentaContable x) => new(
        x.CuentaContableId, x.Codigo, x.Nombre, x.NaturalezaCodigo, x.PermiteMovimiento, x.Habilitado,
        Convert.ToBase64String(x.RowVersion));

    private void MarcarModificacion(CuentaContable cuenta, int usuarioId, byte[] rowVersion)
    {
        cuenta.FechaModificacion = DateTime.UtcNow;
        cuenta.ModificadoPorUsuarioId = usuarioId;
        _context.Entry(cuenta).Property(x => x.RowVersion).OriginalValue = rowVersion;
    }

    private async Task GuardarAsync(CancellationToken cancellationToken)
    {
        try { await _context.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateConcurrencyException)
        {
            throw Error(TipoErrorContabilidadMantenimiento.Conflicto, "La cuenta contable cambió concurrentemente. Recargue los datos.");
        }
        catch (DbUpdateException ex) when (ex.GetBaseException() is SqlException { Number: 2601 or 2627 })
        {
            throw Error(TipoErrorContabilidadMantenimiento.Conflicto, "El código de cuenta contable ya está registrado.");
        }
    }

    private static ContabilidadMantenimientoException Error(TipoErrorContabilidadMantenimiento tipo, string mensaje) => new(tipo, mensaje);
}

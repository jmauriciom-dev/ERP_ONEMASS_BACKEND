using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Servicios.Tesoreria;

public enum TipoErrorTesoreria
{
    DatosInvalidos,
    NoEncontrado,
    NoAutorizado,
    Conflicto,
    NoProcesable
}

public sealed class TesoreriaOperacionException : Exception
{
    public TipoErrorTesoreria Tipo { get; }

    public TesoreriaOperacionException(TipoErrorTesoreria tipo, string mensaje)
        : base(mensaje)
    {
        Tipo = tipo;
    }
}

internal static class TesoreriaValidacionHelper
{
    public static readonly string[] MediosBancarios = ["TRANSFERENCIA", "DEPOSITO", "CHEQUE", "TARJETA"];

    public static byte[] DecodificarRowVersion(string? base64, string campo)
    {
        if (string.IsNullOrWhiteSpace(base64))
            throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, $"El campo {campo} es obligatorio.");
        try
        {
            var bytes = Convert.FromBase64String(base64.Trim());
            if (bytes.Length == 0)
                throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, $"El campo {campo} es inválido.");
            return bytes;
        }
        catch (FormatException)
        {
            throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, $"El campo {campo} debe estar en formato Base64 válido.");
        }
    }

    public static void ValidarRowVersion(byte[] actual, byte[] solicitado, string mensaje)
    {
        if (actual is { Length: > 0 } && !actual.SequenceEqual(solicitado))
            throw new TesoreriaOperacionException(TipoErrorTesoreria.Conflicto, mensaje);
    }

    public static string NormalizarReferencia(string? referencia)
    {
        var limpia = string.Join(" ", (referencia ?? string.Empty).Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(limpia))
            throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, "La referencia es obligatoria.");
        return limpia.Length <= 100 ? limpia : limpia[..100];
    }

    public static async Task<decimal> ResolverTipoCambioAsync(
        ApplicationDbContext context,
        Moneda moneda,
        decimal? tipoCambioSolicitado,
        DateOnly fecha,
        bool usarCompra,
        CancellationToken cancellationToken)
    {
        if (moneda.EsMonedaBase) return 1m;
        if (tipoCambioSolicitado.HasValue && tipoCambioSolicitado.Value > 0m && tipoCambioSolicitado.Value != 1m)
            return tipoCambioSolicitado.Value;

        var tc = await context.TipoCambio.AsNoTracking()
            .Where(t => t.MonedaOrigenCodigo == moneda.MonedaCodigo && t.Fecha <= fecha)
            .OrderByDescending(t => t.Fecha)
            .FirstOrDefaultAsync(cancellationToken);

        var tasa = usarCompra ? tc?.TasaCompra : tc?.TasaVenta;
        if (tasa.HasValue && tasa.Value > 0m) return tasa.Value;

        if (tipoCambioSolicitado.HasValue && tipoCambioSolicitado.Value > 0m)
            return tipoCambioSolicitado.Value;

        throw new TesoreriaOperacionException(
            TipoErrorTesoreria.NoProcesable,
            $"Se requiere un tipo de cambio vigente mayor que cero para la moneda '{moneda.MonedaCodigo}'.");
    }

    public static async Task ValidarCuentaContableActivaMovimientoAsync(
        ApplicationDbContext context,
        int cuentaContableId,
        string etiqueta,
        CancellationToken cancellationToken)
    {
        var cta = await context.CuentaContable.AsNoTracking()
            .FirstOrDefaultAsync(c => c.CuentaContableId == cuentaContableId, cancellationToken);
        if (cta is null || !cta.Habilitado || !string.Equals(cta.Estado, "ACTIVA", StringComparison.OrdinalIgnoreCase))
            throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, $"La cuenta contable de {etiqueta} no existe o está inactiva.");
        if (!cta.PermiteMovimiento)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, $"La cuenta contable {cta.Codigo} de {etiqueta} no acepta movimientos.");
    }

    public static async Task<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction?> IniciarTransaccionSiSoportaAsync(
        ApplicationDbContext context,
        CancellationToken cancellationToken)
    {
        if (!context.Database.IsRelational())
            return null;

        return await context.Database.BeginTransactionAsync(cancellationToken);
    }

    public static async Task<T> EjecutarEnTransaccionAsync<T>(
        ApplicationDbContext context,
        Func<CancellationToken, Task<T>> operacion,
        CancellationToken cancellationToken)
    {
        var strategy = context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async ct =>
        {
            await using var tx = await IniciarTransaccionSiSoportaAsync(context, ct);
            var resultado = await operacion(ct);
            if (tx is not null)
                await tx.CommitAsync(ct);
            return resultado;
        }, cancellationToken);
    }

    public static async Task<Sucursal> ValidarSucursalActivaAsync(
        ApplicationDbContext context,
        int sucursalId,
        CancellationToken cancellationToken)
    {
        var sucursal = await context.Sucursal.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == sucursalId, cancellationToken);
        if (sucursal is null || !sucursal.Habilitado || !sucursal.Activo)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, $"La sucursal {sucursalId} no existe o está inactiva.");
        return sucursal;
    }

    public static async Task<Moneda> ValidarMonedaHabilitadaAsync(
        ApplicationDbContext context,
        string monedaCodigo,
        CancellationToken cancellationToken)
    {
        var codigo = (monedaCodigo ?? string.Empty).Trim().ToUpperInvariant();
        var moneda = await context.Moneda.AsNoTracking()
            .FirstOrDefaultAsync(m => m.MonedaCodigo == codigo && m.Habilitada, cancellationToken);
        if (moneda is null)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, $"La moneda '{codigo}' no existe o no está habilitada.");
        return moneda;
    }

    public static async Task ValidarCentroCostoExisteAsync(
        ApplicationDbContext context,
        int? centroCostoId,
        CancellationToken cancellationToken)
    {
        if (!centroCostoId.HasValue) return;
        var existe = await context.CentroCosto.AsNoTracking()
            .AnyAsync(c => c.CentroCostoId == centroCostoId.Value, cancellationToken);
        if (!existe)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, $"El centro de costo {centroCostoId.Value} no existe.");
    }

    public static string TemporalCodigo() => $"TMP-{Guid.NewGuid():N}"[..24];

    public static byte[] NuevoRowVersion() => [1, 0, 0, 0, 0, 0, 0, 1];

    public static void AvanzarRowVersionEnMemoria(ApplicationDbContext context, Models.Entidades.Base.EntidadAuditable entidad)
    {
        if (context.Database.IsRelational()) return;
        var copia = entidad.RowVersion is { Length: > 0 } ? entidad.RowVersion.ToArray() : NuevoRowVersion();
        unchecked { copia[^1]++; }
        entidad.RowVersion = copia;
    }
}

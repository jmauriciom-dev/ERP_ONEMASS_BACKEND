using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Servicios.Contabilidad;

/// <summary>
/// Genera el asiento contable de COBRANZA_CLIENTE (Debe CuentaBancaria.CuentaContableId / Haber 1212)
/// derivando obligatoriamente la cuenta contable Debe desde CuentaBancaria.CuentaContableId en el servidor.
/// </summary>
public sealed class CobranzaContableService
{
    private readonly ApplicationDbContext _context;
    private readonly IContabilizacionService _motorContable;
    private readonly ISucursalScopeService _sucursalScope;

    public CobranzaContableService(
        ApplicationDbContext context,
        IContabilizacionService motorContable,
        ISucursalScopeService sucursalScope)
    {
        _context = context;
        _motorContable = motorContable;
        _sucursalScope = sucursalScope;
    }

    public async Task<AsientoCobranzaRespuestaDto> GenerarAsientoCobranzaAsync(
        long cobranzaClienteId,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (cobranzaClienteId <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El identificador de la cobranza debe ser mayor que cero.");
        if (usuarioId <= 0)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El usuario autenticado no posee un identificador válido.");

        var cobranza = await _context.CobranzaCliente
            .Include(c => c.Cliente)
            .Include(c => c.CuentaBancaria)
            .Include(c => c.Aplicaciones).ThenInclude(a => a.CuentaPorCobrar)
            .FirstOrDefaultAsync(c => c.CobranzaClienteId == cobranzaClienteId && c.Habilitado, cancellationToken);

        if (cobranza is null)
            throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, "Cobranza no encontrada o inhabilitada.");

        var sucursalContableId = cobranza.SucursalContableId ?? cobranza.SucursalId;
        await _sucursalScope.ValidarOperacionSucursalAsync(sucursalContableId, cancellationToken);

        // Separación de funciones: quien confirmó o aplicó no genera/contabiliza su mismo movimiento
        if (cobranza.ConfirmadoPorUsuarioId == usuarioId || cobranza.AplicadoPorUsuarioId == usuarioId)
        {
            throw new AsientoContableException(
                TipoErrorAsientoContable.NoAutorizado,
                "Separación de funciones: el usuario que confirmó o aplicó la cobranza no puede contabilizarla.");
        }

        if (cobranza.Estado != EstadoCobranzaCliente.Aplicada || cobranza.ImporteAplicado <= 0m)
        {
            throw new AsientoContableException(
                TipoErrorAsientoContable.Conflicto,
                $"La cobranza debe estar en estado Aplicada con importe aplicado > 0 antes de generar su asiento. Estado actual: {cobranza.Estado}.");
        }

        if (string.Equals(cobranza.MedioPagoCodigo, "EFECTIVO", StringComparison.OrdinalIgnoreCase))
        {
            throw new AsientoContableException(
                TipoErrorAsientoContable.NoProcesable,
                "No se permite contabilizar efectivo contra cuenta bancaria (1041); se requiere entidad de Caja configurada.");
        }

        if (!cobranza.CuentaBancariaId.HasValue || cobranza.CuentaBancaria is null || !cobranza.CuentaBancaria.Habilitado)
        {
            throw new AsientoContableException(
                TipoErrorAsientoContable.NoProcesable,
                "La cobranza bancaria debe estar asociada a una cuenta bancaria activa.");
        }

        if (!cobranza.CuentaBancaria.CuentaContableId.HasValue)
        {
            throw new AsientoContableException(
                TipoErrorAsientoContable.NoProcesable,
                "La cuenta bancaria asociada a la cobranza no tiene CuentaContableId configurada.");
        }

        var cuentaContableDebeId = cobranza.CuentaBancaria.CuentaContableId.Value;

        var cxcCodigos = cobranza.Aplicaciones
            .Where(a => a.Habilitado && a.CuentaPorCobrar is not null)
            .Select(a => a.CuentaPorCobrar.Codigo)
            .Distinct()
            .ToList();

        var glosa = $"Cobranza {cobranza.Codigo} ({cobranza.MedioPagoCodigo} Ref:{cobranza.Referencia}) - Cliente {cobranza.Cliente?.RazonSocial ?? cobranza.ClienteId.ToString()}" +
                    (cxcCodigos.Count > 0 ? $" - CxC: {string.Join(", ", cxcCodigos)}" : string.Empty);

        var comando = new ComandoContabilizacion
        {
            TipoOperacionCodigo = DAParametrizacionContable.CobranzaCliente,
            TipoMovimientoCodigo = cobranza.MedioPagoCodigo,
            FechaContable = cobranza.FechaCobranza,
            MonedaCodigo = cobranza.MonedaCodigo,
            TipoCambio = cobranza.TipoCambio > 0m ? cobranza.TipoCambio : 1m,
            SucursalId = sucursalContableId,
            TerceroTipo = "CLIENTE",
            TerceroId = cobranza.ClienteId,
            DocumentoTipo = "COBRANZA_CLIENTE",
            DocumentoId = cobranza.CobranzaClienteId,
            Referencia = cobranza.Referencia,
            Glosa = glosa.Length <= 500 ? glosa : glosa[..500],
            ImporteBase = cobranza.ImporteAplicado,
            Impuesto = 0m,
            Descuento = 0m,
            ImporteTotal = cobranza.ImporteAplicado,
            CuentaContableDebeOverrideId = cuentaContableDebeId,
            ActorUsuarioId = usuarioId,
            EstadoInicial = EstadoAsientoContable.Propuesto
        };

        var resultado = await _motorContable.GenerarAsientoAsync(comando, cancellationToken);

        var cobTrack = await _context.CobranzaCliente.FirstOrDefaultAsync(c => c.CobranzaClienteId == cobranza.CobranzaClienteId, cancellationToken);
        if (cobTrack is not null && cobTrack.AsientoContableId != resultado.AsientoContableId)
        {
            cobTrack.AsientoContableId = resultado.AsientoContableId;
            cobTrack.FechaModificacion = DateTime.UtcNow;
            cobTrack.ModificadoPorUsuarioId = usuarioId;
            await _context.SaveChangesAsync(cancellationToken);
        }

        return new AsientoCobranzaRespuestaDto(
            resultado.AsientoContableId,
            resultado.NumeroAsiento,
            cobranza.CobranzaClienteId,
            cobranza.ClienteId,
            sucursalContableId,
            cobranza.CuentaBancariaId,
            cuentaContableDebeId,
            resultado.FechaContable,
            resultado.TipoOperacionCodigo,
            resultado.MonedaCodigo,
            resultado.TipoCambio,
            resultado.Glosa,
            resultado.TotalDebe,
            resultado.TotalHaber,
            resultado.Estado,
            resultado.TipoResultado,
            resultado.Mensaje,
            resultado.RowVersion,
            resultado.Detalles);
    }
}

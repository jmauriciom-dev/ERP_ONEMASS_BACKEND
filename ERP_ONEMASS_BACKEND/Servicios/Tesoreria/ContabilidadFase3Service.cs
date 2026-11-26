using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.DTOs.Tesoreria;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Contabilidad;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Servicios.Tesoreria;

public sealed class ContabilidadFase3Service
{
    private readonly ApplicationDbContext _context;
    private readonly IContabilizacionService _motorContable;
    private readonly ISucursalScopeService _sucursalScope;

    public ContabilidadFase3Service(
        ApplicationDbContext context,
        IContabilizacionService motorContable,
        ISucursalScopeService sucursalScope)
    {
        _context = context;
        _motorContable = motorContable;
        _sucursalScope = sucursalScope;
    }

    public async Task<AsientoTesoreriaRespuestaDto> GenerarAsientoIngresoAsync(
        long ingresoTesoreriaId,
        int actorUsuarioId,
        CancellationToken cancellationToken = default)
    {
        var ingreso = await _context.IngresoTesoreria
            .Include(i => i.CategoriaIngreso)
            .Include(i => i.Caja)
            .Include(i => i.CuentaBancaria)
            .FirstOrDefaultAsync(i => i.IngresoTesoreriaId == ingresoTesoreriaId && i.Habilitado, cancellationToken)
            ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe el ingreso de tesorería {ingresoTesoreriaId}.");

        await _sucursalScope.ValidarOperacionSucursalAsync(ingreso.SucursalId, cancellationToken);

        if (ingreso.ConfirmadoPorUsuarioId == actorUsuarioId)
            throw new AsientoContableException(TipoErrorAsientoContable.NoAutorizado, "Segregación de funciones: quien confirmó el ingreso no puede generar su asiento contable.");

        if (ingreso.Estado is not (EstadoIngresoTesoreria.Confirmado or EstadoIngresoTesoreria.Contabilizado))
            throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, $"El ingreso {ingreso.Codigo} debe estar confirmado antes de generar asiento (estado actual: {ingreso.Estado}).");

        var cuentaFondoId = ingreso.Caja?.CuentaContableId ?? ingreso.CuentaBancaria?.CuentaContableId;
        if (!cuentaFondoId.HasValue)
            throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, "La cuenta bancaria o caja del ingreso no tiene CuentaContableId configurada.");

        var resultado = await _motorContable.GenerarAsientoAsync(new ComandoContabilizacion
        {
            TipoOperacionCodigo = DAParametrizacionContable.IngresoTesoreria,
            TipoMovimientoCodigo = ingreso.MedioPagoCodigo,
            FechaContable = ingreso.FechaIngreso,
            MonedaCodigo = ingreso.MonedaCodigo,
            TipoCambio = ingreso.TipoCambio,
            SucursalId = ingreso.SucursalId,
            CentroCostoId = ingreso.CentroCostoId,
            TerceroTipo = ingreso.TerceroId.HasValue ? ingreso.TerceroTipo : null,
            TerceroId = ingreso.TerceroId,
            DocumentoTipo = "INGRESO_TESORERIA",
            DocumentoId = ingreso.IngresoTesoreriaId,
            Referencia = ingreso.Referencia,
            Glosa = Truncar($"Ingreso tesorería {ingreso.Codigo} ({ingreso.MedioPagoCodigo} Ref:{ingreso.Referencia}) - {ingreso.Concepto}", 500),
            ImporteBase = ingreso.Importe,
            ImporteTotal = ingreso.Importe,
            CuentaContableDebeOverrideId = cuentaFondoId.Value,
            CuentaContableHaberOverrideId = ingreso.CategoriaIngreso.CuentaContableId,
            ActorUsuarioId = actorUsuarioId,
            EstadoInicial = EstadoAsientoContable.Propuesto
        }, cancellationToken);

        if (ingreso.AsientoContableId != resultado.AsientoContableId)
        {
            ingreso.AsientoContableId = resultado.AsientoContableId;
            ingreso.ModificadoPorUsuarioId = actorUsuarioId;
            ingreso.FechaModificacion = DateTime.UtcNow;

            if (ingreso.MovimientoBancarioId.HasValue)
            {
                var mb = await _context.MovimientoBancario.FirstOrDefaultAsync(m => m.MovimientoBancarioId == ingreso.MovimientoBancarioId.Value, cancellationToken);
                if (mb is not null) mb.AsientoContableId = resultado.AsientoContableId;
            }
            if (ingreso.MovimientoCajaId.HasValue)
            {
                var mc = await _context.MovimientoCaja.FirstOrDefaultAsync(m => m.MovimientoCajaId == ingreso.MovimientoCajaId.Value, cancellationToken);
                if (mc is not null) mc.AsientoContableId = resultado.AsientoContableId;
            }

            await _context.SaveChangesAsync(cancellationToken);
        }

        return MapearRespuesta(resultado, "INGRESO_TESORERIA", ingreso.IngresoTesoreriaId);
    }

    public async Task<AsientoTesoreriaRespuestaDto> GenerarAsientoEgresoAsync(
        long egresoTesoreriaId,
        int actorUsuarioId,
        CancellationToken cancellationToken = default)
    {
        var egreso = await _context.EgresoTesoreria
            .Include(e => e.SolicitudEgreso)
            .Include(e => e.CategoriaEgreso)
            .Include(e => e.Caja)
            .Include(e => e.CuentaBancaria)
            .FirstOrDefaultAsync(e => e.EgresoTesoreriaId == egresoTesoreriaId && e.Habilitado, cancellationToken)
            ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe el egreso de tesorería {egresoTesoreriaId}.");

        await _sucursalScope.ValidarOperacionSucursalAsync(egreso.SucursalId, cancellationToken);

        if (egreso.EjecutadoPorUsuarioId == actorUsuarioId)
            throw new AsientoContableException(TipoErrorAsientoContable.NoAutorizado, "Segregación de funciones: quien ejecutó el egreso no puede generar su asiento contable.");

        if (egreso.Estado is not (EstadoEgresoTesoreria.Ejecutado or EstadoEgresoTesoreria.Contabilizado))
            throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, $"El egreso {egreso.Codigo} debe estar ejecutado antes de generar asiento (estado actual: {egreso.Estado}).");

        var cuentaFondoId = egreso.Caja?.CuentaContableId ?? egreso.CuentaBancaria?.CuentaContableId;
        if (!cuentaFondoId.HasValue)
            throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, "La cuenta bancaria o caja del egreso no tiene CuentaContableId configurada.");

        var resultado = await _motorContable.GenerarAsientoAsync(new ComandoContabilizacion
        {
            TipoOperacionCodigo = DAParametrizacionContable.EgresoTesoreria,
            TipoMovimientoCodigo = egreso.MedioPagoCodigo,
            FechaContable = egreso.FechaEgreso,
            MonedaCodigo = egreso.MonedaCodigo,
            TipoCambio = egreso.TipoCambio,
            SucursalId = egreso.SucursalId,
            CentroCostoId = egreso.CentroCostoId,
            TerceroTipo = egreso.SolicitudEgreso.BeneficiarioId.HasValue ? egreso.SolicitudEgreso.BeneficiarioTipo : null,
            TerceroId = egreso.SolicitudEgreso.BeneficiarioId,
            DocumentoTipo = "EGRESO_TESORERIA",
            DocumentoId = egreso.EgresoTesoreriaId,
            Referencia = egreso.Referencia,
            Glosa = Truncar($"Egreso tesorería {egreso.Codigo} ({egreso.MedioPagoCodigo} Ref:{egreso.Referencia}) - {egreso.SolicitudEgreso.Concepto}", 500),
            ImporteBase = egreso.Importe,
            ImporteTotal = egreso.Importe,
            CuentaContableDebeOverrideId = egreso.CategoriaEgreso.CuentaContableId,
            CuentaContableHaberOverrideId = cuentaFondoId.Value,
            ActorUsuarioId = actorUsuarioId,
            EstadoInicial = EstadoAsientoContable.Propuesto
        }, cancellationToken);

        if (egreso.AsientoContableId != resultado.AsientoContableId)
        {
            egreso.AsientoContableId = resultado.AsientoContableId;
            egreso.ModificadoPorUsuarioId = actorUsuarioId;
            egreso.FechaModificacion = DateTime.UtcNow;

            if (egreso.MovimientoBancarioId.HasValue)
            {
                var mb = await _context.MovimientoBancario.FirstOrDefaultAsync(m => m.MovimientoBancarioId == egreso.MovimientoBancarioId.Value, cancellationToken);
                if (mb is not null) mb.AsientoContableId = resultado.AsientoContableId;
            }
            if (egreso.MovimientoCajaId.HasValue)
            {
                var mc = await _context.MovimientoCaja.FirstOrDefaultAsync(m => m.MovimientoCajaId == egreso.MovimientoCajaId.Value, cancellationToken);
                if (mc is not null) mc.AsientoContableId = resultado.AsientoContableId;
            }

            await _context.SaveChangesAsync(cancellationToken);
        }

        return MapearRespuesta(resultado, "EGRESO_TESORERIA", egreso.EgresoTesoreriaId);
    }

    public async Task<AsientoTesoreriaRespuestaDto> GenerarAsientoDiferenciaCajaAsync(
        long cajaSesionId,
        int actorUsuarioId,
        CancellationToken cancellationToken = default)
    {
        var sesion = await _context.CajaSesion
            .Include(s => s.Caja)
            .FirstOrDefaultAsync(s => s.CajaSesionId == cajaSesionId && s.Habilitado, cancellationToken)
            ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe la sesión de caja {cajaSesionId}.");

        await _sucursalScope.ValidarOperacionSucursalAsync(sesion.Caja.SucursalId, cancellationToken);

        if (sesion.Estado != EstadoCajaSesion.Cerrada)
            throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, "La sesión de caja debe estar cerrada antes de contabilizar su diferencia.");

        if (sesion.UsuarioCierreId == actorUsuarioId)
            throw new AsientoContableException(TipoErrorAsientoContable.NoAutorizado, "Segregación de funciones: quien cerró la caja no puede generar el asiento de diferencia.");

        if (!sesion.Diferencia.HasValue || sesion.Diferencia.Value == 0m)
            throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, "La sesión de caja cerró sin diferencia contable.");

        var diferencia = sesion.Diferencia.Value;
        var esFaltante = diferencia < 0m;
        var absDiff = Math.Abs(diferencia);
        var fecha = DateOnly.FromDateTime(sesion.FechaHoraCierre ?? HoraPeru.Ahora());

        var moneda = await _context.Moneda.AsNoTracking()
            .FirstAsync(m => m.MonedaCodigo == sesion.Caja.MonedaCodigo, cancellationToken);
        var tc = await ResolverTcAsync(moneda.MonedaCodigo, moneda.EsMonedaBase, fecha, cancellationToken);

        var resultado = await _motorContable.GenerarAsientoAsync(new ComandoContabilizacion
        {
            TipoOperacionCodigo = DAParametrizacionContable.CierreCajaDiferencia,
            TipoMovimientoCodigo = esFaltante ? "FALTANTE" : "SOBRANTE",
            FechaContable = fecha,
            MonedaCodigo = sesion.Caja.MonedaCodigo,
            TipoCambio = tc,
            SucursalId = sesion.Caja.SucursalId,
            DocumentoTipo = "CAJA_SESION",
            DocumentoId = sesion.CajaSesionId,
            Referencia = $"DIF-CAJA-{sesion.CajaSesionId:D6}",
            Glosa = Truncar($"Diferencia cierre caja {sesion.Caja.Codigo} ({(esFaltante ? "Faltante" : "Sobrante")} {absDiff:F2}): {sesion.MotivoDiferencia}", 500),
            ImporteBase = absDiff,
            ImporteTotal = absDiff,
            CuentaContableDebeOverrideId = esFaltante ? null : sesion.Caja.CuentaContableId,
            CuentaContableHaberOverrideId = esFaltante ? sesion.Caja.CuentaContableId : null,
            ActorUsuarioId = actorUsuarioId,
            EstadoInicial = EstadoAsientoContable.Propuesto
        }, cancellationToken);

        if (sesion.AsientoDiferenciaId != resultado.AsientoContableId)
        {
            sesion.AsientoDiferenciaId = resultado.AsientoContableId;
            sesion.ModificadoPorUsuarioId = actorUsuarioId;
            sesion.FechaModificacion = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);
        }

        return MapearRespuesta(resultado, "CAJA_SESION", sesion.CajaSesionId);
    }

    public async Task<AsientoTesoreriaRespuestaDto> GenerarAsientoRendicionFondoAsync(
        long rendicionFondoFijoId,
        int actorUsuarioId,
        CancellationToken cancellationToken = default)
    {
        var rendicion = await _context.RendicionFondoFijo
            .Include(r => r.FondoFijo)
            .Include(r => r.Detalles.Where(d => d.Habilitado))
                .ThenInclude(d => d.CategoriaEgreso)
            .FirstOrDefaultAsync(r => r.RendicionFondoFijoId == rendicionFondoFijoId && r.Habilitado, cancellationToken)
            ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe la rendición de fondo fijo {rendicionFondoFijoId}.");

        await _sucursalScope.ValidarOperacionSucursalAsync(rendicion.SucursalId, cancellationToken);

        if (rendicion.ResponsableUsuarioId == actorUsuarioId || rendicion.CreadoPorUsuarioId == actorUsuarioId)
            throw new AsientoContableException(TipoErrorAsientoContable.NoAutorizado, "Segregación de funciones: quien registró o es responsable de la rendición no puede contabilizarla.");

        if (rendicion.Estado is not (EstadoRendicionFondoFijo.Aprobada or EstadoRendicionFondoFijo.Contabilizada or EstadoRendicionFondoFijo.Repuesta))
            throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, $"La rendición {rendicion.Codigo} debe estar aprobada antes de generar asiento (estado actual: {rendicion.Estado}).");

        if (rendicion.ImporteGastado <= 0m)
            throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, "La rendición no tiene importe de gasto mayor que cero.");

        var gruposDebe = rendicion.Detalles
            .Where(d => d.Habilitado)
            .GroupBy(d => new { d.CategoriaEgreso.CuentaContableId, d.CentroCostoId })
            .Select(g => new LineaContableOverride(
                g.Key.CuentaContableId,
                decimal.Round(g.Sum(x => x.Importe), 2),
                g.Key.CentroCostoId,
                "RENDICION_FONDO_FIJO"))
            .ToList();

        if (gruposDebe.Count == 0)
            throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, "La rendición no posee detalles de gasto habilitados.");

        var moneda = await _context.Moneda.AsNoTracking()
            .FirstAsync(m => m.MonedaCodigo == rendicion.FondoFijo.MonedaCodigo, cancellationToken);
        var tc = await ResolverTcAsync(moneda.MonedaCodigo, moneda.EsMonedaBase, rendicion.FechaRendicion, cancellationToken);

        var resultado = await _motorContable.GenerarAsientoAsync(new ComandoContabilizacion
        {
            TipoOperacionCodigo = DAParametrizacionContable.RendicionFondoFijo,
            FechaContable = rendicion.FechaRendicion,
            MonedaCodigo = rendicion.FondoFijo.MonedaCodigo,
            TipoCambio = tc,
            SucursalId = rendicion.SucursalId,
            DocumentoTipo = "RENDICION_FONDO_FIJO",
            DocumentoId = rendicion.RendicionFondoFijoId,
            Referencia = rendicion.Codigo,
            Glosa = Truncar($"Rendición fondo fijo {rendicion.FondoFijo.Codigo} - {rendicion.Codigo}", 500),
            ImporteBase = rendicion.ImporteGastado,
            ImporteTotal = rendicion.ImporteGastado,
            CuentaContableDebeOverrideId = gruposDebe.Count == 1 ? gruposDebe[0].CuentaContableId : null,
            CuentaContableHaberOverrideId = rendicion.FondoFijo.CuentaContableId,
            LineasDebeOverride = gruposDebe.Count > 1 ? gruposDebe : null,
            CentroCostoId = gruposDebe.Count == 1 ? gruposDebe[0].CentroCostoId : null,
            ActorUsuarioId = actorUsuarioId,
            EstadoInicial = EstadoAsientoContable.Propuesto
        }, cancellationToken);

        if (rendicion.AsientoContableId != resultado.AsientoContableId)
        {
            rendicion.AsientoContableId = resultado.AsientoContableId;
            rendicion.ModificadoPorUsuarioId = actorUsuarioId;
            rendicion.FechaModificacion = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);
        }

        return MapearRespuesta(resultado, "RENDICION_FONDO_FIJO", rendicion.RendicionFondoFijoId);
    }

    public async Task<AsientoTesoreriaRespuestaDto> GenerarAsientoReposicionFondoAsync(
        long reposicionFondoFijoId,
        int actorUsuarioId,
        CancellationToken cancellationToken = default)
    {
        var reposicion = await _context.ReposicionFondoFijo
            .Include(r => r.FondoFijo)
            .Include(r => r.Caja)
            .Include(r => r.CuentaBancaria)
            .FirstOrDefaultAsync(r => r.ReposicionFondoFijoId == reposicionFondoFijoId && r.Habilitado, cancellationToken)
            ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe la reposición de fondo fijo {reposicionFondoFijoId}.");

        await _sucursalScope.ValidarOperacionSucursalAsync(reposicion.SucursalId, cancellationToken);

        if (reposicion.EjecutadoPorUsuarioId == actorUsuarioId)
            throw new AsientoContableException(TipoErrorAsientoContable.NoAutorizado, "Segregación de funciones: quien ejecutó la reposición no puede generar su asiento contable.");

        if (reposicion.Estado is not (EstadoReposicionFondoFijo.Ejecutada or EstadoReposicionFondoFijo.Contabilizada))
            throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, $"La reposición {reposicion.Codigo} debe estar ejecutada.");

        var cuentaHaberId = reposicion.Caja?.CuentaContableId ?? reposicion.CuentaBancaria?.CuentaContableId;
        if (!cuentaHaberId.HasValue)
            throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, "La cuenta origen de reposición no tiene CuentaContableId configurada.");

        var moneda = await _context.Moneda.AsNoTracking()
            .FirstAsync(m => m.MonedaCodigo == reposicion.FondoFijo.MonedaCodigo, cancellationToken);
        var tc = await ResolverTcAsync(moneda.MonedaCodigo, moneda.EsMonedaBase, reposicion.FechaReposicion, cancellationToken);

        var resultado = await _motorContable.GenerarAsientoAsync(new ComandoContabilizacion
        {
            TipoOperacionCodigo = DAParametrizacionContable.ReposicionFondoFijo,
            TipoMovimientoCodigo = reposicion.MedioPagoCodigo,
            FechaContable = reposicion.FechaReposicion,
            MonedaCodigo = reposicion.FondoFijo.MonedaCodigo,
            TipoCambio = tc,
            SucursalId = reposicion.SucursalId,
            DocumentoTipo = "REPOSICION_FONDO_FIJO",
            DocumentoId = reposicion.ReposicionFondoFijoId,
            Referencia = reposicion.Referencia,
            Glosa = Truncar($"Reposición fondo fijo {reposicion.FondoFijo.Codigo} ({reposicion.Codigo} Ref:{reposicion.Referencia})", 500),
            ImporteBase = reposicion.ImporteRepuesto,
            ImporteTotal = reposicion.ImporteRepuesto,
            CuentaContableDebeOverrideId = reposicion.FondoFijo.CuentaContableId,
            CuentaContableHaberOverrideId = cuentaHaberId.Value,
            ActorUsuarioId = actorUsuarioId,
            EstadoInicial = EstadoAsientoContable.Propuesto
        }, cancellationToken);

        if (reposicion.AsientoContableId != resultado.AsientoContableId)
        {
            reposicion.AsientoContableId = resultado.AsientoContableId;
            reposicion.ModificadoPorUsuarioId = actorUsuarioId;
            reposicion.FechaModificacion = DateTime.UtcNow;

            if (reposicion.MovimientoBancarioId.HasValue)
            {
                var mb = await _context.MovimientoBancario.FirstOrDefaultAsync(m => m.MovimientoBancarioId == reposicion.MovimientoBancarioId.Value, cancellationToken);
                if (mb is not null) mb.AsientoContableId = resultado.AsientoContableId;
            }
            if (reposicion.MovimientoCajaId.HasValue)
            {
                var mc = await _context.MovimientoCaja.FirstOrDefaultAsync(m => m.MovimientoCajaId == reposicion.MovimientoCajaId.Value, cancellationToken);
                if (mc is not null) mc.AsientoContableId = resultado.AsientoContableId;
            }

            await _context.SaveChangesAsync(cancellationToken);
        }

        return MapearRespuesta(resultado, "REPOSICION_FONDO_FIJO", reposicion.ReposicionFondoFijoId);
    }

    public async Task<AsientoTesoreriaRespuestaDto> GenerarAsientoTransferenciaBancariaAsync(
        long transferenciaBancariaId,
        int actorUsuarioId,
        CancellationToken cancellationToken = default)
    {
        var tr = await _context.TransferenciaBancaria
            .Include(t => t.CuentaOrigen)
            .Include(t => t.CuentaDestino)
            .FirstOrDefaultAsync(t => t.TransferenciaBancariaId == transferenciaBancariaId && t.Habilitado, cancellationToken)
            ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe la transferencia bancaria {transferenciaBancariaId}.");

        await _sucursalScope.ValidarOperacionSucursalAsync(tr.SucursalOrigenId, cancellationToken);

        if (tr.EjecutadoPorUsuarioId == actorUsuarioId)
            throw new AsientoContableException(TipoErrorAsientoContable.NoAutorizado, "Segregación de funciones: quien ejecutó la transferencia no puede generar su asiento contable.");

        if (tr.Estado != EstadoTransferenciaBancaria.Ejecutada)
            throw new AsientoContableException(TipoErrorAsientoContable.Conflicto, $"La transferencia {tr.Codigo} debe estar ejecutada antes de generar asiento.");

        if (!tr.CuentaOrigen.CuentaContableId.HasValue || !tr.CuentaDestino.CuentaContableId.HasValue)
            throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, "Tanto la cuenta bancaria origen como destino deben tener CuentaContableId configurada.");

        var monedaAsiento = tr.MonedaOrigenCodigo == tr.MonedaDestinoCodigo
            ? tr.MonedaOrigenCodigo
            : tr.MonedaOrigenCodigo == "PEN"
                ? "PEN"
                : tr.MonedaDestinoCodigo == "PEN"
                    ? "PEN"
                    : tr.MonedaOrigenCodigo;

        var importeAsiento = tr.MonedaOrigenCodigo == tr.MonedaDestinoCodigo
            ? tr.ImporteOrigen
            : tr.MonedaDestinoCodigo == "PEN"
                ? tr.ImporteDestino
                : tr.ImporteOrigen;

        var resultado = await _motorContable.GenerarAsientoAsync(new ComandoContabilizacion
        {
            TipoOperacionCodigo = DAParametrizacionContable.TransferenciaBancaria,
            FechaContable = tr.Fecha,
            MonedaCodigo = monedaAsiento,
            TipoCambio = tr.TipoCambio,
            SucursalId = tr.SucursalOrigenId,
            DocumentoTipo = "TRANSFERENCIA_BANCARIA",
            DocumentoId = tr.TransferenciaBancariaId,
            Referencia = tr.Referencia,
            Glosa = Truncar($"Transferencia entre cuentas {tr.Codigo} (Ref:{tr.Referencia}) - {tr.Concepto}", 500),
            ImporteBase = importeAsiento,
            ImporteTotal = importeAsiento,
            CuentaContableDebeOverrideId = tr.CuentaDestino.CuentaContableId.Value,
            CuentaContableHaberOverrideId = tr.CuentaOrigen.CuentaContableId.Value,
            ActorUsuarioId = actorUsuarioId,
            EstadoInicial = EstadoAsientoContable.Propuesto
        }, cancellationToken);

        if (tr.AsientoContableId != resultado.AsientoContableId)
        {
            tr.AsientoContableId = resultado.AsientoContableId;
            tr.ModificadoPorUsuarioId = actorUsuarioId;
            tr.FechaModificacion = DateTime.UtcNow;

            if (tr.MovimientoSalidaId.HasValue)
            {
                var ms = await _context.MovimientoBancario.FirstOrDefaultAsync(m => m.MovimientoBancarioId == tr.MovimientoSalidaId.Value, cancellationToken);
                if (ms is not null) ms.AsientoContableId = resultado.AsientoContableId;
            }
            if (tr.MovimientoEntradaId.HasValue)
            {
                var me = await _context.MovimientoBancario.FirstOrDefaultAsync(m => m.MovimientoBancarioId == tr.MovimientoEntradaId.Value, cancellationToken);
                if (me is not null) me.AsientoContableId = resultado.AsientoContableId;
            }

            await _context.SaveChangesAsync(cancellationToken);
        }

        return MapearRespuesta(resultado, "TRANSFERENCIA_BANCARIA", tr.TransferenciaBancariaId);
    }

    public async Task<AsientoTesoreriaRespuestaDto> GenerarAsientoComisionBancariaAsync(
        long comisionBancariaId,
        int actorUsuarioId,
        CancellationToken cancellationToken = default)
    {
        var com = await _context.ComisionBancaria
            .Include(c => c.CuentaBancaria)
            .Include(c => c.CategoriaEgreso)
            .FirstOrDefaultAsync(c => c.ComisionBancariaId == comisionBancariaId && c.Habilitado, cancellationToken)
            ?? throw new AsientoContableException(TipoErrorAsientoContable.NoEncontrado, $"No existe la comisión bancaria {comisionBancariaId}.");

        await _sucursalScope.ValidarOperacionSucursalAsync(com.SucursalId, cancellationToken);

        if (!com.CuentaBancaria.CuentaContableId.HasValue)
            throw new AsientoContableException(TipoErrorAsientoContable.NoProcesable, "La cuenta bancaria no tiene CuentaContableId configurada.");

        var resultado = await _motorContable.GenerarAsientoAsync(new ComandoContabilizacion
        {
            TipoOperacionCodigo = DAParametrizacionContable.ComisionBancaria,
            FechaContable = com.Fecha,
            MonedaCodigo = com.MonedaCodigo,
            TipoCambio = com.TipoCambio,
            SucursalId = com.SucursalId,
            CentroCostoId = com.CentroCostoId,
            DocumentoTipo = "COMISION_BANCARIA",
            DocumentoId = com.ComisionBancariaId,
            Referencia = com.Referencia,
            Glosa = Truncar($"Comisión bancaria {com.Codigo} (Ref:{com.Referencia}) - {com.Concepto}", 500),
            ImporteBase = com.Importe,
            ImporteTotal = com.Importe,
            CuentaContableDebeOverrideId = com.CategoriaEgreso?.CuentaContableId,
            CuentaContableHaberOverrideId = com.CuentaBancaria.CuentaContableId.Value,
            ActorUsuarioId = actorUsuarioId,
            EstadoInicial = EstadoAsientoContable.Propuesto
        }, cancellationToken);

        if (com.AsientoContableId != resultado.AsientoContableId)
        {
            com.AsientoContableId = resultado.AsientoContableId;
            com.ModificadoPorUsuarioId = actorUsuarioId;
            com.FechaModificacion = DateTime.UtcNow;

            if (com.MovimientoBancarioId.HasValue)
            {
                var mb = await _context.MovimientoBancario.FirstOrDefaultAsync(m => m.MovimientoBancarioId == com.MovimientoBancarioId.Value, cancellationToken);
                if (mb is not null) mb.AsientoContableId = resultado.AsientoContableId;
            }

            await _context.SaveChangesAsync(cancellationToken);
        }

        return MapearRespuesta(resultado, "COMISION_BANCARIA", com.ComisionBancariaId);
    }

    internal async Task<ResultadoMotorContableDto> GenerarAsientoCajaBancoInternoAsync(
        string tipoOperacionCodigo,
        long movimientoCajaId,
        long movimientoBancarioId,
        int sucursalId,
        DateOnly fecha,
        string monedaCodigo,
        decimal tipoCambio,
        decimal importe,
        string referencia,
        string glosa,
        int cuentaDebeId,
        int cuentaHaberId,
        int actorUsuarioId,
        CancellationToken cancellationToken)
    {
        var res = await _motorContable.GenerarAsientoAsync(new ComandoContabilizacion
        {
            TipoOperacionCodigo = tipoOperacionCodigo,
            FechaContable = fecha,
            MonedaCodigo = monedaCodigo,
            TipoCambio = tipoCambio,
            SucursalId = sucursalId,
            DocumentoTipo = "MOVIMIENTO_CAJA",
            DocumentoId = movimientoCajaId,
            Referencia = referencia,
            Glosa = Truncar(glosa, 500),
            ImporteBase = importe,
            ImporteTotal = importe,
            CuentaContableDebeOverrideId = cuentaDebeId,
            CuentaContableHaberOverrideId = cuentaHaberId,
            ActorUsuarioId = actorUsuarioId,
            EstadoInicial = EstadoAsientoContable.Propuesto
        }, cancellationToken);

        var mc = await _context.MovimientoCaja.FirstOrDefaultAsync(m => m.MovimientoCajaId == movimientoCajaId, cancellationToken);
        if (mc is not null) mc.AsientoContableId = res.AsientoContableId;
        var mb = await _context.MovimientoBancario.FirstOrDefaultAsync(m => m.MovimientoBancarioId == movimientoBancarioId, cancellationToken);
        if (mb is not null) mb.AsientoContableId = res.AsientoContableId;
        await _context.SaveChangesAsync(cancellationToken);

        return res;
    }

    private async Task<decimal> ResolverTcAsync(string monedaCodigo, bool esBase, DateOnly fecha, CancellationToken cancellationToken)
    {
        if (esBase) return 1m;
        var tc = await _context.TipoCambio.AsNoTracking()
            .Where(t => t.MonedaOrigenCodigo == monedaCodigo && t.Fecha <= fecha)
            .OrderByDescending(t => t.Fecha)
            .FirstOrDefaultAsync(cancellationToken);
        return tc is not null && tc.TasaVenta > 0m ? tc.TasaVenta : 1m;
    }

    private static AsientoTesoreriaRespuestaDto MapearRespuesta(
        ResultadoMotorContableDto r,
        string docTipo,
        long docId) => new(
        r.AsientoContableId,
        r.NumeroAsiento,
        docTipo,
        docId,
        r.SucursalId ?? 0,
        r.FechaContable,
        r.TipoOperacionCodigo,
        r.MonedaCodigo,
        r.TipoCambio,
        r.Glosa,
        r.TotalDebe,
        r.TotalHaber,
        r.Estado,
        r.TipoResultado,
        r.Mensaje,
        r.RowVersion,
        r.Detalles);

    private static string Truncar(string texto, int max) =>
        texto.Length <= max ? texto : texto[..max];
}

using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.DTOs.Tesoreria;
using ERP_ONEMASS_BACKEND.Models.Entidades.Tesoreria;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Servicios.Tesoreria;

public sealed class BancosTesoreriaService
{
    private readonly ApplicationDbContext _context;
    private readonly ISucursalScopeService _sucursalScope;
    private readonly ContabilidadFase3Service _contabilidadFase3;

    public BancosTesoreriaService(
        ApplicationDbContext context,
        ISucursalScopeService sucursalScope,
        ContabilidadFase3Service contabilidadFase3)
    {
        _context = context;
        _sucursalScope = sucursalScope;
        _contabilidadFase3 = contabilidadFase3;
    }

    // =========================================================
    // MOVIMIENTOS BANCARIOS
    // =========================================================

    public async Task<List<MovimientoBancarioDto>> ListarMovimientosBancariosAsync(
        int? cuentaBancariaId,
        DateOnly? desde,
        DateOnly? hasta,
        CancellationToken cancellationToken,
        int? sucursalId = null)
    {
        var alcance = await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
        if (sucursalId.HasValue)
            await _sucursalScope.ValidarConsultaSucursalAsync(sucursalId.Value, cancellationToken);

        var query = _context.MovimientoBancario.AsNoTracking()
            .Where(m => m.Habilitado && m.Estado != EstadoMovimientoBancario.Anulado);

        if (sucursalId.HasValue)
            query = query.Where(m => m.SucursalId == sucursalId.Value);
        else if (!alcance.AlcanceGlobalConsulta)
            query = query.Where(m => alcance.SucursalesConsultaIds.Contains(m.SucursalId));
        if (cuentaBancariaId.HasValue)
            query = query.Where(m => m.CuentaBancariaId == cuentaBancariaId.Value);
        if (desde.HasValue)
            query = query.Where(m => m.FechaOperacion >= desde.Value);
        if (hasta.HasValue)
            query = query.Where(m => m.FechaOperacion <= hasta.Value);

        var items = await query
            .OrderByDescending(m => m.FechaOperacion)
            .ThenByDescending(m => m.MovimientoBancarioId)
            .ToListAsync(cancellationToken);

        return items.Select(MapearMovimientoBancario).ToList();
    }

    public async Task<MovimientoBancarioDto> ObtenerMovimientoBancarioPorIdAsync(long movimientoBancarioId, CancellationToken cancellationToken)
    {
        var mov = await _context.MovimientoBancario.AsNoTracking()
            .FirstOrDefaultAsync(m => m.MovimientoBancarioId == movimientoBancarioId && m.Habilitado, cancellationToken)
            ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoEncontrado, $"No existe el movimiento bancario {movimientoBancarioId}.");

        await _sucursalScope.ValidarConsultaSucursalAsync(mov.SucursalId, cancellationToken);
        return MapearMovimientoBancario(mov);
    }

    // =========================================================
    // TRANSFERENCIAS BANCARIAS ENTRE CUENTAS PROPIAS
    // =========================================================

    public async Task<TransferenciaBancariaDto> CrearTransferenciaAsync(
        CrearTransferenciaBancariaDto dto,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        if (dto.CuentaOrigenId == dto.CuentaDestinoId)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, "La cuenta bancaria origen y destino deben ser distintas.");

        await _sucursalScope.ValidarOperacionSucursalAsync(dto.SucursalOrigenId, cancellationToken);
        await _sucursalScope.ValidarOperacionSucursalAsync(dto.SucursalDestinoId, cancellationToken);
        await TesoreriaValidacionHelper.ValidarSucursalActivaAsync(_context, dto.SucursalOrigenId, cancellationToken);
        await TesoreriaValidacionHelper.ValidarSucursalActivaAsync(_context, dto.SucursalDestinoId, cancellationToken);

        var cuentaOrigen = await _context.CuentaBancaria.AsNoTracking()
            .FirstOrDefaultAsync(c => c.CuentaBancariaId == dto.CuentaOrigenId && c.Habilitado, cancellationToken)
            ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, "La cuenta bancaria origen no existe o está inactiva.");

        var cuentaDestino = await _context.CuentaBancaria.AsNoTracking()
            .FirstOrDefaultAsync(c => c.CuentaBancariaId == dto.CuentaDestinoId && c.Habilitado, cancellationToken)
            ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, "La cuenta bancaria destino no existe o está inactiva.");

        var monedaOrigen = await TesoreriaValidacionHelper.ValidarMonedaHabilitadaAsync(_context, cuentaOrigen.MonedaCodigo, cancellationToken);
        var monedaDestino = await TesoreriaValidacionHelper.ValidarMonedaHabilitadaAsync(_context, cuentaDestino.MonedaCodigo, cancellationToken);

        var fecha = dto.Fecha ?? HoraPeru.Hoy();
        decimal tipoCambio;
        decimal importeOrigen = decimal.Round(dto.ImporteOrigen, 2);
        decimal importeDestino;

        if (string.Equals(monedaOrigen.MonedaCodigo, monedaDestino.MonedaCodigo, StringComparison.OrdinalIgnoreCase))
        {
            tipoCambio = await TesoreriaValidacionHelper.ResolverTipoCambioAsync(_context, monedaOrigen, dto.TipoCambio, fecha, usarCompra: false, cancellationToken);
            if (dto.ImporteDestino.HasValue && decimal.Round(dto.ImporteDestino.Value, 2) != importeOrigen)
                throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, "En transferencias en la misma moneda, ImporteDestino debe coincidir con ImporteOrigen.");
            importeDestino = importeOrigen;
        }
        else
        {
            var monedaExtranjera = monedaOrigen.EsMonedaBase ? monedaDestino : monedaOrigen;
            tipoCambio = await TesoreriaValidacionHelper.ResolverTipoCambioAsync(_context, monedaExtranjera, dto.TipoCambio, fecha, usarCompra: false, cancellationToken);

            decimal calculado;
            if (monedaOrigen.EsMonedaBase && !monedaDestino.EsMonedaBase)
                calculado = decimal.Round(importeOrigen / tipoCambio, 2);
            else if (!monedaOrigen.EsMonedaBase && monedaDestino.EsMonedaBase)
                calculado = decimal.Round(importeOrigen * tipoCambio, 2);
            else
                calculado = decimal.Round(dto.ImporteDestino ?? (importeOrigen * tipoCambio), 2);

            if (dto.ImporteDestino.HasValue)
            {
                var solicitadoDest = decimal.Round(dto.ImporteDestino.Value, 2);
                if (Math.Abs(solicitadoDest - calculado) > 0.05m)
                    throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, $"ImporteDestino ({solicitadoDest:F2}) no es coherente con ImporteOrigen ({importeOrigen:F2}) y TipoCambio ({tipoCambio:F4}).");
                importeDestino = solicitadoDest;
            }
            else
            {
                importeDestino = calculado;
            }

            if (importeDestino <= 0m)
                throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, "El importe destino calculado debe ser mayor que cero.");
        }

        var refNorm = TesoreriaValidacionHelper.NormalizarReferencia(dto.Referencia);
        var dup = await _context.TransferenciaBancaria.AnyAsync(
            t => t.CuentaOrigenId == dto.CuentaOrigenId &&
                 t.CuentaDestinoId == dto.CuentaDestinoId &&
                 t.Referencia == refNorm &&
                 t.Habilitado &&
                 t.Estado != EstadoTransferenciaBancaria.Rechazada &&
                 t.Estado != EstadoTransferenciaBancaria.Anulada,
            cancellationToken);
        if (dup)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.Conflicto, $"Ya existe una transferencia activa entre esas cuentas con la referencia '{refNorm}'.");

        return await TesoreriaValidacionHelper.EjecutarEnTransaccionAsync(_context, async ct =>
        {
            var tr = new TransferenciaBancaria
            {
                Codigo = TesoreriaValidacionHelper.TemporalCodigo(),
                CuentaOrigenId = dto.CuentaOrigenId,
                CuentaDestinoId = dto.CuentaDestinoId,
                SucursalOrigenId = dto.SucursalOrigenId,
                SucursalDestinoId = dto.SucursalDestinoId,
                Fecha = fecha,
                MonedaOrigenCodigo = monedaOrigen.MonedaCodigo,
                MonedaDestinoCodigo = monedaDestino.MonedaCodigo,
                TipoCambio = tipoCambio,
                ImporteOrigen = importeOrigen,
                ImporteDestino = importeDestino,
                Referencia = refNorm,
                Concepto = dto.Concepto.Trim(),
                Estado = EstadoTransferenciaBancaria.Registrada,
                CreadoPorUsuarioId = usuarioId,
                FechaCreacion = DateTime.UtcNow,
                Habilitado = true,
                RowVersion = TesoreriaValidacionHelper.NuevoRowVersion()
            };

            _context.TransferenciaBancaria.Add(tr);
            await _context.SaveChangesAsync(ct);

            tr.Codigo = $"TRF-{fecha.Year}-{tr.TransferenciaBancariaId:D6}";
            await _context.SaveChangesAsync(ct);

            return MapearTransferencia(tr);
        }, cancellationToken);
    }

    public async Task<TransferenciaBancariaDto> AutorizarTransferenciaAsync(
        long transferenciaBancariaId,
        AutorizarTransferenciaBancariaDto dto,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        var reqRv = TesoreriaValidacionHelper.DecodificarRowVersion(dto.RowVersion, nameof(dto.RowVersion));

        var tr = await _context.TransferenciaBancaria
            .FirstOrDefaultAsync(t => t.TransferenciaBancariaId == transferenciaBancariaId && t.Habilitado, cancellationToken)
            ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoEncontrado, $"No existe la transferencia bancaria {transferenciaBancariaId}.");

        await _sucursalScope.ValidarOperacionSucursalAsync(tr.SucursalOrigenId, cancellationToken);
        await _sucursalScope.ValidarOperacionSucursalAsync(tr.SucursalDestinoId, cancellationToken);
        TesoreriaValidacionHelper.ValidarRowVersion(tr.RowVersion, reqRv, "La transferencia bancaria fue modificada concurrentemente.");

        if (tr.Estado != EstadoTransferenciaBancaria.Registrada)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.Conflicto, $"La transferencia {tr.Codigo} está en estado {tr.Estado} y no puede autorizarse.");

        if (tr.CreadoPorUsuarioId == usuarioId)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.NoAutorizado, "Segregación de funciones: quien registró la transferencia no puede autorizarla.");

        tr.Estado = EstadoTransferenciaBancaria.Autorizada;
        tr.AutorizadoPorUsuarioId = usuarioId;
        tr.FechaAutorizacion = DateTime.UtcNow;
        tr.ModificadoPorUsuarioId = usuarioId;
        tr.FechaModificacion = DateTime.UtcNow;
        TesoreriaValidacionHelper.AvanzarRowVersionEnMemoria(_context, tr);

        await _context.SaveChangesAsync(cancellationToken);
        return MapearTransferencia(tr);
    }

    public async Task<TransferenciaBancariaDto> EjecutarTransferenciaAsync(
        long transferenciaBancariaId,
        EjecutarTransferenciaBancariaDto dto,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        var reqRv = TesoreriaValidacionHelper.DecodificarRowVersion(dto.RowVersion, nameof(dto.RowVersion));

        var tr = await _context.TransferenciaBancaria
            .FirstOrDefaultAsync(t => t.TransferenciaBancariaId == transferenciaBancariaId && t.Habilitado, cancellationToken)
            ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoEncontrado, $"No existe la transferencia bancaria {transferenciaBancariaId}.");

        await _sucursalScope.ValidarOperacionSucursalAsync(tr.SucursalOrigenId, cancellationToken);
        await _sucursalScope.ValidarOperacionSucursalAsync(tr.SucursalDestinoId, cancellationToken);
        TesoreriaValidacionHelper.ValidarRowVersion(tr.RowVersion, reqRv, "La transferencia bancaria fue modificada concurrentemente.");

        if (tr.Estado != EstadoTransferenciaBancaria.Autorizada)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.Conflicto, $"La transferencia {tr.Codigo} debe estar autorizada antes de ejecutarse (estado actual: {tr.Estado}).");

        if (tr.CreadoPorUsuarioId == usuarioId || tr.AutorizadoPorUsuarioId == usuarioId)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.NoAutorizado, "Segregación de funciones: quien registró o autorizó la transferencia no puede ejecutarla.");

        var dupMov = await _context.MovimientoBancario.AnyAsync(
            m => m.DocumentoOrigenTipo == "TRANSFERENCIA_BANCARIA" &&
                 m.DocumentoOrigenId == tr.TransferenciaBancariaId &&
                 m.Habilitado &&
                 m.Estado != EstadoMovimientoBancario.Anulado,
            cancellationToken);
        if (dupMov)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.Conflicto, "La transferencia bancaria ya generó sus movimientos.");

        return await TesoreriaValidacionHelper.EjecutarEnTransaccionAsync(_context, async ct =>
        {
            var movSalida = new MovimientoBancario
            {
                Codigo = TesoreriaValidacionHelper.TemporalCodigo(),
                CuentaBancariaId = tr.CuentaOrigenId,
                SucursalId = tr.SucursalOrigenId,
                FechaOperacion = tr.Fecha,
                FechaValor = tr.Fecha,
                TipoMovimiento = TipoMovimientoBancario.TransferenciaSalida,
                MonedaCodigo = tr.MonedaOrigenCodigo,
                TipoCambio = tr.TipoCambio,
                Importe = tr.ImporteOrigen,
                Cargo = tr.ImporteOrigen,
                Abono = 0m,
                Referencia = tr.Referencia,
                Descripcion = $"Salida por transferencia {tr.Codigo}: {tr.Concepto}",
                DocumentoOrigenTipo = "TRANSFERENCIA_BANCARIA",
                DocumentoOrigenId = tr.TransferenciaBancariaId,
                Estado = EstadoMovimientoBancario.Confirmado,
                CreadoPorUsuarioId = usuarioId,
                FechaCreacion = DateTime.UtcNow,
                Habilitado = true
            };

            var movEntrada = new MovimientoBancario
            {
                Codigo = TesoreriaValidacionHelper.TemporalCodigo(),
                CuentaBancariaId = tr.CuentaDestinoId,
                SucursalId = tr.SucursalDestinoId,
                FechaOperacion = tr.Fecha,
                FechaValor = tr.Fecha,
                TipoMovimiento = TipoMovimientoBancario.TransferenciaEntrada,
                MonedaCodigo = tr.MonedaDestinoCodigo,
                TipoCambio = tr.TipoCambio,
                Importe = tr.ImporteDestino,
                Cargo = 0m,
                Abono = tr.ImporteDestino,
                Referencia = tr.Referencia,
                Descripcion = $"Entrada por transferencia {tr.Codigo}: {tr.Concepto}",
                DocumentoOrigenTipo = "TRANSFERENCIA_BANCARIA",
                DocumentoOrigenId = tr.TransferenciaBancariaId,
                Estado = EstadoMovimientoBancario.Confirmado,
                CreadoPorUsuarioId = usuarioId,
                FechaCreacion = DateTime.UtcNow,
                Habilitado = true
            };

            _context.MovimientoBancario.AddRange(movSalida, movEntrada);
            await _context.SaveChangesAsync(ct);

            movSalida.Codigo = $"MOVB-{tr.Fecha.Year}-{movSalida.MovimientoBancarioId:D6}";
            movEntrada.Codigo = $"MOVB-{tr.Fecha.Year}-{movEntrada.MovimientoBancarioId:D6}";

            tr.MovimientoSalidaId = movSalida.MovimientoBancarioId;
            tr.MovimientoEntradaId = movEntrada.MovimientoBancarioId;
            tr.Estado = EstadoTransferenciaBancaria.Ejecutada;
            tr.EjecutadoPorUsuarioId = usuarioId;
            tr.FechaEjecucion = DateTime.UtcNow;
            tr.ModificadoPorUsuarioId = usuarioId;
            tr.FechaModificacion = DateTime.UtcNow;
            TesoreriaValidacionHelper.AvanzarRowVersionEnMemoria(_context, tr);

            await _context.SaveChangesAsync(ct);
            return MapearTransferencia(tr);
        }, cancellationToken);
    }

    public async Task<List<TransferenciaBancariaDto>> ListarTransferenciasAsync(CancellationToken cancellationToken, int? sucursalId = null)
    {
        var alcance = await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
        if (sucursalId.HasValue)
            await _sucursalScope.ValidarConsultaSucursalAsync(sucursalId.Value, cancellationToken);

        var query = _context.TransferenciaBancaria.AsNoTracking().Where(t => t.Habilitado);

        if (sucursalId.HasValue)
        {
            query = query.Where(t =>
                t.SucursalOrigenId == sucursalId.Value ||
                t.SucursalDestinoId == sucursalId.Value);
        }
        else if (!alcance.AlcanceGlobalConsulta)
        {
            query = query.Where(t =>
                alcance.SucursalesConsultaIds.Contains(t.SucursalOrigenId) ||
                alcance.SucursalesConsultaIds.Contains(t.SucursalDestinoId));
        }

        var items = await query.OrderByDescending(t => t.TransferenciaBancariaId).ToListAsync(cancellationToken);
        return items.Select(MapearTransferencia).ToList();
    }

    public async Task<TransferenciaBancariaDto> ObtenerTransferenciaPorIdAsync(long transferenciaBancariaId, CancellationToken cancellationToken)
    {
        var tr = await _context.TransferenciaBancaria.AsNoTracking()
            .FirstOrDefaultAsync(t => t.TransferenciaBancariaId == transferenciaBancariaId && t.Habilitado, cancellationToken)
            ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoEncontrado, $"No existe la transferencia bancaria {transferenciaBancariaId}.");

        var alcance = await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
        if (!alcance.AlcanceGlobalConsulta &&
            !alcance.SucursalesConsultaIds.Contains(tr.SucursalOrigenId) &&
            !alcance.SucursalesConsultaIds.Contains(tr.SucursalDestinoId))
        {
            throw new AlcanceSucursalException(TipoErrorAlcanceSucursal.AccesoDenegado, "No tiene permiso para consultar esta transferencia bancaria.");
        }

        return MapearTransferencia(tr);
    }

    // =========================================================
    // DEPÓSITO CAJA -> BANCO Y RETIRO BANCO -> CAJA
    // =========================================================

    public async Task<OperacionCajaBancoRespuestaDto> RegistrarDepositoCajaBancoAsync(
        OperacionCajaBancoDto dto,
        int usuarioId,
        CancellationToken cancellationToken) =>
        await EjecutarOperacionCajaBancoAsync(esDepositoCajaABanco: true, dto, usuarioId, cancellationToken);

    public async Task<OperacionCajaBancoRespuestaDto> RegistrarRetiroBancoCajaAsync(
        OperacionCajaBancoDto dto,
        int usuarioId,
        CancellationToken cancellationToken) =>
        await EjecutarOperacionCajaBancoAsync(esDepositoCajaABanco: false, dto, usuarioId, cancellationToken);

    private async Task<OperacionCajaBancoRespuestaDto> EjecutarOperacionCajaBancoAsync(
        bool esDepositoCajaABanco,
        OperacionCajaBancoDto dto,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        var caja = await _context.Caja.AsNoTracking()
            .FirstOrDefaultAsync(c => c.CajaId == dto.CajaId && c.Habilitado && c.Estado == EstadoCaja.Activa, cancellationToken)
            ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, "La caja no existe o no está activa.");

        await _sucursalScope.ValidarOperacionSucursalAsync(caja.SucursalId, cancellationToken);

        var cuenta = await _context.CuentaBancaria.AsNoTracking()
            .FirstOrDefaultAsync(c => c.CuentaBancariaId == dto.CuentaBancariaId && c.Habilitado, cancellationToken)
            ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, "La cuenta bancaria no existe o está inactiva.");

        if (!string.Equals(caja.MonedaCodigo, cuenta.MonedaCodigo, StringComparison.OrdinalIgnoreCase))
            throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, $"La moneda de la caja ({caja.MonedaCodigo}) no coincide con la de la cuenta bancaria ({cuenta.MonedaCodigo}).");

        if (!cuenta.CuentaContableId.HasValue)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, "La cuenta bancaria no tiene CuentaContableId configurada.");

        if (caja.CuentaContableId == cuenta.CuentaContableId.Value)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, "La cuenta contable de la caja y del banco deben ser distintas.");

        var sesion = await _context.CajaSesion
            .FirstOrDefaultAsync(s => s.CajaId == caja.CajaId && s.Estado == EstadoCajaSesion.Abierta && s.Habilitado, cancellationToken)
            ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, "La caja debe tener una sesión abierta.");

        var importe = decimal.Round(dto.Importe, 2);
        if (esDepositoCajaABanco && sesion.SaldoTeorico < importe)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, $"Saldo insuficiente en caja para depositar al banco (disponible: {sesion.SaldoTeorico:F2}, requerido: {importe:F2}).");

        var fecha = dto.Fecha ?? HoraPeru.Hoy();
        var refNorm = TesoreriaValidacionHelper.NormalizarReferencia(dto.Referencia);
        var docTipo = esDepositoCajaABanco ? "DEPOSITO_CAJA_BANCO" : "RETIRO_BANCO_CAJA";

        var dupRef = await _context.MovimientoCaja.AnyAsync(
            m => m.CajaId == caja.CajaId && m.DocumentoOrigenTipo == docTipo && m.Referencia == refNorm && m.Habilitado,
            cancellationToken);
        if (dupRef)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.Conflicto, $"Ya existe un movimiento {docTipo} con la referencia '{refNorm}'.");

        var tipoOpContable = esDepositoCajaABanco
            ? DAParametrizacionContable.DepositoCajaBanco
            : DAParametrizacionContable.RetiroBancoCaja;

        // Validar precondiciones contables antes de confirmar movimientos para evitar estados huérfanos
        var tieneParam = await _context.ParametrizacionContable.AsNoTracking()
            .AnyAsync(p => p.Habilitado && p.TipoOperacionCodigo == tipoOpContable && p.FechaInicio <= fecha && (!p.FechaFin.HasValue || p.FechaFin.Value >= fecha), cancellationToken);
        if (!tieneParam)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, $"No existe parametrización contable vigente para '{tipoOpContable}' al {fecha:yyyy-MM-dd}.");

        var tienePeriodo = await _context.PeriodoContable.AsNoTracking()
            .AnyAsync(p => p.Habilitado && p.Estado == EstadoPeriodoContable.Abierto && p.Anio == fecha.Year && p.Mes == fecha.Month, cancellationToken);
        if (!tienePeriodo)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.Conflicto, $"El periodo contable {fecha:yyyy-MM} no está abierto.");

        var moneda = await TesoreriaValidacionHelper.ValidarMonedaHabilitadaAsync(_context, caja.MonedaCodigo, cancellationToken);
        var tc = await TesoreriaValidacionHelper.ResolverTipoCambioAsync(_context, moneda, null, fecha, usarCompra: !esDepositoCajaABanco, cancellationToken);

        var (movCaja, movBanco) = await TesoreriaValidacionHelper.EjecutarEnTransaccionAsync(_context, async ct =>
        {
            var saldoAnterior = sesion.SaldoTeorico;
            var saldoPosterior = decimal.Round(esDepositoCajaABanco ? saldoAnterior - importe : saldoAnterior + importe, 2);
            var ahora = HoraPeru.Ahora();

            var mc = new MovimientoCaja
            {
                Codigo = TesoreriaValidacionHelper.TemporalCodigo(),
                CajaId = caja.CajaId,
                CajaSesionId = sesion.CajaSesionId,
                SucursalId = caja.SucursalId,
                FechaHora = ahora,
                TipoMovimiento = TipoMovimientoCaja.Transferencia,
                MonedaCodigo = caja.MonedaCodigo,
                Importe = importe,
                EsIngreso = !esDepositoCajaABanco,
                SaldoAnterior = saldoAnterior,
                SaldoPosterior = saldoPosterior,
                Referencia = refNorm,
                Concepto = dto.Concepto.Trim(),
                DocumentoOrigenTipo = docTipo,
                CreadoPorUsuarioId = usuarioId,
                FechaCreacion = DateTime.UtcNow,
                Habilitado = true
            };

            sesion.SaldoTeorico = saldoPosterior;
            sesion.ModificadoPorUsuarioId = usuarioId;
            sesion.FechaModificacion = DateTime.UtcNow;

            _context.MovimientoCaja.Add(mc);
            await _context.SaveChangesAsync(ct);
            mc.Codigo = $"MCJ-{fecha.Year}-{mc.MovimientoCajaId:D6}";

            var mb = new MovimientoBancario
            {
                Codigo = TesoreriaValidacionHelper.TemporalCodigo(),
                CuentaBancariaId = cuenta.CuentaBancariaId,
                SucursalId = caja.SucursalId,
                FechaOperacion = fecha,
                FechaValor = fecha,
                TipoMovimiento = esDepositoCajaABanco ? TipoMovimientoBancario.Deposito : TipoMovimientoBancario.Retiro,
                MonedaCodigo = cuenta.MonedaCodigo,
                TipoCambio = tc,
                Importe = importe,
                Cargo = esDepositoCajaABanco ? 0m : importe,
                Abono = esDepositoCajaABanco ? importe : 0m,
                Referencia = refNorm,
                Descripcion = dto.Concepto.Trim(),
                DocumentoOrigenTipo = docTipo,
                DocumentoOrigenId = mc.MovimientoCajaId,
                Estado = EstadoMovimientoBancario.Confirmado,
                CreadoPorUsuarioId = usuarioId,
                FechaCreacion = DateTime.UtcNow,
                Habilitado = true
            };

            _context.MovimientoBancario.Add(mb);
            await _context.SaveChangesAsync(ct);
            mb.Codigo = $"MOVB-{fecha.Year}-{mb.MovimientoBancarioId:D6}";
            mc.DocumentoOrigenId = mb.MovimientoBancarioId;

            await _context.SaveChangesAsync(ct);
            return (mc, mb);
        }, cancellationToken);

        var resAsiento = await _contabilidadFase3.GenerarAsientoCajaBancoInternoAsync(
            tipoOpContable,
            movCaja.MovimientoCajaId,
            movBanco.MovimientoBancarioId,
            caja.SucursalId,
            fecha,
            caja.MonedaCodigo,
            tc,
            importe,
            refNorm,
            $"{(esDepositoCajaABanco ? "Depósito caja a banco" : "Retiro banco a caja")} {caja.Codigo} <-> {cuenta.NumeroCuenta} (Ref:{refNorm})",
            esDepositoCajaABanco ? cuenta.CuentaContableId.Value : caja.CuentaContableId,
            esDepositoCajaABanco ? caja.CuentaContableId : cuenta.CuentaContableId.Value,
            usuarioId,
            cancellationToken);

        return new OperacionCajaBancoRespuestaDto(
            tipoOpContable,
            caja.CajaId,
            sesion.CajaSesionId,
            cuenta.CuentaBancariaId,
            movCaja.MovimientoCajaId,
            movBanco.MovimientoBancarioId,
            importe,
            sesion.SaldoTeorico,
            refNorm,
            resAsiento.AsientoContableId,
            resAsiento.NumeroAsiento,
            resAsiento.Estado);
    }

    // =========================================================
    // COMISIONES Y CARGOS BANCARIOS
    // =========================================================

    public async Task<ComisionBancariaDto> RegistrarComisionBancariaAsync(
        RegistrarComisionBancariaDto dto,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        await _sucursalScope.ValidarOperacionSucursalAsync(dto.SucursalId, cancellationToken);
        await TesoreriaValidacionHelper.ValidarSucursalActivaAsync(_context, dto.SucursalId, cancellationToken);

        var cuenta = await _context.CuentaBancaria.AsNoTracking()
            .FirstOrDefaultAsync(c => c.CuentaBancariaId == dto.CuentaBancariaId && c.Habilitado, cancellationToken)
            ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, "La cuenta bancaria no existe o está inactiva.");

        if (dto.CategoriaEgresoId.HasValue)
        {
            var catOk = await _context.CategoriaEgreso.AsNoTracking()
                .AnyAsync(c => c.CategoriaEgresoId == dto.CategoriaEgresoId.Value && c.Habilitado, cancellationToken);
            if (!catOk)
                throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, "La categoría de egreso no existe o está inhabilitada.");
        }

        await TesoreriaValidacionHelper.ValidarCentroCostoExisteAsync(_context, dto.CentroCostoId, cancellationToken);

        var moneda = await TesoreriaValidacionHelper.ValidarMonedaHabilitadaAsync(_context, cuenta.MonedaCodigo, cancellationToken);
        var fecha = dto.Fecha ?? HoraPeru.Hoy();
        var tc = await TesoreriaValidacionHelper.ResolverTipoCambioAsync(_context, moneda, dto.TipoCambio, fecha, usarCompra: false, cancellationToken);
        var refNorm = TesoreriaValidacionHelper.NormalizarReferencia(dto.Referencia);
        var importe = decimal.Round(dto.Importe, 2);

        var dup = await _context.ComisionBancaria.AnyAsync(
            c => c.CuentaBancariaId == cuenta.CuentaBancariaId &&
                 c.Referencia == refNorm &&
                 c.Fecha == fecha &&
                 c.Importe == importe &&
                 c.Habilitado &&
                 c.Estado != EstadoComisionBancaria.Anulada,
            cancellationToken);
        if (dup)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.Conflicto, $"Ya existe una comisión bancaria registrada para esa cuenta, fecha, importe y referencia '{refNorm}'.");

        return await TesoreriaValidacionHelper.EjecutarEnTransaccionAsync(_context, async ct =>
        {
            var comision = new ComisionBancaria
            {
                Codigo = TesoreriaValidacionHelper.TemporalCodigo(),
                CuentaBancariaId = cuenta.CuentaBancariaId,
                SucursalId = dto.SucursalId,
                CentroCostoId = dto.CentroCostoId,
                CategoriaEgresoId = dto.CategoriaEgresoId,
                Fecha = fecha,
                MonedaCodigo = moneda.MonedaCodigo,
                TipoCambio = tc,
                Importe = importe,
                Referencia = refNorm,
                Concepto = dto.Concepto.Trim(),
                Estado = EstadoComisionBancaria.Confirmada,
                CreadoPorUsuarioId = usuarioId,
                FechaCreacion = DateTime.UtcNow,
                Habilitado = true,
                RowVersion = TesoreriaValidacionHelper.NuevoRowVersion()
            };

            _context.ComisionBancaria.Add(comision);
            await _context.SaveChangesAsync(ct);
            comision.Codigo = $"COMI-{fecha.Year}-{comision.ComisionBancariaId:D6}";

            var movBanco = new MovimientoBancario
            {
                Codigo = TesoreriaValidacionHelper.TemporalCodigo(),
                CuentaBancariaId = cuenta.CuentaBancariaId,
                SucursalId = dto.SucursalId,
                FechaOperacion = fecha,
                FechaValor = fecha,
                TipoMovimiento = TipoMovimientoBancario.Comision,
                MonedaCodigo = moneda.MonedaCodigo,
                TipoCambio = tc,
                Importe = importe,
                Cargo = importe,
                Abono = 0m,
                Referencia = refNorm,
                Descripcion = dto.Concepto.Trim(),
                DocumentoOrigenTipo = "COMISION_BANCARIA",
                DocumentoOrigenId = comision.ComisionBancariaId,
                Estado = EstadoMovimientoBancario.Confirmado,
                CreadoPorUsuarioId = usuarioId,
                FechaCreacion = DateTime.UtcNow,
                Habilitado = true
            };

            _context.MovimientoBancario.Add(movBanco);
            await _context.SaveChangesAsync(ct);
            movBanco.Codigo = $"MOVB-{fecha.Year}-{movBanco.MovimientoBancarioId:D6}";
            comision.MovimientoBancarioId = movBanco.MovimientoBancarioId;

            await _context.SaveChangesAsync(ct);
            return MapearComision(comision);
        }, cancellationToken);
    }

    public async Task<List<ComisionBancariaDto>> ListarComisionesAsync(int? cuentaBancariaId, CancellationToken cancellationToken, int? sucursalId = null)
    {
        var alcance = await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
        if (sucursalId.HasValue)
            await _sucursalScope.ValidarConsultaSucursalAsync(sucursalId.Value, cancellationToken);

        var query = _context.ComisionBancaria.AsNoTracking().Where(c => c.Habilitado);

        if (sucursalId.HasValue)
            query = query.Where(c => c.SucursalId == sucursalId.Value);
        else if (!alcance.AlcanceGlobalConsulta)
            query = query.Where(c => alcance.SucursalesConsultaIds.Contains(c.SucursalId));
        if (cuentaBancariaId.HasValue)
            query = query.Where(c => c.CuentaBancariaId == cuentaBancariaId.Value);

        var items = await query.OrderByDescending(c => c.ComisionBancariaId).ToListAsync(cancellationToken);
        return items.Select(MapearComision).ToList();
    }

    private static MovimientoBancarioDto MapearMovimientoBancario(MovimientoBancario m) => new(
        m.MovimientoBancarioId,
        m.Codigo,
        m.CuentaBancariaId,
        m.SucursalId,
        m.FechaOperacion,
        m.FechaValor,
        m.TipoMovimiento.ToString(),
        m.MonedaCodigo,
        m.TipoCambio,
        m.Importe,
        m.Cargo,
        m.Abono,
        m.Referencia,
        m.Descripcion,
        m.DocumentoOrigenTipo,
        m.DocumentoOrigenId,
        m.Estado.ToString(),
        m.AsientoContableId,
        m.Conciliado,
        m.CreadoPorUsuarioId,
        Convert.ToBase64String(m.RowVersion));

    private static TransferenciaBancariaDto MapearTransferencia(TransferenciaBancaria t) => new(
        t.TransferenciaBancariaId,
        t.Codigo,
        t.CuentaOrigenId,
        t.CuentaDestinoId,
        t.SucursalOrigenId,
        t.SucursalDestinoId,
        t.Fecha,
        t.MonedaOrigenCodigo,
        t.MonedaDestinoCodigo,
        t.TipoCambio,
        t.ImporteOrigen,
        t.ImporteDestino,
        t.Referencia,
        t.Concepto,
        t.Estado.ToString(),
        t.CreadoPorUsuarioId,
        t.AutorizadoPorUsuarioId,
        t.EjecutadoPorUsuarioId,
        t.MovimientoSalidaId,
        t.MovimientoEntradaId,
        t.AsientoContableId,
        Convert.ToBase64String(t.RowVersion));

    private static ComisionBancariaDto MapearComision(ComisionBancaria c) => new(
        c.ComisionBancariaId,
        c.Codigo,
        c.CuentaBancariaId,
        c.SucursalId,
        c.CentroCostoId,
        c.CategoriaEgresoId,
        c.Fecha,
        c.MonedaCodigo,
        c.TipoCambio,
        c.Importe,
        c.Referencia,
        c.Concepto,
        c.Estado.ToString(),
        c.MovimientoBancarioId,
        c.AsientoContableId,
        c.CreadoPorUsuarioId,
        Convert.ToBase64String(c.RowVersion));
}

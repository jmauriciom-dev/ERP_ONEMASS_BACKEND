using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Models.DTOs.Tesoreria;
using ERP_ONEMASS_BACKEND.Models.Entidades.Tesoreria;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Servicios.Tesoreria;

public sealed class CajaFondoFijoService
{
    private static readonly string[] MediosPagoPermitidos = ["EFECTIVO", "TRANSFERENCIA", "DEPOSITO", "CHEQUE", "TARJETA"];

    private readonly ApplicationDbContext _context;
    private readonly ISucursalScopeService _sucursalScope;

    public CajaFondoFijoService(
        ApplicationDbContext context,
        ISucursalScopeService sucursalScope)
    {
        _context = context;
        _sucursalScope = sucursalScope;
    }

    // =========================================================
    // CAJA Y SESIONES DE CAJA
    // =========================================================

    public async Task<CajaDto> CrearCajaAsync(
        CrearCajaDto dto,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        await _sucursalScope.ValidarOperacionSucursalAsync(dto.SucursalId, cancellationToken);
        await TesoreriaValidacionHelper.ValidarSucursalActivaAsync(_context, dto.SucursalId, cancellationToken);
        var moneda = await TesoreriaValidacionHelper.ValidarMonedaHabilitadaAsync(_context, dto.MonedaCodigo, cancellationToken);
        await TesoreriaValidacionHelper.ValidarCuentaContableActivaMovimientoAsync(_context, dto.CuentaContableId, "caja", cancellationToken);

        var codigo = dto.Codigo.Trim().ToUpperInvariant();
        if (await _context.Caja.AnyAsync(c => c.Codigo == codigo, cancellationToken))
            throw new TesoreriaOperacionException(TipoErrorTesoreria.Conflicto, $"Ya existe una caja con código '{codigo}'.");

        var entidad = new Caja
        {
            Codigo = codigo,
            Nombre = dto.Nombre.Trim(),
            SucursalId = dto.SucursalId,
            MonedaCodigo = moneda.MonedaCodigo,
            CuentaContableId = dto.CuentaContableId,
            ResponsableUsuarioId = dto.ResponsableUsuarioId,
            ToleranciaDiferencia = decimal.Round(dto.ToleranciaDiferencia, 2),
            Estado = EstadoCaja.Activa,
            CreadoPorUsuarioId = usuarioId,
            FechaCreacion = DateTime.UtcNow,
            Habilitado = true,
            RowVersion = TesoreriaValidacionHelper.NuevoRowVersion()
        };

        _context.Caja.Add(entidad);
        await _context.SaveChangesAsync(cancellationToken);

        return await ObtenerCajaPorIdInternaAsync(entidad.CajaId, cancellationToken);
    }

    public async Task<List<CajaDto>> ListarCajasAsync(int? sucursalId, CancellationToken cancellationToken)
    {
        var alcance = await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
        if (sucursalId.HasValue)
            await _sucursalScope.ValidarConsultaSucursalAsync(sucursalId.Value, cancellationToken);

        var query = _context.Caja.AsNoTracking().Where(c => c.Habilitado);
        if (sucursalId.HasValue)
            query = query.Where(c => c.SucursalId == sucursalId.Value);
        else if (!alcance.AlcanceGlobalConsulta)
            query = query.Where(c => alcance.SucursalesConsultaIds.Contains(c.SucursalId));

        var cajas = await query
            .Include(c => c.Sesiones.Where(s => s.Estado == EstadoCajaSesion.Abierta && s.Habilitado))
            .OrderBy(c => c.Codigo)
            .ToListAsync(cancellationToken);

        return cajas.Select(MapearCaja).ToList();
    }

    public async Task<CajaDto> ObtenerCajaPorIdAsync(int cajaId, CancellationToken cancellationToken)
    {
        var dto = await ObtenerCajaPorIdInternaAsync(cajaId, cancellationToken);
        await _sucursalScope.ValidarConsultaSucursalAsync(dto.SucursalId, cancellationToken);
        return dto;
    }

    public async Task<CajaSesionDto> AbrirCajaAsync(
        int cajaId,
        AbrirCajaDto dto,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        var caja = await _context.Caja
            .FirstOrDefaultAsync(c => c.CajaId == cajaId && c.Habilitado, cancellationToken)
            ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoEncontrado, $"No existe la caja {cajaId}.");

        await _sucursalScope.ValidarOperacionSucursalAsync(caja.SucursalId, cancellationToken);
        if (caja.Estado != EstadoCaja.Activa)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, $"La caja '{caja.Codigo}' se encuentra en estado {caja.Estado} y no puede abrirse.");

        var existeAbierta = await _context.CajaSesion.AnyAsync(
            s => s.CajaId == cajaId &&
                 (s.Estado == EstadoCajaSesion.Abierta || s.Estado == EstadoCajaSesion.EnCierre) &&
                 s.Habilitado,
            cancellationToken);
        if (existeAbierta)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.Conflicto, $"La caja '{caja.Codigo}' ya tiene una sesión abierta.");

        var sesionId = await TesoreriaValidacionHelper.EjecutarEnTransaccionAsync(_context, async ct =>
        {
            var ahora = HoraPeru.Ahora();
            var saldoInicial = decimal.Round(dto.SaldoInicial, 2);

            var sesion = new CajaSesion
            {
                CajaId = caja.CajaId,
                UsuarioAperturaId = usuarioId,
                FechaHoraApertura = ahora,
                SaldoInicial = saldoInicial,
                SaldoTeorico = saldoInicial,
                Estado = EstadoCajaSesion.Abierta,
                Observacion = dto.Observacion?.Trim(),
                CreadoPorUsuarioId = usuarioId,
                FechaCreacion = DateTime.UtcNow,
                Habilitado = true,
                RowVersion = TesoreriaValidacionHelper.NuevoRowVersion()
            };

            _context.CajaSesion.Add(sesion);
            await _context.SaveChangesAsync(ct);

            var mov = new MovimientoCaja
            {
                Codigo = TesoreriaValidacionHelper.TemporalCodigo(),
                CajaId = caja.CajaId,
                CajaSesionId = sesion.CajaSesionId,
                SucursalId = caja.SucursalId,
                FechaHora = ahora,
                TipoMovimiento = TipoMovimientoCaja.Apertura,
                MonedaCodigo = caja.MonedaCodigo,
                Importe = saldoInicial,
                EsIngreso = true,
                SaldoAnterior = 0m,
                SaldoPosterior = saldoInicial,
                Referencia = $"APE-{sesion.CajaSesionId:D6}",
                Concepto = string.IsNullOrWhiteSpace(dto.Observacion) ? "Apertura de sesión de caja" : dto.Observacion.Trim(),
                DocumentoOrigenTipo = "CAJA_SESION",
                DocumentoOrigenId = sesion.CajaSesionId,
                CreadoPorUsuarioId = usuarioId,
                FechaCreacion = DateTime.UtcNow,
                Habilitado = true
            };

            _context.MovimientoCaja.Add(mov);
            await _context.SaveChangesAsync(ct);
            mov.Codigo = $"MCJ-{ahora.Year}-{mov.MovimientoCajaId:D6}";
            await _context.SaveChangesAsync(ct);
            return sesion.CajaSesionId;
        }, cancellationToken);

        return await ObtenerSesionInternaAsync(sesionId, cancellationToken);
    }

    public async Task<MovimientoCajaDto> RegistrarMovimientoCajaAsync(
        int cajaId,
        RegistrarMovimientoCajaDto dto,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        var caja = await _context.Caja.AsNoTracking()
            .FirstOrDefaultAsync(c => c.CajaId == cajaId && c.Habilitado, cancellationToken)
            ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoEncontrado, $"No existe la caja {cajaId}.");

        await _sucursalScope.ValidarOperacionSucursalAsync(caja.SucursalId, cancellationToken);
        if (caja.Estado != EstadoCaja.Activa)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, "La caja no está activa.");

        var sesion = await _context.CajaSesion
            .FirstOrDefaultAsync(s => s.CajaId == cajaId && s.Estado == EstadoCajaSesion.Abierta && s.Habilitado, cancellationToken)
            ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, "La caja debe tener una sesión abierta para registrar movimientos.");

        var tipoText = dto.TipoMovimiento.Trim().ToUpperInvariant();
        var (tipoEnum, esIngreso) = tipoText switch
        {
            "INGRESO" => (TipoMovimientoCaja.Ingreso, true),
            "EGRESO" => (TipoMovimientoCaja.Egreso, false),
            "TRANSFERENCIA" => (TipoMovimientoCaja.Transferencia, dto.EsIngreso),
            "REPOSICION" => (TipoMovimientoCaja.Reposicion, dto.EsIngreso),
            "RENDICION" => (TipoMovimientoCaja.Rendicion, dto.EsIngreso),
            "AJUSTE" or "AJUSTE_AUTORIZADO" => (TipoMovimientoCaja.AjusteAutorizado, dto.EsIngreso),
            _ => throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, $"Tipo de movimiento de caja '{dto.TipoMovimiento}' no soportado.")
        };

        var refNorm = TesoreriaValidacionHelper.NormalizarReferencia(dto.Referencia);
        var dup = await _context.MovimientoCaja.AnyAsync(
            m => m.CajaId == cajaId && m.TipoMovimiento == tipoEnum && m.Referencia == refNorm && m.Habilitado,
            cancellationToken);
        if (dup)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.Conflicto, $"Ya existe un movimiento de caja {tipoEnum} con la referencia '{refNorm}'.");

        var importe = decimal.Round(dto.Importe, 2);
        var saldoAnterior = sesion.SaldoTeorico;
        if (!esIngreso && saldoAnterior < importe)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, $"Saldo insuficiente en caja (disponible: {saldoAnterior:F2}, requerido: {importe:F2}).");

        var saldoPosterior = decimal.Round(esIngreso ? saldoAnterior + importe : saldoAnterior - importe, 2);
        var ahora = HoraPeru.Ahora();

        return await TesoreriaValidacionHelper.EjecutarEnTransaccionAsync(_context, async ct =>
        {
            var mov = new MovimientoCaja
            {
                Codigo = TesoreriaValidacionHelper.TemporalCodigo(),
                CajaId = caja.CajaId,
                CajaSesionId = sesion.CajaSesionId,
                SucursalId = caja.SucursalId,
                FechaHora = ahora,
                TipoMovimiento = tipoEnum,
                MonedaCodigo = caja.MonedaCodigo,
                Importe = importe,
                EsIngreso = esIngreso,
                SaldoAnterior = saldoAnterior,
                SaldoPosterior = saldoPosterior,
                Referencia = refNorm,
                Concepto = dto.Concepto.Trim(),
                DocumentoOrigenTipo = "MOVIMIENTO_MANUAL",
                CreadoPorUsuarioId = usuarioId,
                FechaCreacion = DateTime.UtcNow,
                Habilitado = true
            };

            sesion.SaldoTeorico = saldoPosterior;
            sesion.ModificadoPorUsuarioId = usuarioId;
            sesion.FechaModificacion = DateTime.UtcNow;

            _context.MovimientoCaja.Add(mov);
            await _context.SaveChangesAsync(ct);
            mov.Codigo = $"MCJ-{ahora.Year}-{mov.MovimientoCajaId:D6}";
            await _context.SaveChangesAsync(ct);

            return MapearMovimientoCaja(mov);
        }, cancellationToken);
    }

    public async Task<ArqueoCajaDto> RegistrarArqueoAsync(
        int cajaId,
        RegistrarArqueoCajaDto dto,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        var caja = await _context.Caja.AsNoTracking()
            .FirstOrDefaultAsync(c => c.CajaId == cajaId && c.Habilitado, cancellationToken)
            ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoEncontrado, $"No existe la caja {cajaId}.");

        await _sucursalScope.ValidarOperacionSucursalAsync(caja.SucursalId, cancellationToken);

        var sesion = await _context.CajaSesion
            .FirstOrDefaultAsync(s => s.CajaId == cajaId && s.Estado == EstadoCajaSesion.Abierta && s.Habilitado, cancellationToken)
            ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, "La caja no tiene una sesión abierta para realizar arqueo.");

        var detalles = new List<ArqueoCajaDetalle>();
        var efectivoContado = decimal.Round(dto.EfectivoContado, 2);

        if (dto.Detalles is { Count: > 0 })
        {
            decimal sumaDetalles = 0m;
            foreach (var d in dto.Detalles)
            {
                var subtotal = decimal.Round(d.Denominacion * d.Cantidad, 2);
                sumaDetalles += subtotal;
                detalles.Add(new ArqueoCajaDetalle
                {
                    Denominacion = decimal.Round(d.Denominacion, 2),
                    Cantidad = d.Cantidad,
                    Subtotal = subtotal,
                    CreadoPorUsuarioId = usuarioId,
                    FechaCreacion = DateTime.UtcNow,
                    Habilitado = true
                });
            }

            sumaDetalles = decimal.Round(sumaDetalles, 2);
            if (efectivoContado > 0m && sumaDetalles != efectivoContado)
                throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, $"La suma de denominaciones ({sumaDetalles:F2}) no coincide con el efectivo contado ({efectivoContado:F2}).");

            if (efectivoContado == 0m)
                efectivoContado = sumaDetalles;
        }

        var otros = decimal.Round(dto.OtrosMedios, 2);
        var totalContado = decimal.Round(efectivoContado + otros, 2);
        var diferencia = decimal.Round(totalContado - sesion.SaldoTeorico, 2);

        var estadoArqueo = diferencia == 0m
            ? EstadoArqueoCaja.Conforme
            : Math.Abs(diferencia) <= caja.ToleranciaDiferencia
                ? EstadoArqueoCaja.Registrado
                : EstadoArqueoCaja.Observado;

        var arqueo = new ArqueoCaja
        {
            CajaId = caja.CajaId,
            CajaSesionId = sesion.CajaSesionId,
            FechaHora = HoraPeru.Ahora(),
            SaldoTeorico = sesion.SaldoTeorico,
            EfectivoContado = efectivoContado,
            OtrosMedios = otros,
            TotalContado = totalContado,
            Diferencia = diferencia,
            Observacion = dto.Observacion?.Trim(),
            Estado = estadoArqueo,
            UsuarioArqueoId = usuarioId,
            CreadoPorUsuarioId = usuarioId,
            FechaCreacion = DateTime.UtcNow,
            Habilitado = true,
            RowVersion = TesoreriaValidacionHelper.NuevoRowVersion(),
            Detalles = detalles
        };

        _context.ArqueoCaja.Add(arqueo);
        await _context.SaveChangesAsync(cancellationToken);

        return MapearArqueo(arqueo);
    }

    public async Task<CajaSesionDto> CerrarCajaAsync(
        int cajaId,
        CerrarCajaDto dto,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        var reqRv = TesoreriaValidacionHelper.DecodificarRowVersion(dto.RowVersion, nameof(dto.RowVersion));

        var caja = await _context.Caja.AsNoTracking()
            .FirstOrDefaultAsync(c => c.CajaId == cajaId && c.Habilitado, cancellationToken)
            ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoEncontrado, $"No existe la caja {cajaId}.");

        await _sucursalScope.ValidarOperacionSucursalAsync(caja.SucursalId, cancellationToken);

        var sesion = await _context.CajaSesion
            .FirstOrDefaultAsync(s => s.CajaId == cajaId && (s.Estado == EstadoCajaSesion.Abierta || s.Estado == EstadoCajaSesion.EnCierre) && s.Habilitado, cancellationToken)
            ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.Conflicto, "La caja no tiene una sesión abierta para cerrar.");

        TesoreriaValidacionHelper.ValidarRowVersion(sesion.RowVersion, reqRv, "La sesión de caja fue modificada concurrentemente.");

        var saldoContado = decimal.Round(dto.SaldoContado, 2);
        var diferencia = decimal.Round(saldoContado - sesion.SaldoTeorico, 2);

        if (diferencia != 0m && string.IsNullOrWhiteSpace(dto.MotivoDiferencia))
            throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, "Debe especificar MotivoDiferencia cuando existe diferencia entre el saldo teórico y el contado.");

        if (Math.Abs(diferencia) > caja.ToleranciaDiferencia && !sesion.AprobadoDiferenciaPorUsuarioId.HasValue)
        {
            throw new TesoreriaOperacionException(
                TipoErrorTesoreria.NoProcesable,
                $"La diferencia de caja ({diferencia:F2}) supera la tolerancia permitida ({caja.ToleranciaDiferencia:F2}) y requiere aprobación de diferencia antes del cierre.");
        }

        await TesoreriaValidacionHelper.EjecutarEnTransaccionAsync(_context, async ct =>
        {
            var ahora = HoraPeru.Ahora();
            var saldoTeoricoAnterior = sesion.SaldoTeorico;

            var movCierre = new MovimientoCaja
            {
                Codigo = TesoreriaValidacionHelper.TemporalCodigo(),
                CajaId = caja.CajaId,
                CajaSesionId = sesion.CajaSesionId,
                SucursalId = caja.SucursalId,
                FechaHora = ahora,
                TipoMovimiento = TipoMovimientoCaja.Cierre,
                MonedaCodigo = caja.MonedaCodigo,
                Importe = Math.Abs(diferencia),
                EsIngreso = diferencia >= 0m,
                SaldoAnterior = saldoTeoricoAnterior,
                SaldoPosterior = saldoContado,
                Referencia = $"CIE-{sesion.CajaSesionId:D6}",
                Concepto = diferencia == 0m
                    ? "Cierre conforme de sesión de caja"
                    : $"Cierre de sesión de caja con diferencia ({diferencia:F2}): {dto.MotivoDiferencia?.Trim()}",
                DocumentoOrigenTipo = "CAJA_SESION",
                DocumentoOrigenId = sesion.CajaSesionId,
                CreadoPorUsuarioId = usuarioId,
                FechaCreacion = DateTime.UtcNow,
                Habilitado = true
            };

            _context.MovimientoCaja.Add(movCierre);

            sesion.SaldoContado = saldoContado;
            sesion.Diferencia = diferencia;
            sesion.MotivoDiferencia = dto.MotivoDiferencia?.Trim();
            sesion.Observacion = dto.Observacion?.Trim() ?? sesion.Observacion;
            sesion.UsuarioCierreId = usuarioId;
            sesion.FechaHoraCierre = ahora;
            sesion.Estado = EstadoCajaSesion.Cerrada;
            sesion.ModificadoPorUsuarioId = usuarioId;
            sesion.FechaModificacion = DateTime.UtcNow;
            TesoreriaValidacionHelper.AvanzarRowVersionEnMemoria(_context, sesion);

            await _context.SaveChangesAsync(ct);
            movCierre.Codigo = $"MCJ-{ahora.Year}-{movCierre.MovimientoCajaId:D6}";
            await _context.SaveChangesAsync(ct);
            return sesion.CajaSesionId;
        }, cancellationToken);

        return await ObtenerSesionInternaAsync(sesion.CajaSesionId, cancellationToken);
    }

    public async Task<List<CajaSesionDto>> ListarSesionesCajaAsync(int cajaId, CancellationToken cancellationToken)
    {
        var caja = await _context.Caja.AsNoTracking()
            .FirstOrDefaultAsync(c => c.CajaId == cajaId && c.Habilitado, cancellationToken)
            ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoEncontrado, $"No existe la caja {cajaId}.");

        await _sucursalScope.ValidarConsultaSucursalAsync(caja.SucursalId, cancellationToken);

        var sesiones = await _context.CajaSesion.AsNoTracking()
            .Where(s => s.CajaId == cajaId && s.Habilitado)
            .Include(s => s.Movimientos)
            .Include(s => s.Arqueos)
            .OrderByDescending(s => s.CajaSesionId)
            .ToListAsync(cancellationToken);

        return sesiones.Select(MapearSesion).ToList();
    }

    // =========================================================
    // FONDO FIJO / CAJA CHICA
    // =========================================================

    public async Task<FondoFijoDto> CrearFondoFijoAsync(
        CrearFondoFijoDto dto,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        await _sucursalScope.ValidarOperacionSucursalAsync(dto.SucursalId, cancellationToken);
        await TesoreriaValidacionHelper.ValidarSucursalActivaAsync(_context, dto.SucursalId, cancellationToken);
        var moneda = await TesoreriaValidacionHelper.ValidarMonedaHabilitadaAsync(_context, dto.MonedaCodigo, cancellationToken);
        await TesoreriaValidacionHelper.ValidarCuentaContableActivaMovimientoAsync(_context, dto.CuentaContableId, "fondo fijo", cancellationToken);

        var responsableExiste = await _context.Usuario.AsNoTracking()
            .AnyAsync(u => u.UsuarioId == dto.ResponsableUsuarioId && u.Habilitado, cancellationToken);
        if (!responsableExiste)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, $"El usuario responsable {dto.ResponsableUsuarioId} no existe o está inactivo.");

        var codigo = dto.Codigo.Trim().ToUpperInvariant();
        if (await _context.FondoFijo.AnyAsync(f => f.Codigo == codigo, cancellationToken))
            throw new TesoreriaOperacionException(TipoErrorTesoreria.Conflicto, $"Ya existe un fondo fijo con código '{codigo}'.");

        var desde = dto.FechaVigenciaDesde ?? HoraPeru.Hoy();
        if (dto.FechaVigenciaHasta.HasValue && dto.FechaVigenciaHasta.Value < desde)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, "FechaVigenciaHasta no puede ser anterior a FechaVigenciaDesde.");

        var fondo = new FondoFijo
        {
            Codigo = codigo,
            Nombre = dto.Nombre.Trim(),
            SucursalId = dto.SucursalId,
            ResponsableUsuarioId = dto.ResponsableUsuarioId,
            MonedaCodigo = moneda.MonedaCodigo,
            ImporteAutorizado = decimal.Round(dto.ImporteAutorizado, 2),
            SaldoDisponible = 0m,
            CuentaContableId = dto.CuentaContableId,
            Estado = EstadoFondoFijo.Activo,
            FechaVigenciaDesde = desde,
            FechaVigenciaHasta = dto.FechaVigenciaHasta,
            CreadoPorUsuarioId = usuarioId,
            FechaCreacion = DateTime.UtcNow,
            Habilitado = true,
            RowVersion = TesoreriaValidacionHelper.NuevoRowVersion()
        };

        _context.FondoFijo.Add(fondo);
        await _context.SaveChangesAsync(cancellationToken);

        return MapearFondoFijo(fondo);
    }

    public async Task<List<FondoFijoDto>> ListarFondosFijosAsync(int? sucursalId, CancellationToken cancellationToken)
    {
        var alcance = await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
        if (sucursalId.HasValue)
            await _sucursalScope.ValidarConsultaSucursalAsync(sucursalId.Value, cancellationToken);

        var query = _context.FondoFijo.AsNoTracking().Where(f => f.Habilitado);
        if (sucursalId.HasValue)
            query = query.Where(f => f.SucursalId == sucursalId.Value);
        else if (!alcance.AlcanceGlobalConsulta)
            query = query.Where(f => alcance.SucursalesConsultaIds.Contains(f.SucursalId));

        var items = await query.OrderBy(f => f.Codigo).ToListAsync(cancellationToken);
        return items.Select(MapearFondoFijo).ToList();
    }

    public async Task<FondoFijoDto> ObtenerFondoFijoPorIdAsync(int fondoFijoId, CancellationToken cancellationToken)
    {
        var fondo = await _context.FondoFijo.AsNoTracking()
            .FirstOrDefaultAsync(f => f.FondoFijoId == fondoFijoId && f.Habilitado, cancellationToken)
            ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoEncontrado, $"No existe el fondo fijo {fondoFijoId}.");

        await _sucursalScope.ValidarConsultaSucursalAsync(fondo.SucursalId, cancellationToken);
        return MapearFondoFijo(fondo);
    }

    public async Task<EntregaFondoFijoDto> EntregarFondoFijoAsync(
        int fondoFijoId,
        EntregarFondoFijoDto dto,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        var fondo = await _context.FondoFijo
            .FirstOrDefaultAsync(f => f.FondoFijoId == fondoFijoId && f.Habilitado, cancellationToken)
            ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoEncontrado, $"No existe el fondo fijo {fondoFijoId}.");

        await _sucursalScope.ValidarOperacionSucursalAsync(fondo.SucursalId, cancellationToken);
        if (fondo.Estado is EstadoFondoFijo.Cerrado or EstadoFondoFijo.Bloqueado)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, $"El fondo fijo '{fondo.Codigo}' no admite entregas en estado {fondo.Estado}.");

        var importe = decimal.Round(dto.ImporteEntregado, 2);
        if (fondo.SaldoDisponible + importe > fondo.ImporteAutorizado)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, $"La entrega ({importe:F2}) más el saldo disponible ({fondo.SaldoDisponible:F2}) supera el límite autorizado ({fondo.ImporteAutorizado:F2}).");

        var medio = dto.MedioPagoCodigo.Trim().ToUpperInvariant();
        if (!MediosPagoPermitidos.Contains(medio))
            throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, $"Medio de pago '{dto.MedioPagoCodigo}' no soportado.");

        var refNorm = TesoreriaValidacionHelper.NormalizarReferencia(dto.Referencia);
        var fecha = dto.FechaEntrega ?? HoraPeru.Hoy();

        var moneda = await TesoreriaValidacionHelper.ValidarMonedaHabilitadaAsync(_context, fondo.MonedaCodigo, cancellationToken);
        var tipoCambio = await TesoreriaValidacionHelper.ResolverTipoCambioAsync(_context, moneda, null, fecha, usarCompra: false, cancellationToken);

        return await TesoreriaValidacionHelper.EjecutarEnTransaccionAsync(_context, async ct =>
        {
            var entrega = new EntregaFondoFijo
            {
                Codigo = TesoreriaValidacionHelper.TemporalCodigo(),
                FondoFijoId = fondo.FondoFijoId,
                SucursalId = fondo.SucursalId,
                FechaEntrega = fecha,
                ImporteEntregado = importe,
                MedioPagoCodigo = medio,
                CuentaBancariaId = dto.CuentaBancariaId,
                CajaId = dto.CajaId,
                Referencia = refNorm,
                Estado = EstadoEntregaFondoFijo.Entregada,
                EntregadoPorUsuarioId = usuarioId,
                CreadoPorUsuarioId = usuarioId,
                FechaCreacion = DateTime.UtcNow,
                Habilitado = true,
                RowVersion = TesoreriaValidacionHelper.NuevoRowVersion()
            };

            _context.EntregaFondoFijo.Add(entrega);
            await _context.SaveChangesAsync(ct);
            entrega.Codigo = $"EFF-{fecha.Year}-{entrega.EntregaFondoFijoId:D6}";

            await RegistrarSalidaPorMedioAsync(
                medio,
                dto.CuentaBancariaId,
                dto.CajaId,
                fondo.SucursalId,
                fondo.MonedaCodigo,
                tipoCambio,
                fecha,
                importe,
                refNorm,
                $"Entrega de fondo fijo {fondo.Codigo}",
                "ENTREGA_FONDO_FIJO",
                entrega.EntregaFondoFijoId,
                TipoMovimientoCaja.Egreso,
                usuarioId,
                ct);

            fondo.SaldoDisponible = decimal.Round(fondo.SaldoDisponible + importe, 2);
            if (fondo.Estado is EstadoFondoFijo.Creado or EstadoFondoFijo.Aprobado)
                fondo.Estado = EstadoFondoFijo.Entregado;
            fondo.ModificadoPorUsuarioId = usuarioId;
            fondo.FechaModificacion = DateTime.UtcNow;

            await _context.SaveChangesAsync(ct);
            return MapearEntrega(entrega);
        }, cancellationToken);
    }

    public async Task<RendicionFondoFijoDto> RegistrarRendicionAsync(
        RegistrarRendicionFondoDto dto,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        var fondo = await _context.FondoFijo
            .FirstOrDefaultAsync(f => f.FondoFijoId == dto.FondoFijoId && f.Habilitado, cancellationToken)
            ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoEncontrado, $"No existe el fondo fijo {dto.FondoFijoId}.");

        await _sucursalScope.ValidarOperacionSucursalAsync(fondo.SucursalId, cancellationToken);
        if (fondo.Estado is EstadoFondoFijo.Cerrado or EstadoFondoFijo.Bloqueado)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, "El fondo fijo se encuentra cerrado o bloqueado.");

        var entrega = await _context.EntregaFondoFijo
            .FirstOrDefaultAsync(e => e.EntregaFondoFijoId == dto.EntregaFondoFijoId && e.FondoFijoId == fondo.FondoFijoId && e.Habilitado, cancellationToken)
            ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoEncontrado, $"No existe la entrega {dto.EntregaFondoFijoId} para el fondo fijo {fondo.Codigo}.");

        if (entrega.Estado == EstadoEntregaFondoFijo.Anulada)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.Conflicto, "La entrega del fondo fijo está anulada.");

        if (await _context.RendicionFondoFijo.AnyAsync(
            r => r.EntregaFondoFijoId == entrega.EntregaFondoFijoId && r.Habilitado && r.Estado != EstadoRendicionFondoFijo.Rechazada,
            cancellationToken))
        {
            throw new TesoreriaOperacionException(TipoErrorTesoreria.Conflicto, $"La entrega {entrega.Codigo} ya tiene una rendición registrada.");
        }

        if (dto.Detalles.Count == 0)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, "Debe registrar al menos un comprobante en la rendición.");

        var importeGastado = decimal.Round(dto.Detalles.Sum(d => d.Importe), 2);
        var importeDevuelto = decimal.Round(dto.ImporteDevuelto, 2);
        var importeRendido = decimal.Round(importeGastado + importeDevuelto, 2);

        if (importeRendido > fondo.SaldoDisponible)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, $"La rendición ({importeRendido:F2}) supera el saldo disponible del fondo ({fondo.SaldoDisponible:F2}).");

        var clavesVistas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var detalles = new List<RendicionFondoFijoDetalle>(dto.Detalles.Count);
        var linea = 1;

        foreach (var d in dto.Detalles)
        {
            var catOk = await _context.CategoriaEgreso.AsNoTracking()
                .AnyAsync(c => c.CategoriaEgresoId == d.CategoriaEgresoId && c.Habilitado, cancellationToken);
            if (!catOk)
                throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, $"La categoría de egreso {d.CategoriaEgresoId} no existe o está inactiva.");

            await TesoreriaValidacionHelper.ValidarCentroCostoExisteAsync(_context, d.CentroCostoId, cancellationToken);

            var ruc = d.RucProveedor.Trim().ToUpperInvariant();
            var tipo = d.TipoDocumento.Trim().ToUpperInvariant();
            var serie = d.SerieDocumento.Trim().ToUpperInvariant();
            var numero = d.NumeroDocumento.Trim().ToUpperInvariant();
            var clave = $"{ruc}|{tipo}|{serie}|{numero}";

            if (!clavesVistas.Add(clave))
                throw new TesoreriaOperacionException(TipoErrorTesoreria.Conflicto, $"Comprobante duplicado en la misma rendición: {ruc} {tipo} {serie}-{numero}.");

            var existeEnBd = await _context.RendicionFondoFijoDetalle.AsNoTracking()
                .AnyAsync(x => x.Habilitado && x.RucProveedor == ruc && x.TipoDocumento == tipo && x.SerieDocumento == serie && x.NumeroDocumento == numero, cancellationToken);
            if (existeEnBd)
                throw new TesoreriaOperacionException(TipoErrorTesoreria.Conflicto, $"El comprobante {ruc} {tipo} {serie}-{numero} ya fue rendido en otra rendición activa.");

            detalles.Add(new RendicionFondoFijoDetalle
            {
                NumeroLinea = linea++,
                FechaGasto = d.FechaGasto,
                CategoriaEgresoId = d.CategoriaEgresoId,
                CentroCostoId = d.CentroCostoId,
                TipoDocumento = tipo,
                SerieDocumento = serie,
                NumeroDocumento = numero,
                RucProveedor = ruc,
                NombreProveedor = d.NombreProveedor.Trim(),
                Concepto = d.Concepto.Trim(),
                Importe = decimal.Round(d.Importe, 2),
                CreadoPorUsuarioId = usuarioId,
                FechaCreacion = DateTime.UtcNow,
                Habilitado = true
            });
        }

        var fecha = dto.FechaRendicion ?? HoraPeru.Hoy();
        var rendicionId = await TesoreriaValidacionHelper.EjecutarEnTransaccionAsync(_context, async ct =>
        {
            var rendicion = new RendicionFondoFijo
            {
                Codigo = TesoreriaValidacionHelper.TemporalCodigo(),
                FondoFijoId = fondo.FondoFijoId,
                EntregaFondoFijoId = entrega.EntregaFondoFijoId,
                SucursalId = fondo.SucursalId,
                ResponsableUsuarioId = fondo.ResponsableUsuarioId,
                FechaRendicion = fecha,
                ImporteEntregado = entrega.ImporteEntregado,
                ImporteGastado = importeGastado,
                ImporteDevuelto = importeDevuelto,
                ImporteRendido = importeRendido,
                Estado = EstadoRendicionFondoFijo.Registrada,
                Observacion = dto.Observacion?.Trim(),
                CreadoPorUsuarioId = usuarioId,
                FechaCreacion = DateTime.UtcNow,
                Habilitado = true,
                RowVersion = TesoreriaValidacionHelper.NuevoRowVersion(),
                Detalles = detalles
            };

            fondo.SaldoDisponible = decimal.Round(fondo.SaldoDisponible - importeRendido, 2);
            fondo.ModificadoPorUsuarioId = usuarioId;
            fondo.FechaModificacion = DateTime.UtcNow;

            _context.RendicionFondoFijo.Add(rendicion);
            await _context.SaveChangesAsync(ct);

            rendicion.Codigo = $"RFF-{fecha.Year}-{rendicion.RendicionFondoFijoId:D6}";
            await _context.SaveChangesAsync(ct);
            return rendicion.RendicionFondoFijoId;
        }, cancellationToken);

        return await ObtenerRendicionInternaAsync(rendicionId, cancellationToken);
    }

    public async Task<RendicionFondoFijoDto> DecidirRendicionAsync(
        long rendicionFondoFijoId,
        DecidirRendicionFondoDto dto,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        var reqRv = TesoreriaValidacionHelper.DecodificarRowVersion(dto.RowVersion, nameof(dto.RowVersion));

        var rendicion = await _context.RendicionFondoFijo
            .Include(r => r.FondoFijo)
            .Include(r => r.Detalles)
            .FirstOrDefaultAsync(r => r.RendicionFondoFijoId == rendicionFondoFijoId && r.Habilitado, cancellationToken)
            ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoEncontrado, $"No existe la rendición {rendicionFondoFijoId}.");

        await _sucursalScope.ValidarOperacionSucursalAsync(rendicion.SucursalId, cancellationToken);
        TesoreriaValidacionHelper.ValidarRowVersion(rendicion.RowVersion, reqRv, "La rendición de fondo fijo fue modificada concurrentemente.");

        if (rendicion.Estado is not (EstadoRendicionFondoFijo.Registrada or EstadoRendicionFondoFijo.Observada))
            throw new TesoreriaOperacionException(TipoErrorTesoreria.Conflicto, $"La rendición {rendicion.Codigo} está en estado {rendicion.Estado} y no puede decidirse.");

        if (rendicion.ResponsableUsuarioId == usuarioId || rendicion.CreadoPorUsuarioId == usuarioId)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.NoAutorizado, "Segregación de funciones: el responsable o creador de la rendición no puede aprobarla ni rechazarla.");

        var dec = dto.Decision.Trim().ToUpperInvariant();
        if (dec is not ("APROBAR" or "OBSERVAR" or "RECHAZAR"))
            throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, "La decisión debe ser APROBAR, OBSERVAR o RECHAZAR.");

        if (dec != "APROBAR" && string.IsNullOrWhiteSpace(dto.Observacion))
            throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, "Debe indicar una observación al observar o rechazar la rendición.");

        if (dec == "APROBAR")
        {
            rendicion.Estado = EstadoRendicionFondoFijo.Aprobada;
            rendicion.AprobadoPorUsuarioId = usuarioId;
            rendicion.FechaAprobacion = DateTime.UtcNow;
        }
        else if (dec == "OBSERVAR")
        {
            rendicion.Estado = EstadoRendicionFondoFijo.Observada;
        }
        else
        {
            rendicion.Estado = EstadoRendicionFondoFijo.Rechazada;
            rendicion.FondoFijo.SaldoDisponible = decimal.Round(rendicion.FondoFijo.SaldoDisponible + rendicion.ImporteRendido, 2);
            foreach (var d in rendicion.Detalles)
            {
                d.Habilitado = false;
                d.ModificadoPorUsuarioId = usuarioId;
                d.FechaModificacion = DateTime.UtcNow;
            }
        }

        rendicion.Observacion = dto.Observacion?.Trim() ?? rendicion.Observacion;
        rendicion.ModificadoPorUsuarioId = usuarioId;
        rendicion.FechaModificacion = DateTime.UtcNow;
        TesoreriaValidacionHelper.AvanzarRowVersionEnMemoria(_context, rendicion);

        await _context.SaveChangesAsync(cancellationToken);
        return await ObtenerRendicionInternaAsync(rendicion.RendicionFondoFijoId, cancellationToken);
    }

    public async Task<ReposicionFondoFijoDto> ReponerFondoFijoAsync(
        long rendicionFondoFijoId,
        ReponerFondoFijoDto dto,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        var reqRv = TesoreriaValidacionHelper.DecodificarRowVersion(dto.RowVersionRendicion, nameof(dto.RowVersionRendicion));

        var rendicion = await _context.RendicionFondoFijo
            .Include(r => r.FondoFijo)
            .FirstOrDefaultAsync(r => r.RendicionFondoFijoId == rendicionFondoFijoId && r.Habilitado, cancellationToken)
            ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoEncontrado, $"No existe la rendición {rendicionFondoFijoId}.");

        await _sucursalScope.ValidarOperacionSucursalAsync(rendicion.SucursalId, cancellationToken);
        TesoreriaValidacionHelper.ValidarRowVersion(rendicion.RowVersion, reqRv, "La rendición de fondo fijo fue modificada concurrentemente.");

        if (rendicion.Estado is not (EstadoRendicionFondoFijo.Aprobada or EstadoRendicionFondoFijo.Contabilizada))
            throw new TesoreriaOperacionException(TipoErrorTesoreria.Conflicto, $"La rendición {rendicion.Codigo} debe estar aprobada antes de reponerse (estado actual: {rendicion.Estado}).");

        if (await _context.ReposicionFondoFijo.AnyAsync(
            x => x.RendicionFondoFijoId == rendicion.RendicionFondoFijoId && x.Habilitado && x.Estado != EstadoReposicionFondoFijo.Anulada,
            cancellationToken))
        {
            throw new TesoreriaOperacionException(TipoErrorTesoreria.Conflicto, $"La rendición {rendicion.Codigo} ya fue repuesta.");
        }

        var importe = decimal.Round(dto.ImporteRepuesto, 2);
        if (importe > rendicion.ImporteGastado)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, $"El importe de reposición ({importe:F2}) no puede superar el gasto rendido aprobado ({rendicion.ImporteGastado:F2}).");

        var fondo = rendicion.FondoFijo;
        if (fondo.SaldoDisponible + importe > fondo.ImporteAutorizado)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, $"La reposición ({importe:F2}) más el saldo disponible ({fondo.SaldoDisponible:F2}) excede el límite autorizado ({fondo.ImporteAutorizado:F2}).");

        var medio = dto.MedioPagoCodigo.Trim().ToUpperInvariant();
        if (!MediosPagoPermitidos.Contains(medio))
            throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, $"Medio de pago '{dto.MedioPagoCodigo}' no soportado.");

        var refNorm = TesoreriaValidacionHelper.NormalizarReferencia(dto.Referencia);
        var fecha = dto.FechaReposicion ?? HoraPeru.Hoy();
        var moneda = await TesoreriaValidacionHelper.ValidarMonedaHabilitadaAsync(_context, fondo.MonedaCodigo, cancellationToken);
        var tipoCambio = await TesoreriaValidacionHelper.ResolverTipoCambioAsync(_context, moneda, null, fecha, usarCompra: false, cancellationToken);

        return await TesoreriaValidacionHelper.EjecutarEnTransaccionAsync(_context, async ct =>
        {
            var reposicion = new ReposicionFondoFijo
            {
                Codigo = TesoreriaValidacionHelper.TemporalCodigo(),
                FondoFijoId = fondo.FondoFijoId,
                RendicionFondoFijoId = rendicion.RendicionFondoFijoId,
                SucursalId = fondo.SucursalId,
                FechaReposicion = fecha,
                ImporteRepuesto = importe,
                MedioPagoCodigo = medio,
                CuentaBancariaId = dto.CuentaBancariaId,
                CajaId = dto.CajaId,
                Referencia = refNorm,
                Estado = EstadoReposicionFondoFijo.Ejecutada,
                EjecutadoPorUsuarioId = usuarioId,
                CreadoPorUsuarioId = usuarioId,
                FechaCreacion = DateTime.UtcNow,
                Habilitado = true,
                RowVersion = TesoreriaValidacionHelper.NuevoRowVersion()
            };

            _context.ReposicionFondoFijo.Add(reposicion);
            await _context.SaveChangesAsync(ct);
            reposicion.Codigo = $"REPFF-{fecha.Year}-{reposicion.ReposicionFondoFijoId:D6}";

            var (movBancoId, movCajaId) = await RegistrarSalidaPorMedioAsync(
                medio,
                dto.CuentaBancariaId,
                dto.CajaId,
                fondo.SucursalId,
                fondo.MonedaCodigo,
                tipoCambio,
                fecha,
                importe,
                refNorm,
                $"Reposición de fondo fijo {fondo.Codigo} - {rendicion.Codigo}",
                "REPOSICION_FONDO_FIJO",
                reposicion.ReposicionFondoFijoId,
                TipoMovimientoCaja.Reposicion,
                usuarioId,
                ct);

            reposicion.MovimientoBancarioId = movBancoId;
            reposicion.MovimientoCajaId = movCajaId;
            fondo.SaldoDisponible = decimal.Round(fondo.SaldoDisponible + importe, 2);
            fondo.ModificadoPorUsuarioId = usuarioId;
            fondo.FechaModificacion = DateTime.UtcNow;
            rendicion.Estado = EstadoRendicionFondoFijo.Repuesta;
            rendicion.ModificadoPorUsuarioId = usuarioId;
            rendicion.FechaModificacion = DateTime.UtcNow;
            TesoreriaValidacionHelper.AvanzarRowVersionEnMemoria(_context, rendicion);

            await _context.SaveChangesAsync(ct);
            return MapearReposicion(reposicion);
        }, cancellationToken);
    }

    public async Task<List<RendicionFondoFijoDto>> ListarRendicionesAsync(int? fondoFijoId, CancellationToken cancellationToken, int? sucursalId = null)
    {
        var alcance = await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
        if (sucursalId.HasValue)
            await _sucursalScope.ValidarConsultaSucursalAsync(sucursalId.Value, cancellationToken);

        var query = _context.RendicionFondoFijo.AsNoTracking().Where(r => r.Habilitado);

        if (fondoFijoId.HasValue)
        {
            var fondo = await _context.FondoFijo.AsNoTracking()
                .FirstOrDefaultAsync(f => f.FondoFijoId == fondoFijoId.Value && f.Habilitado, cancellationToken);
            if (fondo is not null)
            {
                await _sucursalScope.ValidarConsultaSucursalAsync(fondo.SucursalId, cancellationToken);
                if (sucursalId.HasValue && fondo.SucursalId != sucursalId.Value)
                {
                    throw new AlcanceSucursalException(
                        TipoErrorAlcanceSucursal.AccesoDenegado,
                        "El fondo fijo solicitado pertenece a otra sucursal.");
                }
            }

            query = query.Where(r => r.FondoFijoId == fondoFijoId.Value);
        }

        if (sucursalId.HasValue)
            query = query.Where(r => r.SucursalId == sucursalId.Value);
        else if (!alcance.AlcanceGlobalConsulta)
            query = query.Where(r => alcance.SucursalesConsultaIds.Contains(r.SucursalId));

        var items = await query
            .Include(r => r.Detalles.Where(d => d.Habilitado))
            .OrderByDescending(r => r.RendicionFondoFijoId)
            .ToListAsync(cancellationToken);

        return items.Select(MapearRendicion).ToList();
    }

    public async Task<RendicionFondoFijoDto> ObtenerRendicionPorIdAsync(long rendicionFondoFijoId, CancellationToken cancellationToken)
    {
        var dto = await ObtenerRendicionInternaAsync(rendicionFondoFijoId, cancellationToken);
        await _sucursalScope.ValidarConsultaSucursalAsync(dto.SucursalId, cancellationToken);
        return dto;
    }

    // =========================================================
    // HELPERS PRIVADOS
    // =========================================================

    private async Task<(long? MovBancoId, long? MovCajaId)> RegistrarSalidaPorMedioAsync(
        string medio,
        int? cuentaBancariaId,
        int? cajaId,
        int sucursalId,
        string monedaCodigo,
        decimal tipoCambio,
        DateOnly fecha,
        decimal importe,
        string refNorm,
        string concepto,
        string docTipo,
        long docId,
        TipoMovimientoCaja tipoMovCaja,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        if (medio == "EFECTIVO")
        {
            if (!cajaId.HasValue || cuentaBancariaId.HasValue)
                throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, "Para pagos en EFECTIVO debe indicar CajaId y omitir CuentaBancariaId.");

            var caja = await _context.Caja.AsNoTracking()
                .FirstOrDefaultAsync(c => c.CajaId == cajaId.Value && c.Habilitado && c.Estado == EstadoCaja.Activa, cancellationToken)
                ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, "La caja origen no existe o no está activa.");

            if (caja.SucursalId != sucursalId || !string.Equals(caja.MonedaCodigo, monedaCodigo, StringComparison.OrdinalIgnoreCase))
                throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, "La caja no coincide con la sucursal o moneda del fondo fijo.");

            var sesion = await _context.CajaSesion
                .FirstOrDefaultAsync(s => s.CajaId == caja.CajaId && s.Estado == EstadoCajaSesion.Abierta && s.Habilitado, cancellationToken)
                ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, "La caja origen debe tener una sesión abierta.");

            if (sesion.SaldoTeorico < importe)
                throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, $"Saldo insuficiente en caja (disponible: {sesion.SaldoTeorico:F2}).");

            var saldoAnterior = sesion.SaldoTeorico;
            var saldoPosterior = decimal.Round(saldoAnterior - importe, 2);
            var ahora = HoraPeru.Ahora();

            var movCaja = new MovimientoCaja
            {
                Codigo = TesoreriaValidacionHelper.TemporalCodigo(),
                CajaId = caja.CajaId,
                CajaSesionId = sesion.CajaSesionId,
                SucursalId = sucursalId,
                FechaHora = ahora,
                TipoMovimiento = tipoMovCaja,
                MonedaCodigo = monedaCodigo,
                Importe = importe,
                EsIngreso = false,
                SaldoAnterior = saldoAnterior,
                SaldoPosterior = saldoPosterior,
                Referencia = refNorm,
                Concepto = concepto,
                DocumentoOrigenTipo = docTipo,
                DocumentoOrigenId = docId,
                CreadoPorUsuarioId = usuarioId,
                FechaCreacion = DateTime.UtcNow,
                Habilitado = true
            };

            sesion.SaldoTeorico = saldoPosterior;
            sesion.ModificadoPorUsuarioId = usuarioId;
            sesion.FechaModificacion = DateTime.UtcNow;

            _context.MovimientoCaja.Add(movCaja);
            await _context.SaveChangesAsync(cancellationToken);
            movCaja.Codigo = $"MCJ-{fecha.Year}-{movCaja.MovimientoCajaId:D6}";
            return (null, movCaja.MovimientoCajaId);
        }

        if (!cuentaBancariaId.HasValue || cajaId.HasValue)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, $"Para el medio '{medio}' debe indicar CuentaBancariaId y omitir CajaId.");

        var cta = await _context.CuentaBancaria.AsNoTracking()
            .FirstOrDefaultAsync(c => c.CuentaBancariaId == cuentaBancariaId.Value && c.Habilitado, cancellationToken)
            ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, "La cuenta bancaria origen no existe o está inactiva.");

        if (!string.Equals(cta.MonedaCodigo, monedaCodigo, StringComparison.OrdinalIgnoreCase))
            throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, $"La moneda de la cuenta bancaria ({cta.MonedaCodigo}) no coincide con la del fondo fijo ({monedaCodigo}).");

        var movBanco = new MovimientoBancario
        {
            Codigo = TesoreriaValidacionHelper.TemporalCodigo(),
            CuentaBancariaId = cta.CuentaBancariaId,
            SucursalId = sucursalId,
            FechaOperacion = fecha,
            FechaValor = fecha,
            TipoMovimiento = TipoMovimientoBancario.Cargo,
            MonedaCodigo = monedaCodigo,
            TipoCambio = tipoCambio,
            Importe = importe,
            Cargo = importe,
            Abono = 0m,
            Referencia = refNorm,
            Descripcion = concepto,
            DocumentoOrigenTipo = docTipo,
            DocumentoOrigenId = docId,
            Estado = EstadoMovimientoBancario.Confirmado,
            CreadoPorUsuarioId = usuarioId,
            FechaCreacion = DateTime.UtcNow,
            Habilitado = true
        };

        _context.MovimientoBancario.Add(movBanco);
        await _context.SaveChangesAsync(cancellationToken);
        movBanco.Codigo = $"MOVB-{fecha.Year}-{movBanco.MovimientoBancarioId:D6}";
        return (movBanco.MovimientoBancarioId, null);
    }

    private async Task<CajaDto> ObtenerCajaPorIdInternaAsync(int cajaId, CancellationToken cancellationToken)
    {
        var caja = await _context.Caja.AsNoTracking()
            .Include(c => c.Sesiones.Where(s => s.Estado == EstadoCajaSesion.Abierta && s.Habilitado))
            .FirstOrDefaultAsync(c => c.CajaId == cajaId && c.Habilitado, cancellationToken)
            ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoEncontrado, $"No existe la caja {cajaId}.");

        return MapearCaja(caja);
    }

    private async Task<CajaSesionDto> ObtenerSesionInternaAsync(long sesionId, CancellationToken cancellationToken)
    {
        var sesion = await _context.CajaSesion.AsNoTracking()
            .Include(s => s.Movimientos.OrderBy(m => m.MovimientoCajaId))
            .Include(s => s.Arqueos.OrderBy(a => a.ArqueoCajaId))
            .FirstOrDefaultAsync(s => s.CajaSesionId == sesionId && s.Habilitado, cancellationToken)
            ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoEncontrado, $"No existe la sesión de caja {sesionId}.");

        return MapearSesion(sesion);
    }

    private async Task<RendicionFondoFijoDto> ObtenerRendicionInternaAsync(long rendicionId, CancellationToken cancellationToken)
    {
        var item = await _context.RendicionFondoFijo.AsNoTracking()
            .Include(r => r.Detalles.Where(d => d.Habilitado).OrderBy(d => d.NumeroLinea))
            .FirstOrDefaultAsync(r => r.RendicionFondoFijoId == rendicionId && r.Habilitado, cancellationToken)
            ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoEncontrado, $"No existe la rendición de fondo fijo {rendicionId}.");

        return MapearRendicion(item);
    }

    private static CajaDto MapearCaja(Caja c)
    {
        var sesionAbierta = c.Sesiones.FirstOrDefault(s => s.Estado == EstadoCajaSesion.Abierta && s.Habilitado);
        return new CajaDto(
            c.CajaId,
            c.Codigo,
            c.Nombre,
            c.SucursalId,
            c.MonedaCodigo,
            c.CuentaContableId,
            c.ResponsableUsuarioId,
            c.ToleranciaDiferencia,
            c.Estado.ToString(),
            sesionAbierta?.CajaSesionId,
            sesionAbierta?.SaldoTeorico,
            Convert.ToBase64String(c.RowVersion));
    }

    private static MovimientoCajaDto MapearMovimientoCaja(MovimientoCaja m) => new(
        m.MovimientoCajaId,
        m.Codigo,
        m.CajaId,
        m.CajaSesionId,
        m.FechaHora,
        m.TipoMovimiento.ToString(),
        m.MonedaCodigo,
        m.Importe,
        m.EsIngreso,
        m.SaldoAnterior,
        m.SaldoPosterior,
        m.Referencia,
        m.Concepto,
        m.DocumentoOrigenTipo,
        m.DocumentoOrigenId,
        m.CreadoPorUsuarioId);

    private static ArqueoCajaDto MapearArqueo(ArqueoCaja a) => new(
        a.ArqueoCajaId,
        a.CajaId,
        a.CajaSesionId,
        a.FechaHora,
        a.SaldoTeorico,
        a.EfectivoContado,
        a.OtrosMedios,
        a.TotalContado,
        a.Diferencia,
        a.Estado.ToString(),
        a.UsuarioArqueoId,
        a.Observacion,
        Convert.ToBase64String(a.RowVersion));

    private static CajaSesionDto MapearSesion(CajaSesion s) => new(
        s.CajaSesionId,
        s.CajaId,
        s.UsuarioAperturaId,
        s.FechaHoraApertura,
        s.SaldoInicial,
        s.FechaHoraCierre,
        s.SaldoTeorico,
        s.SaldoContado,
        s.Diferencia,
        s.MotivoDiferencia,
        s.UsuarioCierreId,
        s.Estado.ToString(),
        s.Observacion,
        Convert.ToBase64String(s.RowVersion),
        s.Movimientos.OrderBy(m => m.MovimientoCajaId).Select(MapearMovimientoCaja).ToList(),
        s.Arqueos.OrderBy(a => a.ArqueoCajaId).Select(MapearArqueo).ToList());

    private static FondoFijoDto MapearFondoFijo(FondoFijo f) => new(
        f.FondoFijoId,
        f.Codigo,
        f.Nombre,
        f.SucursalId,
        f.ResponsableUsuarioId,
        f.MonedaCodigo,
        f.ImporteAutorizado,
        f.SaldoDisponible,
        f.CuentaContableId,
        f.Estado.ToString(),
        f.FechaVigenciaDesde,
        f.FechaVigenciaHasta,
        Convert.ToBase64String(f.RowVersion));

    private static EntregaFondoFijoDto MapearEntrega(EntregaFondoFijo e) => new(
        e.EntregaFondoFijoId,
        e.Codigo,
        e.FondoFijoId,
        e.SucursalId,
        e.FechaEntrega,
        e.ImporteEntregado,
        e.MedioPagoCodigo,
        e.CuentaBancariaId,
        e.CajaId,
        e.Referencia,
        e.Estado.ToString(),
        e.EntregadoPorUsuarioId,
        Convert.ToBase64String(e.RowVersion));

    private static RendicionFondoFijoDto MapearRendicion(RendicionFondoFijo r) => new(
        r.RendicionFondoFijoId,
        r.Codigo,
        r.FondoFijoId,
        r.EntregaFondoFijoId,
        r.SucursalId,
        r.ResponsableUsuarioId,
        r.FechaRendicion,
        r.ImporteEntregado,
        r.ImporteGastado,
        r.ImporteDevuelto,
        r.ImporteRendido,
        r.Estado.ToString(),
        r.AprobadoPorUsuarioId,
        r.AsientoContableId,
        Convert.ToBase64String(r.RowVersion),
        r.Detalles.OrderBy(d => d.NumeroLinea).Select(d => new RendicionFondoDetalleDto(
            d.RendicionFondoFijoDetalleId,
            d.NumeroLinea,
            d.FechaGasto,
            d.CategoriaEgresoId,
            d.TipoDocumento,
            d.SerieDocumento,
            d.NumeroDocumento,
            d.RucProveedor,
            d.NombreProveedor,
            d.Concepto,
            d.Importe)).ToList());

    private static ReposicionFondoFijoDto MapearReposicion(ReposicionFondoFijo r) => new(
        r.ReposicionFondoFijoId,
        r.Codigo,
        r.FondoFijoId,
        r.RendicionFondoFijoId,
        r.FechaReposicion,
        r.ImporteRepuesto,
        r.MedioPagoCodigo,
        r.CuentaBancariaId,
        r.CajaId,
        r.Referencia,
        r.Estado.ToString(),
        r.EjecutadoPorUsuarioId,
        r.MovimientoBancarioId,
        r.MovimientoCajaId,
        r.AsientoContableId,
        Convert.ToBase64String(r.RowVersion));
}

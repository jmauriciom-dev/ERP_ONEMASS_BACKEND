using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Models.DTOs.Tesoreria;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Tesoreria;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Servicios.Tesoreria;

public sealed class IngresosEgresosTesoreriaService
{
    private static readonly string[] TercerosPermitidos = ["CLIENTE", "PROVEEDOR", "EMPLEADO", "BANCO", "TERCERO", "OTRO"];
    private static readonly string[] MediosPagoPermitidos = ["EFECTIVO", "TRANSFERENCIA", "DEPOSITO", "CHEQUE", "TARJETA"];

    private readonly ApplicationDbContext _context;
    private readonly ISucursalScopeService _sucursalScope;

    public IngresosEgresosTesoreriaService(
        ApplicationDbContext context,
        ISucursalScopeService sucursalScope)
    {
        _context = context;
        _sucursalScope = sucursalScope;
    }

    // =========================================================
    // CATEGORÍAS DE INGRESO Y EGRESO
    // =========================================================

    public async Task<CategoriaIngresoDto> CrearCategoriaIngresoAsync(
        CrearCategoriaIngresoDto dto,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        var codigo = dto.Codigo.Trim().ToUpperInvariant();
        if (await _context.CategoriaIngreso.AnyAsync(c => c.Codigo == codigo, cancellationToken))
            throw new TesoreriaOperacionException(TipoErrorTesoreria.Conflicto, $"Ya existe una categoría de ingreso con el código '{codigo}'.");

        await TesoreriaValidacionHelper.ValidarCuentaContableActivaMovimientoAsync(_context, dto.CuentaContableId, "categoría de ingreso", cancellationToken);
        var cta = await _context.CuentaContable.AsNoTracking().FirstAsync(c => c.CuentaContableId == dto.CuentaContableId, cancellationToken);

        var entidad = new CategoriaIngreso
        {
            Codigo = codigo,
            Nombre = dto.Nombre.Trim(),
            CuentaContableId = dto.CuentaContableId,
            EsAnticipo = dto.EsAnticipo,
            CreadoPorUsuarioId = usuarioId,
            FechaCreacion = DateTime.UtcNow,
            Habilitado = true
        };

        _context.CategoriaIngreso.Add(entidad);
        await _context.SaveChangesAsync(cancellationToken);

        return new CategoriaIngresoDto(
            entidad.CategoriaIngresoId,
            entidad.Codigo,
            entidad.Nombre,
            entidad.CuentaContableId,
            cta.Codigo,
            entidad.EsAnticipo,
            entidad.Habilitado);
    }

    public async Task<List<CategoriaIngresoDto>> ListarCategoriasIngresoAsync(CancellationToken cancellationToken)
    {
        return await _context.CategoriaIngreso.AsNoTracking()
            .Where(c => c.Habilitado)
            .OrderBy(c => c.Codigo)
            .Select(c => new CategoriaIngresoDto(
                c.CategoriaIngresoId,
                c.Codigo,
                c.Nombre,
                c.CuentaContableId,
                c.CuentaContable.Codigo,
                c.EsAnticipo,
                c.Habilitado))
            .ToListAsync(cancellationToken);
    }

    public async Task<CategoriaEgresoDto> CrearCategoriaEgresoAsync(
        CrearCategoriaEgresoDto dto,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        var codigo = dto.Codigo.Trim().ToUpperInvariant();
        if (await _context.CategoriaEgreso.AnyAsync(c => c.Codigo == codigo, cancellationToken))
            throw new TesoreriaOperacionException(TipoErrorTesoreria.Conflicto, $"Ya existe una categoría de egreso con el código '{codigo}'.");

        await TesoreriaValidacionHelper.ValidarCuentaContableActivaMovimientoAsync(_context, dto.CuentaContableId, "categoría de egreso", cancellationToken);
        var cta = await _context.CuentaContable.AsNoTracking().FirstAsync(c => c.CuentaContableId == dto.CuentaContableId, cancellationToken);

        var entidad = new CategoriaEgreso
        {
            Codigo = codigo,
            Nombre = dto.Nombre.Trim(),
            CuentaContableId = dto.CuentaContableId,
            RequiereCentroCosto = dto.RequiereCentroCosto,
            EsAnticipo = dto.EsAnticipo,
            CreadoPorUsuarioId = usuarioId,
            FechaCreacion = DateTime.UtcNow,
            Habilitado = true
        };

        _context.CategoriaEgreso.Add(entidad);
        await _context.SaveChangesAsync(cancellationToken);

        return new CategoriaEgresoDto(
            entidad.CategoriaEgresoId,
            entidad.Codigo,
            entidad.Nombre,
            entidad.CuentaContableId,
            cta.Codigo,
            entidad.RequiereCentroCosto,
            entidad.EsAnticipo,
            entidad.Habilitado);
    }

    public async Task<List<CategoriaEgresoDto>> ListarCategoriasEgresoAsync(CancellationToken cancellationToken)
    {
        return await _context.CategoriaEgreso.AsNoTracking()
            .Where(c => c.Habilitado)
            .OrderBy(c => c.Codigo)
            .Select(c => new CategoriaEgresoDto(
                c.CategoriaEgresoId,
                c.Codigo,
                c.Nombre,
                c.CuentaContableId,
                c.CuentaContable.Codigo,
                c.RequiereCentroCosto,
                c.EsAnticipo,
                c.Habilitado))
            .ToListAsync(cancellationToken);
    }

    // =========================================================
    // INGRESOS DE TESORERÍA
    // =========================================================

    public async Task<IngresoTesoreriaDto> RegistrarIngresoAsync(
        RegistrarIngresoTesoreriaDto dto,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        await _sucursalScope.ValidarOperacionSucursalAsync(dto.SucursalId, cancellationToken);
        await TesoreriaValidacionHelper.ValidarSucursalActivaAsync(_context, dto.SucursalId, cancellationToken);

        var categoria = await _context.CategoriaIngreso.AsNoTracking()
            .FirstOrDefaultAsync(c => c.CategoriaIngresoId == dto.CategoriaIngresoId && c.Habilitado, cancellationToken)
            ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, "La categoría de ingreso no existe o está inhabilitada.");

        await TesoreriaValidacionHelper.ValidarCuentaContableActivaMovimientoAsync(_context, categoria.CuentaContableId, "categoría de ingreso", cancellationToken);

        var terceroTipo = dto.TerceroTipo.Trim().ToUpperInvariant();
        if (!TercerosPermitidos.Contains(terceroTipo))
            throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, $"Tipo de tercero '{dto.TerceroTipo}' no soportado.");

        await TesoreriaValidacionHelper.ValidarCentroCostoExisteAsync(_context, dto.CentroCostoId, cancellationToken);

        var moneda = await TesoreriaValidacionHelper.ValidarMonedaHabilitadaAsync(_context, dto.MonedaCodigo, cancellationToken);
        var fecha = dto.FechaIngreso ?? HoraPeru.Hoy();
        var tipoCambio = await TesoreriaValidacionHelper.ResolverTipoCambioAsync(_context, moneda, dto.TipoCambio, fecha, usarCompra: true, cancellationToken);

        var medio = dto.MedioPagoCodigo.Trim().ToUpperInvariant();
        if (!MediosPagoPermitidos.Contains(medio))
            throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, $"Medio de pago '{dto.MedioPagoCodigo}' no soportado.");

        var refNorm = TesoreriaValidacionHelper.NormalizarReferencia(dto.Referencia);
        await ValidarDestinoFondoYReferenciaIngresoAsync(medio, dto.CuentaBancariaId, dto.CajaId, dto.SucursalId, moneda.MonedaCodigo, refNorm, cancellationToken);

        var detalles = await ConstruirDetallesIngresoAsync(dto, cancellationToken);

        var ingresoId = await TesoreriaValidacionHelper.EjecutarEnTransaccionAsync(_context, async ct =>
        {
            var entidad = new IngresoTesoreria
            {
                Codigo = TesoreriaValidacionHelper.TemporalCodigo(),
                CategoriaIngresoId = categoria.CategoriaIngresoId,
                TerceroTipo = terceroTipo,
                TerceroId = dto.TerceroId,
                TerceroNombre = dto.TerceroNombre?.Trim(),
                SucursalId = dto.SucursalId,
                CentroCostoId = dto.CentroCostoId,
                FechaIngreso = fecha,
                MonedaCodigo = moneda.MonedaCodigo,
                TipoCambio = tipoCambio,
                Importe = decimal.Round(dto.Importe, 2),
                MedioPagoCodigo = medio,
                CuentaBancariaId = dto.CuentaBancariaId,
                CajaId = dto.CajaId,
                Referencia = refNorm,
                DocumentoTipo = dto.DocumentoTipo.Trim().ToUpperInvariant(),
                DocumentoNumero = dto.DocumentoNumero.Trim().ToUpperInvariant(),
                Concepto = dto.Concepto.Trim(),
                Estado = EstadoIngresoTesoreria.Registrado,
                CreadoPorUsuarioId = usuarioId,
                FechaCreacion = DateTime.UtcNow,
                Habilitado = true,
                RowVersion = TesoreriaValidacionHelper.NuevoRowVersion(),
                Detalles = detalles
            };

            _context.IngresoTesoreria.Add(entidad);
            await _context.SaveChangesAsync(ct);

            entidad.Codigo = $"ING-{fecha.Year}-{entidad.IngresoTesoreriaId:D6}";
            await _context.SaveChangesAsync(ct);
            return entidad.IngresoTesoreriaId;
        }, cancellationToken);

        return await ObtenerIngresoPorIdInternoAsync(ingresoId, cancellationToken);
    }

    public async Task<IngresoTesoreriaDto> ConfirmarIngresoAsync(
        long ingresoTesoreriaId,
        ConfirmarIngresoTesoreriaDto dto,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        var reqRv = TesoreriaValidacionHelper.DecodificarRowVersion(dto.RowVersion, nameof(dto.RowVersion));

        var ingreso = await _context.IngresoTesoreria
            .Include(i => i.CategoriaIngreso)
            .FirstOrDefaultAsync(i => i.IngresoTesoreriaId == ingresoTesoreriaId && i.Habilitado, cancellationToken)
            ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoEncontrado, $"No existe el ingreso de tesorería {ingresoTesoreriaId}.");

        await _sucursalScope.ValidarOperacionSucursalAsync(ingreso.SucursalId, cancellationToken);
        TesoreriaValidacionHelper.ValidarRowVersion(ingreso.RowVersion, reqRv, "El ingreso de tesorería fue modificado concurrentemente.");

        if (ingreso.Estado is not (EstadoIngresoTesoreria.Borrador or EstadoIngresoTesoreria.Registrado))
            throw new TesoreriaOperacionException(TipoErrorTesoreria.Conflicto, $"El ingreso {ingreso.Codigo} se encuentra en estado {ingreso.Estado} y no puede confirmarse.");

        await TesoreriaValidacionHelper.EjecutarEnTransaccionAsync(_context, async ct =>
        {
            if (ingreso.CuentaBancariaId.HasValue)
            {
                var existeMov = await _context.MovimientoBancario.AnyAsync(
                    m => m.CuentaBancariaId == ingreso.CuentaBancariaId.Value &&
                         m.DocumentoOrigenTipo == "INGRESO_TESORERIA" &&
                         m.DocumentoOrigenId == ingreso.IngresoTesoreriaId &&
                         m.Habilitado &&
                         m.Estado != EstadoMovimientoBancario.Anulado,
                    ct);
                if (existeMov)
                    throw new TesoreriaOperacionException(TipoErrorTesoreria.Conflicto, "Ya existe un movimiento bancario generado para este ingreso.");

                var movBanco = new MovimientoBancario
                {
                    Codigo = TesoreriaValidacionHelper.TemporalCodigo(),
                    CuentaBancariaId = ingreso.CuentaBancariaId.Value,
                    SucursalId = ingreso.SucursalId,
                    FechaOperacion = ingreso.FechaIngreso,
                    FechaValor = ingreso.FechaIngreso,
                    TipoMovimiento = TipoMovimientoBancario.Abono,
                    MonedaCodigo = ingreso.MonedaCodigo,
                    TipoCambio = ingreso.TipoCambio,
                    Importe = ingreso.Importe,
                    Cargo = 0m,
                    Abono = ingreso.Importe,
                    Referencia = ingreso.Referencia,
                    Descripcion = ingreso.Concepto,
                    DocumentoOrigenTipo = "INGRESO_TESORERIA",
                    DocumentoOrigenId = ingreso.IngresoTesoreriaId,
                    Estado = EstadoMovimientoBancario.Confirmado,
                    CreadoPorUsuarioId = usuarioId,
                    FechaCreacion = DateTime.UtcNow,
                    Habilitado = true
                };

                _context.MovimientoBancario.Add(movBanco);
                await _context.SaveChangesAsync(ct);
                movBanco.Codigo = $"MOVB-{ingreso.FechaIngreso.Year}-{movBanco.MovimientoBancarioId:D6}";
                ingreso.MovimientoBancarioId = movBanco.MovimientoBancarioId;
            }
            else if (ingreso.CajaId.HasValue)
            {
                var sesion = await _context.CajaSesion
                    .FirstOrDefaultAsync(s => s.CajaId == ingreso.CajaId.Value && s.Estado == EstadoCajaSesion.Abierta && s.Habilitado, ct)
                    ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, "La caja destino no tiene una sesión abierta.");

                var saldoAnterior = sesion.SaldoTeorico;
                var saldoPosterior = decimal.Round(saldoAnterior + ingreso.Importe, 2);

                var movCaja = new MovimientoCaja
                {
                    Codigo = TesoreriaValidacionHelper.TemporalCodigo(),
                    CajaId = ingreso.CajaId.Value,
                    CajaSesionId = sesion.CajaSesionId,
                    SucursalId = ingreso.SucursalId,
                    FechaHora = HoraPeru.Ahora(),
                    TipoMovimiento = TipoMovimientoCaja.Ingreso,
                    MonedaCodigo = ingreso.MonedaCodigo,
                    Importe = ingreso.Importe,
                    EsIngreso = true,
                    SaldoAnterior = saldoAnterior,
                    SaldoPosterior = saldoPosterior,
                    Referencia = ingreso.Referencia,
                    Concepto = ingreso.Concepto,
                    DocumentoOrigenTipo = "INGRESO_TESORERIA",
                    DocumentoOrigenId = ingreso.IngresoTesoreriaId,
                    CreadoPorUsuarioId = usuarioId,
                    FechaCreacion = DateTime.UtcNow,
                    Habilitado = true
                };

                _context.MovimientoCaja.Add(movCaja);
                sesion.SaldoTeorico = saldoPosterior;
                sesion.ModificadoPorUsuarioId = usuarioId;
                sesion.FechaModificacion = DateTime.UtcNow;

                await _context.SaveChangesAsync(ct);
                movCaja.Codigo = $"MCJ-{ingreso.FechaIngreso.Year}-{movCaja.MovimientoCajaId:D6}";
                ingreso.CajaSesionId = sesion.CajaSesionId;
                ingreso.MovimientoCajaId = movCaja.MovimientoCajaId;
            }
            else
            {
                throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, "El ingreso no tiene una caja o cuenta bancaria asociada.");
            }

            ingreso.Estado = EstadoIngresoTesoreria.Confirmado;
            ingreso.ConfirmadoPorUsuarioId = usuarioId;
            ingreso.FechaConfirmacion = DateTime.UtcNow;
            ingreso.ModificadoPorUsuarioId = usuarioId;
            ingreso.FechaModificacion = DateTime.UtcNow;
            TesoreriaValidacionHelper.AvanzarRowVersionEnMemoria(_context, ingreso);

            await _context.SaveChangesAsync(ct);
            return ingreso.IngresoTesoreriaId;
        }, cancellationToken);

        return await ObtenerIngresoPorIdInternoAsync(ingreso.IngresoTesoreriaId, cancellationToken);
    }

    public async Task<List<IngresoTesoreriaDto>> ListarIngresosAsync(int? sucursalId, CancellationToken cancellationToken)
    {
        var alcance = await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
        if (sucursalId.HasValue)
            await _sucursalScope.ValidarConsultaSucursalAsync(sucursalId.Value, cancellationToken);

        var query = _context.IngresoTesoreria.AsNoTracking()
            .Where(i => i.Habilitado);

        if (sucursalId.HasValue)
            query = query.Where(i => i.SucursalId == sucursalId.Value);
        else if (!alcance.AlcanceGlobalConsulta)
            query = query.Where(i => alcance.SucursalesConsultaIds.Contains(i.SucursalId));

        var items = await query
            .Include(i => i.CategoriaIngreso)
            .Include(i => i.Detalles)
            .OrderByDescending(i => i.IngresoTesoreriaId)
            .ToListAsync(cancellationToken);

        return items.Select(MapearIngreso).ToList();
    }

    public async Task<IngresoTesoreriaDto> ObtenerIngresoPorIdAsync(long ingresoTesoreriaId, CancellationToken cancellationToken)
    {
        var dto = await ObtenerIngresoPorIdInternoAsync(ingresoTesoreriaId, cancellationToken);
        await _sucursalScope.ValidarConsultaSucursalAsync(dto.SucursalId, cancellationToken);
        return dto;
    }

    // =========================================================
    // SOLICITUDES Y APROBACIONES DE EGRESO
    // =========================================================

    public async Task<SolicitudEgresoDto> CrearSolicitudEgresoAsync(
        CrearSolicitudEgresoDto dto,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        await _sucursalScope.ValidarOperacionSucursalAsync(dto.SucursalId, cancellationToken);
        await TesoreriaValidacionHelper.ValidarSucursalActivaAsync(_context, dto.SucursalId, cancellationToken);

        var categoria = await _context.CategoriaEgreso.AsNoTracking()
            .FirstOrDefaultAsync(c => c.CategoriaEgresoId == dto.CategoriaEgresoId && c.Habilitado, cancellationToken)
            ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, "La categoría de egreso no existe o está inhabilitada.");

        await TesoreriaValidacionHelper.ValidarCuentaContableActivaMovimientoAsync(_context, categoria.CuentaContableId, "categoría de egreso", cancellationToken);
        await TesoreriaValidacionHelper.ValidarCentroCostoExisteAsync(_context, dto.CentroCostoId, cancellationToken);

        var detalles = await ConstruirDetallesSolicitudAsync(dto, cancellationToken);
        if (categoria.RequiereCentroCosto)
        {
            var sinCentro = !dto.CentroCostoId.HasValue && detalles.Any(d => !d.CentroCostoId.HasValue);
            if (sinCentro)
                throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, "La categoría de egreso seleccionada requiere indicar centro de costo.");
        }

        var benefTipo = dto.BeneficiarioTipo.Trim().ToUpperInvariant();
        if (!TercerosPermitidos.Contains(benefTipo))
            throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, $"Tipo de beneficiario '{dto.BeneficiarioTipo}' no soportado.");

        var moneda = await TesoreriaValidacionHelper.ValidarMonedaHabilitadaAsync(_context, dto.MonedaCodigo, cancellationToken);
        var fecha = dto.FechaSolicitud ?? HoraPeru.Hoy();
        var tipoCambio = await TesoreriaValidacionHelper.ResolverTipoCambioAsync(_context, moneda, dto.TipoCambio, fecha, usarCompra: false, cancellationToken);

        var solicitudId = await TesoreriaValidacionHelper.EjecutarEnTransaccionAsync(_context, async ct =>
        {
            var entidad = new SolicitudEgreso
            {
                Codigo = TesoreriaValidacionHelper.TemporalCodigo(),
                SolicitanteUsuarioId = usuarioId,
                SucursalId = dto.SucursalId,
                CentroCostoId = dto.CentroCostoId,
                CategoriaEgresoId = categoria.CategoriaEgresoId,
                BeneficiarioTipo = benefTipo,
                BeneficiarioId = dto.BeneficiarioId,
                BeneficiarioNombre = dto.BeneficiarioNombre.Trim(),
                FechaSolicitud = fecha,
                MonedaCodigo = moneda.MonedaCodigo,
                TipoCambio = tipoCambio,
                ImporteSolicitado = decimal.Round(dto.ImporteSolicitado, 2),
                Concepto = dto.Concepto.Trim(),
                DocumentoSustento = dto.DocumentoSustento.Trim(),
                Estado = EstadoSolicitudEgreso.Borrador,
                CreadoPorUsuarioId = usuarioId,
                FechaCreacion = DateTime.UtcNow,
                Habilitado = true,
                RowVersion = TesoreriaValidacionHelper.NuevoRowVersion(),
                Detalles = detalles
            };

            _context.SolicitudEgreso.Add(entidad);
            await _context.SaveChangesAsync(ct);

            entidad.Codigo = $"SEG-{fecha.Year}-{entidad.SolicitudEgresoId:D6}";
            await _context.SaveChangesAsync(ct);
            return entidad.SolicitudEgresoId;
        }, cancellationToken);

        return await ObtenerSolicitudInternaAsync(solicitudId, cancellationToken);
    }

    public async Task<SolicitudEgresoDto> EnviarSolicitudEgresoAsync(
        long solicitudEgresoId,
        EnviarSolicitudEgresoDto dto,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        var reqRv = TesoreriaValidacionHelper.DecodificarRowVersion(dto.RowVersion, nameof(dto.RowVersion));

        var solicitud = await _context.SolicitudEgreso
            .FirstOrDefaultAsync(s => s.SolicitudEgresoId == solicitudEgresoId && s.Habilitado, cancellationToken)
            ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoEncontrado, $"No existe la solicitud de egreso {solicitudEgresoId}.");

        await _sucursalScope.ValidarOperacionSucursalAsync(solicitud.SucursalId, cancellationToken);
        TesoreriaValidacionHelper.ValidarRowVersion(solicitud.RowVersion, reqRv, "La solicitud de egreso fue modificada concurrentemente.");

        if (solicitud.Estado is not (EstadoSolicitudEgreso.Borrador or EstadoSolicitudEgreso.Observada))
            throw new TesoreriaOperacionException(TipoErrorTesoreria.Conflicto, $"La solicitud {solicitud.Codigo} se encuentra en estado {solicitud.Estado} y no puede enviarse a aprobación.");

        solicitud.Estado = EstadoSolicitudEgreso.EnAprobacion;
        solicitud.ModificadoPorUsuarioId = usuarioId;
        solicitud.FechaModificacion = DateTime.UtcNow;
        TesoreriaValidacionHelper.AvanzarRowVersionEnMemoria(_context, solicitud);

        await _context.SaveChangesAsync(cancellationToken);
        return await ObtenerSolicitudInternaAsync(solicitud.SolicitudEgresoId, cancellationToken);
    }

    public async Task<SolicitudEgresoDto> DecidirSolicitudEgresoAsync(
        long solicitudEgresoId,
        DecidirSolicitudEgresoDto dto,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        var reqRv = TesoreriaValidacionHelper.DecodificarRowVersion(dto.RowVersion, nameof(dto.RowVersion));

        var solicitud = await _context.SolicitudEgreso
            .Include(s => s.Aprobaciones)
            .FirstOrDefaultAsync(s => s.SolicitudEgresoId == solicitudEgresoId && s.Habilitado, cancellationToken)
            ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoEncontrado, $"No existe la solicitud de egreso {solicitudEgresoId}.");

        await _sucursalScope.ValidarOperacionSucursalAsync(solicitud.SucursalId, cancellationToken);
        TesoreriaValidacionHelper.ValidarRowVersion(solicitud.RowVersion, reqRv, "La solicitud de egreso fue modificada concurrentemente.");

        if (solicitud.Estado != EstadoSolicitudEgreso.EnAprobacion)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.Conflicto, $"La solicitud {solicitud.Codigo} no se encuentra pendiente de aprobación (estado actual: {solicitud.Estado}).");

        if (solicitud.SolicitanteUsuarioId == usuarioId)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.NoAutorizado, "Segregación de funciones: el solicitante no puede aprobar ni decidir su propia solicitud de egreso.");

        var decisionText = dto.Decision.Trim().ToUpperInvariant();
        var (decisionEnum, nuevoEstado) = decisionText switch
        {
            "APROBAR" => (DecisionAprobacionEgreso.Aprobada, EstadoSolicitudEgreso.Aprobada),
            "OBSERVAR" => (DecisionAprobacionEgreso.Observada, EstadoSolicitudEgreso.Observada),
            "RECHAZAR" => (DecisionAprobacionEgreso.Rechazada, EstadoSolicitudEgreso.Rechazada),
            _ => throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, "La decisión debe ser APROBAR, OBSERVAR o RECHAZAR.")
        };

        if (decisionEnum != DecisionAprobacionEgreso.Aprobada && string.IsNullOrWhiteSpace(dto.Comentario))
            throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, "Debe registrar un comentario al observar o rechazar la solicitud.");

        var aprobacion = new AprobacionEgreso
        {
            SolicitudEgresoId = solicitud.SolicitudEgresoId,
            Nivel = (short)(solicitud.Aprobaciones.Count + 1),
            UsuarioAprobadorId = usuarioId,
            Decision = decisionEnum,
            Comentario = dto.Comentario?.Trim(),
            FechaDecision = DateTime.UtcNow,
            CreadoPorUsuarioId = usuarioId,
            FechaCreacion = DateTime.UtcNow,
            Habilitado = true
        };

        _context.AprobacionEgreso.Add(aprobacion);
        solicitud.Estado = nuevoEstado;
        solicitud.AprobadoPorUsuarioId = decisionEnum == DecisionAprobacionEgreso.Aprobada ? usuarioId : null;
        solicitud.FechaAprobacion = DateTime.UtcNow;
        solicitud.ComentarioAprobacion = dto.Comentario?.Trim();
        solicitud.ModificadoPorUsuarioId = usuarioId;
        solicitud.FechaModificacion = DateTime.UtcNow;
        TesoreriaValidacionHelper.AvanzarRowVersionEnMemoria(_context, solicitud);

        await _context.SaveChangesAsync(cancellationToken);
        return await ObtenerSolicitudInternaAsync(solicitud.SolicitudEgresoId, cancellationToken);
    }

    public async Task<List<SolicitudEgresoDto>> ListarSolicitudesEgresoAsync(int? sucursalId, CancellationToken cancellationToken)
    {
        var alcance = await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
        if (sucursalId.HasValue)
            await _sucursalScope.ValidarConsultaSucursalAsync(sucursalId.Value, cancellationToken);

        var query = _context.SolicitudEgreso.AsNoTracking()
            .Where(s => s.Habilitado);

        if (sucursalId.HasValue)
            query = query.Where(s => s.SucursalId == sucursalId.Value);
        else if (!alcance.AlcanceGlobalConsulta)
            query = query.Where(s => alcance.SucursalesConsultaIds.Contains(s.SucursalId));

        var items = await query
            .Include(s => s.CategoriaEgreso)
            .Include(s => s.Aprobaciones)
            .OrderByDescending(s => s.SolicitudEgresoId)
            .ToListAsync(cancellationToken);

        return items.Select(MapearSolicitud).ToList();
    }

    public async Task<SolicitudEgresoDto> ObtenerSolicitudEgresoPorIdAsync(long solicitudEgresoId, CancellationToken cancellationToken)
    {
        var dto = await ObtenerSolicitudInternaAsync(solicitudEgresoId, cancellationToken);
        await _sucursalScope.ValidarConsultaSucursalAsync(dto.SucursalId, cancellationToken);
        return dto;
    }

    // =========================================================
    // EGRESOS DE TESORERÍA
    // =========================================================

    public async Task<EgresoTesoreriaDto> RegistrarEgresoAsync(
        RegistrarEgresoTesoreriaDto dto,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        var solicitud = await _context.SolicitudEgreso
            .FirstOrDefaultAsync(s => s.SolicitudEgresoId == dto.SolicitudEgresoId && s.Habilitado, cancellationToken)
            ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoEncontrado, $"No existe la solicitud de egreso {dto.SolicitudEgresoId}.");

        await _sucursalScope.ValidarOperacionSucursalAsync(solicitud.SucursalId, cancellationToken);

        if (solicitud.Estado != EstadoSolicitudEgreso.Aprobada)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.Conflicto, $"Solo se puede generar un egreso para una solicitud aprobada (estado actual: {solicitud.Estado}).");

        if (await _context.EgresoTesoreria.AnyAsync(
            e => e.SolicitudEgresoId == solicitud.SolicitudEgresoId && e.Habilitado && e.Estado != EstadoEgresoTesoreria.Anulado,
            cancellationToken))
        {
            throw new TesoreriaOperacionException(TipoErrorTesoreria.Conflicto, $"La solicitud {solicitud.Codigo} ya tiene un egreso asociado.");
        }

        var medio = dto.MedioPagoCodigo.Trim().ToUpperInvariant();
        if (!MediosPagoPermitidos.Contains(medio))
            throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, $"Medio de pago '{dto.MedioPagoCodigo}' no soportado.");

        var refNorm = TesoreriaValidacionHelper.NormalizarReferencia(dto.Referencia);
        await ValidarDestinoFondoYReferenciaEgresoAsync(medio, dto.CuentaBancariaId, dto.CajaId, solicitud.SucursalId, solicitud.MonedaCodigo, solicitud.ImporteSolicitado, refNorm, cancellationToken);

        var fecha = dto.FechaEgreso ?? HoraPeru.Hoy();
        var egresoId = await TesoreriaValidacionHelper.EjecutarEnTransaccionAsync(_context, async ct =>
        {
            var egreso = new EgresoTesoreria
            {
                Codigo = TesoreriaValidacionHelper.TemporalCodigo(),
                SolicitudEgresoId = solicitud.SolicitudEgresoId,
                SucursalId = solicitud.SucursalId,
                CentroCostoId = solicitud.CentroCostoId,
                CategoriaEgresoId = solicitud.CategoriaEgresoId,
                FechaEgreso = fecha,
                MonedaCodigo = solicitud.MonedaCodigo,
                TipoCambio = solicitud.TipoCambio,
                Importe = solicitud.ImporteSolicitado,
                MedioPagoCodigo = medio,
                CuentaBancariaId = dto.CuentaBancariaId,
                CajaId = dto.CajaId,
                Referencia = refNorm,
                Estado = EstadoEgresoTesoreria.Registrado,
                CreadoPorUsuarioId = usuarioId,
                FechaCreacion = DateTime.UtcNow,
                Habilitado = true,
                RowVersion = TesoreriaValidacionHelper.NuevoRowVersion()
            };

            solicitud.Estado = EstadoSolicitudEgreso.Programada;
            solicitud.ModificadoPorUsuarioId = usuarioId;
            solicitud.FechaModificacion = DateTime.UtcNow;

            _context.EgresoTesoreria.Add(egreso);
            await _context.SaveChangesAsync(ct);

            egreso.Codigo = $"EGR-{fecha.Year}-{egreso.EgresoTesoreriaId:D6}";
            await _context.SaveChangesAsync(ct);
            return egreso.EgresoTesoreriaId;
        }, cancellationToken);

        return await ObtenerEgresoInternoAsync(egresoId, cancellationToken);
    }

    public async Task<EgresoTesoreriaDto> EjecutarEgresoAsync(
        long egresoTesoreriaId,
        EjecutarEgresoTesoreriaDto dto,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        var reqRv = TesoreriaValidacionHelper.DecodificarRowVersion(dto.RowVersion, nameof(dto.RowVersion));

        var egreso = await _context.EgresoTesoreria
            .Include(e => e.SolicitudEgreso)
            .FirstOrDefaultAsync(e => e.EgresoTesoreriaId == egresoTesoreriaId && e.Habilitado, cancellationToken)
            ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoEncontrado, $"No existe el egreso de tesorería {egresoTesoreriaId}.");

        await _sucursalScope.ValidarOperacionSucursalAsync(egreso.SucursalId, cancellationToken);
        TesoreriaValidacionHelper.ValidarRowVersion(egreso.RowVersion, reqRv, "El egreso de tesorería fue modificado concurrentemente.");

        if (egreso.Estado != EstadoEgresoTesoreria.Registrado)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.Conflicto, $"El egreso {egreso.Codigo} se encuentra en estado {egreso.Estado} y no puede ejecutarse.");

        var solicitud = egreso.SolicitudEgreso;
        if (solicitud.SolicitanteUsuarioId == usuarioId)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.NoAutorizado, "Segregación de funciones: quien solicitó el egreso no puede ejecutarlo.");
        if (solicitud.AprobadoPorUsuarioId == usuarioId)
            throw new TesoreriaOperacionException(TipoErrorTesoreria.NoAutorizado, "Segregación de funciones: quien aprobó la solicitud de egreso no puede ejecutar su pago.");

        await TesoreriaValidacionHelper.EjecutarEnTransaccionAsync(_context, async ct =>
        {
            if (egreso.CuentaBancariaId.HasValue)
            {
                var existeMov = await _context.MovimientoBancario.AnyAsync(
                    m => m.CuentaBancariaId == egreso.CuentaBancariaId.Value &&
                         m.DocumentoOrigenTipo == "EGRESO_TESORERIA" &&
                         m.DocumentoOrigenId == egreso.EgresoTesoreriaId &&
                         m.Habilitado &&
                         m.Estado != EstadoMovimientoBancario.Anulado,
                    ct);
                if (existeMov)
                    throw new TesoreriaOperacionException(TipoErrorTesoreria.Conflicto, "Ya existe un movimiento bancario generado para este egreso.");

                var movBanco = new MovimientoBancario
                {
                    Codigo = TesoreriaValidacionHelper.TemporalCodigo(),
                    CuentaBancariaId = egreso.CuentaBancariaId.Value,
                    SucursalId = egreso.SucursalId,
                    FechaOperacion = egreso.FechaEgreso,
                    FechaValor = egreso.FechaEgreso,
                    TipoMovimiento = TipoMovimientoBancario.Cargo,
                    MonedaCodigo = egreso.MonedaCodigo,
                    TipoCambio = egreso.TipoCambio,
                    Importe = egreso.Importe,
                    Cargo = egreso.Importe,
                    Abono = 0m,
                    Referencia = egreso.Referencia,
                    Descripcion = solicitud.Concepto,
                    DocumentoOrigenTipo = "EGRESO_TESORERIA",
                    DocumentoOrigenId = egreso.EgresoTesoreriaId,
                    Estado = EstadoMovimientoBancario.Confirmado,
                    CreadoPorUsuarioId = usuarioId,
                    FechaCreacion = DateTime.UtcNow,
                    Habilitado = true
                };

                _context.MovimientoBancario.Add(movBanco);
                await _context.SaveChangesAsync(ct);
                movBanco.Codigo = $"MOVB-{egreso.FechaEgreso.Year}-{movBanco.MovimientoBancarioId:D6}";
                egreso.MovimientoBancarioId = movBanco.MovimientoBancarioId;
            }
            else if (egreso.CajaId.HasValue)
            {
                var sesion = await _context.CajaSesion
                    .FirstOrDefaultAsync(s => s.CajaId == egreso.CajaId.Value && s.Estado == EstadoCajaSesion.Abierta && s.Habilitado, ct)
                    ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, "La caja origen no tiene una sesión abierta.");

                var saldoAnterior = sesion.SaldoTeorico;
                if (saldoAnterior < egreso.Importe)
                    throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, $"Saldo insuficiente en la sesión de caja abierta (disponible: {saldoAnterior:F2}, requerido: {egreso.Importe:F2}).");

                var saldoPosterior = decimal.Round(saldoAnterior - egreso.Importe, 2);

                var movCaja = new MovimientoCaja
                {
                    Codigo = TesoreriaValidacionHelper.TemporalCodigo(),
                    CajaId = egreso.CajaId.Value,
                    CajaSesionId = sesion.CajaSesionId,
                    SucursalId = egreso.SucursalId,
                    FechaHora = HoraPeru.Ahora(),
                    TipoMovimiento = TipoMovimientoCaja.Egreso,
                    MonedaCodigo = egreso.MonedaCodigo,
                    Importe = egreso.Importe,
                    EsIngreso = false,
                    SaldoAnterior = saldoAnterior,
                    SaldoPosterior = saldoPosterior,
                    Referencia = egreso.Referencia,
                    Concepto = solicitud.Concepto,
                    DocumentoOrigenTipo = "EGRESO_TESORERIA",
                    DocumentoOrigenId = egreso.EgresoTesoreriaId,
                    CreadoPorUsuarioId = usuarioId,
                    FechaCreacion = DateTime.UtcNow,
                    Habilitado = true
                };

                _context.MovimientoCaja.Add(movCaja);
                sesion.SaldoTeorico = saldoPosterior;
                sesion.ModificadoPorUsuarioId = usuarioId;
                sesion.FechaModificacion = DateTime.UtcNow;

                await _context.SaveChangesAsync(ct);
                movCaja.Codigo = $"MCJ-{egreso.FechaEgreso.Year}-{movCaja.MovimientoCajaId:D6}";
                egreso.CajaSesionId = sesion.CajaSesionId;
                egreso.MovimientoCajaId = movCaja.MovimientoCajaId;
            }
            else
            {
                throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, "El egreso no tiene caja o cuenta bancaria asociada.");
            }

            egreso.Estado = EstadoEgresoTesoreria.Ejecutado;
            egreso.EjecutadoPorUsuarioId = usuarioId;
            egreso.FechaEjecucion = DateTime.UtcNow;
            egreso.ModificadoPorUsuarioId = usuarioId;
            egreso.FechaModificacion = DateTime.UtcNow;
            TesoreriaValidacionHelper.AvanzarRowVersionEnMemoria(_context, egreso);

            solicitud.Estado = EstadoSolicitudEgreso.Ejecutada;
            solicitud.ModificadoPorUsuarioId = usuarioId;
            solicitud.FechaModificacion = DateTime.UtcNow;

            await _context.SaveChangesAsync(ct);
            return egreso.EgresoTesoreriaId;
        }, cancellationToken);

        return await ObtenerEgresoInternoAsync(egreso.EgresoTesoreriaId, cancellationToken);
    }

    public async Task<List<EgresoTesoreriaDto>> ListarEgresosAsync(int? sucursalId, CancellationToken cancellationToken)
    {
        var alcance = await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
        if (sucursalId.HasValue)
            await _sucursalScope.ValidarConsultaSucursalAsync(sucursalId.Value, cancellationToken);

        var query = _context.EgresoTesoreria.AsNoTracking()
            .Where(e => e.Habilitado);

        if (sucursalId.HasValue)
            query = query.Where(e => e.SucursalId == sucursalId.Value);
        else if (!alcance.AlcanceGlobalConsulta)
            query = query.Where(e => alcance.SucursalesConsultaIds.Contains(e.SucursalId));

        var items = await query
            .OrderByDescending(e => e.EgresoTesoreriaId)
            .ToListAsync(cancellationToken);

        return items.Select(MapearEgreso).ToList();
    }

    public async Task<EgresoTesoreriaDto> ObtenerEgresoPorIdAsync(long egresoTesoreriaId, CancellationToken cancellationToken)
    {
        var dto = await ObtenerEgresoInternoAsync(egresoTesoreriaId, cancellationToken);
        await _sucursalScope.ValidarConsultaSucursalAsync(dto.SucursalId, cancellationToken);
        return dto;
    }

    // =========================================================
    // HELPERS PRIVADOS
    // =========================================================

    private async Task ValidarDestinoFondoYReferenciaIngresoAsync(
        string medio,
        int? cuentaBancariaId,
        int? cajaId,
        int sucursalId,
        string monedaCodigo,
        string refNorm,
        CancellationToken cancellationToken)
    {
        if (medio == "EFECTIVO")
        {
            if (!cajaId.HasValue || cuentaBancariaId.HasValue)
                throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, "Para ingresos en EFECTIVO debe indicar CajaId y omitir CuentaBancariaId.");

            var caja = await _context.Caja.AsNoTracking()
                .FirstOrDefaultAsync(c => c.CajaId == cajaId.Value && c.Habilitado, cancellationToken)
                ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, "La caja indicada no existe.");

            if (caja.Estado != EstadoCaja.Activa)
                throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, "La caja indicada no está activa.");
            if (caja.SucursalId != sucursalId)
                throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, "La caja pertenece a otra sucursal.");
            if (!string.Equals(caja.MonedaCodigo, monedaCodigo, StringComparison.OrdinalIgnoreCase))
                throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, $"La moneda del ingreso ({monedaCodigo}) no coincide con la moneda de la caja ({caja.MonedaCodigo}).");

            var tieneSesion = await _context.CajaSesion.AsNoTracking()
                .AnyAsync(s => s.CajaId == caja.CajaId && s.Estado == EstadoCajaSesion.Abierta && s.Habilitado, cancellationToken);
            if (!tieneSesion)
                throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, "La caja indicada debe tener una sesión abierta.");

            var duplicado = await _context.IngresoTesoreria.AnyAsync(
                i => i.CajaId == caja.CajaId && i.Referencia == refNorm && i.Habilitado && i.Estado != EstadoIngresoTesoreria.Anulado,
                cancellationToken);
            if (duplicado)
                throw new TesoreriaOperacionException(TipoErrorTesoreria.Conflicto, $"Ya existe un ingreso registrado en esta caja con la referencia '{refNorm}'.");
        }
        else
        {
            if (!cuentaBancariaId.HasValue || cajaId.HasValue)
                throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, $"Para el medio '{medio}' debe indicar CuentaBancariaId y omitir CajaId.");

            var cta = await _context.CuentaBancaria.AsNoTracking()
                .FirstOrDefaultAsync(c => c.CuentaBancariaId == cuentaBancariaId.Value && c.Habilitado, cancellationToken)
                ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, "La cuenta bancaria indicada no existe o está inactiva.");

            if (!string.Equals(cta.MonedaCodigo, monedaCodigo, StringComparison.OrdinalIgnoreCase))
                throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, $"La moneda del ingreso ({monedaCodigo}) no coincide con la de la cuenta bancaria ({cta.MonedaCodigo}).");

            var duplicado = await _context.IngresoTesoreria.AnyAsync(
                i => i.CuentaBancariaId == cta.CuentaBancariaId && i.Referencia == refNorm && i.Habilitado && i.Estado != EstadoIngresoTesoreria.Anulado,
                cancellationToken);
            if (duplicado)
                throw new TesoreriaOperacionException(TipoErrorTesoreria.Conflicto, $"Ya existe un ingreso registrado en la cuenta bancaria con la referencia '{refNorm}'.");
        }
    }

    private async Task ValidarDestinoFondoYReferenciaEgresoAsync(
        string medio,
        int? cuentaBancariaId,
        int? cajaId,
        int sucursalId,
        string monedaCodigo,
        decimal importe,
        string refNorm,
        CancellationToken cancellationToken)
    {
        if (medio == "EFECTIVO")
        {
            if (!cajaId.HasValue || cuentaBancariaId.HasValue)
                throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, "Para egresos en EFECTIVO debe indicar CajaId y omitir CuentaBancariaId.");

            var caja = await _context.Caja.AsNoTracking()
                .FirstOrDefaultAsync(c => c.CajaId == cajaId.Value && c.Habilitado, cancellationToken)
                ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, "La caja indicada no existe.");

            if (caja.Estado != EstadoCaja.Activa)
                throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, "La caja indicada no está activa.");
            if (caja.SucursalId != sucursalId)
                throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, "La caja pertenece a otra sucursal.");
            if (!string.Equals(caja.MonedaCodigo, monedaCodigo, StringComparison.OrdinalIgnoreCase))
                throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, $"La moneda del egreso ({monedaCodigo}) no coincide con la moneda de la caja ({caja.MonedaCodigo}).");

            var sesion = await _context.CajaSesion.AsNoTracking()
                .FirstOrDefaultAsync(s => s.CajaId == caja.CajaId && s.Estado == EstadoCajaSesion.Abierta && s.Habilitado, cancellationToken)
                ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, "La caja indicada debe tener una sesión abierta.");

            if (sesion.SaldoTeorico < importe)
                throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, $"Saldo insuficiente en la caja abierta (disponible: {sesion.SaldoTeorico:F2}, requerido: {importe:F2}).");

            var duplicado = await _context.EgresoTesoreria.AnyAsync(
                e => e.CajaId == caja.CajaId && e.Referencia == refNorm && e.Habilitado && e.Estado != EstadoEgresoTesoreria.Anulado,
                cancellationToken);
            if (duplicado)
                throw new TesoreriaOperacionException(TipoErrorTesoreria.Conflicto, $"Ya existe un egreso registrado en esta caja con la referencia '{refNorm}'.");
        }
        else
        {
            if (!cuentaBancariaId.HasValue || cajaId.HasValue)
                throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, $"Para el medio '{medio}' debe indicar CuentaBancariaId y omitir CajaId.");

            var cta = await _context.CuentaBancaria.AsNoTracking()
                .FirstOrDefaultAsync(c => c.CuentaBancariaId == cuentaBancariaId.Value && c.Habilitado, cancellationToken)
                ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, "La cuenta bancaria indicada no existe o está inactiva.");

            if (!string.Equals(cta.MonedaCodigo, monedaCodigo, StringComparison.OrdinalIgnoreCase))
                throw new TesoreriaOperacionException(TipoErrorTesoreria.NoProcesable, $"La moneda del egreso ({monedaCodigo}) no coincide con la de la cuenta bancaria ({cta.MonedaCodigo}).");

            var duplicado = await _context.EgresoTesoreria.AnyAsync(
                e => e.CuentaBancariaId == cta.CuentaBancariaId && e.Referencia == refNorm && e.Habilitado && e.Estado != EstadoEgresoTesoreria.Anulado,
                cancellationToken);
            if (duplicado)
                throw new TesoreriaOperacionException(TipoErrorTesoreria.Conflicto, $"Ya existe un egreso registrado en la cuenta bancaria con la referencia '{refNorm}'.");
        }
    }

    private async Task<List<IngresoTesoreriaDetalle>> ConstruirDetallesIngresoAsync(
        RegistrarIngresoTesoreriaDto dto,
        CancellationToken cancellationToken)
    {
        if (dto.Detalles is null || dto.Detalles.Count == 0)
        {
            return
            [
                new IngresoTesoreriaDetalle
                {
                    NumeroLinea = 1,
                    Descripcion = dto.Concepto.Trim(),
                    Importe = decimal.Round(dto.Importe, 2),
                    CentroCostoId = dto.CentroCostoId,
                    FechaCreacion = DateTime.UtcNow,
                    Habilitado = true
                }
            ];
        }

        var suma = decimal.Round(dto.Detalles.Sum(d => d.Importe), 2);
        if (suma != decimal.Round(dto.Importe, 2))
            throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, $"La suma de los detalles ({suma:F2}) no coincide con el importe total ({dto.Importe:F2}).");

        var resultado = new List<IngresoTesoreriaDetalle>(dto.Detalles.Count);
        var linea = 1;
        foreach (var d in dto.Detalles)
        {
            await TesoreriaValidacionHelper.ValidarCentroCostoExisteAsync(_context, d.CentroCostoId, cancellationToken);
            resultado.Add(new IngresoTesoreriaDetalle
            {
                NumeroLinea = linea++,
                Descripcion = d.Descripcion.Trim(),
                Importe = decimal.Round(d.Importe, 2),
                CentroCostoId = d.CentroCostoId ?? dto.CentroCostoId,
                FechaCreacion = DateTime.UtcNow,
                Habilitado = true
            });
        }

        return resultado;
    }

    private async Task<List<SolicitudEgresoDetalle>> ConstruirDetallesSolicitudAsync(
        CrearSolicitudEgresoDto dto,
        CancellationToken cancellationToken)
    {
        if (dto.Detalles is null || dto.Detalles.Count == 0)
        {
            return
            [
                new SolicitudEgresoDetalle
                {
                    NumeroLinea = 1,
                    Concepto = dto.Concepto.Trim(),
                    Importe = decimal.Round(dto.ImporteSolicitado, 2),
                    CentroCostoId = dto.CentroCostoId,
                    FechaCreacion = DateTime.UtcNow,
                    Habilitado = true
                }
            ];
        }

        var suma = decimal.Round(dto.Detalles.Sum(d => d.Importe), 2);
        if (suma != decimal.Round(dto.ImporteSolicitado, 2))
            throw new TesoreriaOperacionException(TipoErrorTesoreria.DatosInvalidos, $"La suma de los detalles ({suma:F2}) no coincide con el importe solicitado ({dto.ImporteSolicitado:F2}).");

        var resultado = new List<SolicitudEgresoDetalle>(dto.Detalles.Count);
        var linea = 1;
        foreach (var d in dto.Detalles)
        {
            await TesoreriaValidacionHelper.ValidarCentroCostoExisteAsync(_context, d.CentroCostoId, cancellationToken);
            resultado.Add(new SolicitudEgresoDetalle
            {
                NumeroLinea = linea++,
                Concepto = d.Concepto.Trim(),
                Importe = decimal.Round(d.Importe, 2),
                CentroCostoId = d.CentroCostoId ?? dto.CentroCostoId,
                FechaCreacion = DateTime.UtcNow,
                Habilitado = true
            });
        }

        return resultado;
    }

    private async Task<IngresoTesoreriaDto> ObtenerIngresoPorIdInternoAsync(long id, CancellationToken cancellationToken)
    {
        var item = await _context.IngresoTesoreria.AsNoTracking()
            .Include(i => i.CategoriaIngreso)
            .Include(i => i.Detalles.OrderBy(d => d.NumeroLinea))
            .FirstOrDefaultAsync(i => i.IngresoTesoreriaId == id && i.Habilitado, cancellationToken)
            ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoEncontrado, $"No existe el ingreso de tesorería {id}.");

        return MapearIngreso(item);
    }

    private async Task<SolicitudEgresoDto> ObtenerSolicitudInternaAsync(long id, CancellationToken cancellationToken)
    {
        var item = await _context.SolicitudEgreso.AsNoTracking()
            .Include(s => s.CategoriaEgreso)
            .Include(s => s.Aprobaciones.OrderBy(a => a.Nivel))
            .FirstOrDefaultAsync(s => s.SolicitudEgresoId == id && s.Habilitado, cancellationToken)
            ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoEncontrado, $"No existe la solicitud de egreso {id}.");

        return MapearSolicitud(item);
    }

    private async Task<EgresoTesoreriaDto> ObtenerEgresoInternoAsync(long id, CancellationToken cancellationToken)
    {
        var item = await _context.EgresoTesoreria.AsNoTracking()
            .FirstOrDefaultAsync(e => e.EgresoTesoreriaId == id && e.Habilitado, cancellationToken)
            ?? throw new TesoreriaOperacionException(TipoErrorTesoreria.NoEncontrado, $"No existe el egreso de tesorería {id}.");

        return MapearEgreso(item);
    }

    private static IngresoTesoreriaDto MapearIngreso(IngresoTesoreria i) => new(
        i.IngresoTesoreriaId,
        i.Codigo,
        i.CategoriaIngresoId,
        i.CategoriaIngreso?.Nombre ?? string.Empty,
        i.TerceroTipo,
        i.TerceroId,
        i.TerceroNombre,
        i.SucursalId,
        i.CentroCostoId,
        i.FechaIngreso,
        i.MonedaCodigo,
        i.TipoCambio,
        i.Importe,
        i.MedioPagoCodigo,
        i.CuentaBancariaId,
        i.CajaId,
        i.CajaSesionId,
        i.Referencia,
        i.DocumentoTipo,
        i.DocumentoNumero,
        i.Concepto,
        i.Estado.ToString(),
        i.ConfirmadoPorUsuarioId,
        i.MovimientoCajaId,
        i.MovimientoBancarioId,
        i.AsientoContableId,
        i.CreadoPorUsuarioId,
        i.FechaCreacion,
        Convert.ToBase64String(i.RowVersion),
        i.Detalles.OrderBy(d => d.NumeroLinea).Select(d => new IngresoTesoreriaDetalleDto(
            d.IngresoTesoreriaDetalleId,
            d.NumeroLinea,
            d.Descripcion,
            d.Importe,
            d.CentroCostoId)).ToList());

    private static SolicitudEgresoDto MapearSolicitud(SolicitudEgreso s) => new(
        s.SolicitudEgresoId,
        s.Codigo,
        s.SolicitanteUsuarioId,
        s.SucursalId,
        s.CentroCostoId,
        s.CategoriaEgresoId,
        s.CategoriaEgreso?.Nombre ?? string.Empty,
        s.BeneficiarioTipo,
        s.BeneficiarioId,
        s.BeneficiarioNombre,
        s.FechaSolicitud,
        s.MonedaCodigo,
        s.TipoCambio,
        s.ImporteSolicitado,
        s.Concepto,
        s.DocumentoSustento,
        s.Estado.ToString(),
        s.AprobadoPorUsuarioId,
        s.FechaAprobacion,
        s.ComentarioAprobacion,
        Convert.ToBase64String(s.RowVersion),
        s.Aprobaciones.OrderBy(a => a.Nivel).Select(a => new AprobacionEgresoDto(
            a.AprobacionEgresoId,
            a.Nivel,
            a.UsuarioAprobadorId,
            a.Decision.ToString(),
            a.Comentario,
            a.FechaDecision)).ToList());

    private static EgresoTesoreriaDto MapearEgreso(EgresoTesoreria e) => new(
        e.EgresoTesoreriaId,
        e.Codigo,
        e.SolicitudEgresoId,
        e.SucursalId,
        e.CentroCostoId,
        e.CategoriaEgresoId,
        e.FechaEgreso,
        e.MonedaCodigo,
        e.TipoCambio,
        e.Importe,
        e.MedioPagoCodigo,
        e.CuentaBancariaId,
        e.CajaId,
        e.CajaSesionId,
        e.Referencia,
        e.Estado.ToString(),
        e.CreadoPorUsuarioId,
        e.EjecutadoPorUsuarioId,
        e.FechaEjecucion,
        e.MovimientoCajaId,
        e.MovimientoBancarioId,
        e.AsientoContableId,
        Convert.ToBase64String(e.RowVersion));
}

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
    public const string PagoProveedor = "PAGO_PROVEEDOR";
    public const string ReconocimientoFacturaProveedor = "RECONOCIMIENTO_FACTURA_PROVEEDOR";
    public const string DestinoCompraMercaderia = "DESTINO_COMPRA_MERCADERIA";
    public const string VentaMercaderia = "VENTA_MERCADERIA";
    public const string CostoVenta = "COSTO_VENTA";
    public const string CobranzaCliente = "COBRANZA_CLIENTE";
    public const string IngresoTesoreria = "INGRESO_TESORERIA";
    public const string EgresoTesoreria = "EGRESO_TESORERIA";
    public const string CierreCajaDiferencia = "CIERRE_CAJA_DIFERENCIA";
    public const string RendicionFondoFijo = "RENDICION_FONDO_FIJO";
    public const string ReposicionFondoFijo = "REPOSICION_FONDO_FIJO";
    public const string TransferenciaBancaria = "TRANSFERENCIA_BANCARIA";
    public const string DepositoCajaBanco = "DEPOSITO_CAJA_BANCO";
    public const string RetiroBancoCaja = "RETIRO_BANCO_CAJA";
    public const string ComisionBancaria = "COMISION_BANCARIA";
    public const string CapitalizacionActivoFijo = "CAPITALIZACION_ACTIVO_FIJO";
    public const string MejoraActivoFijo = "MEJORA_ACTIVO_FIJO";
    public const string DepreciacionActivoFijo = "DEPRECIACION_ACTIVO_FIJO";
    public const string NotaCreditoVenta = "NOTA_CREDITO_VENTA";
    public const string NotaDebitoVenta = "NOTA_DEBITO_VENTA";
    public const string NotaCreditoCompra = "NOTA_CREDITO_COMPRA";
    public const string NotaDebitoCompra = "NOTA_DEBITO_COMPRA";
    public const string LiquidacionMensualIgv = "LIQUIDACION_MENSUAL_IGV";
    public const string DetraccionCompra = "DETRACCION_COMPRA";
    public const string DetraccionVenta = "DETRACCION_VENTA";

    private static readonly string[] OperacionesSoportadas =
    [
        PagoProveedor,
        ReconocimientoFacturaProveedor,
        DestinoCompraMercaderia,
        VentaMercaderia,
        CostoVenta,
        CobranzaCliente,
        IngresoTesoreria,
        EgresoTesoreria,
        CierreCajaDiferencia,
        RendicionFondoFijo,
        ReposicionFondoFijo,
        TransferenciaBancaria,
        DepositoCajaBanco,
        RetiroBancoCaja,
        ComisionBancaria
    ];

    private static readonly string[] ConceptosPermitidos =
    [
        "BASE",
        "IMPUESTO",
        "TOTAL",
        "INVENTARIO",
        "COSTO_VENTA",
        "COBRANZA",
        "INGRESO",
        "EGRESO",
        "CAJA",
        "BANCO_ORIGEN",
        "BANCO_DESTINO",
        "DIFERENCIA_CAJA",
        "FONDO_FIJO",
        "REPOSICION",
        "DESCUENTO",
        "RETENCION",
        "DETRACCION",
        "DIFERENCIA_CAMBIO",
        "COMISION"
    ];

    private readonly ApplicationDbContext _context;

    public DAParametrizacionContable(ApplicationDbContext context) => _context = context;

    public async Task<List<ParametrizacionContableDto>> ListarAsync(CancellationToken cancellationToken = default)
    {
        var items = await _context.ParametrizacionContable
            .AsNoTracking()
            .Include(x => x.Detalles.OrderBy(d => d.Orden))
                .ThenInclude(d => d.CuentaContable)
            .OrderBy(x => x.TipoOperacionCodigo)
            .ThenBy(x => x.MonedaCodigo)
            .ThenBy(x => x.FechaInicio)
            .ToListAsync(cancellationToken);

        return items.Select(Proyectar).ToList();
    }

    public async Task<ParametrizacionContableDto?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await _context.ParametrizacionContable
            .AsNoTracking()
            .Include(x => x.Detalles.OrderBy(d => d.Orden))
                .ThenInclude(d => d.CuentaContable)
            .SingleOrDefaultAsync(x => x.ParametrizacionContableId == id, cancellationToken);

        return entity is null ? null : Proyectar(entity);
    }

    public async Task<ParametrizacionContableDto> CrearAsync(ParametrizacionContableCrearDto dto, int usuarioId, CancellationToken cancellationToken = default)
    {
        var strategy = _context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            _context.ChangeTracker.Clear();
            await using var tx = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var valores = await ValidarAsync(dto, null, cancellationToken);
            await ValidarSolapamientoAsync(
                valores.Operacion, valores.Movimiento, valores.Moneda,
                valores.SucursalId, valores.TipoDocumento,
                valores.FechaInicio, valores.FechaFin, null, cancellationToken);

            var ahora = DateTime.UtcNow;
            var entity = new ParametrizacionContable
            {
                TipoOperacionCodigo = valores.Operacion,
                TipoMovimientoCodigo = valores.Movimiento,
                CuentaDebeId = valores.CuentaDebeId,
                CuentaHaberId = valores.CuentaHaberId,
                CentroCostoId = valores.CentroCostoId,
                SucursalId = valores.SucursalId,
                TipoDocumento = valores.TipoDocumento,
                MonedaCodigo = valores.Moneda,
                FechaInicio = valores.FechaInicio,
                FechaFin = valores.FechaFin,
                Habilitado = true,
                FechaCreacion = ahora,
                CreadoPorUsuarioId = usuarioId,
                Detalles = valores.Detalles.Select(d => new ParametrizacionContableDetalle
                {
                    Orden = d.Orden,
                    TipoLinea = d.TipoLinea,
                    Concepto = d.Concepto,
                    CuentaContableId = d.CuentaContableId,
                    FormulaImporte = d.FormulaImporte,
                    RequiereCentroCosto = d.RequiereCentroCosto,
                    RequiereTercero = d.RequiereTercero,
                    Habilitado = true
                }).ToList()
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
            var entity = await _context.ParametrizacionContable
                .Include(x => x.Detalles)
                .FirstOrDefaultAsync(x => x.ParametrizacionContableId == id, cancellationToken)
                ?? throw Error(TipoErrorContabilidadMantenimiento.NoEncontrado, "La parametrización contable no existe.");
            RowVersionContabilidad.Validar(entity.RowVersion, rowVersion, "La parametrización contable cambió. Recargue los datos.");
            var valores = await ValidarAsync(dto, id, cancellationToken);
            if (entity.Habilitado)
            {
                await ValidarSolapamientoAsync(
                    valores.Operacion, valores.Movimiento, valores.Moneda,
                    valores.SucursalId, valores.TipoDocumento,
                    valores.FechaInicio, valores.FechaFin, id, cancellationToken);
            }

            Aplicar(entity, valores);
            if (dto.Detalles is not null)
            {
                _context.ParametrizacionContableDetalle.RemoveRange(entity.Detalles);
                entity.Detalles.Clear();
                foreach (var d in valores.Detalles)
                {
                    entity.Detalles.Add(new ParametrizacionContableDetalle
                    {
                        Orden = d.Orden,
                        TipoLinea = d.TipoLinea,
                        Concepto = d.Concepto,
                        CuentaContableId = d.CuentaContableId,
                        FormulaImporte = d.FormulaImporte,
                        RequiereCentroCosto = d.RequiereCentroCosto,
                        RequiereTercero = d.RequiereTercero,
                        Habilitado = true
                    });
                }
            }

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
            var entity = await _context.ParametrizacionContable
                .Include(x => x.Detalles)
                .FirstOrDefaultAsync(x => x.ParametrizacionContableId == id, cancellationToken)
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
                    SucursalId = entity.SucursalId,
                    TipoDocumento = entity.TipoDocumento,
                    MonedaCodigo = entity.MonedaCodigo ?? string.Empty,
                    FechaInicio = entity.FechaInicio,
                    FechaFin = entity.FechaFin,
                    Detalles = entity.Detalles.Count == 0
                        ? null
                        : entity.Detalles.OrderBy(d => d.Orden).Select(d => new ParametrizacionContableDetalleCrearDto
                        {
                            Orden = d.Orden,
                            TipoLinea = d.TipoLinea,
                            Concepto = d.Concepto,
                            CuentaContableId = d.CuentaContableId,
                            FormulaImporte = d.FormulaImporte,
                            RequiereCentroCosto = d.RequiereCentroCosto,
                            RequiereTercero = d.RequiereTercero
                        }).ToList()
                };
                var valores = await ValidarAsync(input, id, cancellationToken);
                await ValidarSolapamientoAsync(
                    valores.Operacion, valores.Movimiento, valores.Moneda,
                    valores.SucursalId, valores.TipoDocumento,
                    valores.FechaInicio, valores.FechaFin, id, cancellationToken);
            }
            else
            {
                var cuentasIds = entity.Detalles.Select(d => d.CuentaContableId)
                    .Append(entity.CuentaDebeId)
                    .Append(entity.CuentaHaberId)
                    .Distinct()
                    .ToList();

                var usadaPorAsientoContabilizado = await _context.AsientoContable.AnyAsync(a =>
                    a.Habilitado && a.TipoOperacionCodigo == entity.TipoOperacionCodigo &&
                    a.Estado == EstadoAsientoContable.Contabilizado && a.FechaContable >= entity.FechaInicio &&
                    (!entity.FechaFin.HasValue || a.FechaContable <= entity.FechaFin.Value) &&
                    a.Detalles.Any(d => cuentasIds.Contains(d.CuentaContableId)),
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

    private sealed record DetalleValidado(
        int Orden,
        string TipoLinea,
        string Concepto,
        int CuentaContableId,
        string? FormulaImporte,
        bool RequiereCentroCosto,
        bool RequiereTercero);

    private sealed record ParametrizacionValidada(
        string Operacion,
        string? Movimiento,
        int CuentaDebeId,
        int CuentaHaberId,
        int? CentroCostoId,
        int? SucursalId,
        string? TipoDocumento,
        string Moneda,
        DateOnly FechaInicio,
        DateOnly? FechaFin,
        List<DetalleValidado> Detalles);

    private async Task<ParametrizacionValidada> ValidarAsync(
        ParametrizacionContableCrearDto dto, int? excluirId, CancellationToken cancellationToken)
    {
        var operacion = (dto.TipoOperacionCodigo ?? string.Empty).Trim().ToUpperInvariant();
        var movimiento = string.IsNullOrWhiteSpace(dto.TipoMovimientoCodigo) ? null : dto.TipoMovimientoCodigo.Trim().ToUpperInvariant();
        var tipoDocumento = string.IsNullOrWhiteSpace(dto.TipoDocumento) ? null : dto.TipoDocumento.Trim().ToUpperInvariant();
        var moneda = (dto.MonedaCodigo ?? string.Empty).Trim().ToUpperInvariant();

        if (!OperacionesSoportadas.Contains(operacion, StringComparer.Ordinal))
            throw Error(TipoErrorContabilidadMantenimiento.DatosInvalidos, $"Operación contable no soportada: '{operacion}'.");

        if (operacion == PagoProveedor && movimiento is not null)
            throw Error(TipoErrorContabilidadMantenimiento.DatosInvalidos, "Solo se admite PAGO_PROVEEDOR sin tipo de movimiento.");

        if (dto.FechaInicio == default || (dto.FechaFin.HasValue && dto.FechaFin.Value < dto.FechaInicio) ||
            moneda.Length != 3 || (dto.CentroCostoId.HasValue && dto.CentroCostoId <= 0) ||
            (dto.SucursalId.HasValue && dto.SucursalId <= 0))
            throw Error(TipoErrorContabilidadMantenimiento.DatosInvalidos, "Los datos de vigencia, centro de costo, sucursal o moneda no son válidos.");

        var monedaExistente = await _context.Moneda.AsNoTracking().AnyAsync(x => x.MonedaCodigo == moneda && x.Habilitada, cancellationToken);
        if (!monedaExistente)
            throw Error(TipoErrorContabilidadMantenimiento.Inactivo, "La moneda no existe o está deshabilitada.");

        if (dto.CentroCostoId.HasValue && !await _context.CentroCosto.AsNoTracking().AnyAsync(x => x.CentroCostoId == dto.CentroCostoId.Value, cancellationToken))
            throw Error(TipoErrorContabilidadMantenimiento.NoEncontrado, "El centro de costo no existe.");

        if (dto.SucursalId.HasValue && !await _context.Sucursal.AsNoTracking().AnyAsync(x => x.Id == dto.SucursalId.Value && x.Activo && x.Habilitado, cancellationToken))
            throw Error(TipoErrorContabilidadMantenimiento.NoEncontrado, "La sucursal no existe o está inactiva.");

        var detallesValidados = new List<DetalleValidado>();
        int cuentaDebeId = dto.CuentaDebeId;
        int cuentaHaberId = dto.CuentaHaberId;

        if (dto.Detalles is { Count: > 0 })
        {
            if (dto.Detalles.Count < 2)
                throw Error(TipoErrorContabilidadMantenimiento.DatosInvalidos, "Una parametrización multilínea debe definir al menos dos líneas (DEBE y HABER).");

            var ordenes = new HashSet<int>();
            var tieneDebe = false;
            var tieneHaber = false;

            var cuentaIds = dto.Detalles.Select(d => d.CuentaContableId).Distinct().ToList();
            var cuentas = await _context.CuentaContable.AsNoTracking()
                .Where(c => cuentaIds.Contains(c.CuentaContableId))
                .ToDictionaryAsync(c => c.CuentaContableId, cancellationToken);

            foreach (var d in dto.Detalles.OrderBy(x => x.Orden))
            {
                if (d.Orden <= 0 || !ordenes.Add(d.Orden))
                    throw Error(TipoErrorContabilidadMantenimiento.DatosInvalidos, "El orden de las líneas de parametrización debe ser positivo y único.");

                var tipoLinea = (d.TipoLinea ?? string.Empty).Trim().ToUpperInvariant();
                if (tipoLinea is not ("DEBE" or "HABER"))
                    throw Error(TipoErrorContabilidadMantenimiento.DatosInvalidos, $"Tipo de línea no válido: '{d.TipoLinea}'. Use DEBE o HABER.");

                var concepto = (d.Concepto ?? string.Empty).Trim().ToUpperInvariant();
                if (!ConceptosPermitidos.Contains(concepto, StringComparer.Ordinal))
                    throw Error(TipoErrorContabilidadMantenimiento.DatosInvalidos, $"Concepto contable no válido: '{d.Concepto}'.");

                if (!cuentas.TryGetValue(d.CuentaContableId, out var cuenta))
                    throw Error(TipoErrorContabilidadMantenimiento.NoEncontrado, $"La cuenta contable {d.CuentaContableId} no existe.");

                if (!cuenta.Habilitado || cuenta.Estado != "ACTIVA")
                    throw Error(TipoErrorContabilidadMantenimiento.Inactivo, $"La cuenta contable {cuenta.Codigo} está deshabilitada o inactiva.");

                if (!cuenta.PermiteMovimiento)
                    throw Error(TipoErrorContabilidadMantenimiento.Incompatible, $"La cuenta contable {cuenta.Codigo} no permite movimientos.");

                if (tipoLinea == "DEBE") tieneDebe = true;
                if (tipoLinea == "HABER") tieneHaber = true;

                detallesValidados.Add(new DetalleValidado(
                    d.Orden,
                    tipoLinea,
                    concepto,
                    d.CuentaContableId,
                    string.IsNullOrWhiteSpace(d.FormulaImporte) ? null : d.FormulaImporte.Trim(),
                    d.RequiereCentroCosto,
                    d.RequiereTercero));
            }

            if (!tieneDebe || !tieneHaber)
                throw Error(TipoErrorContabilidadMantenimiento.DatosInvalidos, "La parametrización multilínea debe incluir al menos una línea DEBE y una línea HABER.");

            // Completar CuentaDebeId / CuentaHaberId de cabecera para compatibilidad relacional con FK existente
            if (cuentaDebeId <= 0)
                cuentaDebeId = detallesValidados.First(x => x.TipoLinea == "DEBE").CuentaContableId;
            if (cuentaHaberId <= 0)
                cuentaHaberId = detallesValidados.First(x => x.TipoLinea == "HABER").CuentaContableId;
        }
        else
        {
            if (operacion == ReconocimientoFacturaProveedor)
                throw Error(TipoErrorContabilidadMantenimiento.DatosInvalidos, "La operación RECONOCIMIENTO_FACTURA_PROVEEDOR requiere definir líneas de detalle multilínea.");

            if (dto.CuentaDebeId <= 0 || dto.CuentaHaberId <= 0 || dto.CuentaDebeId == dto.CuentaHaberId)
                throw Error(TipoErrorContabilidadMantenimiento.DatosInvalidos, "Los datos de vigencia, cuentas, centro de costo o moneda no son válidos.");

            var debe = await _context.CuentaContable.AsNoTracking().FirstOrDefaultAsync(x => x.CuentaContableId == dto.CuentaDebeId, cancellationToken)
                ?? throw Error(TipoErrorContabilidadMantenimiento.NoEncontrado, "La cuenta Debe no existe.");
            var haber = await _context.CuentaContable.AsNoTracking().FirstOrDefaultAsync(x => x.CuentaContableId == dto.CuentaHaberId, cancellationToken)
                ?? throw Error(TipoErrorContabilidadMantenimiento.NoEncontrado, "La cuenta Haber no existe.");
            DACuentaContable.ValidarNaturalezaUso(debe, acreedora: true, "Debe (Cuentas por Pagar)");
            DACuentaContable.ValidarNaturalezaUso(haber, acreedora: false, "Haber (Banco)");
        }

        return new ParametrizacionValidada(
            operacion, movimiento, cuentaDebeId, cuentaHaberId,
            dto.CentroCostoId, dto.SucursalId, tipoDocumento, moneda,
            dto.FechaInicio, dto.FechaFin, detallesValidados);
    }

    private async Task ValidarSolapamientoAsync(
        string operacion,
        string? movimiento,
        string moneda,
        int? sucursalId,
        string? tipoDocumento,
        DateOnly desde,
        DateOnly? hasta,
        int? excluirId,
        CancellationToken cancellationToken)
    {
        var limite = hasta ?? DateOnly.MaxValue;
        var solapada = await _context.ParametrizacionContable.AnyAsync(p => p.Habilitado &&
            p.TipoOperacionCodigo == operacion &&
            p.TipoMovimientoCodigo == movimiento &&
            p.MonedaCodigo == moneda &&
            p.SucursalId == sucursalId &&
            p.TipoDocumento == tipoDocumento &&
            (!excluirId.HasValue || p.ParametrizacionContableId != excluirId.Value) &&
            p.FechaInicio <= limite && (!p.FechaFin.HasValue || p.FechaFin.Value >= desde), cancellationToken);
        if (solapada)
            throw Error(TipoErrorContabilidadMantenimiento.Conflicto, "La vigencia se superpone con otra parametrización activa para la operación y moneda.");
    }

    private static void Aplicar(ParametrizacionContable entity, ParametrizacionValidada v)
    {
        entity.TipoOperacionCodigo = v.Operacion;
        entity.TipoMovimientoCodigo = v.Movimiento;
        entity.CuentaDebeId = v.CuentaDebeId;
        entity.CuentaHaberId = v.CuentaHaberId;
        entity.CentroCostoId = v.CentroCostoId;
        entity.SucursalId = v.SucursalId;
        entity.TipoDocumento = v.TipoDocumento;
        entity.MonedaCodigo = v.Moneda;
        entity.FechaInicio = v.FechaInicio;
        entity.FechaFin = v.FechaFin;
    }

    private static ParametrizacionContableDto Proyectar(ParametrizacionContable x) => new(
        x.ParametrizacionContableId,
        x.TipoOperacionCodigo,
        x.TipoMovimientoCodigo,
        x.CuentaDebeId,
        x.CuentaHaberId,
        x.CentroCostoId,
        x.MonedaCodigo ?? string.Empty,
        x.FechaInicio,
        x.FechaFin,
        x.Habilitado,
        Convert.ToBase64String(x.RowVersion),
        x.SucursalId,
        x.TipoDocumento,
        x.Detalles is { Count: > 0 }
            ? x.Detalles.OrderBy(d => d.Orden).Select(d => new ParametrizacionContableDetalleDto(
                d.ParametrizacionContableDetalleId,
                d.Orden,
                d.TipoLinea,
                d.Concepto,
                d.CuentaContableId,
                d.CuentaContable?.Codigo,
                d.CuentaContable?.Nombre,
                d.FormulaImporte,
                d.RequiereCentroCosto,
                d.RequiereTercero,
                d.Habilitado)).ToList()
            : null);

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

using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Models.DTOs.CuentasPorCobrar;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorCobrar;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Ventas;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Servicios.CuentasPorCobrar;

/// <summary>
/// Servicio de generación y consulta de Cuentas por Cobrar, cuotas y movimientos.
/// Política explícita:
/// - Venta al crédito: genera CxC en estado Pendiente con sus cuotas programadas según CondicionPago.
/// - Venta al contado: genera CxC transitoria (1 cuota con vencimiento = FechaRegistro) en estado Pendiente
///   para garantizar trazabilidad completa hasta su cobranza inmediata y aplicación total (Saldo = 0, Estado = Cobrada).
/// </summary>
public sealed class CuentaPorCobrarService : ICuentaPorCobrarService
{
    private readonly ApplicationDbContext _context;
    private readonly ISucursalScopeService _sucursalScope;

    public CuentaPorCobrarService(ApplicationDbContext context, ISucursalScopeService sucursalScope)
    {
        _context = context;
        _sucursalScope = sucursalScope;
    }

    public async Task<CuentaPorCobrarDetalleDto> GenerarDesdeComprobanteAsync(
        long comprobanteVentaId,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (comprobanteVentaId <= 0)
            throw new Fase2OperacionException(TipoErrorFase2.DatosInvalidos, "El identificador del comprobante de venta debe ser mayor que cero.");
        if (usuarioId <= 0)
            throw new Fase2OperacionException(TipoErrorFase2.NoAutorizado, "Usuario autenticado inválido.");

        var comprobante = await _context.ComprobanteVenta
            .AsNoTracking()
            .Include(c => c.Venta)
            .Include(c => c.Cliente)
            .Include(c => c.CondicionPago)
            .FirstOrDefaultAsync(c => c.ComprobanteVentaId == comprobanteVentaId && c.Habilitado, cancellationToken);

        if (comprobante is null)
            throw new Fase2OperacionException(TipoErrorFase2.NoEncontrado, "Comprobante de venta no encontrado o inhabilitado.");

        await _sucursalScope.ValidarOperacionSucursalAsync(comprobante.SucursalId, cancellationToken);

        if (comprobante.Estado == EstadoComprobanteVenta.Anulado || comprobante.Venta.Estado == EstadoVenta.Anulada)
            throw new Fase2OperacionException(TipoErrorFase2.Conflicto, "No se puede generar una Cuenta por Cobrar para una venta o comprobante anulado.");

        if (comprobante.Venta.EsAnticipo)
            throw new Fase2OperacionException(TipoErrorFase2.NoProcesable, "Un anticipo de cliente no genera Cuenta por Cobrar de venta definitiva.");

        if (comprobante.ImporteTotal <= 0m)
            throw new Fase2OperacionException(TipoErrorFase2.NoProcesable, "El importe del comprobante de venta debe ser mayor que cero.");

        var strategy = _context.Database.CreateExecutionStrategy();
        var cxcId = await strategy.ExecuteAsync(async () =>
        {
            var usaTx = !(_context.Database.ProviderName?.Contains("InMemory", StringComparison.OrdinalIgnoreCase) ?? false);
            Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? tx = null;
            if (usaTx)
                tx = await _context.Database.BeginTransactionAsync(cancellationToken);

            try
            {
                var existeActiva = await _context.CuentaPorCobrar
                    .AsNoTracking()
                    .AnyAsync(c =>
                        c.ComprobanteVentaId == comprobanteVentaId &&
                        c.Habilitado &&
                        c.Estado != EstadoCuentaPorCobrar.Anulada,
                        cancellationToken);

                if (existeActiva)
                    throw new Fase2OperacionException(
                        TipoErrorFase2.Conflicto,
                        "Ya existe una Cuenta por Cobrar activa para este comprobante de venta.");

                var ahoraUtc = DateTime.UtcNow;
                var fechaRegistro = HoraPeru.Hoy();
                var condicion = comprobante.CondicionPago;
                var diasCredito = condicion.EsContado ? 0 : Math.Max(0, (int)condicion.DiasCredito);
                var fechaVencCalculada = comprobante.FechaEmision.AddDays(diasCredito);
                var fechaVencimiento = fechaVencCalculada < fechaRegistro ? fechaRegistro : fechaVencCalculada;

                var cantidadCuotas = !condicion.EsContado && condicion.PermiteCuotas && condicion.CantidadCuotas.HasValue && condicion.CantidadCuotas.Value > 1
                    ? (int)condicion.CantidadCuotas.Value
                    : 1;

                var tipoCambio = comprobante.TipoCambio > 0m ? comprobante.TipoCambio : 1m;
                var importeOriginal = Math.Round(comprobante.ImporteTotal, 2);
                var importeMonedaBase = Math.Round(importeOriginal * tipoCambio, 2);

                var cxc = new CuentaPorCobrar
                {
                    Codigo = $"TMP-CXC-{Guid.NewGuid():N}"[..24],
                    ClienteId = comprobante.ClienteId,
                    ComprobanteVentaId = comprobante.ComprobanteVentaId,
                    SucursalId = comprobante.SucursalId,
                    MonedaCodigo = comprobante.MonedaCodigo,
                    TipoCambio = tipoCambio,
                    FechaRegistro = fechaRegistro,
                    FechaVencimiento = fechaVencimiento,
                    ImporteOriginal = importeOriginal,
                    ImporteMonedaBase = importeMonedaBase,
                    SaldoPendiente = importeOriginal,
                    Estado = EstadoCuentaPorCobrar.Pendiente,
                    Bloqueada = false,
                    AsientoReconocimientoId = comprobante.AsientoReconocimientoId,
                    FechaCreacion = ahoraUtc,
                    CreadoPorUsuarioId = usuarioId,
                    Habilitado = true,
                    RowVersion = [1, 0, 0, 0, 0, 0, 0, 1]
                };

                _context.CuentaPorCobrar.Add(cxc);
                await _context.SaveChangesAsync(cancellationToken);

                cxc.Codigo = $"CXC-{fechaRegistro.Year}-{cxc.CuentaPorCobrarId:D6}";

                // Generar cuotas asegurando que la suma de ImporteCuota == ImporteOriginal y FechaVencimiento >= FechaRegistro
                var importeBaseCuota = Math.Floor((importeOriginal / cantidadCuotas) * 100m) / 100m;
                var acumulado = 0m;
                for (short n = 1; n <= cantidadCuotas; n++)
                {
                    var importeCuota = n == cantidadCuotas
                        ? Math.Round(importeOriginal - acumulado, 2)
                        : importeBaseCuota;
                    acumulado = Math.Round(acumulado + importeCuota, 2);

                    var diasCuota = cantidadCuotas == 1
                        ? diasCredito
                        : (int)Math.Ceiling((double)diasCredito * n / cantidadCuotas);
                    var vencCuotaCalc = comprobante.FechaEmision.AddDays(diasCuota);
                    var vencCuota = vencCuotaCalc < fechaRegistro ? fechaRegistro : vencCuotaCalc;

                    _context.CuotaCuentaPorCobrar.Add(new CuotaCuentaPorCobrar
                    {
                        CuentaPorCobrarId = cxc.CuentaPorCobrarId,
                        NumeroCuota = n,
                        FechaVencimiento = vencCuota,
                        ImporteCuota = importeCuota,
                        SaldoCuota = importeCuota,
                        Estado = EstadoCuotaCuentaPorCobrar.Pendiente,
                        FechaCreacion = ahoraUtc,
                        CreadoPorUsuarioId = usuarioId,
                        Habilitado = true,
                        RowVersion = [1, 0, 0, 0, 0, 0, 0, 1]
                    });
                }

                var refDoc = $"{comprobante.TipoComprobanteCodigo} {comprobante.Serie}-{comprobante.Numero}";
                _context.MovimientoCuentaPorCobrar.Add(new MovimientoCuentaPorCobrar
                {
                    CuentaPorCobrarId = cxc.CuentaPorCobrarId,
                    CuotaCuentaPorCobrarId = null,
                    TipoMovimiento = TipoMovimientoCuentaPorCobrar.RegistroInicial,
                    Importe = importeOriginal,
                    SaldoAnterior = 0m,
                    SaldoPosterior = importeOriginal,
                    Referencia = refDoc,
                    DocumentoOrigen = $"COMPROBANTE_VENTA:{comprobante.ComprobanteVentaId}",
                    FechaCreacion = ahoraUtc,
                    CreadoPorUsuarioId = usuarioId,
                    Habilitado = true,
                    RowVersion = [1, 0, 0, 0, 0, 0, 0, 1]
                });

                await _context.SaveChangesAsync(cancellationToken);

                if (tx is not null)
                    await tx.CommitAsync(cancellationToken);

                return cxc.CuentaPorCobrarId;
            }
            catch (DbUpdateException)
            {
                if (tx is not null) { try { await tx.RollbackAsync(cancellationToken); } catch { } }
                throw new Fase2OperacionException(
                    TipoErrorFase2.Conflicto,
                    "Ya existe una Cuenta por Cobrar activa para este comprobante o se produjo un conflicto de integridad.");
            }
            catch
            {
                if (tx is not null) { try { await tx.RollbackAsync(cancellationToken); } catch { } }
                throw;
            }
            finally
            {
                if (tx is not null) await tx.DisposeAsync();
            }
        });

        return (await ObtenerPorIdAsync(cxcId, cancellationToken))!;
    }

    public async Task<List<CuentaPorCobrarListaDto>> ListarAsync(
        int? sucursalId = null,
        int? clienteId = null,
        string? estado = null,
        CancellationToken cancellationToken = default)
    {
        var alcance = await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
        var query = _context.CuentaPorCobrar
            .AsNoTracking()
            .Include(c => c.Cliente)
            .Include(c => c.ComprobanteVenta)
            .Include(c => c.Cuotas)
            .Where(c => c.Habilitado);

        if (sucursalId.HasValue)
        {
            await _sucursalScope.ValidarConsultaSucursalAsync(sucursalId.Value, cancellationToken);
            query = query.Where(c => c.SucursalId == sucursalId.Value);
        }
        else if (!alcance.AlcanceGlobalConsulta)
        {
            var permitidas = alcance.SucursalesConsultaIds;
            query = query.Where(c => permitidas.Contains(c.SucursalId));
        }

        if (clienteId.HasValue)
            query = query.Where(c => c.ClienteId == clienteId.Value);

        if (!string.IsNullOrWhiteSpace(estado) && Enum.TryParse<EstadoCuentaPorCobrar>(estado.Trim(), true, out var estEnum))
            query = query.Where(c => c.Estado == estEnum);

        var items = await query.OrderByDescending(c => c.CuentaPorCobrarId).Take(200).ToListAsync(cancellationToken);
        return items.Select(c => new CuentaPorCobrarListaDto(
            c.CuentaPorCobrarId,
            c.Codigo,
            c.ClienteId,
            c.Cliente?.RazonSocial ?? string.Empty,
            c.ComprobanteVentaId,
            c.ComprobanteVenta is null ? string.Empty : $"{c.ComprobanteVenta.TipoComprobanteCodigo} {c.ComprobanteVenta.Serie}-{c.ComprobanteVenta.Numero}",
            c.SucursalId,
            c.FechaRegistro,
            c.FechaVencimiento,
            c.MonedaCodigo,
            c.TipoCambio,
            c.ImporteOriginal,
            c.ImporteMonedaBase,
            c.SaldoPendiente,
            c.Estado.ToString(),
            c.Bloqueada,
            c.AsientoReconocimientoId,
            c.Cuotas.Count(q => q.Habilitado),
            Convert.ToBase64String(c.RowVersion))).ToList();
    }

    public async Task<CuentaPorCobrarDetalleDto?> ObtenerPorIdAsync(long cuentaPorCobrarId, CancellationToken cancellationToken = default)
    {
        var c = await _context.CuentaPorCobrar
            .AsNoTracking()
            .Include(x => x.Cliente)
            .Include(x => x.ComprobanteVenta)
            .Include(x => x.Cuotas)
            .FirstOrDefaultAsync(x => x.CuentaPorCobrarId == cuentaPorCobrarId && x.Habilitado, cancellationToken);

        if (c is null) return null;
        await _sucursalScope.ValidarConsultaSucursalAsync(c.SucursalId, cancellationToken);

        return new CuentaPorCobrarDetalleDto(
            c.CuentaPorCobrarId,
            c.Codigo,
            c.ClienteId,
            c.Cliente?.RazonSocial ?? string.Empty,
            c.ComprobanteVentaId,
            c.ComprobanteVenta is null ? string.Empty : $"{c.ComprobanteVenta.TipoComprobanteCodigo} {c.ComprobanteVenta.Serie}-{c.ComprobanteVenta.Numero}",
            c.SucursalId,
            c.FechaRegistro,
            c.FechaVencimiento,
            c.MonedaCodigo,
            c.TipoCambio,
            c.ImporteOriginal,
            c.ImporteMonedaBase,
            c.SaldoPendiente,
            c.Estado.ToString(),
            c.Bloqueada,
            c.MotivoBloqueo,
            c.AsientoReconocimientoId,
            c.FechaCreacion,
            c.CreadoPorUsuarioId,
            Convert.ToBase64String(c.RowVersion),
            c.Cuotas
                .Where(q => q.Habilitado)
                .OrderBy(q => q.NumeroCuota)
                .Select(q => new CuotaCuentaPorCobrarDto(
                    q.CuotaCuentaPorCobrarId,
                    q.NumeroCuota,
                    q.FechaVencimiento,
                    q.ImporteCuota,
                    q.SaldoCuota,
                    q.Estado.ToString(),
                    Convert.ToBase64String(q.RowVersion)))
                .ToList());
    }

    public async Task<List<MovimientoCuentaPorCobrarDto>> ListarMovimientosAsync(long cuentaPorCobrarId, CancellationToken cancellationToken = default)
    {
        var cxc = await _context.CuentaPorCobrar.AsNoTracking()
            .FirstOrDefaultAsync(x => x.CuentaPorCobrarId == cuentaPorCobrarId && x.Habilitado, cancellationToken);
        if (cxc is null)
            throw new Fase2OperacionException(TipoErrorFase2.NoEncontrado, "Cuenta por Cobrar no encontrada.");

        await _sucursalScope.ValidarConsultaSucursalAsync(cxc.SucursalId, cancellationToken);

        return await _context.MovimientoCuentaPorCobrar
            .AsNoTracking()
            .Where(m => m.CuentaPorCobrarId == cuentaPorCobrarId && m.Habilitado)
            .OrderBy(m => m.MovimientoCuentaPorCobrarId)
            .Select(m => new MovimientoCuentaPorCobrarDto(
                m.MovimientoCuentaPorCobrarId,
                m.CuentaPorCobrarId,
                m.CuotaCuentaPorCobrarId,
                m.TipoMovimiento.ToString(),
                m.Importe,
                m.SaldoAnterior,
                m.SaldoPosterior,
                m.Referencia,
                m.DocumentoOrigen,
                m.FechaCreacion,
                m.CreadoPorUsuarioId))
            .ToListAsync(cancellationToken);
    }
}

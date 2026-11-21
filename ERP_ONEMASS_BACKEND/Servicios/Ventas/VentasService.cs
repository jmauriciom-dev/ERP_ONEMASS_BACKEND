using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.DTOs.Ventas;
using ERP_ONEMASS_BACKEND.Models.Entidades.Costos;
using ERP_ONEMASS_BACKEND.Models.Entidades.Inventario;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Ventas;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Servicios.Ventas;

public sealed class VentasService
{
    private const decimal TasaIgvDefault = 0.18m;
    private readonly ApplicationDbContext _context;
    private readonly ISucursalScopeService _sucursalScope;

    public VentasService(ApplicationDbContext context, ISucursalScopeService sucursalScope)
    {
        _context = context;
        _sucursalScope = sucursalScope;
    }

    // =====================================================
    // CLIENTES
    // =====================================================

    public async Task<List<ClienteDto>> ListarClientesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Cliente
            .AsNoTracking()
            .Where(c => c.Habilitado)
            .OrderBy(c => c.RazonSocial)
            .Select(c => new ClienteDto(
                c.ClienteId,
                c.TipoDocumento,
                c.NumeroDocumento,
                c.RazonSocial,
                c.NombreComercial,
                c.Direccion,
                c.Correo,
                c.Telefono,
                c.MonedaCodigo,
                c.CondicionPagoId,
                c.LimiteCredito,
                c.Habilitado,
                Convert.ToBase64String(c.RowVersion)))
            .ToListAsync(cancellationToken);
    }

    public async Task<ClienteDto> CrearClienteAsync(CrearClienteDto dto, int usuarioId, CancellationToken cancellationToken = default)
    {
        if (usuarioId <= 0)
            throw new Fase2OperacionException(TipoErrorFase2.NoAutorizado, "Usuario autenticado inválido.");

        var tipoDoc = dto.TipoDocumento.Trim().ToUpperInvariant();
        var numDoc = dto.NumeroDocumento.Trim().ToUpperInvariant();
        var moneda = dto.MonedaCodigo.Trim().ToUpperInvariant();

        var monedaOk = await _context.Moneda.AsNoTracking().AnyAsync(m => m.MonedaCodigo == moneda && m.Habilitada, cancellationToken);
        if (!monedaOk)
            throw new Fase2OperacionException(TipoErrorFase2.NoProcesable, $"La moneda '{moneda}' no existe o está deshabilitada.");

        if (dto.CondicionPagoId.HasValue)
        {
            var condOk = await _context.CondicionPago.AsNoTracking().AnyAsync(c => c.CondicionPagoId == dto.CondicionPagoId.Value && c.Habilitado, cancellationToken);
            if (!condOk)
                throw new Fase2OperacionException(TipoErrorFase2.NoEncontrado, "La condición de pago indicada no existe o está deshabilitada.");
        }

        var duplicado = await _context.Cliente.AsNoTracking()
            .AnyAsync(c => c.Habilitado && c.TipoDocumento == tipoDoc && c.NumeroDocumento == numDoc, cancellationToken);
        if (duplicado)
            throw new Fase2OperacionException(TipoErrorFase2.Conflicto, $"Ya existe un cliente activo con documento {tipoDoc} {numDoc}.");

        var cliente = new Cliente
        {
            TipoDocumento = tipoDoc,
            NumeroDocumento = numDoc,
            RazonSocial = dto.RazonSocial.Trim(),
            NombreComercial = string.IsNullOrWhiteSpace(dto.NombreComercial) ? null : dto.NombreComercial.Trim(),
            Direccion = string.IsNullOrWhiteSpace(dto.Direccion) ? null : dto.Direccion.Trim(),
            Correo = string.IsNullOrWhiteSpace(dto.Correo) ? null : dto.Correo.Trim(),
            Telefono = string.IsNullOrWhiteSpace(dto.Telefono) ? null : dto.Telefono.Trim(),
            MonedaCodigo = moneda,
            CondicionPagoId = dto.CondicionPagoId,
            LimiteCredito = Math.Round(dto.LimiteCredito, 2),
            FechaCreacion = DateTime.UtcNow,
            CreadoPorUsuarioId = usuarioId,
            Habilitado = true,
            RowVersion = [1, 0, 0, 0, 0, 0, 0, 1]
        };

        try
        {
            _context.Cliente.Add(cliente);
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            throw new Fase2OperacionException(TipoErrorFase2.Conflicto, $"Conflicto de integridad al registrar cliente {tipoDoc} {numDoc}.");
        }

        return new ClienteDto(
            cliente.ClienteId, cliente.TipoDocumento, cliente.NumeroDocumento, cliente.RazonSocial,
            cliente.NombreComercial, cliente.Direccion, cliente.Correo, cliente.Telefono,
            cliente.MonedaCodigo, cliente.CondicionPagoId, cliente.LimiteCredito, cliente.Habilitado,
            Convert.ToBase64String(cliente.RowVersion));
    }

    // =====================================================
    // VENTAS Y COMPROBANTES DE VENTA
    // =====================================================

    public async Task<VentaDto> RegistrarVentaAsync(CrearVentaDto dto, int usuarioId, CancellationToken cancellationToken = default)
    {
        if (usuarioId <= 0)
            throw new Fase2OperacionException(TipoErrorFase2.NoAutorizado, "Usuario autenticado inválido.");
        if (dto.Lineas is null || dto.Lineas.Count == 0)
            throw new Fase2OperacionException(TipoErrorFase2.DatosInvalidos, "La venta debe incluir al menos una línea.");

        var almacen = await _context.Almacen.AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == dto.AlmacenId && a.Habilitado, cancellationToken);
        if (almacen is null)
            throw new Fase2OperacionException(TipoErrorFase2.NoEncontrado, "El almacén indicado no existe o está deshabilitado.");

        if (!almacen.SucursalId.HasValue)
            throw new Fase2OperacionException(TipoErrorFase2.NoProcesable, "El almacén indicado no tiene una sucursal asociada.");

        // Derivar SucursalId desde el Almacén (no desde el cliente) y validar alcance operativo
        var sucursalId = almacen.SucursalId.Value;
        await _sucursalScope.ValidarOperacionSucursalAsync(sucursalId, cancellationToken);

        var cliente = await _context.Cliente.AsNoTracking()
            .FirstOrDefaultAsync(c => c.ClienteId == dto.ClienteId && c.Habilitado, cancellationToken);
        if (cliente is null)
            throw new Fase2OperacionException(TipoErrorFase2.NoEncontrado, "El cliente indicado no existe o está deshabilitado.");

        var condicion = await _context.CondicionPago.AsNoTracking()
            .FirstOrDefaultAsync(c => c.CondicionPagoId == dto.CondicionPagoId && c.Habilitado, cancellationToken);
        if (condicion is null)
            throw new Fase2OperacionException(TipoErrorFase2.NoEncontrado, "La condición de pago indicada no existe o está deshabilitada.");

        var monedaCodigo = dto.MonedaCodigo.Trim().ToUpperInvariant();
        var moneda = await _context.Moneda.AsNoTracking()
            .FirstOrDefaultAsync(m => m.MonedaCodigo == monedaCodigo && m.Habilitada, cancellationToken);
        if (moneda is null)
            throw new Fase2OperacionException(TipoErrorFase2.NoProcesable, $"La moneda '{monedaCodigo}' no existe o está deshabilitada.");

        var tipoCompCodigo = dto.TipoComprobanteCodigo.Trim().ToUpperInvariant();
        var tipoComp = await _context.TipoComprobante.AsNoTracking()
            .FirstOrDefaultAsync(t => t.TipoComprobanteCodigo == tipoCompCodigo && t.Habilitado, cancellationToken);
        if (tipoComp is null)
            throw new Fase2OperacionException(TipoErrorFase2.NoEncontrado, $"El tipo de comprobante '{tipoCompCodigo}' no existe o está deshabilitado.");

        var fechaVenta = dto.FechaVenta ?? HoraPeru.Hoy();
        var tipoCambio = await ResolverTipoCambioAsync(moneda, dto.TipoCambio, fechaVenta, cancellationToken);

        var serie = dto.Serie.Trim().ToUpperInvariant();
        var numero = dto.Numero.Trim().ToUpperInvariant();

        var prodIds = dto.Lineas.Select(l => l.ProductoId).Distinct().ToList();
        var productos = await _context.Producto.AsNoTracking()
            .Where(p => prodIds.Contains(p.Id) && p.Habilitado)
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        if (productos.Count != prodIds.Count)
            throw new Fase2OperacionException(TipoErrorFase2.NoEncontrado, "Uno o más productos de la venta no existen o están deshabilitados.");

        var strategy = _context.Database.CreateExecutionStrategy();
        var ventaId = await strategy.ExecuteAsync(async () =>
        {
            var usaTx = !(_context.Database.ProviderName?.Contains("InMemory", StringComparison.OrdinalIgnoreCase) ?? false);
            Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? tx = null;
            if (usaTx)
                tx = await _context.Database.BeginTransactionAsync(cancellationToken);

            try
            {
                var dupComp = await _context.ComprobanteVenta.AsNoTracking()
                    .AnyAsync(c => c.Habilitado && c.TipoComprobanteCodigo == tipoCompCodigo && c.Serie == serie && c.Numero == numero, cancellationToken);
                if (dupComp)
                    throw new Fase2OperacionException(TipoErrorFase2.Conflicto, $"Ya existe un comprobante de venta {tipoCompCodigo} {serie}-{numero}.");

                var ahoraUtc = DateTime.UtcNow;
                decimal subtotalTotal = 0m, descuentoTotal = 0m, impuestoTotal = 0m;
                var lineasCalculadas = new List<(CrearVentaLineaDto Input, decimal Sub, decimal Imp, decimal Tot)>();

                foreach (var linea in dto.Lineas)
                {
                    var bruto = Math.Round(linea.Cantidad * linea.PrecioUnitario, 2);
                    var desc = Math.Round(linea.Descuento, 2);
                    if (desc > bruto)
                        throw new Fase2OperacionException(TipoErrorFase2.DatosInvalidos, "El descuento de línea no puede superar el importe bruto.");
                    var sub = Math.Round(bruto - desc, 2);
                    var imp = linea.AfectoIgv ? Math.Round(sub * TasaIgvDefault, 2) : 0m;
                    var tot = Math.Round(sub + imp, 2);
                    subtotalTotal += sub;
                    descuentoTotal += desc;
                    impuestoTotal += imp;
                    lineasCalculadas.Add((linea, sub, imp, tot));
                }

                var importeTotal = Math.Round(subtotalTotal + impuestoTotal, 2);
                if (importeTotal <= 0m)
                    throw new Fase2OperacionException(TipoErrorFase2.DatosInvalidos, "El importe total de la venta debe ser mayor que cero.");

                var venta = new Venta
                {
                    Codigo = $"TMP-VTA-{Guid.NewGuid():N}"[..24],
                    ClienteId = cliente.ClienteId,
                    SucursalId = sucursalId,
                    AlmacenId = almacen.Id,
                    CondicionPagoId = condicion.CondicionPagoId,
                    MonedaCodigo = monedaCodigo,
                    TipoCambio = tipoCambio,
                    FechaVenta = fechaVenta,
                    Subtotal = Math.Round(subtotalTotal, 2),
                    Descuento = Math.Round(descuentoTotal, 2),
                    Impuesto = Math.Round(impuestoTotal, 2),
                    ImporteTotal = importeTotal,
                    EsAnticipo = dto.EsAnticipo,
                    Estado = EstadoVenta.Confirmada,
                    Observacion = string.IsNullOrWhiteSpace(dto.Observacion) ? null : dto.Observacion.Trim(),
                    FechaCreacion = ahoraUtc,
                    CreadoPorUsuarioId = usuarioId,
                    Habilitado = true,
                    RowVersion = [1, 0, 0, 0, 0, 0, 0, 1]
                };

                _context.Venta.Add(venta);
                await _context.SaveChangesAsync(cancellationToken);

                venta.Codigo = $"VTA-{fechaVenta.Year}-{venta.VentaId:D6}";

                var refDoc = $"{tipoCompCodigo} {serie}-{numero}";
                var numLinea = 1;
                foreach (var (linea, sub, imp, tot) in lineasCalculadas)
                {
                    int? movId = null;
                    int? kardexId = null;
                    long? kardexValId = null;

                    // Salida valorizada de inventario solo si NO es anticipo y existe costo promedio valorizado
                    if (!dto.EsAnticipo)
                    {
                        var salida = await RegistrarSalidaValorizadaSiDisponibleAsync(
                            linea.ProductoId, almacen.Id, linea.Cantidad, refDoc, ahoraUtc, usuarioId, cancellationToken);
                        movId = salida.MovimientoId;
                        kardexId = salida.KardexId;
                        kardexValId = salida.KardexValorizadoId;
                    }

                    _context.VentaDetalle.Add(new VentaDetalle
                    {
                        VentaId = venta.VentaId,
                        NumeroLinea = numLinea++,
                        ProductoId = linea.ProductoId,
                        AlmacenId = almacen.Id,
                        Cantidad = linea.Cantidad,
                        PrecioUnitario = linea.PrecioUnitario,
                        Descuento = Math.Round(linea.Descuento, 2),
                        Subtotal = sub,
                        Impuesto = imp,
                        ImporteTotal = tot,
                        MovimientoInventarioId = movId,
                        KardexId = kardexId,
                        KardexValorizadoId = kardexValId,
                        FechaCreacion = ahoraUtc,
                        CreadoPorUsuarioId = usuarioId,
                        Habilitado = true,
                        RowVersion = [1, 0, 0, 0, 0, 0, 0, 1]
                    });
                }

                var comprobante = new ComprobanteVenta
                {
                    VentaId = venta.VentaId,
                    ClienteId = cliente.ClienteId,
                    SucursalId = sucursalId,
                    CondicionPagoId = condicion.CondicionPagoId,
                    TipoComprobanteCodigo = tipoCompCodigo,
                    Serie = serie,
                    Numero = numero,
                    FechaEmision = fechaVenta,
                    MonedaCodigo = monedaCodigo,
                    TipoCambio = tipoCambio,
                    Subtotal = venta.Subtotal,
                    Descuento = venta.Descuento,
                    Impuesto = venta.Impuesto,
                    ImporteTotal = venta.ImporteTotal,
                    Estado = EstadoComprobanteVenta.Emitido,
                    FechaCreacion = ahoraUtc,
                    CreadoPorUsuarioId = usuarioId,
                    Habilitado = true,
                    RowVersion = [1, 0, 0, 0, 0, 0, 0, 1]
                };

                _context.ComprobanteVenta.Add(comprobante);
                await _context.SaveChangesAsync(cancellationToken);

                if (tx is not null)
                    await tx.CommitAsync(cancellationToken);

                return venta.VentaId;
            }
            catch (DbUpdateException)
            {
                if (tx is not null) { try { await tx.RollbackAsync(cancellationToken); } catch { } }
                throw new Fase2OperacionException(TipoErrorFase2.Conflicto, "Conflicto de integridad al registrar la venta o su comprobante.");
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

        return (await ObtenerVentaPorIdAsync(ventaId, cancellationToken))!;
    }

    public async Task<VentaDto> AnularVentaAsync(long ventaId, AnularVentaDto dto, int usuarioId, CancellationToken cancellationToken = default)
    {
        if (usuarioId <= 0)
            throw new Fase2OperacionException(TipoErrorFase2.NoAutorizado, "Usuario autenticado inválido.");

        var rvSolicitado = DecodificarRowVersion(dto.RowVersion, nameof(dto.RowVersion));

        var venta = await _context.Venta
            .Include(v => v.Comprobantes)
            .FirstOrDefaultAsync(v => v.VentaId == ventaId && v.Habilitado, cancellationToken);
        if (venta is null)
            throw new Fase2OperacionException(TipoErrorFase2.NoEncontrado, "Venta no encontrada.");

        await _sucursalScope.ValidarOperacionSucursalAsync(venta.SucursalId, cancellationToken);

        if (venta.RowVersion is { Length: > 0 } && !venta.RowVersion.SequenceEqual(rvSolicitado))
            throw new Fase2OperacionException(TipoErrorFase2.Conflicto, "La venta fue modificada concurrentemente.");

        if (venta.Estado == EstadoVenta.Anulada)
            throw new Fase2OperacionException(TipoErrorFase2.Conflicto, "La venta ya se encuentra anulada.");

        var compIds = venta.Comprobantes.Select(c => c.ComprobanteVentaId).ToList();
        var tieneCxcActiva = await _context.CuentaPorCobrar.AsNoTracking()
            .AnyAsync(c => compIds.Contains(c.ComprobanteVentaId) && c.Habilitado && c.Estado != EstadoCuentaPorCobrar.Anulada, cancellationToken);
        if (tieneCxcActiva)
            throw new Fase2OperacionException(TipoErrorFase2.Conflicto, "No se puede anular una venta que ya tiene una Cuenta por Cobrar activa.");

        var ahoraUtc = DateTime.UtcNow;
        venta.Estado = EstadoVenta.Anulada;
        venta.Observacion = string.IsNullOrWhiteSpace(dto.Motivo) ? venta.Observacion : dto.Motivo.Trim();
        venta.FechaModificacion = ahoraUtc;
        venta.ModificadoPorUsuarioId = usuarioId;

        foreach (var comp in venta.Comprobantes.Where(c => c.Habilitado))
        {
            comp.Estado = EstadoComprobanteVenta.Anulado;
            comp.FechaModificacion = ahoraUtc;
            comp.ModificadoPorUsuarioId = usuarioId;
        }

        await _context.SaveChangesAsync(cancellationToken);
        return (await ObtenerVentaPorIdAsync(venta.VentaId, cancellationToken))!;
    }

    public async Task<List<VentaDto>> ListarVentasAsync(int? sucursalId = null, CancellationToken cancellationToken = default)
    {
        var alcance = await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
        var query = _context.Venta
            .AsNoTracking()
            .Include(v => v.Cliente)
            .Include(v => v.CondicionPago)
            .Include(v => v.Comprobantes)
            .Include(v => v.Detalles).ThenInclude(d => d.Producto)
            .Where(v => v.Habilitado);

        if (sucursalId.HasValue)
        {
            await _sucursalScope.ValidarConsultaSucursalAsync(sucursalId.Value, cancellationToken);
            query = query.Where(v => v.SucursalId == sucursalId.Value);
        }
        else if (!alcance.AlcanceGlobalConsulta)
        {
            var permitidas = alcance.SucursalesConsultaIds;
            query = query.Where(v => permitidas.Contains(v.SucursalId));
        }

        var items = await query.OrderByDescending(v => v.VentaId).Take(200).ToListAsync(cancellationToken);
        return items.Select(MapearVenta).ToList();
    }

    public async Task<VentaDto?> ObtenerVentaPorIdAsync(long ventaId, CancellationToken cancellationToken = default)
    {
        var venta = await _context.Venta
            .AsNoTracking()
            .Include(v => v.Cliente)
            .Include(v => v.CondicionPago)
            .Include(v => v.Comprobantes)
            .Include(v => v.Detalles).ThenInclude(d => d.Producto)
            .FirstOrDefaultAsync(v => v.VentaId == ventaId && v.Habilitado, cancellationToken);

        if (venta is null) return null;
        await _sucursalScope.ValidarConsultaSucursalAsync(venta.SucursalId, cancellationToken);
        return MapearVenta(venta);
    }

    public async Task<List<ComprobanteVentaDto>> ListarComprobantesAsync(int? sucursalId = null, CancellationToken cancellationToken = default)
    {
        var alcance = await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
        var query = _context.ComprobanteVenta
            .AsNoTracking()
            .Include(c => c.Cliente)
            .Include(c => c.CondicionPago)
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

        var items = await query.OrderByDescending(c => c.ComprobanteVentaId).Take(200).ToListAsync(cancellationToken);
        return items.Select(MapearComprobante).ToList();
    }

    public async Task<ComprobanteVentaDto?> ObtenerComprobantePorIdAsync(long comprobanteVentaId, CancellationToken cancellationToken = default)
    {
        var comp = await _context.ComprobanteVenta
            .AsNoTracking()
            .Include(c => c.Cliente)
            .Include(c => c.CondicionPago)
            .FirstOrDefaultAsync(c => c.ComprobanteVentaId == comprobanteVentaId && c.Habilitado, cancellationToken);
        if (comp is null) return null;
        await _sucursalScope.ValidarConsultaSucursalAsync(comp.SucursalId, cancellationToken);
        return MapearComprobante(comp);
    }

    // =====================================================
    // HELPERS DE VALORIZACIÓN Y MAPEO
    // =====================================================

    private async Task<(int? MovimientoId, int? KardexId, long? KardexValorizadoId)> RegistrarSalidaValorizadaSiDisponibleAsync(
        int productoId,
        int almacenId,
        decimal cantidad,
        string documentoReferencia,
        DateTime ahoraUtc,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        // Obtener costo unitario promedio ponderado móvil desde KardexValorizado o Kardex (NUNCA precio de venta)
        var ultimoKv = await _context.KardexValorizado
            .AsNoTracking()
            .Where(k => k.Habilitado && k.ProductoId == productoId && k.AlmacenId == almacenId)
            .OrderByDescending(k => k.KardexValorizadoId)
            .FirstOrDefaultAsync(cancellationToken);

        decimal costoUnitario = 0m;
        decimal saldoAnteriorCant = 0m;
        decimal saldoAnteriorValor = 0m;

        if (ultimoKv is not null && ultimoKv.CostoUnitario > 0m)
        {
            costoUnitario = ultimoKv.CantidadSaldo > 0m && ultimoKv.ValorSaldo > 0m
                ? Math.Round(ultimoKv.ValorSaldo / ultimoKv.CantidadSaldo, 6)
                : ultimoKv.CostoUnitario;
            saldoAnteriorCant = ultimoKv.CantidadSaldo;
            saldoAnteriorValor = ultimoKv.ValorSaldo;
        }
        else
        {
            var ultimoKardex = await _context.Kardex
                .AsNoTracking()
                .Where(k => k.Habilitado && k.ProductoId == productoId && k.AlmacenId == almacenId && k.CostoUnitario > 0m)
                .OrderByDescending(k => k.Id)
                .FirstOrDefaultAsync(cancellationToken);

            if (ultimoKardex is not null)
            {
                costoUnitario = ultimoKardex.CostoUnitario;
                saldoAnteriorCant = ultimoKardex.SaldoFisico;
                saldoAnteriorValor = Math.Round(ultimoKardex.SaldoFisico * ultimoKardex.CostoUnitario, 2);
            }
        }

        if (costoUnitario <= 0m)
        {
            // No inventar costo desde precio de venta; si se intenta contabilizar COSTO_VENTA luego devolverá 422.
            return (null, null, null);
        }

        var valorSalida = Math.Round(cantidad * costoUnitario, 2);
        var nuevoSaldoCant = Math.Max(0m, saldoAnteriorCant - cantidad);
        var nuevoSaldoValor = Math.Max(0m, Math.Round(saldoAnteriorValor - valorSalida, 2));

        var mov = new MovimientoInventario
        {
            ProductoId = productoId,
            AlmacenId = almacenId,
            TipoMovimiento = "SALIDA_VENTA",
            Cantidad = (int)Math.Ceiling(cantidad),
            DocumentoReferencia = documentoReferencia.Length <= 100 ? documentoReferencia : documentoReferencia[..100],
            FechaMovimiento = ahoraUtc,
            Observacion = $"Salida por venta {documentoReferencia}",
            FechaCreacion = ahoraUtc,
            CreadoPorUsuarioId = usuarioId,
            Habilitado = true,
            RowVersion = [1, 0, 0, 0, 0, 0, 0, 1]
        };
        _context.MovimientoInventario.Add(mov);
        await _context.SaveChangesAsync(cancellationToken);

        var kardex = new Kardex
        {
            ProductoId = productoId,
            AlmacenId = almacenId,
            MovimientoInventarioId = mov.Id,
            FechaTransaccion = ahoraUtc,
            TipoOperacionSunat = "01",
            CantidadEntrada = 0,
            CantidadSalida = (int)Math.Ceiling(cantidad),
            SaldoFisico = (int)Math.Max(0, Math.Floor(nuevoSaldoCant)),
            CostoUnitario = Math.Round(costoUnitario, 4),
            CostoTotal = Math.Round(valorSalida, 4),
            FechaCreacion = ahoraUtc,
            CreadoPorUsuarioId = usuarioId,
            Habilitado = true,
            RowVersion = [1, 0, 0, 0, 0, 0, 0, 1]
        };
        _context.Kardex.Add(kardex);

        var kv = new KardexValorizado
        {
            MovimientoInventarioId = mov.Id,
            ProductoId = productoId,
            AlmacenId = almacenId,
            FechaMovimiento = DateTimeOffset.UtcNow,
            TipoMovimientoCodigo = "SALIDA_VENTA",
            CantidadEntrada = 0m,
            CantidadSalida = cantidad,
            CostoUnitario = costoUnitario,
            ValorMovimiento = valorSalida,
            CantidadSaldo = nuevoSaldoCant,
            ValorSaldo = nuevoSaldoValor,
            FechaCreacion = ahoraUtc,
            CreadoPorUsuarioId = usuarioId,
            Habilitado = true,
            RowVersion = [1, 0, 0, 0, 0, 0, 0, 1]
        };
        _context.KardexValorizado.Add(kv);
        await _context.SaveChangesAsync(cancellationToken);

        return (mov.Id, kardex.Id, kv.KardexValorizadoId);
    }

    private async Task<decimal> ResolverTipoCambioAsync(Moneda moneda, decimal? tipoCambioSolicitado, DateOnly fecha, CancellationToken cancellationToken)
    {
        if (moneda.EsMonedaBase) return 1m;
        if (tipoCambioSolicitado.HasValue && tipoCambioSolicitado.Value > 0m) return tipoCambioSolicitado.Value;

        var tc = await _context.TipoCambio.AsNoTracking()
            .Where(t => t.MonedaOrigenCodigo == moneda.MonedaCodigo && t.Fecha <= fecha)
            .OrderByDescending(t => t.Fecha)
            .FirstOrDefaultAsync(cancellationToken);

        if (tc is not null && tc.TasaVenta > 0m) return tc.TasaVenta;

        throw new Fase2OperacionException(
            TipoErrorFase2.NoProcesable,
            $"Se requiere un tipo de cambio vigente mayor que cero para la moneda '{moneda.MonedaCodigo}'.");
    }

    private static byte[] DecodificarRowVersion(string? base64, string campo)
    {
        if (string.IsNullOrWhiteSpace(base64))
            throw new Fase2OperacionException(TipoErrorFase2.DatosInvalidos, $"El campo {campo} es obligatorio.");
        try
        {
            var bytes = Convert.FromBase64String(base64.Trim());
            if (bytes.Length == 0)
                throw new Fase2OperacionException(TipoErrorFase2.DatosInvalidos, $"El campo {campo} es inválido.");
            return bytes;
        }
        catch (FormatException)
        {
            throw new Fase2OperacionException(TipoErrorFase2.DatosInvalidos, $"El campo {campo} debe estar en formato Base64 válido.");
        }
    }

    private static ComprobanteVentaDto MapearComprobante(ComprobanteVenta c) => new(
        c.ComprobanteVentaId, c.VentaId, c.ClienteId, c.Cliente?.RazonSocial ?? string.Empty,
        c.SucursalId, c.CondicionPagoId, c.CondicionPago?.Codigo ?? string.Empty,
        c.CondicionPago?.EsContado ?? false, c.TipoComprobanteCodigo, c.Serie, c.Numero,
        c.FechaEmision, c.MonedaCodigo, c.TipoCambio, c.Subtotal, c.Descuento, c.Impuesto,
        c.ImporteTotal, c.Estado.ToString(), c.ComprobanteReferenciaId, c.AsientoReconocimientoId,
        Convert.ToBase64String(c.RowVersion));

    private static VentaDto MapearVenta(Venta v)
    {
        var comp = v.Comprobantes.OrderByDescending(c => c.ComprobanteVentaId).FirstOrDefault();
        return new VentaDto(
            v.VentaId, v.Codigo, v.ClienteId, v.Cliente?.RazonSocial ?? string.Empty,
            v.SucursalId, v.AlmacenId, v.CondicionPagoId, v.CondicionPago?.Codigo ?? string.Empty,
            v.CondicionPago?.EsContado ?? false, v.MonedaCodigo, v.TipoCambio, v.FechaVenta,
            v.Subtotal, v.Descuento, v.Impuesto, v.ImporteTotal, v.EsAnticipo, v.Estado.ToString(),
            v.AsientoCostoVentaId, v.Observacion, Convert.ToBase64String(v.RowVersion),
            comp is null ? null : MapearComprobante(comp),
            v.Detalles.OrderBy(d => d.NumeroLinea).Select(d => new VentaDetalleDto(
                d.VentaDetalleId, d.NumeroLinea, d.ProductoId, d.Producto?.SKU, d.Producto?.Nombre,
                d.AlmacenId, d.Cantidad, d.PrecioUnitario, d.Descuento, d.Subtotal, d.Impuesto,
                d.ImporteTotal, d.MovimientoInventarioId, d.KardexId, d.KardexValorizadoId)).ToList());
    }
}

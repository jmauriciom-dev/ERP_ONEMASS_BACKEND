using ERP_ONEMASS_BACKEND.Models.DTOs.Integraciones;
using ERP_ONEMASS_BACKEND.Models.DTOs.Recepciones;
using ERP_ONEMASS_BACKEND.Models.Entidades;
using ERP_ONEMASS_BACKEND.Models.Entidades.Inventario;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Recepciones;

public class DARecepcion
{
    private readonly ApplicationDbContext _db;
    private readonly ISucursalScopeService _sucursalScope;

    public DARecepcion(
        ApplicationDbContext db,
        ISucursalScopeService sucursalScope)
    {
        _db = db;
        _sucursalScope = sucursalScope;
    }

    public async Task<List<RecepcionDto>> ListarAsync(string? estado, int? sucursalId = null)
    {
        var consulta = _db.Recepcion
            .AsNoTracking()
            .Where(r => r.Habilitado);

        consulta = await AplicarFiltroConsultaAsync(consulta, sucursalId);

        if (!string.IsNullOrWhiteSpace(estado))
        {
            if (!Enum.TryParse<EstadoRecepcion>(estado.Trim(), true, out var e))
                throw new InvalidOperationException($"El estado '{estado}' no es válido.");

            consulta = consulta.Where(r => r.Estado == e);
        }

        var filas = await consulta
            .OrderByDescending(r => r.Id)
            .Select(r => new
            {
                r.Id,
                r.Numero,
                r.SucursalId,
                NumeroOC = r.OrdenCompra.Numero,
                Proveedor = r.Proveedor.RazonSocial,
                RucProveedor = r.Proveedor.Ruc,
                r.Placa,
                r.Transportista,
                r.ConductorNombre,
                r.FechaLlegada,
                r.SerieGuia,
                r.NumeroGuia,
                r.EstadoGuia,
                r.Estado,
                EstadoOC = r.OrdenCompra.Estado,
                Items = r.Detalles
                    .Where(d => d.Habilitado)
                    .OrderBy(d => d.NumeroLinea)
                    .Select(d => new RecepcionDto.ItemDto
                    {
                        Sku = d.Producto.SKU,
                        Producto = d.Producto.Nombre,
                        Unidad = d.Producto.UnidadMedida != null
                            ? d.Producto.UnidadMedida.Abreviatura
                            : "",
                        PermiteDecimales = d.Producto.UnidadMedida != null
                            && d.Producto.UnidadMedida.PermiteDecimales,
                        CantidadOrdenada = d.OrdenCompraDetalle.CantidadOrdenada,
                        CantidadOC = d.CantidadOC
                    })
                    .ToList()
            })
            .ToListAsync();

        return filas.Select(f => new RecepcionDto
        {
            Id = f.Id,
            Numero = f.Numero,
            SucursalId = f.SucursalId,
            NumeroOC = f.NumeroOC,
            Proveedor = f.Proveedor,
            RucProveedor = f.RucProveedor,
            Placa = f.Placa,
            Transportista = f.Transportista,
            ConductorNombre = f.ConductorNombre,
            FechaLlegada = f.FechaLlegada,
            Guia = ArmarGuia(f.SerieGuia, f.NumeroGuia),
            EstadoGuia = f.EstadoGuia.ToString(),
            Estado = f.Estado.ToString(),
            EstadoOC = f.EstadoOC,
            Items = f.Items
        }).ToList();
    }

    public async Task<DashboardKpisDto> ObtenerDashboardKpisAsync(int? sucursalId = null)
    {
        var alcance = await _sucursalScope.ObtenerAlcanceActualAsync();
        if (sucursalId.HasValue)
            await _sucursalScope.ValidarConsultaSucursalAsync(sucursalId.Value);
        else if (!alcance.AlcanceGlobalConsulta && alcance.SucursalesConsultaIds.Count == 0)
            throw new AlcanceSucursalException(
                TipoErrorAlcanceSucursal.AccesoDenegado,
                "No tiene sucursales autorizadas para consultar el tablero de inventario.");

        var sucursalesPermitidas = alcance.SucursalesConsultaIds;

        var recepcionesConsulta = _db.Recepcion
            .AsNoTracking()
            .Where(r => r.Habilitado);

        if (sucursalId.HasValue)
        {
            recepcionesConsulta = recepcionesConsulta.Where(r => r.SucursalId == sucursalId.Value);
        }
        else if (!alcance.AlcanceGlobalConsulta)
        {
            recepcionesConsulta = recepcionesConsulta.Where(r =>
                r.SucursalId.HasValue
                && sucursalesPermitidas.Contains(r.SucursalId.Value));
        }

        int recepcionesPendientes = await recepcionesConsulta
            .CountAsync(r =>
                r.Estado == EstadoRecepcion.EnProceso
                || r.Estado == EstadoRecepcion.Observada);

        int productosCount = await _db.Set<Producto>()
            .AsNoTracking()
            .CountAsync(p => p.Activo && p.Habilitado);

        var kardexConsulta = _db.Set<Kardex>()
            .AsNoTracking()
            .Where(k => k.Habilitado);

        if (sucursalId.HasValue)
        {
            kardexConsulta = kardexConsulta.Where(k =>
                k.Almacen != null
                && k.Almacen.SucursalId == sucursalId.Value);
        }
        else if (!alcance.AlcanceGlobalConsulta)
        {
            kardexConsulta = kardexConsulta.Where(k =>
                k.Almacen != null
                && k.Almacen.SucursalId.HasValue
                && sucursalesPermitidas.Contains(k.Almacen.SucursalId.Value));
        }

        var stockPorProducto = await kardexConsulta
            .GroupBy(k => k.ProductoId)
            .Select(g => new
            {
                ProductoId = g.Key,
                Stock = g.Sum(x => x.CantidadEntrada - x.CantidadSalida)
            })
            .ToDictionaryAsync(x => x.ProductoId, x => x.Stock);

        decimal stockTotal = stockPorProducto.Values.Sum();

        var minimos = await _db.Set<Producto>()
            .AsNoTracking()
            .Where(p => p.Activo && p.Habilitado && p.StockMinimo > 0)
            .Select(p => new { p.Id, p.StockMinimo })
            .ToListAsync();

        int alertasStock = minimos.Count(
            p => stockPorProducto.GetValueOrDefault(p.Id) < p.StockMinimo);

        // Los movimientos se guardan en UTC; los días del gráfico son días de Lima.
        const int offsetLimaHoras = 5;
        var fechaInicio = HoraPeru.Ahora().Date.AddDays(-6);
        var inicioUtc = fechaInicio.AddHours(offsetLimaHoras);

        var movimientosConsulta = _db.Set<MovimientoInventario>()
            .AsNoTracking()
            .Where(m => m.Habilitado && m.FechaMovimiento >= inicioUtc);

        if (sucursalId.HasValue)
        {
            movimientosConsulta = movimientosConsulta.Where(m =>
                m.Almacen != null
                && m.Almacen.SucursalId == sucursalId.Value);
        }
        else if (!alcance.AlcanceGlobalConsulta)
        {
            movimientosConsulta = movimientosConsulta.Where(m =>
                m.Almacen != null
                && m.Almacen.SucursalId.HasValue
                && sucursalesPermitidas.Contains(m.Almacen.SucursalId.Value));
        }

        var movimientosDb = await movimientosConsulta
            .GroupBy(m => m.FechaMovimiento.AddHours(-offsetLimaHoras).Date)
            .Select(g => new
            {
                Fecha = g.Key,
                Entradas = g
                    .Where(x =>
                        x.TipoMovimiento == "ENTRADA"
                        || x.TipoMovimiento == "INGRESO")
                    .Sum(x => (int)x.Cantidad),
                Salidas = g
                    .Where(x =>
                        x.TipoMovimiento == "SALIDA"
                        || x.TipoMovimiento == "DESPACHO")
                    .Sum(x => (int)x.Cantidad)
            })
            .ToListAsync();

        var diasSemana = new[] { "Dom", "Lun", "Mar", "Mié", "Jue", "Vie", "Sáb" };

        var movimientosSemanales = Enumerable.Range(0, 7)
            .Select(i => fechaInicio.AddDays(i))
            .Select(fecha =>
            {
                var movimiento = movimientosDb
                    .FirstOrDefault(m => m.Fecha.Date == fecha.Date);

                return new MovimientoSemanalDto
                {
                    Dia = diasSemana[(int)fecha.DayOfWeek],
                    Entradas = movimiento?.Entradas ?? 0,
                    Salidas = movimiento?.Salidas ?? 0
                };
            })
            .ToList();

        return new DashboardKpisDto
        {
            ProductosRegistrados = productosCount,
            StockDisponibleTotal = stockTotal,
            RecepcionesPendientes = recepcionesPendientes,
            AlertasStockCritico = alertasStock,
            MovimientosSemanales = movimientosSemanales
        };
    }

    public async Task<PaginacionResult<RecepcionBandejaDto>> ListarBandejaAsync(
        string? estado,
        string? buscarTexto,
        int pagina = 1,
        int registrosPorPagina = 15,
        int? sucursalId = null)
    {
        if (pagina < 1)
            pagina = 1;

        if (registrosPorPagina < 1)
            registrosPorPagina = 15;

        var consulta = _db.Recepcion
            .AsNoTracking()
            .Where(r => r.Habilitado);

        consulta = await AplicarFiltroConsultaAsync(consulta, sucursalId);

        if (!string.IsNullOrWhiteSpace(estado))
        {
            if (!Enum.TryParse<EstadoRecepcion>(estado.Trim(), true, out var e))
                throw new InvalidOperationException($"El estado '{estado}' no es válido.");

            consulta = consulta.Where(r => r.Estado == e);
        }

        if (!string.IsNullOrWhiteSpace(buscarTexto))
        {
            var texto = buscarTexto.Trim();

            consulta = consulta.Where(r =>
                r.OrdenCompra.Numero.Contains(texto)
                || r.Proveedor.RazonSocial.Contains(texto)
                || r.Numero.Contains(texto)
                || (r.SerieGuia + "-" + r.NumeroGuia).Contains(texto));
        }

        var totalRegistros = await consulta.CountAsync();
        var totalPaginas = (int)Math.Ceiling(
            totalRegistros / (double)registrosPorPagina);

        var filas = await consulta
            .OrderByDescending(r => r.FechaLlegada)
            .Skip((pagina - 1) * registrosPorPagina)
            .Take(registrosPorPagina)
            .Select(r => new RecepcionBandejaDto
            {
                Id = r.Id,
                Numero = r.Numero,
                SucursalId = r.SucursalId,
                NumeroOC = r.OrdenCompra.Numero,
                Proveedor = r.Proveedor.RazonSocial,
                FechaLlegada = r.FechaLlegada,
                Guia = ArmarGuia(r.SerieGuia, r.NumeroGuia),
                Estado = r.Estado.ToString()
            })
            .ToListAsync();

        return new PaginacionResult<RecepcionBandejaDto>
        {
            Items = filas,
            TotalRegistros = totalRegistros,
            PaginaActual = pagina,
            TotalPaginas = totalPaginas
        };
    }

    public async Task<RecepcionDto?> ObtenerAsync(long id)
    {
        var info = await _db.Recepcion
            .AsNoTracking()
            .Where(r => r.Id == id && r.Habilitado)
            .Select(r => new { r.SucursalId })
            .FirstOrDefaultAsync();

        if (info is null)
            return null;

        if (!info.SucursalId.HasValue)
        {
            var alcance = await _sucursalScope.ObtenerAlcanceActualAsync();
            if (!alcance.AlcanceGlobalConsulta)
                throw new AlcanceSucursalException(
                    TipoErrorAlcanceSucursal.AccesoDenegado,
                    "No tiene alcance sobre esta recepción.");
        }
        else
        {
            await _sucursalScope.ValidarConsultaSucursalAsync(info.SucursalId.Value);
        }

        var f = await _db.Recepcion
            .AsNoTracking()
            .Where(r =>
                r.Id == id
                && r.Habilitado)
            .Select(r => new
            {
                r.Id,
                r.Numero,
                r.SucursalId,
                NumeroOC = r.OrdenCompra.Numero,
                Proveedor = r.Proveedor.RazonSocial,
                RucProveedor = r.Proveedor.Ruc,
                r.Placa,
                r.Transportista,
                r.ConductorNombre,
                r.FechaLlegada,
                r.SerieGuia,
                r.NumeroGuia,
                r.EstadoGuia,
                r.Estado,
                EstadoOC = r.OrdenCompra.Estado,
                Items = r.Detalles
                    .Where(d => d.Habilitado)
                    .OrderBy(d => d.NumeroLinea)
                    .Select(d => new RecepcionDto.ItemDto
                    {
                        Sku = d.Producto.SKU,
                        Producto = d.Producto.Nombre,
                        Unidad = d.Producto.UnidadMedida != null
                            ? d.Producto.UnidadMedida.Abreviatura
                            : "",
                        PermiteDecimales = d.Producto.UnidadMedida != null
                            && d.Producto.UnidadMedida.PermiteDecimales,
                        CantidadOrdenada = d.OrdenCompraDetalle.CantidadOrdenada,
                        CantidadOC = d.CantidadOC
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync();

        if (f is null)
            return null;

        return new RecepcionDto
        {
            Id = f.Id,
            Numero = f.Numero,
            SucursalId = f.SucursalId,
            NumeroOC = f.NumeroOC,
            Proveedor = f.Proveedor,
            RucProveedor = f.RucProveedor,
            Placa = f.Placa,
            Transportista = f.Transportista,
            ConductorNombre = f.ConductorNombre,
            FechaLlegada = f.FechaLlegada,
            Guia = ArmarGuia(f.SerieGuia, f.NumeroGuia),
            EstadoGuia = f.EstadoGuia.ToString(),
            Estado = f.Estado.ToString(),
            EstadoOC = f.EstadoOC,
            Items = f.Items
        };
    }

    public async Task<Recepcion> CargarAsync(
        long id,
        bool incluirDetalles = false)
    {
        var consulta = _db.Recepcion
            .Where(r => r.Id == id && r.Habilitado);

        if (incluirDetalles)
            consulta = consulta.Include(r => r.Detalles);

        var recepcion = await consulta.FirstOrDefaultAsync()
            ?? throw new InvalidOperationException("Recepción no encontrada.");

        if (!recepcion.SucursalId.HasValue)
        {
            var alcance = await _sucursalScope.ObtenerAlcanceActualAsync();

            if (!alcance.AlcanceGlobalOperacion)
            {
                throw new AlcanceSucursalException(
                    TipoErrorAlcanceSucursal.AccesoDenegado,
                    "La recepción no tiene sucursal asignada y no puedes operarla.");
            }

            return recepcion;
        }

        await _sucursalScope.ValidarOperacionSucursalAsync(
            recepcion.SucursalId.Value);

        return recepcion;
    }

    public static void ExigirEnProceso(Recepcion recepcion)
    {
        if (recepcion.Estado != EstadoRecepcion.EnProceso)
        {
            throw new InvalidOperationException(
                $"La recepción {recepcion.Numero} está {recepcion.Estado} y no admite más cambios.");
        }
    }

    public static void ExigirGuiaValida(Recepcion recepcion)
    {
        if (recepcion.EstadoGuia != EstadoGuia.Valida)
        {
            throw new InvalidOperationException(
                "No se puede continuar: la guía de remisión electrónica aún no es válida.");
        }
    }

    public void RegistrarBitacora(
        Recepcion recepcion,
        string actividadCodigo,
        ResultadoActividad resultado,
        string? detalle = null,
        int? usuarioId = null,
        int? duracionSegundos = null,
        string? referenciaTipo = null,
        long? referenciaId = null)
    {
        recepcion.Bitacora.Add(new BitacoraRecepcion
        {
            ActividadCodigo = actividadCodigo,
            FechaRegistro = DateTime.UtcNow,
            UsuarioId = usuarioId,
            Resultado = resultado,
            Detalle = Recortar(detalle, 300),
            DuracionSegundos = duracionSegundos,
            ReferenciaTipo = referenciaTipo,
            ReferenciaId = referenciaId
        });
    }

    public Task<T> EjecutarEnTransaccionAsync<T>(Func<Task<T>> accion)
    {
        var estrategia = _db.Database.CreateExecutionStrategy();
        var intentos = 0;

        return estrategia.ExecuteAsync(async () =>
        {
            if (++intentos > 1)
            {
                throw new InvalidOperationException(
                    "Se interrumpió la conexión con la base de datos y la operación se revirtió. Intente de nuevo.");
            }

            await using var transaccion =
                await _db.Database.BeginTransactionAsync();

            try
            {
                var resultado = await accion();
                await transaccion.CommitAsync();
                return resultado;
            }
            catch
            {
                await transaccion.RollbackAsync();
                throw;
            }
        });
    }

    public async Task<List<RecepcionDetalle>> CargarDetallesAsync(
        long recepcionId,
        bool conInspecciones = false,
        bool conLineaOC = false)
    {
        IQueryable<RecepcionDetalle> consulta = _db.RecepcionDetalle
            .Include(d => d.Producto)
                .ThenInclude(p => p.UnidadMedida)
            .Where(d => d.RecepcionId == recepcionId && d.Habilitado);

        if (conInspecciones)
            consulta = consulta.Include(d => d.Inspecciones);

        if (conLineaOC)
            consulta = consulta.Include(d => d.OrdenCompraDetalle);

        return await consulta
            .OrderBy(d => d.NumeroLinea)
            .ToListAsync();
    }

    private async Task<IQueryable<Recepcion>> AplicarFiltroConsultaAsync(
        IQueryable<Recepcion> consulta,
        int? sucursalId = null)
    {
        if (sucursalId.HasValue)
        {
            await _sucursalScope.ValidarConsultaSucursalAsync(sucursalId.Value);
            return consulta.Where(r => r.SucursalId == sucursalId.Value);
        }

        var alcance = await _sucursalScope.ObtenerAlcanceActualAsync();

        if (alcance.AlcanceGlobalConsulta)
            return consulta;

        var sucursalesPermitidas = alcance.SucursalesConsultaIds;

        return consulta.Where(r =>
            r.SucursalId.HasValue
            && sucursalesPermitidas.Contains(r.SucursalId.Value));
    }

    public async Task<List<RecepcionPendienteFacturacionDto>> ListarPendientesFacturacionAsync(
        int? sucursalId = null,
        int? proveedorId = null,
        long? ordenCompraId = null,
        string? monedaCodigo = null,
        CancellationToken cancellationToken = default)
    {
        var consulta = _db.Recepcion
            .AsNoTracking()
            .Where(r => r.Habilitado && r.Estado == EstadoRecepcion.Conforme);

        consulta = await AplicarFiltroConsultaAsync(consulta, sucursalId);

        if (proveedorId.HasValue)
            consulta = consulta.Where(r => r.ProveedorId == proveedorId.Value);

        if (ordenCompraId.HasValue)
            consulta = consulta.Where(r => r.OrdenCompraId == ordenCompraId.Value);

        if (!string.IsNullOrWhiteSpace(monedaCodigo))
        {
            var mon = monedaCodigo.Trim().ToUpperInvariant();
            consulta = consulta.Where(r => r.OrdenCompra.MonedaCodigo == mon);
        }

        var recepciones = await consulta
            .OrderByDescending(r => r.FechaCierre ?? r.FechaLlegada)
            .ThenByDescending(r => r.Id)
            .Select(r => new
            {
                r.Id,
                r.Numero,
                r.SerieGuia,
                r.NumeroGuia,
                r.SucursalId,
                SucursalNombre = r.Sucursal != null ? r.Sucursal.Nombre : null,
                r.OrdenCompraId,
                NumeroOrdenCompra = r.OrdenCompra.Numero,
                r.ProveedorId,
                ProveedorRuc = r.Proveedor.Ruc,
                ProveedorRazonSocial = r.Proveedor.RazonSocial,
                MonedaCodigo = r.OrdenCompra.MonedaCodigo,
                TipoCambioOc = r.OrdenCompra.TipoCambio,
                r.FechaLlegada,
                r.FechaCierre,
                Estado = r.Estado,
                Detalles = r.Detalles
                    .Where(d => d.Habilitado && (d.CantidadAceptada ?? 0m) > 0m)
                    .OrderBy(d => d.NumeroLinea)
                    .Select(d => new
                    {
                        d.Id,
                        d.OrdenCompraDetalleId,
                        d.NumeroLinea,
                        d.ProductoId,
                        Sku = d.Producto.SKU,
                        ProductoNombre = d.Producto.Nombre,
                        CantidadAceptada = d.CantidadAceptada ?? 0m,
                        d.PrecioUnitarioOC,
                        PorcentajeImpuesto = d.OrdenCompraDetalle.PorcentajeImpuesto
                    })
                    .ToList()
            })
            .ToListAsync(cancellationToken);

        var detalleIds = recepciones
            .SelectMany(r => r.Detalles.Select(d => d.Id))
            .Distinct()
            .ToList();

        if (detalleIds.Count == 0)
            return [];

        var facturadoRows = await _db.ComprobanteProveedorDetalle
            .AsNoTracking()
            .Where(d => d.RecepcionDetalleId.HasValue
                && detalleIds.Contains(d.RecepcionDetalleId.Value)
                && d.ComprobanteProveedor.Habilitado)
            .Select(d => new
            {
                RecepcionDetalleId = d.RecepcionDetalleId!.Value,
                d.Cantidad
            })
            .ToListAsync(cancellationToken);

        var facturadoPorDetalle = facturadoRows
            .GroupBy(x => x.RecepcionDetalleId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Cantidad));

        var resultado = new List<RecepcionPendienteFacturacionDto>();

        foreach (var r in recepciones)
        {
            var lineasPendientes = new List<RecepcionPendienteFacturacionLineaDto>();
            decimal totalAceptado = 0m;
            decimal totalFacturado = 0m;
            decimal saldoTotal = 0m;
            decimal valorPendiente = 0m;

            foreach (var d in r.Detalles)
            {
                var facturada = facturadoPorDetalle.GetValueOrDefault(d.Id, 0m);
                var saldo = Math.Max(0m, Math.Round(d.CantidadAceptada - facturada, 4));
                totalAceptado += d.CantidadAceptada;
                totalFacturado += Math.Min(d.CantidadAceptada, facturada);
                saldoTotal += saldo;

                if (saldo <= 0m)
                    continue;

                var pctIgv = d.PorcentajeImpuesto;
                valorPendiente += Math.Round(saldo * d.PrecioUnitarioOC * (1m + pctIgv / 100m), 2);

                lineasPendientes.Add(new RecepcionPendienteFacturacionLineaDto
                {
                    RecepcionDetalleId = d.Id,
                    OrdenCompraDetalleId = d.OrdenCompraDetalleId,
                    NumeroLinea = d.NumeroLinea,
                    ProductoId = d.ProductoId,
                    Sku = d.Sku,
                    ProductoNombre = d.ProductoNombre,
                    CantidadAceptada = d.CantidadAceptada,
                    CantidadFacturada = facturada,
                    SaldoPendienteFacturar = saldo,
                    PrecioUnitarioOc = d.PrecioUnitarioOC,
                    PorcentajeImpuesto = pctIgv
                });
            }

            if (lineasPendientes.Count == 0 || saldoTotal <= 0m)
                continue;

            resultado.Add(new RecepcionPendienteFacturacionDto
            {
                RecepcionId = r.Id,
                Numero = r.Numero,
                Guia = ArmarGuia(r.SerieGuia, r.NumeroGuia),
                SucursalId = r.SucursalId,
                SucursalNombre = r.SucursalNombre,
                OrdenCompraId = r.OrdenCompraId,
                NumeroOrdenCompra = r.NumeroOrdenCompra,
                ProveedorId = r.ProveedorId,
                ProveedorRuc = r.ProveedorRuc,
                ProveedorRazonSocial = r.ProveedorRazonSocial,
                MonedaCodigo = string.IsNullOrWhiteSpace(r.MonedaCodigo) ? "PEN" : r.MonedaCodigo,
                TipoCambioOc = r.TipoCambioOc > 0m ? r.TipoCambioOc : 1m,
                FechaLlegada = r.FechaLlegada,
                FechaCierre = r.FechaCierre,
                EstadoRecepcion = r.Estado.ToString(),
                EstadoFacturacion = totalFacturado > 0m ? "FACTURADA_PARCIAL" : "PENDIENTE_FACTURA",
                CantidadAceptadaTotal = Math.Round(totalAceptado, 4),
                CantidadFacturadaTotal = Math.Round(totalFacturado, 4),
                SaldoPendienteTotal = Math.Round(saldoTotal, 4),
                ValorPendienteEstimado = Math.Round(valorPendiente, 2),
                Lineas = lineasPendientes
            });
        }

        return resultado;
    }

    private static string ArmarGuia(string serie, string numero)
        => string.IsNullOrEmpty(serie) ? "" : $"{serie}-{numero}";

    private static string? Recortar(string? texto, int max)
        => texto is null || texto.Length <= max ? texto : texto[..max];
}
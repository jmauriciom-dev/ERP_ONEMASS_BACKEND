using System.Data;
using Microsoft.EntityFrameworkCore;
using ERP_ONEMASS_BACKEND.Models.DTOs.Inventario;
using ERP_ONEMASS_BACKEND.Models.Entidades;
using ERP_ONEMASS_BACKEND.Models.Entidades.Costos;
using ERP_ONEMASS_BACKEND.Models.Entidades.Inventario;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Inventario
{
    public class DAInventario
    {
        private readonly ApplicationDbContext _context;
        private readonly ISucursalScopeService _sucursalScope;

        public DAInventario(
            ApplicationDbContext context,
            ISucursalScopeService sucursalScope)
        {
            _context = context;
            _sucursalScope = sucursalScope;
        }

        private sealed record ResultadoUbicacion(string Oi, string Oc, List<int> KardexIds);

        private static DateTime HoyPeru() => DateTime.UtcNow.AddHours(-5).Date;

        private static string Truncar(string texto, int maximo)
            => texto.Length <= maximo ? texto : texto[..maximo];


        private async Task<AlcanceTerritorialUsuario> ResolverFiltroAlcanceAlmacenAsync(
            int? sucursalId,
            int? almacenId,
            bool operacion = false)
        {
            if (sucursalId.HasValue)
            {
                if (operacion) await _sucursalScope.ValidarOperacionSucursalAsync(sucursalId.Value);
                else await _sucursalScope.ValidarConsultaSucursalAsync(sucursalId.Value);
            }

            if (almacenId.HasValue)
            {
                if (operacion) await _sucursalScope.ValidarOperacionAlmacenAsync(almacenId.Value, sucursalId);
                else await _sucursalScope.ValidarConsultaAlmacenAsync(almacenId.Value, sucursalId);
            }

            var alcance = await _sucursalScope.ObtenerAlcanceActualAsync();
            if (!sucursalId.HasValue && !almacenId.HasValue)
            {
                if (operacion && !alcance.AlcanceGlobalOperacion && alcance.SucursalesOperacionIds.Count == 0)
                {
                    throw new AlcanceSucursalException(
                        TipoErrorAlcanceSucursal.AccesoDenegado,
                        "El usuario no tiene sucursales autorizadas para operar.");
                }

                if (!operacion && !alcance.AlcanceGlobalConsulta && alcance.SucursalesConsultaIds.Count == 0 && !alcance.PuedeVerAlmacenesSinSucursal)
                {
                    throw new AlcanceSucursalException(
                        TipoErrorAlcanceSucursal.AccesoDenegado,
                        "El usuario no tiene sucursales autorizadas para consultar.");
                }
            }

            return alcance;
        }

        public async Task<List<OrdenIngresoPendienteDto>> ListarOrdenesPendientesAsync(
            int? almacenId = null, string? ordenCompra = null, int? sucursalId = null)
        {
            var alcance = await ResolverFiltroAlcanceAlmacenAsync(sucursalId, almacenId, operacion: false);

            var q = _context.OrdenIngreso.AsNoTracking()
                .Where(o => o.Habilitado
                            && o.Estado == EstadoOrdenIngreso.Emitida
                            && o.Recepcion.OrdenCompra.TipoCompra != "ACTIVO"
                            && o.Recepcion.OrdenCompra.TipoCompra != "SERVICIO");

            if (sucursalId.HasValue)
            {
                q = q.Where(o => o.Recepcion.SucursalId == sucursalId.Value);
            }
            else if (!alcance.AlcanceGlobalOperacion && !alcance.AlcanceGlobalConsulta)
            {
                var sucursalesPermitidas = alcance.SucursalesOperacionIds.Count > 0
                    ? alcance.SucursalesOperacionIds
                    : alcance.SucursalesConsultaIds;

                q = q.Where(o =>
                    o.Recepcion.SucursalId.HasValue
                    && sucursalesPermitidas.Contains(o.Recepcion.SucursalId.Value));
            }

            if (almacenId.HasValue)
                q = q.Where(o => o.AlmacenId == almacenId.Value);

            if (!string.IsNullOrWhiteSpace(ordenCompra))
            {
                var texto = ordenCompra.Trim();
                q = q.Where(o => o.Recepcion.OrdenCompra.Numero.Contains(texto));
            }

            var datos = await q
                .OrderBy(o => o.Fecha)
                .Select(o => new
                {
                    o.Id,
                    o.Numero,
                    OcId = o.Recepcion.OrdenCompraId,
                    OcNumero = o.Recepcion.OrdenCompra.Numero,
                    Tipo = o.Recepcion.OrdenCompra.TipoCompra,
                    Proveedor = o.Recepcion.Proveedor.RazonSocial,
                    o.AlmacenId,
                    Almacen = o.Almacen.Nombre,
                    o.Fecha,
                    o.TotalAceptado,
                    Lineas = o.Detalles
                        .OrderBy(d => d.NumeroLinea)
                        .Select(d => new
                        {
                            d.Id,
                            d.NumeroLinea,
                            d.ProductoId,
                            Sku = d.Producto.SKU,
                            Producto = d.Producto.Nombre,
                            Categoria = d.Producto.CategoriaProducto!.Nombre,
                            Condicion = d.Producto.CategoriaProducto!.CondicionAlmacenamientoDefault,
                            Perecedero = d.Producto.CategoriaProducto!.EsPerecedero,
                            d.LoteId,
                            d.CodigoLote,
                            d.FechaVencimiento,
                            d.PrioridadFefo,
                            d.CantidadAceptada,
                            d.CostoUnitario
                        })
                        .ToList()
                })
                .ToListAsync();

            return datos.Select(o => new OrdenIngresoPendienteDto(
                o.Id, o.Numero, o.OcId, o.OcNumero, o.Tipo, o.Proveedor,
                o.AlmacenId, o.Almacen, o.Fecha, o.TotalAceptado,
                o.Lineas.Select(l => new OrdenIngresoLineaDto(
                    l.Id, l.NumeroLinea, l.ProductoId, l.Sku, l.Producto,
                    l.Categoria, l.Condicion, l.Perecedero,
                    l.LoteId, l.CodigoLote, l.FechaVencimiento, l.PrioridadFefo,
                    l.CantidadAceptada, l.CostoUnitario)).ToList()
            )).ToList();
        }

        /// <summary>
        /// Ubica TODAS las líneas de una orden de ingreso y las sube al Kardex.
        /// Todo ocurre en una sola transacción: o entran todas las líneas o ninguna.
        /// Devuelve null si la orden de ingreso no existe.
        /// </summary>
        public async Task<UbicacionRegistradaDto?> UbicarOrdenIngresoAsync(UbicarOrdenIngresoDto dto)
        {
            var estrategia = _context.Database.CreateExecutionStrategy();

            var resultado = await estrategia.ExecuteAsync<ResultadoUbicacion?>(async () =>
            {
                _context.ChangeTracker.Clear();
                await using var transaccion = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

                var oi = await _context.OrdenIngreso
                    .Include(o => o.Detalles)
                    .Include(o => o.Recepcion).ThenInclude(r => r.OrdenCompra)
                    .FirstOrDefaultAsync(o => o.Id == dto.OrdenIngresoId && o.Habilitado);

                if (oi is null) return null;

                var sucursalId = oi.Recepcion.SucursalId;

                if (!sucursalId.HasValue)
                {
                    throw new InvalidOperationException(
                        "La recepción no tiene sucursal asignada. No se puede ingresar mercadería al inventario.");
                }

                if (!await _sucursalScope.PuedeOperarSucursalAsync(sucursalId.Value))
                {
                    throw new UnauthorizedAccessException(
                        "No tienes permiso para operar en la sucursal de esta recepción.");
                }

                var almacenDestino = await _context.Almacen
                    .AsNoTracking()
                    .Where(a => a.Id == oi.AlmacenId && a.Habilitado && a.Activo)
                    .Select(a => new { a.SucursalId })
                    .FirstOrDefaultAsync();

                if (almacenDestino is null)
                {
                    throw new InvalidOperationException(
                        "El almacén de la orden de ingreso no existe o está inactivo.");
                }

                if (almacenDestino.SucursalId != sucursalId.Value)
                {
                    throw new UnauthorizedAccessException(
                        "El almacén de destino no pertenece a la sucursal de la recepción.");
                }

                var oc = oi.Recepcion.OrdenCompra;
                if (oi.Estado != EstadoOrdenIngreso.Emitida)
                    throw new InvalidOperationException($"La orden de ingreso {oi.Numero} ya fue atendida o anulada.");
                if (oc.TipoCompra == "ACTIVO")
                    throw new InvalidOperationException(
                        $"La OC {oc.Numero} es de activo fijo: no entra al Kardex. Regístrala en la bandeja de Activos Fijos.");
                if (oc.TipoCompra == "SERVICIO")
                    throw new InvalidOperationException($"La OC {oc.Numero} es de servicio: no tiene ingreso físico.");

                // --- Todas las líneas de la orden deben venir en la solicitud ---
                var detalles = oi.Detalles.OrderBy(d => d.NumeroLinea).ToList();
                var idsEnviados = dto.Lineas.Select(l => l.OrdenIngresoDetalleId).ToList();
                if (idsEnviados.Count != idsEnviados.Distinct().Count())
                    throw new InvalidOperationException("Hay líneas repetidas en la solicitud.");
                if (detalles.Count != idsEnviados.Count || detalles.Any(d => !idsEnviados.Contains(d.Id)))
                    throw new InvalidOperationException(
                        $"La orden {oi.Numero} tiene {detalles.Count} producto(s) y debes asignar ubicación a todos (enviaste {idsEnviados.Count}).");

                // --- Datos de apoyo (sin tracking) ---
                var ubicacionIds = dto.Lineas.Select(l => l.UbicacionAnaquelId).Distinct().ToList();
                var ubicaciones = await _context.UbicacionAnaquel.AsNoTracking()
                    .Include(u => u.ZonaAlmacen)
                    .Where(u => ubicacionIds.Contains(u.Id))
                    .ToDictionaryAsync(u => u.Id);

                var productoIds = detalles.Select(d => d.ProductoId).Distinct().ToList();
                var productos = await _context.Producto.AsNoTracking()
                    .Include(p => p.CategoriaProducto)
                    .Where(p => productoIds.Contains(p.Id))
                    .ToDictionaryAsync(p => p.Id);

                // --- Validar clasificación (categoría ↔ condición de la zona) ---
                var errores = new List<string>();
                foreach (var d in detalles)
                {
                    var asignacion = dto.Lineas.First(l => l.OrdenIngresoDetalleId == d.Id);
                    productos.TryGetValue(d.ProductoId, out var producto);
                    var etiqueta = $"Línea {d.NumeroLinea} ({producto?.SKU ?? d.ProductoId.ToString()})";

                    if (d.CantidadAceptada <= 0 || d.CantidadAceptada != decimal.Truncate(d.CantidadAceptada)
                        || d.CantidadAceptada > int.MaxValue)
                    {
                        errores.Add($"{etiqueta}: el inventario solo admite cantidades enteras positivas.");
                        continue;
                    }

                    if (!ubicaciones.TryGetValue(asignacion.UbicacionAnaquelId, out var ubicacion))
                    {
                        errores.Add($"{etiqueta}: la ubicación {asignacion.UbicacionAnaquelId} no existe.");
                        continue;
                    }

                    var zona = ubicacion.ZonaAlmacen;
                    if (!ubicacion.Activo || !ubicacion.Habilitado || zona is null || !zona.Activo)
                        errores.Add($"{etiqueta}: la ubicación {ubicacion.CodigoUbicacion} está inactiva.");
                    else if (zona.AlmacenId != oi.AlmacenId)
                        errores.Add($"{etiqueta}: la ubicación {ubicacion.CodigoUbicacion} no pertenece al almacén de la orden.");
                    else if (producto?.CategoriaProducto is { } categoria
                             && !string.Equals(categoria.CondicionAlmacenamientoDefault, zona.CondicionAmbiente,
                                 StringComparison.OrdinalIgnoreCase))
                        errores.Add($"{etiqueta}: requiere zona {categoria.CondicionAlmacenamientoDefault} " +
                                    $"y {ubicacion.CodigoUbicacion} está en zona {zona.CondicionAmbiente}.");
                }
                if (errores.Count > 0)
                    throw new InvalidOperationException(string.Join(" | ", errores));

                // --- Aplicar: stock + movimiento + kardex por cada línea ---
                var fecha = DateTime.UtcNow;
                var kardexIds = new List<int>();

                foreach (var d in detalles)
                {
                    var asignacion = dto.Lineas.First(l => l.OrdenIngresoDetalleId == d.Id);
                    var ubicacion = ubicaciones[asignacion.UbicacionAnaquelId];

                    var lote = d.LoteId.HasValue
                        ? await _context.Lote.FirstOrDefaultAsync(l => l.Id == d.LoteId.Value)
                        : await _context.Lote.FirstOrDefaultAsync(l => l.ProductoId == d.ProductoId && l.CodigoLote == d.CodigoLote);

                    if (lote is null)
                    {
                        lote = new Lote
                        {
                            CodigoLote = d.CodigoLote,
                            ProductoId = d.ProductoId,
                            FechaVencimiento = d.FechaVencimiento.ToDateTime(TimeOnly.MinValue),
                            EstadoCalidad = "Optimo"
                        };
                        _context.Lote.Add(lote);
                        await _context.SaveChangesAsync();
                    }
                    d.LoteId = lote.Id;

                    int? loteId = lote.Id;
                    var stock = await _context.StockUbicacion.FirstOrDefaultAsync(s =>
                        s.AlmacenId == oi.AlmacenId
                        && s.ProductoId == d.ProductoId
                        && s.UbicacionAnaquelId == ubicacion.Id
                        && s.LoteId == loteId);

                    if (stock is null)
                    {
                        stock = new StockUbicacion
                        {
                            AlmacenId = oi.AlmacenId,
                            ProductoId = d.ProductoId,
                            UbicacionAnaquelId = ubicacion.Id,
                            LoteId = lote.Id
                        };
                        _context.StockUbicacion.Add(stock);
                    }

                    var kardex = await AplicarMovimientoAsync(
                        stock,
                        delta: (int)d.CantidadAceptada,
                        aCuarentena: lote.Bloqueado,          // lote observado: entra en cuarentena, no disponible
                        costoEntrada: d.CostoUnitario,
                        tipoMovimiento: "ENTRADA",
                        tipoOperacionSunat: "02",             // Compra (verificar con Tabla 12 SUNAT)
                        codigoValorizado: "ENTRADA_COMPRA",
                        documento: oi.Numero,
                        observacion: $"Ingreso OC {oc.Numero} línea {d.NumeroLinea} en {ubicacion.CodigoUbicacion}",
                        fecha: fecha,
                        codigoLote: lote.CodigoLote);

                    kardexIds.Add(kardex.Id);
                }

                oi.Estado = EstadoOrdenIngreso.Atendida;
                oi.FechaAtencion = fecha;
                oi.FechaModificacion = fecha;
                if (!string.IsNullOrWhiteSpace(dto.Observacion))
                {
                    var nota = dto.Observacion.Trim();
                    oi.Observaciones = Truncar(
                        string.IsNullOrWhiteSpace(oi.Observaciones) ? nota : $"{oi.Observaciones} | {nota}", 300);
                }

                await _context.SaveChangesAsync();
                await transaccion.CommitAsync();
                return new ResultadoUbicacion(oi.Numero, oc.Numero, kardexIds);
            });

            if (resultado is null) return null;

            var movimientos = await ListarKardexPorIdsAsync(resultado.KardexIds);
            return new UbicacionRegistradaDto(resultado.Oi, resultado.Oc, movimientos.Count, movimientos);
        }

        public async Task<KardexMovimientoDto> UbicarIngresoDirectoAsync(UbicarOrdenIngresoDto dto)
        {
            var skuNorm = (dto.Sku ?? string.Empty).Trim().ToUpperInvariant();
            var prod = await _context.Producto
                .Include(p => p.CategoriaProducto)
                .FirstOrDefaultAsync(p => p.SKU.ToUpper() == skuNorm)
                ?? throw new InvalidOperationException($"No existe el producto con SKU {dto.Sku} en la base de datos.");

            var almacen = await _context.Almacen.FirstOrDefaultAsync(a => a.Habilitado && a.Activo)
                          ?? await _context.Almacen.FirstOrDefaultAsync(a => a.Habilitado)
                          ?? throw new InvalidOperationException("No hay almacenes habilitados en la base de datos.");

            var esFrio = (dto.Zona ?? string.Empty).ToUpperInvariant().Contains("FRIO");
            var ubicacion = await _context.UbicacionAnaquel
                .Include(u => u.ZonaAlmacen)
                .Where(u => u.ZonaAlmacen!.AlmacenId == almacen.Id && u.Habilitado && u.Activo)
                .OrderByDescending(u => esFrio
                    ? u.ZonaAlmacen!.CondicionAmbiente.ToUpper().Contains("FRIO") || u.ZonaAlmacen!.CondicionAmbiente.ToUpper().Contains("REFRIG")
                    : u.ZonaAlmacen!.CondicionAmbiente.ToUpper().Contains("SECO"))
                .FirstOrDefaultAsync()
                ?? await _context.UbicacionAnaquel
                    .Include(u => u.ZonaAlmacen)
                    .FirstOrDefaultAsync(u => u.ZonaAlmacen!.AlmacenId == almacen.Id);

            if (ubicacion is null)
                throw new InvalidOperationException("No existen ubicaciones (anaqueles) registradas para el almacén.");

            var codLote = string.IsNullOrWhiteSpace(dto.Lote) ? "L-2026" : dto.Lote.Trim().ToUpperInvariant();
            var fechaVenc = dto.FechaVencimiento ?? DateTime.UtcNow.AddMonths(6);
            var costoIngreso = dto.CostoUnitario > 0 ? dto.CostoUnitario : prod.PrecioVentaBase;
            var docRef = string.IsNullOrWhiteSpace(dto.OrdenCompra) ? "OC-DIRECTA" : dto.OrdenCompra.Trim().ToUpperInvariant();

            var estrategia = _context.Database.CreateExecutionStrategy();

            var kardexId = await estrategia.ExecuteAsync(async () =>
            {
                _context.ChangeTracker.Clear();
                await using var transaccion = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

                var lote = await _context.Lote.FirstOrDefaultAsync(l => l.ProductoId == prod.Id && l.CodigoLote == codLote);
                if (lote is null)
                {
                    lote = new Lote
                    {
                        CodigoLote = codLote,
                        ProductoId = prod.Id,
                        FechaVencimiento = fechaVenc,
                        EstadoCalidad = "Optimo"
                    };
                    _context.Lote.Add(lote);
                    await _context.SaveChangesAsync();
                }

                int? loteId = lote.Id;
                var stock = await _context.StockUbicacion.FirstOrDefaultAsync(s =>
                    s.AlmacenId == almacen.Id
                    && s.ProductoId == prod.Id
                    && s.UbicacionAnaquelId == ubicacion.Id
                    && s.LoteId == loteId);

                if (stock is null)
                {
                    stock = new StockUbicacion
                    {
                        AlmacenId = almacen.Id,
                        ProductoId = prod.Id,
                        UbicacionAnaquelId = ubicacion.Id,
                        LoteId = lote.Id
                    };
                    _context.StockUbicacion.Add(stock);
                }

                var fecha = DateTime.UtcNow;
                var kardex = await AplicarMovimientoAsync(
                    stock,
                    delta: dto.Cantidad,
                    aCuarentena: lote.Bloqueado,
                    costoEntrada: costoIngreso,
                    tipoMovimiento: "ENTRADA",
                    tipoOperacionSunat: "02",
                    codigoValorizado: "ENTRADA_COMPRA",
                    documento: docRef,
                    observacion: $"Ingreso {docRef} ubicado en {ubicacion.CodigoUbicacion}",
                    fecha: fecha,
                    codigoLote: lote.CodigoLote);

                await transaccion.CommitAsync();
                return kardex.Id;
            });

            return (await ObtenerKardexAsync(kardexId))!;
        }

        // =====================================================================
        // PO.03.03 Control de existencias / Kardex
        // =====================================================================

        public async Task<List<KardexMovimientoDto>> ListarKardexAsync(
            int? productoId = null, int? almacenId = null,
            DateTime? desde = null, DateTime? hasta = null, int max = 200,
            int? sucursalId = null)
        {
            var alcance = await ResolverFiltroAlcanceAlmacenAsync(sucursalId, almacenId, operacion: false);
            var q = _context.Kardex.AsNoTracking().Where(k => k.Habilitado);

            if (sucursalId.HasValue)
                q = q.Where(k => k.Almacen != null && k.Almacen.SucursalId == sucursalId.Value);
            else if (!alcance.AlcanceGlobalConsulta)
                q = q.Where(k => k.Almacen != null && k.Almacen.SucursalId.HasValue && alcance.SucursalesConsultaIds.Contains(k.Almacen.SucursalId.Value));

            if (productoId.HasValue) q = q.Where(k => k.ProductoId == productoId.Value);
            if (almacenId.HasValue) q = q.Where(k => k.AlmacenId == almacenId.Value);
            if (desde.HasValue) q = q.Where(k => k.FechaTransaccion >= desde.Value.Date);
            if (hasta.HasValue)
            {
                var limite = hasta.Value.Date.AddDays(1);
                q = q.Where(k => k.FechaTransaccion < limite);
            }

            max = Math.Clamp(max, 1, 1000);
            return await ProyectarKardex(
                    q.OrderByDescending(k => k.FechaTransaccion).ThenByDescending(k => k.Id).Take(max))
                .ToListAsync();
        }

        public async Task<KardexMovimientoDto?> ObtenerKardexAsync(int id)
        {
            var mov = await ProyectarKardex(_context.Kardex.AsNoTracking().Where(k => k.Id == id && k.Habilitado))
                .FirstOrDefaultAsync();

            if (mov is null) return null;

            await _sucursalScope.ValidarConsultaAlmacenAsync(mov.AlmacenId);
            return mov;
        }

        private async Task<List<KardexMovimientoDto>> ListarKardexPorIdsAsync(List<int> ids)
            => await ProyectarKardex(
                    _context.Kardex.AsNoTracking().Where(k => ids.Contains(k.Id)).OrderBy(k => k.Id))
                .ToListAsync();

        private static IQueryable<KardexMovimientoDto> ProyectarKardex(IQueryable<Kardex> q)
            => q.Select(k => new KardexMovimientoDto(
                k.Id,
                k.FechaTransaccion,
                k.MovimientoInventario != null ? (k.MovimientoInventario.DocumentoReferencia ?? "OC-ALM") : "OC-ALM",
                k.MovimientoInventario != null ? (k.MovimientoInventario.Observacion ?? "") : "",
                k.ProductoId,
                k.Producto != null ? k.Producto.SKU : "",
                k.Producto != null ? k.Producto.Nombre : "",
                k.AlmacenId,
                k.Almacen != null ? k.Almacen.Nombre : "ALM-MASS01",
                k.MovimientoInventario != null ? k.MovimientoInventario.TipoMovimiento : (k.CantidadEntrada > 0 ? "ENTRADA" : "SALIDA"),
                k.TipoOperacionSunat ?? "02",
                k.MovimientoInventario != null && k.MovimientoInventario.Lote != null ? k.MovimientoInventario.Lote.CodigoLote : "S/L",
                k.CantidadEntrada,
                k.CantidadSalida,
                k.SaldoFisico,
                k.CostoUnitario,
                k.CostoTotal));

        /// <summary>Existencias por producto y almacén, con alertas contra mínimos y máximos.</summary>
        public async Task<List<ExistenciaDto>> ListarExistenciasAsync(
            int? almacenId = null, int? productoId = null, bool soloAlertas = false, int? sucursalId = null)
        {
            var alcance = await ResolverFiltroAlcanceAlmacenAsync(sucursalId, almacenId, operacion: false);
            var q = _context.StockUbicacion.AsNoTracking().Where(s => s.Habilitado);
            if (sucursalId.HasValue)
                q = q.Where(s => s.Almacen != null && s.Almacen.SucursalId == sucursalId.Value);
            else if (!alcance.AlcanceGlobalConsulta)
                q = q.Where(s => s.Almacen != null && s.Almacen.SucursalId.HasValue && alcance.SucursalesConsultaIds.Contains(s.Almacen.SucursalId.Value));
            if (almacenId.HasValue) q = q.Where(s => s.AlmacenId == almacenId.Value);
            if (productoId.HasValue) q = q.Where(s => s.ProductoId == productoId.Value);

            var grupos = await q
                .GroupBy(s => new { s.ProductoId, s.AlmacenId })
                .Select(g => new
                {
                    g.Key.ProductoId,
                    g.Key.AlmacenId,
                    Fisica = g.Sum(x => x.CantidadFisica),
                    Reservada = g.Sum(x => x.CantidadReservada),
                    Cuarentena = g.Sum(x => x.CantidadCuarentena),
                    Disponible = g.Sum(x => x.CantidadDisponible)
                })
                .ToListAsync();

            var pIds = grupos.Select(g => g.ProductoId).Distinct().ToList();
            var aIds = grupos.Select(g => g.AlmacenId).Distinct().ToList();

            var productos = await _context.Producto.AsNoTracking()
                .Where(p => pIds.Contains(p.Id))
                .Select(p => new
                {
                    p.Id,
                    p.SKU,
                    p.Nombre,
                    Categoria = p.CategoriaProducto!.Nombre,
                    p.StockMinimo,
                    p.StockMaximo,
                    p.PuntoReorden
                })
                .ToDictionaryAsync(p => p.Id);

            var almacenes = await _context.Almacen.AsNoTracking()
                .Where(a => aIds.Contains(a.Id))
                .ToDictionaryAsync(a => a.Id, a => a.Nombre);

            var lista = grupos
                .Where(g => productos.ContainsKey(g.ProductoId))
                .Select(g =>
                {
                    var p = productos[g.ProductoId];
                    return new ExistenciaDto(
                        g.ProductoId, p.SKU, p.Nombre, p.Categoria,
                        g.AlmacenId, almacenes.GetValueOrDefault(g.AlmacenId, ""),
                        g.Fisica, g.Reservada, g.Cuarentena, g.Disponible,
                        p.StockMinimo, p.StockMaximo, p.PuntoReorden,
                        CalcularEstado(g.Fisica, p.StockMinimo, p.StockMaximo, p.PuntoReorden));
                })
                .OrderBy(e => e.Producto).ThenBy(e => e.Almacen)
                .ToList();

            return soloAlertas ? lista.Where(e => e.Estado != "OPTIMO").ToList() : lista;
        }

        private static string CalcularEstado(int fisica, int minimo, int maximo, int reorden)
        {
            if (fisica <= 0) return "SIN_STOCK";
            if (minimo > 0 && fisica < minimo) return "BAJO_MINIMO";
            if (reorden > 0 && fisica <= reorden) return "REPOSICION";
            if (maximo > 0 && fisica > maximo) return "SOBRESTOCK";
            return "OPTIMO";
        }

        /// <summary>
        /// Saldo por ubicación y lote. Con porVencerDias devuelve solo los lotes que
        /// vencen dentro de ese plazo, ordenados por vencimiento (FEFO).
        /// </summary>
        public async Task<List<StockUbicacionDto>> ListarStockPorUbicacionAsync(
            int? almacenId = null, int? productoId = null, bool soloConStock = true, int? porVencerDias = null,
            int? sucursalId = null)
        {
            var alcance = await ResolverFiltroAlcanceAlmacenAsync(sucursalId, almacenId, operacion: false);
            var q = _context.StockUbicacion.AsNoTracking().Where(s => s.Habilitado);
            if (sucursalId.HasValue)
                q = q.Where(s => s.Almacen != null && s.Almacen.SucursalId == sucursalId.Value);
            else if (!alcance.AlcanceGlobalConsulta)
                q = q.Where(s => s.Almacen != null && s.Almacen.SucursalId.HasValue && alcance.SucursalesConsultaIds.Contains(s.Almacen.SucursalId.Value));
            if (almacenId.HasValue) q = q.Where(s => s.AlmacenId == almacenId.Value);
            if (productoId.HasValue) q = q.Where(s => s.ProductoId == productoId.Value);
            if (soloConStock || porVencerDias.HasValue) q = q.Where(s => s.CantidadFisica > 0);

            var hoy = HoyPeru();
            if (porVencerDias.HasValue)
            {
                var limite = hoy.AddDays(Math.Max(0, porVencerDias.Value));
                q = q.Where(s => s.Lote != null && s.Lote.FechaVencimiento <= limite)
                     .OrderBy(s => s.Lote!.FechaVencimiento);
            }
            else
            {
                q = q.OrderBy(s => s.Almacen!.Nombre).ThenBy(s => s.Producto!.Nombre)
                     .ThenBy(s => s.Lote!.FechaVencimiento);
            }

            var datos = await q.Select(s => new StockUbicacionDto(
                    s.Id,
                    s.ProductoId,
                    s.Producto!.SKU,
                    s.Producto!.Nombre,
                    s.AlmacenId,
                    s.UbicacionAnaquelId,
                    s.UbicacionAnaquel!.CodigoUbicacion,
                    s.UbicacionAnaquel!.ZonaAlmacen!.Nombre,
                    s.LoteId,
                    s.Lote!.CodigoLote,
                    (DateTime?)s.Lote!.FechaVencimiento,
                    s.CantidadFisica,
                    s.CantidadReservada,
                    s.CantidadCuarentena,
                    s.CantidadDisponible,
                    null))
                .ToListAsync();

            return datos
                .Select(d => d with
                {
                    DiasParaVencer = d.FechaVencimiento.HasValue
                        ? (int?)(d.FechaVencimiento.Value.Date - hoy).Days
                        : null
                })
                .ToList();
        }

        // =====================================================================
        // PO.03.05 / PO.03.06 Inventario físico, diferencias y mermas
        // =====================================================================

        /// <summary>
        /// Compara el conteo físico contra el sistema y regulariza la diferencia:
        /// faltante = SALIDA (merma), sobrante = ENTRADA. Deja rastro en Kardex.
        /// </summary>
        public async Task<RegularizacionDto> RegularizarDiferenciasAsync(RegularizarDiferenciaDto dto)
        {
            var motivo = dto.Motivo?.Trim().ToUpperInvariant() ?? string.Empty;
            if (motivo.Length == 0)
                throw new InvalidOperationException("El motivo es obligatorio.");
            if (dto.Items.Count == 0)
                throw new InvalidOperationException("No se enviaron ítems para regularizar.");

            var alcance = await ResolverFiltroAlcanceAlmacenAsync(dto.SucursalId, dto.AlmacenId, operacion: true);

            var estrategia = _context.Database.CreateExecutionStrategy();

            var (kardexIds, sinDiferencia) = await estrategia.ExecuteAsync(async () =>
            {
                _context.ChangeTracker.Clear();
                await using var transaccion = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

                Almacen? almacen = null;
                if (dto.AlmacenId.HasValue)
                {
                    almacen = await _context.Almacen.FirstOrDefaultAsync(a => a.Id == dto.AlmacenId.Value && a.Habilitado);
                }
                else if (dto.SucursalId.HasValue)
                {
                    almacen = await _context.Almacen.FirstOrDefaultAsync(a => a.Habilitado && a.Activo && a.SucursalId == dto.SucursalId.Value);
                }
                else if (!alcance.AlcanceGlobalOperacion)
                {
                    var permitidas = alcance.SucursalesOperacionIds;
                    almacen = await _context.Almacen.FirstOrDefaultAsync(
                        a => a.Habilitado && a.Activo && a.SucursalId.HasValue && permitidas.Contains(a.SucursalId.Value));
                }
                else
                {
                    almacen = await _context.Almacen.FirstOrDefaultAsync(a => a.Habilitado && a.Activo)
                              ?? await _context.Almacen.FirstOrDefaultAsync();
                }

                if (almacen is null)
                    throw new InvalidOperationException("No hay almacenes disponibles en la sucursal autorizada.");

                await _sucursalScope.ValidarOperacionAlmacenAsync(almacen.Id, dto.SucursalId);

                var ubicacionDefault = await _context.UbicacionAnaquel
                    .Include(u => u.ZonaAlmacen)
                    .FirstOrDefaultAsync(u => u.ZonaAlmacen!.AlmacenId == almacen.Id && u.Habilitado)
                    ?? throw new InvalidOperationException($"No hay ubicaciones registradas para el almacén {almacen.Nombre}.");

                var fecha = DateTime.UtcNow;
                var documento = $"AJUSTE-{motivo}-{fecha.AddHours(-5):yyyyMMdd}";
                var generados = new List<int>();
                var sinDif = 0;

                foreach (var item in dto.Items)
                {
                    StockUbicacion? stock = null;

                    if (item.StockUbicacionId > 0)
                    {
                        stock = await _context.StockUbicacion
                            .Include(s => s.Lote)
                            .Include(s => s.Producto)
                            .FirstOrDefaultAsync(s => s.Id == item.StockUbicacionId);

                        if (stock is not null)
                        {
                            await _sucursalScope.ValidarOperacionAlmacenAsync(stock.AlmacenId, dto.SucursalId);
                            if (dto.AlmacenId.HasValue && stock.AlmacenId != dto.AlmacenId.Value)
                                throw new AlcanceSucursalException(
                                    TipoErrorAlcanceSucursal.AccesoDenegado,
                                    "La ubicación de stock pertenece a otro almacén fuera del alcance indicado.");
                        }
                    }

                    if (stock is null && !string.IsNullOrWhiteSpace(item.Sku))
                    {
                        var skuNorm = item.Sku.Trim().ToUpperInvariant();
                        var loteNorm = (item.Lote ?? "").Trim().ToUpperInvariant();

                        var prod = await _context.Producto.FirstOrDefaultAsync(p => p.SKU.ToUpper() == skuNorm)
                                   ?? throw new InvalidOperationException($"No existe el producto con SKU {item.Sku}.");

                        var stockScopeQuery = _context.StockUbicacion
                            .Include(s => s.Lote)
                            .Where(s => s.ProductoId == prod.Id);

                        if (dto.AlmacenId.HasValue)
                            stockScopeQuery = stockScopeQuery.Where(s => s.AlmacenId == dto.AlmacenId.Value);
                        else if (dto.SucursalId.HasValue)
                            stockScopeQuery = stockScopeQuery.Where(s => s.Almacen != null && s.Almacen.SucursalId == dto.SucursalId.Value);
                        else if (!alcance.AlcanceGlobalOperacion)
                            stockScopeQuery = stockScopeQuery.Where(s => s.Almacen != null && s.Almacen.SucursalId.HasValue && alcance.SucursalesOperacionIds.Contains(s.Almacen.SucursalId.Value));

                        // 1. Buscar coincidencia por producto y lote dentro del alcance
                        if (!string.IsNullOrEmpty(loteNorm) && loteNorm != "S/L" && loteNorm != "AJUSTE")
                        {
                            stock = await stockScopeQuery
                                .FirstOrDefaultAsync(s => s.Lote != null && s.Lote.CodigoLote.ToUpper() == loteNorm);
                        }

                        // 2. Si no coincide el código exacto de lote, tomar la ubicación con mayor stock físico dentro del alcance
                        stock ??= await stockScopeQuery
                            .OrderByDescending(s => s.CantidadFisica)
                            .FirstOrDefaultAsync();

                        // 3. Si el producto tenía movimientos en Kardex pero aún no tenía fila en StockUbicacion, inicializarla
                        if (stock is null)
                        {
                            var codLote = string.IsNullOrEmpty(loteNorm) ? "L-2026" : loteNorm;
                            var lote = await _context.Lote.FirstOrDefaultAsync(l => l.ProductoId == prod.Id && l.CodigoLote == codLote);
                            if (lote is null)
                            {
                                lote = new Lote
                                {
                                    ProductoId = prod.Id,
                                    CodigoLote = codLote,
                                    FechaVencimiento = DateTime.UtcNow.AddMonths(6),
                                    EstadoCalidad = "Optimo"
                                };
                                _context.Lote.Add(lote);
                                await _context.SaveChangesAsync();
                            }

                            var ultimoSaldo = await _context.Kardex.AsNoTracking()
                                .Where(k => k.ProductoId == prod.Id && k.AlmacenId == almacen.Id)
                                .OrderByDescending(k => k.FechaTransaccion).ThenByDescending(k => k.Id)
                                .Select(k => (int?)k.SaldoFisico)
                                .FirstOrDefaultAsync() ?? 0;

                            stock = new StockUbicacion
                            {
                                AlmacenId = almacen.Id,
                                ProductoId = prod.Id,
                                UbicacionAnaquelId = ubicacionDefault.Id,
                                LoteId = lote.Id,
                                CantidadFisica = Math.Max(ultimoSaldo, item.CantidadContada),
                                CantidadDisponible = Math.Max(ultimoSaldo, item.CantidadContada)
                            };
                            _context.StockUbicacion.Add(stock);
                            await _context.SaveChangesAsync();
                        }
                    }

                    if (stock is null)
                        throw new InvalidOperationException("No se pudo identificar el producto para regularizar.");

                    await _sucursalScope.ValidarOperacionAlmacenAsync(stock.AlmacenId, dto.SucursalId);

                    var delta = item.CantidadContada - stock.CantidadFisica;
                    if (delta == 0) { sinDif++; continue; }

                    var faltante = delta < 0;
                    var kardex = await AplicarMovimientoAsync(
                        stock,
                        delta: delta,
                        aCuarentena: false,
                        costoEntrada: null,
                        tipoMovimiento: faltante ? "SALIDA" : "ENTRADA",
                        tipoOperacionSunat: faltante ? "10" : "99",
                        codigoValorizado: faltante ? "SALIDA_MERMA" : "ENTRADA_SOBRANTE",
                        documento: documento,
                        observacion: string.IsNullOrWhiteSpace(dto.Observaciones)
                            ? $"Diferencia de inventario ({motivo})"
                            : $"{motivo}: {dto.Observaciones.Trim()}",
                        fecha: fecha,
                        codigoLote: stock.Lote?.CodigoLote);

                    generados.Add(kardex.Id);
                }

                await transaccion.CommitAsync();
                return (generados, sinDif);
            });

            var movimientos = await ListarKardexPorIdsAsync(kardexIds);
            return new RegularizacionDto(movimientos.Count, sinDiferencia, movimientos);
        }

        // =====================================================================
        // Núcleo: aplica un movimiento al stock y deja el rastro en el Kardex
        // =====================================================================

        /// <summary>
        /// Debe llamarse dentro de una transacción. Si el StockUbicacion es nuevo,
        /// el llamador ya lo agregó al contexto.
        /// </summary>
        private async Task<Kardex> AplicarMovimientoAsync(
            StockUbicacion stock,
            int delta,
            bool aCuarentena,
            decimal? costoEntrada,
            string tipoMovimiento,
            string tipoOperacionSunat,
            string codigoValorizado,
            string documento,
            string observacion,
            DateTime fecha,
            string? codigoLote)
        {
            if (delta == 0)
                throw new InvalidOperationException("El movimiento debe tener una cantidad distinta de cero.");

            if (delta > 0)
            {
                stock.CantidadFisica += delta;
                if (aCuarentena) stock.CantidadCuarentena += delta;
                else stock.CantidadDisponible += delta;
            }
            else
            {
                var salida = -delta;
                if (stock.CantidadFisica < salida)
                    throw new InvalidOperationException(
                        $"Stock insuficiente en la ubicación (hay {stock.CantidadFisica}, se requiere {salida}).");

                stock.CantidadFisica -= salida;
                var deDisponible = Math.Min(stock.CantidadDisponible, salida);
                stock.CantidadDisponible -= deDisponible;
                var resto = salida - deDisponible;
                var deCuarentena = Math.Min(stock.CantidadCuarentena, resto);
                stock.CantidadCuarentena -= deCuarentena;
                resto -= deCuarentena;
                stock.CantidadReservada = Math.Max(0, stock.CantidadReservada - resto);
            }
            stock.FechaModificacion = fecha;
            await _context.SaveChangesAsync();   // persiste el stock para que la suma de abajo lo incluya

            var saldo = await _context.StockUbicacion.AsNoTracking()
                .Where(s => s.AlmacenId == stock.AlmacenId && s.ProductoId == stock.ProductoId)
                .SumAsync(s => (int?)s.CantidadFisica) ?? 0;

            var costoPrevio = await _context.Kardex.AsNoTracking()
                .Where(k => k.AlmacenId == stock.AlmacenId && k.ProductoId == stock.ProductoId)
                .OrderByDescending(k => k.FechaTransaccion).ThenByDescending(k => k.Id)
                .Select(k => (decimal?)k.CostoUnitario)
                .FirstOrDefaultAsync() ?? 0m;

            // Costo promedio ponderado en las entradas con costo; salidas y ajustes usan el vigente
            var costo = costoPrevio;
            if (delta > 0 && costoEntrada.HasValue)
            {
                var saldoPrevio = saldo - delta;
                costo = saldoPrevio <= 0
                    ? costoEntrada.Value
                    : Math.Round((saldoPrevio * costoPrevio + delta * costoEntrada.Value) / saldo, 4);
            }

            var alcanceActual = await _sucursalScope.ObtenerAlcanceActualAsync();
            var movimiento = new MovimientoInventario
            {
                ProductoId = stock.ProductoId,
                AlmacenId = stock.AlmacenId,
                LoteId = stock.LoteId,
                TipoMovimiento = tipoMovimiento,
                Cantidad = Math.Abs(delta),
                DocumentoReferencia = Truncar(documento, 100),
                FechaMovimiento = fecha,
                Observacion = Truncar(observacion, 255),
                FechaCreacion = DateTime.UtcNow,
                CreadoPorUsuarioId = alcanceActual.UsuarioId
            };

            var kardex = new Kardex
            {
                ProductoId = stock.ProductoId,
                AlmacenId = stock.AlmacenId,
                MovimientoInventario = movimiento,
                FechaTransaccion = fecha,
                TipoOperacionSunat = tipoOperacionSunat,
                CantidadEntrada = delta > 0 ? delta : 0,
                CantidadSalida = delta < 0 ? -delta : 0,
                SaldoFisico = saldo,
                CostoUnitario = costo,
                CostoTotal = Math.Round(saldo * costo, 4)
            };

            _context.MovimientoInventario.Add(movimiento);
            _context.Kardex.Add(kardex);
            await _context.SaveChangesAsync();

            _context.KardexValorizado.Add(new KardexValorizado
            {
                MovimientoInventarioId = movimiento.Id,
                ProductoId = stock.ProductoId,
                AlmacenId = stock.AlmacenId,
                Lote = codigoLote,
                FechaMovimiento = new DateTimeOffset(fecha, TimeSpan.Zero),
                TipoMovimientoCodigo = codigoValorizado,
                CantidadEntrada = delta > 0 ? delta : 0,
                CantidadSalida = delta < 0 ? -delta : 0,
                CostoUnitario = costo,
                ValorMovimiento = Math.Round(Math.Abs(delta) * costo, 2),
                CantidadSaldo = saldo,
                ValorSaldo = Math.Round(saldo * costo, 2)
            });
            await _context.SaveChangesAsync();

            return kardex;
        }


    }
}
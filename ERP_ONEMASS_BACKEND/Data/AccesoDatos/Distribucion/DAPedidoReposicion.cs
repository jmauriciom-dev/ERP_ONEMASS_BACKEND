using ERP_ONEMASS_BACKEND.Models.DTOs.Distribucion;
using ERP_ONEMASS_BACKEND.Models.Entidades.Distribucion;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Distribucion
{
    /// <summary>
    /// Pedido de reposición CEDI -> tienda (PO.01 - Etapa 5): registro, validación de stock,
    /// hoja de picking, recolección, empaque y verificación.
    /// El stock (StockUbicacion) solo se CONSULTA; no se modifica desde Distribución (es de PO.03).
    /// Estados: REGISTRADO -> STOCK_CONFIRMADO | COMPRA_REQUERIDA -> EN_PICKING -> EN_EMPAQUE -> POR_DESPACHAR
    /// </summary>
    public class DAPedidoReposicion
    {
        private readonly ApplicationDbContext _context;
        private readonly ISucursalScopeService? _sucursalScope;

        public DAPedidoReposicion(ApplicationDbContext context, ISucursalScopeService? sucursalScope = null)
        {
            _context = context;
            _sucursalScope = sucursalScope;
        }

        // ---------- Consultas ----------

        public async Task<List<PedidoReposicionListaDto>> ListarAsync(string? estado, int? sucursalId = null)
        {
            var consulta = _context.PedidoReposicion
                .AsNoTracking()
                .Where(p => p.Habilitado);

            if (_sucursalScope is not null)
            {
                if (sucursalId.HasValue)
                {
                    await _sucursalScope.ValidarConsultaSucursalAsync(sucursalId.Value);
                    consulta = consulta.Where(p =>
                        p.AlmacenOrigen.SucursalId == sucursalId.Value ||
                        p.AlmacenDestino.SucursalId == sucursalId.Value);
                }
                else
                {
                    var alcance = await _sucursalScope.ObtenerAlcanceActualAsync();
                    if (!alcance.AlcanceGlobalConsulta)
                    {
                        var permitidas = alcance.SucursalesConsultaIds;
                        consulta = consulta.Where(p =>
                            (p.AlmacenOrigen.SucursalId.HasValue && permitidas.Contains(p.AlmacenOrigen.SucursalId.Value)) ||
                            (p.AlmacenDestino.SucursalId.HasValue && permitidas.Contains(p.AlmacenDestino.SucursalId.Value)));
                    }
                }
            }
            else if (sucursalId.HasValue)
            {
                consulta = consulta.Where(p =>
                    p.AlmacenOrigen.SucursalId == sucursalId.Value ||
                    p.AlmacenDestino.SucursalId == sucursalId.Value);
            }

            if (!string.IsNullOrWhiteSpace(estado))
            {
                var e = estado.Trim().ToUpperInvariant();
                consulta = consulta.Where(p => p.Estado == e);
            }

            return await consulta
                .OrderByDescending(p => p.Id)
                .Select(p => new PedidoReposicionListaDto(
                    p.Id,
                    p.Numero,
                    p.AlmacenOrigen.Nombre,
                    p.AlmacenDestino.Nombre,
                    p.FechaPedido,
                    p.Prioridad,
                    p.Detalles.Count(),
                    p.Estado))
                .ToListAsync();
        }

        public async Task<PedidoReposicionDto?> ObtenerAsync(long id)
        {
            var meta = await _context.PedidoReposicion.AsNoTracking()
                .Where(p => p.Id == id && p.Habilitado)
                .Select(p => new { p.AlmacenOrigenId, p.AlmacenDestinoId })
                .FirstOrDefaultAsync();
            if (meta is null) return null;

            await ValidarAlcancePedidoConsultaAsync(meta.AlmacenOrigenId, meta.AlmacenDestinoId);

            return await _context.PedidoReposicion
                .AsNoTracking()
                .Where(p => p.Id == id && p.Habilitado)
                .Select(p => new PedidoReposicionDto(
                    p.Id,
                    p.Numero,
                    p.AlmacenOrigenId,
                    p.AlmacenOrigen.Nombre,
                    p.AlmacenDestinoId,
                    p.AlmacenDestino.Nombre,
                    p.Prioridad,
                    p.FechaPedido,
                    p.Observacion,
                    p.Estado,
                    p.ProgramacionTransporteId,
                    p.Detalles
                        .OrderBy(d => d.NumeroLinea)
                        .Select(d => new PedidoReposicionDetalleDto(
                            d.Id,
                            d.NumeroLinea,
                            d.ProductoId,
                            d.Producto.SKU,
                            d.Producto.Nombre,
                            d.CantidadSolicitada))
                        .ToList()))
                .FirstOrDefaultAsync();
        }

        // ---------- Registrar pedido de reposición ----------

        public async Task<PedidoReposicionDto> CrearAsync(PedidoReposicionGuardarDto dto)
        {
            if (dto.AlmacenOrigenId == dto.AlmacenDestinoId)
            {
                throw new InvalidOperationException("El origen y el destino no pueden ser el mismo almacén.");
            }

            var prioridad = dto.Prioridad.Trim().ToUpperInvariant();
            if (prioridad != PrioridadPedido.Normal && prioridad != PrioridadPedido.Urgente)
            {
                throw new InvalidOperationException("La prioridad debe ser NORMAL o URGENTE.");
            }

            var almacenes = new[] { dto.AlmacenOrigenId, dto.AlmacenDestinoId };
            var almacenesOk = await _context.Almacen.AsNoTracking()
                .CountAsync(a => almacenes.Contains(a.Id) && a.Activo);

            if (almacenesOk != 2)
            {
                throw new InvalidOperationException("El almacén de origen o el de destino no existe o está inactivo.");
            }

            if (_sucursalScope is not null)
                await _sucursalScope.ValidarOperacionAlmacenAsync(dto.AlmacenDestinoId);

            var productoIds = dto.Detalles.Select(d => d.ProductoId).ToList();
            if (dto.Detalles.Count == 0 || dto.Detalles.Any(d => d.Cantidad < 1 || d.Cantidad != decimal.Truncate(d.Cantidad)))
            {
                throw new InvalidOperationException("Cada producto debe tener una cantidad entera de unidades mayor que cero.");
            }
            if (productoIds.Distinct().Count() != productoIds.Count)
            {
                throw new InvalidOperationException("No repitas el mismo producto en el pedido.");
            }

            var productosOk = await _context.Producto.AsNoTracking()
                .CountAsync(p => productoIds.Contains(p.Id) && p.Activo && p.Habilitado
                    && p.TipoCatalogo == TipoSolicitudPedido.Material);

            if (productosOk != productoIds.Count)
            {
                throw new InvalidOperationException(
                    "Uno o más productos no existen, están inactivos o no son materiales distribuibles.");
            }

            var fecha = dto.FechaPedido == default ? DistribucionUtil.HoyPeru() : dto.FechaPedido;

            var pedido = new PedidoReposicion
            {
                Numero = await GenerarNumeroAsync(fecha.Year),
                AlmacenOrigenId = dto.AlmacenOrigenId,
                AlmacenDestinoId = dto.AlmacenDestinoId,
                Prioridad = prioridad,
                FechaPedido = fecha,
                Observacion = DistribucionUtil.Normalizar(dto.Observacion),
                Estado = EstadoPedidoReposicion.Registrado,
                Habilitado = true,
                FechaCreacion = DateTime.UtcNow
            };

            var linea = 1;
            foreach (var d in dto.Detalles)
            {
                pedido.Detalles.Add(new PedidoReposicionDetalle
                {
                    NumeroLinea = linea++,
                    ProductoId = d.ProductoId,
                    CantidadSolicitada = d.Cantidad
                });
            }

            _context.PedidoReposicion.Add(pedido);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                throw new InvalidOperationException(
                    "No se pudo guardar el pedido. Revisa los datos e inténtalo de nuevo.");
            }

            return (await ObtenerAsync(pedido.Id))!;
        }

        // ---------- Validar stock / ¿Hay stock? ----------

        public async Task<ValidacionStockDto?> ValidarStockAsync(long id)
        {
            var pedido = await _context.PedidoReposicion
                .Include(p => p.Detalles).ThenInclude(d => d.Producto)
                .AsSplitQuery()
                .FirstOrDefaultAsync(p => p.Id == id && p.Habilitado);

            if (pedido is null) return null;

            if (_sucursalScope is not null)
                await _sucursalScope.ValidarOperacionAlmacenAsync(pedido.AlmacenOrigenId);

            if (pedido.Estado != EstadoPedidoReposicion.Registrado
                && pedido.Estado != EstadoPedidoReposicion.CompraRequerida
                && pedido.Estado != EstadoPedidoReposicion.StockConfirmado)
            {
                throw new InvalidOperationException("El pedido ya avanzó y no se puede validar el stock de nuevo.");
            }

            var productoIds = pedido.Detalles.Select(d => d.ProductoId).ToList();

            // Saldo disponible del CEDI según StockUbicacion (módulo Inventario, solo consulta).
            var disponibles = await _context.StockUbicacion
                .AsNoTracking()
                .Where(s => s.AlmacenId == pedido.AlmacenOrigenId && productoIds.Contains(s.ProductoId))
                .GroupBy(s => s.ProductoId)
                .Select(g => new { ProductoId = g.Key, Disponible = g.Sum(x => x.CantidadDisponible) })
                .ToDictionaryAsync(x => x.ProductoId, x => x.Disponible);

            var lineas = pedido.Detalles
                .OrderBy(d => d.NumeroLinea)
                .Select(d =>
                {
                    decimal disponible = disponibles.GetValueOrDefault(d.ProductoId);
                    var faltante = Math.Max(0m, d.CantidadSolicitada - disponible);

                    return new StockLineaDto(
                        d.ProductoId,
                        d.Producto.Nombre,
                        d.CantidadSolicitada,
                        disponible,
                        faltante,
                        faltante == 0m);
                })
                .ToList();

            var hayStock = lineas.All(l => l.TieneStock);

            pedido.Estado = hayStock
                ? EstadoPedidoReposicion.StockConfirmado
                : EstadoPedidoReposicion.CompraRequerida;
            pedido.FechaModificacion = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return new ValidacionStockDto(pedido.Id, pedido.Numero, pedido.Estado, hayStock, lineas);
        }

        // ---------- Generar hoja de picking ----------

        public async Task<HojaPickingDto?> GenerarHojaPickingAsync(long id, GenerarHojaPickingDto dto)
        {
            var pedido = await _context.PedidoReposicion
                .Include(p => p.Detalles)
                .FirstOrDefaultAsync(p => p.Id == id && p.Habilitado);

            if (pedido is null) return null;

            if (_sucursalScope is not null)
                await _sucursalScope.ValidarOperacionAlmacenAsync(pedido.AlmacenOrigenId);

            if (pedido.Estado != EstadoPedidoReposicion.StockConfirmado)
            {
                throw new InvalidOperationException(
                    "Solo se genera la hoja de picking cuando el stock está confirmado (STOCK_CONFIRMADO).");
            }

            if (await _context.HojaPicking.AnyAsync(h => h.PedidoReposicionId == id))
            {
                throw new InvalidOperationException("El pedido ya tiene una hoja de picking.");
            }

            var productoIds = pedido.Detalles.Select(d => d.ProductoId).ToList();

            var stock = await _context.StockUbicacion
                .AsNoTracking()
                .Include(s => s.UbicacionAnaquel)
                .Where(s => s.AlmacenId == pedido.AlmacenOrigenId
                            && productoIds.Contains(s.ProductoId)
                            && s.CantidadDisponible > 0)
                .ToListAsync();

            // Asigna cada producto a las ubicaciones con stock (por código de ubicación).
            var asignaciones = new List<(int ProductoId, int UbicacionId, string Codigo, decimal Cantidad)>();

            foreach (var d in pedido.Detalles.OrderBy(x => x.NumeroLinea))
            {
                var pendiente = d.CantidadSolicitada;

                var ubicaciones = stock
                    .Where(s => s.ProductoId == d.ProductoId && s.UbicacionAnaquel != null)
                    .OrderBy(s => s.UbicacionAnaquel!.CodigoUbicacion, StringComparer.Ordinal);

                foreach (var s in ubicaciones)
                {
                    if (pendiente <= 0m) break;

                    decimal tomar = Math.Min(pendiente, (decimal)s.CantidadDisponible);
                    asignaciones.Add((s.ProductoId, s.UbicacionAnaquelId, s.UbicacionAnaquel!.CodigoUbicacion, tomar));
                    pendiente -= tomar;
                }

                if (pendiente > 0m)
                {
                    throw new InvalidOperationException(
                        "El stock cambió y ya no alcanza. Valida el stock del pedido de nuevo.");
                }
            }

            var hoja = new HojaPicking
            {
                Numero = await GenerarNumeroHojaAsync(DistribucionUtil.HoyPeru().Year),
                PedidoReposicionId = pedido.Id,
                Operario = dto.Operario.Trim(),
                Estado = EstadoHojaPicking.Generada,
                FechaGeneracion = DateTime.UtcNow,
                Habilitado = true,
                FechaCreacion = DateTime.UtcNow
            };

            // La numeración de líneas sigue la ruta de recorrido del almacén.
            var linea = 1;
            foreach (var a in asignaciones
                         .OrderBy(x => x.Codigo, StringComparer.Ordinal)
                         .ThenBy(x => x.ProductoId))
            {
                hoja.Detalles.Add(new HojaPickingDetalle
                {
                    NumeroLinea = linea++,
                    ProductoId = a.ProductoId,
                    UbicacionAnaquelId = a.UbicacionId,
                    CodigoUbicacion = a.Codigo,
                    CantidadSolicitada = a.Cantidad,
                    CantidadRecolectada = 0m
                });
            }

            _context.HojaPicking.Add(hoja);

            pedido.Estado = EstadoPedidoReposicion.EnPicking;
            pedido.FechaModificacion = DateTime.UtcNow;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                throw new InvalidOperationException(
                    "No se pudo generar la hoja de picking. Inténtalo de nuevo.");
            }

            return await ObtenerHojaPickingAsync(id);
        }

        public async Task<HojaPickingDto?> ObtenerHojaPickingAsync(long pedidoId)
        {
            var hoja = await _context.HojaPicking
                .AsNoTracking()
                .Include(h => h.Detalles).ThenInclude(d => d.Producto)
                .AsSplitQuery()
                .FirstOrDefaultAsync(h => h.PedidoReposicionId == pedidoId && h.Habilitado);

            if (hoja is null) return null;

            var pedidoMeta = await _context.PedidoReposicion.AsNoTracking()
                .Where(p => p.Id == pedidoId)
                .Select(p => new { p.AlmacenOrigenId, p.AlmacenDestinoId })
                .FirstOrDefaultAsync();
            if (pedidoMeta is not null)
                await ValidarAlcancePedidoConsultaAsync(pedidoMeta.AlmacenOrigenId, pedidoMeta.AlmacenDestinoId);

            var solicitado = hoja.Detalles.Sum(d => d.CantidadSolicitada);
            var recolectado = hoja.Detalles.Sum(d => d.CantidadRecolectada);
            var avance = solicitado == 0m ? 0m : Math.Round(recolectado / solicitado * 100m, 1);

            return new HojaPickingDto(
                hoja.Id,
                hoja.Numero,
                hoja.PedidoReposicionId,
                hoja.Operario,
                hoja.Estado,
                hoja.FechaGeneracion,
                hoja.FechaConfirmacion,
                avance,
                hoja.Detalles
                    .OrderBy(d => d.NumeroLinea)
                    .Select(d => new HojaPickingDetalleDto(
                        d.Id,
                        d.NumeroLinea,
                        d.ProductoId,
                        d.Producto.Nombre,
                        d.Producto.CodigoBarras,
                        d.CodigoUbicacion,
                        d.CantidadSolicitada,
                        d.CantidadRecolectada))
                    .ToList());
        }

        // ---------- Recolectar productos ----------

        public async Task<HojaPickingDto?> RegistrarRecoleccionAsync(long pedidoId, RecoleccionGuardarDto dto)
        {
            var hoja = await _context.HojaPicking
                .Include(h => h.Detalles)
                .FirstOrDefaultAsync(h => h.PedidoReposicionId == pedidoId && h.Habilitado);

            if (hoja is null) return null;

            if (_sucursalScope is not null)
            {
                var origId = await _context.PedidoReposicion.AsNoTracking()
                    .Where(p => p.Id == pedidoId).Select(p => p.AlmacenOrigenId).FirstOrDefaultAsync();
                if (origId > 0) await _sucursalScope.ValidarOperacionAlmacenAsync(origId);
            }

            if (hoja.Estado == EstadoHojaPicking.Completada)
            {
                throw new InvalidOperationException("La recolección ya fue confirmada.");
            }

            foreach (var linea in dto.Lineas)
            {
                var detalle = hoja.Detalles.FirstOrDefault(d => d.Id == linea.HojaPickingDetalleId);

                if (detalle is null)
                {
                    throw new InvalidOperationException(
                        $"La línea {linea.HojaPickingDetalleId} no pertenece a esta hoja de picking.");
                }

                if (linea.CantidadRecolectada > detalle.CantidadSolicitada)
                {
                    throw new InvalidOperationException(
                        $"No puedes recolectar más de lo solicitado (línea {detalle.NumeroLinea}).");
                }

                detalle.CantidadRecolectada = linea.CantidadRecolectada;
            }

            hoja.Estado = EstadoHojaPicking.EnRecoleccion;
            hoja.FechaModificacion = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return await ObtenerHojaPickingAsync(pedidoId);
        }

        public async Task<HojaPickingDto?> ConfirmarRecoleccionAsync(long pedidoId)
        {
            var pedido = await _context.PedidoReposicion
                .FirstOrDefaultAsync(p => p.Id == pedidoId && p.Habilitado);

            if (pedido is null) return null;

            if (_sucursalScope is not null)
                await _sucursalScope.ValidarOperacionAlmacenAsync(pedido.AlmacenOrigenId);

            var hoja = await _context.HojaPicking
                .Include(h => h.Detalles)
                .FirstOrDefaultAsync(h => h.PedidoReposicionId == pedidoId && h.Habilitado);

            if (hoja is null) return null;

            if (pedido.Estado != EstadoPedidoReposicion.EnPicking)
            {
                throw new InvalidOperationException("El pedido no está en picking.");
            }

            if (hoja.Detalles.Any(d => d.CantidadRecolectada != d.CantidadSolicitada))
            {
                throw new InvalidOperationException(
                    "Recolecta la cantidad solicitada de cada producto antes de confirmar.");
            }

            hoja.Estado = EstadoHojaPicking.Completada;
            hoja.FechaConfirmacion = DateTime.UtcNow;
            hoja.FechaModificacion = DateTime.UtcNow;

            pedido.Estado = EstadoPedidoReposicion.EnEmpaque;
            pedido.FechaModificacion = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return await ObtenerHojaPickingAsync(pedidoId);
        }

        // ---------- Empaquetar y verificar pedido ----------

        public async Task<EmpaquePedidoDto?> ObtenerEmpaqueAsync(long pedidoId)
        {
            var pedidoMeta = await _context.PedidoReposicion.AsNoTracking()
                .Where(p => p.Id == pedidoId && p.Habilitado)
                .Select(p => new { p.AlmacenOrigenId, p.AlmacenDestinoId })
                .FirstOrDefaultAsync();
            if (pedidoMeta is not null)
                await ValidarAlcancePedidoConsultaAsync(pedidoMeta.AlmacenOrigenId, pedidoMeta.AlmacenDestinoId);

            return await _context.EmpaquePedido
                .AsNoTracking()
                .Where(e => e.PedidoReposicionId == pedidoId && e.Habilitado)
                .Select(e => new EmpaquePedidoDto(
                    e.Id,
                    e.PedidoReposicionId,
                    e.TipoEmbalaje,
                    e.CantidadBultos,
                    e.PesoTotalKg,
                    e.FechaEmpaque,
                    e.Verificado,
                    e.FechaVerificacion))
                .FirstOrDefaultAsync();
        }

        public async Task<EmpaquePedidoDto?> RegistrarEmpaqueAsync(long pedidoId, EmpaqueGuardarDto dto)
        {
            var pedido = await _context.PedidoReposicion
                .FirstOrDefaultAsync(p => p.Id == pedidoId && p.Habilitado);

            if (pedido is null) return null;

            if (_sucursalScope is not null)
                await _sucursalScope.ValidarOperacionAlmacenAsync(pedido.AlmacenOrigenId);

            if (pedido.Estado != EstadoPedidoReposicion.EnEmpaque)
            {
                throw new InvalidOperationException(
                    "Solo se empaqueta un pedido con la recolección confirmada (EN_EMPAQUE).");
            }

            var peso = dto.PesoTotalKg
                ?? await _context.HojaPickingDetalle
                    .Where(d => d.HojaPicking.PedidoReposicionId == pedidoId)
                    .SumAsync(d => d.CantidadRecolectada * d.Producto.PesoKg);

            var empaque = await _context.EmpaquePedido
                .FirstOrDefaultAsync(e => e.PedidoReposicionId == pedidoId);

            if (empaque is not null && empaque.Verificado)
            {
                throw new InvalidOperationException("El empaque ya fue verificado.");
            }

            if (empaque is null)
            {
                empaque = new EmpaquePedido
                {
                    PedidoReposicionId = pedidoId,
                    Habilitado = true,
                    FechaCreacion = DateTime.UtcNow
                };
                _context.EmpaquePedido.Add(empaque);
            }
            else
            {
                empaque.FechaModificacion = DateTime.UtcNow;
            }

            empaque.TipoEmbalaje = dto.TipoEmbalaje.Trim();
            empaque.CantidadBultos = dto.CantidadBultos;
            empaque.PesoTotalKg = Math.Round(peso, 2);
            empaque.FechaEmpaque = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return await ObtenerEmpaqueAsync(pedidoId);
        }

        public async Task<EmpaquePedidoDto?> VerificarPedidoAsync(long pedidoId)
        {
            var pedido = await _context.PedidoReposicion
                .FirstOrDefaultAsync(p => p.Id == pedidoId && p.Habilitado);

            if (pedido is null) return null;

            if (_sucursalScope is not null)
                await _sucursalScope.ValidarOperacionAlmacenAsync(pedido.AlmacenOrigenId);

            var empaque = await _context.EmpaquePedido
                .FirstOrDefaultAsync(e => e.PedidoReposicionId == pedidoId);

            if (empaque is null)
            {
                throw new InvalidOperationException("Primero registra el empaque del pedido.");
            }

            if (pedido.Estado != EstadoPedidoReposicion.EnEmpaque || empaque.Verificado)
            {
                throw new InvalidOperationException("El pedido ya fue verificado.");
            }

            empaque.Verificado = true;
            empaque.FechaVerificacion = DateTime.UtcNow;
            empaque.FechaModificacion = DateTime.UtcNow;

            pedido.Estado = EstadoPedidoReposicion.PorDespachar;
            pedido.FechaModificacion = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return await ObtenerEmpaqueAsync(pedidoId);
        }

        // ---------- Auxiliares ----------

        private async Task<string> GenerarNumeroAsync(int anio)
        {
            var prefijo = $"PR-{anio}-";

            var ultimo = await _context.PedidoReposicion
                .AsNoTracking()
                .Where(p => p.Numero.StartsWith(prefijo))
                .OrderByDescending(p => p.Numero)
                .Select(p => p.Numero)
                .FirstOrDefaultAsync();

            return DistribucionUtil.SiguienteNumero(prefijo, ultimo);
        }

        private async Task<string> GenerarNumeroHojaAsync(int anio)
        {
            var prefijo = $"PK-{anio}-";

            var ultimo = await _context.HojaPicking
                .AsNoTracking()
                .Where(h => h.Numero.StartsWith(prefijo))
                .OrderByDescending(h => h.Numero)
                .Select(h => h.Numero)
                .FirstOrDefaultAsync();

            return DistribucionUtil.SiguienteNumero(prefijo, ultimo);
        }

        private async Task ValidarAlcancePedidoConsultaAsync(int almacenOrigenId, int almacenDestinoId)
        {
            if (_sucursalScope is null) return;
            try
            {
                await _sucursalScope.ValidarConsultaAlmacenAsync(almacenOrigenId);
            }
            catch (AlcanceSucursalException)
            {
                await _sucursalScope.ValidarConsultaAlmacenAsync(almacenDestinoId);
            }
        }
    }
}

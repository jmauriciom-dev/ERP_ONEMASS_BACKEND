using ERP_ONEMASS_BACKEND.Models.DTOs.Compras;
using ERP_ONEMASS_BACKEND.Models.Entidades.Compras;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Compras
{
    /// <summary>
    /// Consolidación, cotizaciones, cuadro comparativo y orden de compra (PO.01 - Etapa 2).
    /// Estados: ABIERTA -> COTIZADA -> SELECCIONADA -> ADJUDICADA -> CON_ORDEN_COMPRA
    /// (el rechazo del comité deja la solicitud ANULADA y libera las solicitudes de pedido).
    /// </summary>
    public class DASolicitudCotizacion
    {
        public const int MinimoProveedores = 3;

        private readonly ApplicationDbContext _context;
        private readonly DAOrdenCompra _daOrdenCompra;
        private readonly ISucursalScopeService? _sucursalScope;

        public DASolicitudCotizacion(
            ApplicationDbContext context,
            DAOrdenCompra daOrdenCompra,
            ISucursalScopeService? sucursalScope = null)
        {
            _context = context;
            _daOrdenCompra = daOrdenCompra;
            _sucursalScope = sucursalScope;
        }

        // ---------- Consultas ----------

        public async Task<List<SolicitudCotizacionListaDto>> ListarAsync(string? estado, int? sucursalId = null)
        {
            var consulta = _context.SolicitudCotizacion
                .AsNoTracking()
                .Where(s => s.Habilitado);

            if (_sucursalScope is not null)
            {
                if (sucursalId.HasValue)
                {
                    await _sucursalScope.ValidarConsultaSucursalAsync(sucursalId.Value);
                    consulta = consulta.Where(s =>
                        s.Solicitudes.Any(b => b.SolicitudPedido.SucursalId == sucursalId.Value));
                }
                else
                {
                    var alcance = await _sucursalScope.ObtenerAlcanceActualAsync();
                    if (!alcance.AlcanceGlobalConsulta)
                    {
                        var permitidas = alcance.SucursalesConsultaIds;
                        consulta = consulta.Where(s =>
                            s.Solicitudes.Any(b => b.SolicitudPedido.SucursalId.HasValue && permitidas.Contains(b.SolicitudPedido.SucursalId.Value)) &&
                            s.Solicitudes.All(b => b.SolicitudPedido.SucursalId.HasValue && permitidas.Contains(b.SolicitudPedido.SucursalId.Value)));
                    }
                }
            }
            else if (sucursalId.HasValue)
            {
                consulta = consulta.Where(s =>
                    s.Solicitudes.Any(b => b.SolicitudPedido.SucursalId == sucursalId.Value));
            }

            if (!string.IsNullOrWhiteSpace(estado))
            {
                var e = estado.Trim().ToUpperInvariant();
                consulta = consulta.Where(s => s.Estado == e);
            }

            return await consulta
                .OrderByDescending(s => s.Id)
                .Select(s => new SolicitudCotizacionListaDto(
                    s.Id,
                    s.Numero,
                    s.FechaSolicitud,
                    s.FechaLimiteRespuesta,
                    s.Estado,
                    s.Solicitudes.Count(),
                    s.Proveedores.Count(),
                    s.Cotizaciones.Count(c => c.Estado != EstadoCotizacion.Descartada)))
                .ToListAsync();
        }

        public async Task<SolicitudCotizacionDto?> ObtenerAsync(long id)
        {
            var s = await _context.SolicitudCotizacion
                .AsNoTracking()
                .Include(x => x.Items)
                .Include(x => x.Solicitudes).ThenInclude(b => b.SolicitudPedido)
                .Include(x => x.Proveedores).ThenInclude(p => p.Proveedor)
                .Include(x => x.Cotizaciones).ThenInclude(c => c.Proveedor)
                .AsSplitQuery()
                .FirstOrDefaultAsync(x => x.Id == id && x.Habilitado);

            if (s is null) return null;

            await ValidarAlcanceSolicitudAsync(s, operacion: false);

            var activas = s.Cotizaciones
                .Where(c => c.Estado != EstadoCotizacion.Descartada)
                .ToList();

            return new SolicitudCotizacionDto(
                s.Id,
                s.Numero,
                s.FechaSolicitud,
                s.FechaLimiteRespuesta,
                s.Estado,
                s.Observacion,
                s.JustificacionSeleccion,
                s.FechaSeleccion,
                s.FechaAprobacionComite,
                s.MotivoRechazoComite,
                s.OrdenCompraId,
                s.Solicitudes.Select(b => b.SolicitudPedido.Numero).OrderBy(n => n).ToList(),
                s.Items.OrderBy(i => i.NumeroLinea)
                    .Select(i => new SolicitudCotizacionItemDto(
                        i.Id, i.NumeroLinea, i.ProductoId, i.Descripcion, i.Unidad, i.CantidadTotal))
                    .ToList(),
                s.Proveedores
                    .Select(p => new SolicitudCotizacionProveedorDto(
                        p.ProveedorId,
                        p.Proveedor.RazonSocial,
                        p.Proveedor.Ruc,
                        activas.Any(c => c.ProveedorId == p.ProveedorId)))
                    .ToList(),
                activas.OrderBy(c => c.Total)
                    .Select(c => new CotizacionResumenDto(
                        c.Id,
                        c.ProveedorId,
                        c.Proveedor.RazonSocial,
                        c.FechaCotizacion,
                        c.PlazoEntregaDias,
                        c.MonedaCodigo,
                        c.Total,
                        c.Estado))
                    .ToList());
        }

        // Cuadro comparativo: precios por ítem y proveedor, con el menor total marcado.
        public async Task<ComparativoDto?> ObtenerComparativoAsync(long id)
        {
            var s = await _context.SolicitudCotizacion
                .AsNoTracking()
                .Include(x => x.Items)
                .Include(x => x.Solicitudes).ThenInclude(b => b.SolicitudPedido)
                .Include(x => x.Cotizaciones).ThenInclude(c => c.Proveedor)
                .Include(x => x.Cotizaciones).ThenInclude(c => c.Detalles)
                .AsSplitQuery()
                .FirstOrDefaultAsync(x => x.Id == id && x.Habilitado);

            if (s is null) return null;

            await ValidarAlcanceSolicitudAsync(s, operacion: false);

            var cotizaciones = s.Cotizaciones
                .Where(c => c.Estado != EstadoCotizacion.Descartada)
                .OrderBy(c => c.Total)
                .ToList();

            var menor = cotizaciones.Count > 0 ? cotizaciones.Min(c => c.Total) : 0m;

            var columnas = cotizaciones
                .Select(c => new ComparativoColumnaDto(
                    c.Id,
                    c.ProveedorId,
                    c.Proveedor.RazonSocial,
                    c.PlazoEntregaDias,
                    c.MonedaCodigo,
                    c.Total,
                    c.Total == menor,
                    c.Estado))
                .ToList();

            var filas = s.Items
                .OrderBy(i => i.NumeroLinea)
                .Select(i => new ComparativoFilaDto(
                    i.Id,
                    i.Descripcion,
                    i.Unidad,
                    i.CantidadTotal,
                    cotizaciones.Select(c =>
                    {
                        var d = c.Detalles.FirstOrDefault(x => x.SolicitudCotizacionItemId == i.Id);
                        return new ComparativoPrecioDto(c.Id, d?.PrecioUnitario ?? 0m, d?.Importe ?? 0m);
                    }).ToList()))
                .ToList();

            return new ComparativoDto(s.Id, s.Numero, s.Estado, columnas, filas);
        }

        // ---------- Consolidar solicitudes y solicitar cotizaciones ----------

        public async Task<SolicitudCotizacionDto> ConsolidarAsync(ConsolidarSolicitudesDto dto, int? actorId = null)
        {
            var solicitudIds = dto.SolicitudPedidoIds.Distinct().ToList();
            var proveedorIds = dto.ProveedorIds.Distinct().ToList();

            if (solicitudIds.Count == 0)
            {
                throw new InvalidOperationException("Selecciona al menos una solicitud aprobada.");
            }

            if (proveedorIds.Count < MinimoProveedores)
            {
                throw new InvalidOperationException(
                    $"Selecciona mínimo {MinimoProveedores} proveedores (control interno y auditoría).");
            }

            var hoy = ComprasUtil.HoyPeru();
            var fechaLimite = dto.FechaLimiteRespuesta ?? hoy.AddDays(3);

            if (fechaLimite < hoy)
            {
                throw new InvalidOperationException("La fecha límite no puede ser anterior a hoy.");
            }

            var solicitudes = await _context.SolicitudPedido
                .Include(s => s.Detalles)
                .Where(s => solicitudIds.Contains(s.Id) && s.Habilitado)
                .ToListAsync();

            if (solicitudes.Count != solicitudIds.Count)
            {
                throw new InvalidOperationException("Una o más solicitudes de pedido no existen.");
            }

            var noAprobadas = solicitudes
                .Where(s => s.Estado != EstadoSolicitudPedido.Aprobada)
                .Select(s => s.Numero)
                .ToList();

            if (noAprobadas.Count > 0)
            {
                throw new InvalidOperationException(
                    $"Solo se pueden consolidar solicitudes APROBADAS. No cumplen: {string.Join(", ", noAprobadas)}.");
            }

            if (solicitudes.Select(s => s.Tipo).Distinct().Count() > 1)
            {
                throw new InvalidOperationException(
                    "No mezcles solicitudes de materiales, activos y servicios en la misma consolidación.");
            }

            if (solicitudes.Select(s => s.SucursalId).Distinct().Count() > 1)
            {
                throw new InvalidOperationException(
                    "Consolida por separado las solicitudes de cada sucursal.");
            }

            if (solicitudes[0].Tipo != TipoSolicitudPedido.Servicio && solicitudes[0].SucursalId is null)
            {
                throw new InvalidOperationException(
                    "Asigna una sucursal a las solicitudes de materiales o activos antes de cotizar.");
            }

            if (_sucursalScope is not null)
            {
                foreach (var solPedido in solicitudes)
                {
                    if (solPedido.SucursalId.HasValue)
                    {
                        await _sucursalScope.ValidarOperacionSucursalAsync(solPedido.SucursalId.Value);
                    }
                    else
                    {
                        var alc = await _sucursalScope.ObtenerAlcanceActualAsync();
                        if (!alc.AlcanceGlobalOperacion)
                        {
                            throw new AlcanceSucursalException(
                                TipoErrorAlcanceSucursal.AccesoDenegado,
                                "No tiene alcance para consolidar solicitudes sin sucursal asignada.");
                        }
                    }
                }
            }

            var proveedoresOk = await _context.Proveedor
                .AsNoTracking()
                .CountAsync(p => proveedorIds.Contains(p.ProveedorId) && p.Habilitado);

            if (proveedoresOk != proveedorIds.Count)
            {
                throw new InvalidOperationException("Uno o más proveedores no existen o están inhabilitados.");
            }

            var solicitud = new SolicitudCotizacion
            {
                Numero = await GenerarNumeroAsync(hoy.Year),
                FechaSolicitud = hoy,
                FechaLimiteRespuesta = fechaLimite,
                Estado = EstadoSolicitudCotizacion.Abierta,
                Observacion = ComprasUtil.Normalizar(dto.Observacion),
                Habilitado = true,
                FechaCreacion = DateTime.UtcNow,
                CreadoPorUsuarioId = actorId
            };

            // Consolidar: suma las cantidades por producto (o por descripción en los servicios).
            var grupos = solicitudes
                .SelectMany(s => s.Detalles)
                .GroupBy(d => d.ProductoId is not null
                    ? $"P{d.ProductoId}"
                    : $"S|{d.Descripcion.Trim().ToUpperInvariant()}|{d.Unidad.ToUpperInvariant()}")
                .ToList();

            var linea = 1;
            foreach (var grupo in grupos)
            {
                var primero = grupo.First();

                solicitud.Items.Add(new SolicitudCotizacionItem
                {
                    NumeroLinea = linea++,
                    ProductoId = primero.ProductoId,
                    Descripcion = primero.Descripcion,
                    Unidad = primero.Unidad,
                    CantidadTotal = grupo.Sum(x => x.Cantidad)
                });
            }

            foreach (var s in solicitudes)
            {
                solicitud.Solicitudes.Add(new SolicitudCotizacionSolicitud { SolicitudPedidoId = s.Id });
                s.Estado = EstadoSolicitudPedido.EnCotizacion;
                s.FechaModificacion = DateTime.UtcNow;
            }

            foreach (var proveedorId in proveedorIds)
            {
                solicitud.Proveedores.Add(new SolicitudCotizacionProveedor { ProveedorId = proveedorId });
            }

            _context.SolicitudCotizacion.Add(solicitud);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                throw new InvalidOperationException(
                    "No se pudo consolidar. Otra persona pudo modificar las solicitudes; inténtalo de nuevo.");
            }

            return (await ObtenerAsync(solicitud.Id))!;
        }

        // ---------- Registrar la cotización de un proveedor ----------

        public async Task<SolicitudCotizacionDto?> RegistrarCotizacionAsync(
            long id, int proveedorId, RegistrarCotizacionDto dto)
        {
            var solicitud = await _context.SolicitudCotizacion
                .Include(s => s.Items)
                .Include(s => s.Solicitudes).ThenInclude(b => b.SolicitudPedido)
                .Include(s => s.Proveedores)
                .Include(s => s.Cotizaciones)
                .AsSplitQuery()
                .FirstOrDefaultAsync(s => s.Id == id && s.Habilitado);

            if (solicitud is null) return null;

            await ValidarAlcanceSolicitudAsync(solicitud, operacion: true);

            if (solicitud.Estado != EstadoSolicitudCotizacion.Abierta
                && solicitud.Estado != EstadoSolicitudCotizacion.Cotizada)
            {
                throw new InvalidOperationException(
                    "Solo se pueden registrar cotizaciones mientras la solicitud esté ABIERTA o COTIZADA.");
            }

            if (!solicitud.Proveedores.Any(p => p.ProveedorId == proveedorId))
            {
                throw new InvalidOperationException("El proveedor no fue invitado a cotizar en esta solicitud.");
            }

            var moneda = dto.MonedaCodigo.Trim().ToUpperInvariant();

            var monedaOk = await _context.Moneda.AsNoTracking()
                .AnyAsync(m => m.MonedaCodigo == moneda && m.Habilitada);

            if (!monedaOk)
            {
                throw new InvalidOperationException("La moneda no existe o está inhabilitada.");
            }

            var otras = solicitud.Cotizaciones
                .Where(c => c.ProveedorId != proveedorId && c.Estado != EstadoCotizacion.Descartada)
                .ToList();

            if (otras.Any(c => c.MonedaCodigo != moneda))
            {
                throw new InvalidOperationException(
                    "Todas las cotizaciones de una misma solicitud deben estar en la misma moneda.");
            }

            // Debe cotizar todos los ítems, una sola vez cada uno.
            var itemIds = solicitud.Items.Select(i => i.Id).ToHashSet();
            var enviados = dto.Items.Select(i => i.SolicitudCotizacionItemId).ToList();

            if (enviados.Count != itemIds.Count
                || enviados.Distinct().Count() != itemIds.Count
                || enviados.Any(x => !itemIds.Contains(x)))
            {
                throw new InvalidOperationException(
                    "Debes cotizar todos los ítems de la solicitud, una sola vez cada uno.");
            }

            var detalles = dto.Items
                .Select(i =>
                {
                    var item = solicitud.Items.First(x => x.Id == i.SolicitudCotizacionItemId);

                    return new CotizacionDetalle
                    {
                        SolicitudCotizacionItemId = item.Id,
                        PrecioUnitario = i.PrecioUnitario,
                        Importe = Math.Round(item.CantidadTotal * i.PrecioUnitario, 2)
                    };
                })
                .ToList();

            var estrategia = _context.Database.CreateExecutionStrategy();
            var intentos = 0;
            await estrategia.ExecuteAsync(async () =>
            {
                if (++intentos > 1)
                    throw new InvalidOperationException("Se interrumpió la conexión. Comprueba si se registró la cotización antes de reintentar.");

                await using var transaccion = await _context.Database.BeginTransactionAsync();
                try
                {
                    var cotizacion = solicitud.Cotizaciones.FirstOrDefault(c => c.ProveedorId == proveedorId);

                    if (cotizacion is null)
                    {
                        cotizacion = new Cotizacion
                        {
                            SolicitudCotizacionId = solicitud.Id,
                            ProveedorId = proveedorId,
                            Habilitado = true,
                            FechaCreacion = DateTime.UtcNow
                        };
                        _context.Cotizacion.Add(cotizacion);
                    }
                    else
                    {
                        // El proveedor corrige su cotización: se reemplazan sus precios.
                        await _context.CotizacionDetalle
                            .Where(d => d.CotizacionId == cotizacion.Id)
                            .ExecuteDeleteAsync();

                        cotizacion.FechaModificacion = DateTime.UtcNow;
                    }

                    cotizacion.FechaCotizacion = ComprasUtil.HoyPeru();
                    cotizacion.PlazoEntregaDias = dto.PlazoEntregaDias;
                    cotizacion.MonedaCodigo = moneda;
                    cotizacion.Total = detalles.Sum(d => d.Importe);
                    cotizacion.Estado = EstadoCotizacion.Registrada;

                    foreach (var d in detalles)
                    {
                        cotizacion.Detalles.Add(d);
                    }

                    await _context.SaveChangesAsync();

                    // Con 3 o más cotizaciones registradas, la solicitud pasa a COTIZADA.
                    var registradas = await _context.Cotizacion.CountAsync(c =>
                        c.SolicitudCotizacionId == solicitud.Id && c.Estado == EstadoCotizacion.Registrada);

                    var nuevoEstado = registradas >= MinimoProveedores
                        ? EstadoSolicitudCotizacion.Cotizada
                        : EstadoSolicitudCotizacion.Abierta;

                    if (solicitud.Estado != nuevoEstado)
                    {
                        solicitud.Estado = nuevoEstado;
                        solicitud.FechaModificacion = DateTime.UtcNow;
                        await _context.SaveChangesAsync();
                    }

                    await transaccion.CommitAsync();
                }
                catch (DbUpdateException)
                {
                    await transaccion.RollbackAsync();
                    throw new InvalidOperationException(
                        "No se pudo registrar la cotización. Revisa los datos e inténtalo de nuevo.");
                }
            });

            return await ObtenerAsync(id);
        }

        // ---------- Selección del proveedor y decisión del comité ----------

        public async Task<SolicitudCotizacionDto?> SeleccionarAsync(long id, SeleccionarCotizacionDto dto, int? actorId = null)
        {
            var solicitud = await _context.SolicitudCotizacion
                .Include(s => s.Solicitudes).ThenInclude(b => b.SolicitudPedido)
                .Include(s => s.Cotizaciones)
                .AsSplitQuery()
                .FirstOrDefaultAsync(s => s.Id == id && s.Habilitado);

            if (solicitud is null) return null;

            await ValidarAlcanceSolicitudAsync(solicitud, operacion: true);

            if (solicitud.Estado != EstadoSolicitudCotizacion.Cotizada)
            {
                throw new InvalidOperationException(
                    $"Solo se puede seleccionar proveedor cuando la solicitud está COTIZADA (mínimo {MinimoProveedores} cotizaciones).");
            }

            var registradas = solicitud.Cotizaciones
                .Where(c => c.Estado == EstadoCotizacion.Registrada)
                .ToList();

            var elegida = registradas.FirstOrDefault(c => c.Id == dto.CotizacionId);

            if (elegida is null)
            {
                throw new InvalidOperationException("La cotización no pertenece a esta solicitud.");
            }

            var menor = registradas.Min(c => c.Total);
            var noEsLaMasBarata = elegida.Total > menor;

            if (noEsLaMasBarata
                && (string.IsNullOrWhiteSpace(dto.Justificacion) || dto.Justificacion.Trim().Length < 10))
            {
                throw new InvalidOperationException(
                    "El proveedor elegido no es el de menor precio: la justificación es obligatoria (mínimo 10 caracteres).");
            }

            elegida.Estado = EstadoCotizacion.Seleccionada;
            elegida.FechaModificacion = DateTime.UtcNow;

            solicitud.Estado = EstadoSolicitudCotizacion.Seleccionada;
            solicitud.JustificacionSeleccion = noEsLaMasBarata ? dto.Justificacion!.Trim() : null;
            solicitud.FechaSeleccion = DateTime.UtcNow;
            solicitud.FechaModificacion = DateTime.UtcNow;
            solicitud.ModificadoPorUsuarioId = actorId;

            await _context.SaveChangesAsync();
            return await ObtenerAsync(id);
        }

        public async Task<SolicitudCotizacionDto?> AprobarComiteAsync(long id, int? actorId = null)
        {
            var solicitud = await _context.SolicitudCotizacion
                .Include(s => s.Solicitudes).ThenInclude(b => b.SolicitudPedido)
                .AsSplitQuery()
                .FirstOrDefaultAsync(s => s.Id == id && s.Habilitado);

            if (solicitud is null) return null;

            await ValidarAlcanceSolicitudAsync(solicitud, operacion: true);

            if (solicitud.Estado != EstadoSolicitudCotizacion.Seleccionada)
            {
                throw new InvalidOperationException(
                    "El comité solo puede aprobar una solicitud con proveedor SELECCIONADO.");
            }

            solicitud.Estado = EstadoSolicitudCotizacion.Adjudicada;
            solicitud.FechaAprobacionComite = DateTime.UtcNow;
            solicitud.MotivoRechazoComite = null;
            solicitud.FechaModificacion = DateTime.UtcNow;
            solicitud.ModificadoPorUsuarioId = actorId;

            await _context.SaveChangesAsync();
            return await ObtenerAsync(id);
        }

        // Si el comité rechaza: se anula esta solicitud y las solicitudes de pedido
        // vuelven a APROBADA para poder consolidarlas de nuevo y cotizar otra vez.
        public async Task<SolicitudCotizacionDto?> RechazarComiteAsync(long id, string motivo, int? actorId = null)
        {
            var solicitud = await _context.SolicitudCotizacion
                .Include(s => s.Solicitudes)
                .ThenInclude(x => x.SolicitudPedido)
                .Include(s => s.Cotizaciones)
                .AsSplitQuery()
                .FirstOrDefaultAsync(s => s.Id == id && s.Habilitado);

            if (solicitud is null) return null;

            await ValidarAlcanceSolicitudAsync(solicitud, operacion: true);

            if (solicitud.Estado != EstadoSolicitudCotizacion.Seleccionada)
            {
                throw new InvalidOperationException(
                    "El comité solo puede rechazar una solicitud con proveedor SELECCIONADO.");
            }

            solicitud.Estado = EstadoSolicitudCotizacion.Anulada;
            solicitud.MotivoRechazoComite = motivo.Trim();
            solicitud.FechaModificacion = DateTime.UtcNow;
            solicitud.ModificadoPorUsuarioId = actorId;

            foreach (var c in solicitud.Cotizaciones)
            {
                c.Estado = EstadoCotizacion.Descartada;
                c.FechaModificacion = DateTime.UtcNow;
            }

            var pedidoIds = solicitud.Solicitudes.Select(b => b.SolicitudPedidoId).ToList();

            var pedidos = await _context.SolicitudPedido
                .Where(s => pedidoIds.Contains(s.Id) && s.Estado == EstadoSolicitudPedido.EnCotizacion)
                .ToListAsync();

            foreach (var p in pedidos)
            {
                p.Estado = EstadoSolicitudPedido.Aprobada;
                p.FechaModificacion = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();
            return await ObtenerAsync(id);
        }

        // ---------- Orden de compra desde la cotización ganadora ----------

        public async Task<OrdenCompraDto?> GenerarOrdenCompraAsync(long id, GenerarOrdenCompraDto dto, int? actorId = null)
        {
            var solicitud = await _context.SolicitudCotizacion
                .Include(s => s.Items)
                .Include(s => s.Solicitudes).ThenInclude(x => x.SolicitudPedido)
                .Include(s => s.Cotizaciones).ThenInclude(c => c.Detalles)
                .AsSplitQuery()
                .FirstOrDefaultAsync(s => s.Id == id && s.Habilitado);

            if (solicitud is null) return null;

            await ValidarAlcanceSolicitudAsync(solicitud, operacion: true);

            if (solicitud.Estado != EstadoSolicitudCotizacion.Adjudicada
                && solicitud.Estado != EstadoSolicitudCotizacion.ConOrdenCompra)
            {
                throw new InvalidOperationException(
                    "Solo se puede generar la orden de compra cuando el comité aprobó al proveedor (estado ADJUDICADA).");
            }

            var ganadora = solicitud.Cotizaciones
                .FirstOrDefault(c => c.Estado == EstadoCotizacion.Seleccionada);

            if (ganadora is null)
            {
                throw new InvalidOperationException("No hay una cotización ganadora seleccionada.");
            }

            var sucursalesOrigen = solicitud.Solicitudes
                .Select(x => x.SolicitudPedido.SucursalId).Distinct().ToList();
            if (sucursalesOrigen.Count == 0)
                throw new InvalidOperationException(
                    "La cotización no tiene solicitudes de pedido de origen.");
            if (sucursalesOrigen.Count != 1)
                throw new InvalidOperationException(
                    "La cotización reúne pedidos de distintas sucursales. Separa las órdenes antes de continuar.");

            var sucursalDestinoId = sucursalesOrigen[0];
            if (solicitud.Solicitudes.First().SolicitudPedido.Tipo != TipoSolicitudPedido.Servicio
                && sucursalDestinoId is null)
                throw new InvalidOperationException(
                    "Las solicitudes de esta cotización no tienen sucursal. Asígnalas antes de generar la orden.");

            decimal tipoCambio;
            if (ganadora.MonedaCodigo == "PEN")
            {
                tipoCambio = 1m;
            }
            else if (dto.TipoCambio is not null)
            {
                tipoCambio = dto.TipoCambio.Value;
            }
            else
            {
                throw new InvalidOperationException(
                    "Indica el tipo de cambio: la cotización ganadora está en moneda extranjera.");
            }

            var hoy = ComprasUtil.HoyPeru();

            var guardar = new OrdenCompraGuardarDto
            {
                TipoCompra = solicitud.Solicitudes.First().SolicitudPedido.Tipo,
                SucursalId = sucursalDestinoId,
                SolicitudCotizacionId = id,
                ProveedorId = ganadora.ProveedorId,
                CondicionPagoId = dto.CondicionPagoId,
                MonedaCodigo = ganadora.MonedaCodigo,
                TipoCambio = tipoCambio,
                FechaEmision = hoy,
                FechaEntregaEsperada = dto.FechaEntregaEsperada ?? hoy.AddDays(ganadora.PlazoEntregaDias),
                Observacion = ComprasUtil.Normalizar(dto.Observacion) ?? $"Generada desde {solicitud.Numero}",
                Detalles = solicitud.Items
                    .OrderBy(i => i.NumeroLinea)
                    .Select(i => new OrdenCompraDetalleGuardarDto
                    {
                        ProductoId = i.ProductoId,
                        SolicitudCotizacionItemId = i.Id,
                        Descripcion = i.Descripcion,
                        Unidad = i.Unidad,
                        CantidadOrdenada = i.CantidadTotal,
                        PrecioUnitario = ganadora.Detalles
                            .First(d => d.SolicitudCotizacionItemId == i.Id).PrecioUnitario,
                        PorcentajeDescuento = 0m,
                        PorcentajeImpuesto = 18m
                    })
                    .ToList()
            };

            var estrategia = _context.Database.CreateExecutionStrategy();
            var intentos = 0;
            return await estrategia.ExecuteAsync(async () =>
            {
                if (++intentos > 1)
                    throw new InvalidOperationException("Se interrumpió la conexión. Comprueba si se generó la orden antes de reintentar.");

                await using var transaccion = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                try
                {
                    var estadoActual = await _context.SolicitudCotizacion.AsNoTracking()
                        .Where(s => s.Id == id).Select(s => s.Estado).FirstAsync();
                    if (estadoActual != EstadoSolicitudCotizacion.Adjudicada
                        && estadoActual != EstadoSolicitudCotizacion.ConOrdenCompra)
                        throw new InvalidOperationException("La solicitud de cotización ya no permite generar órdenes.");

                    var previas = await _context.OrdenCompra.AsNoTracking().Include(o => o.Detalles)
                        .Where(o => (o.SolicitudCotizacionId == id || o.Id == solicitud.OrdenCompraId)
                                    && o.Estado != EstadoOC.Anulada)
                        .ToListAsync();
                    if (dto.Lineas is not null
                        && dto.Lineas.Select(x => x.SolicitudCotizacionItemId).Distinct().Count() != dto.Lineas.Count)
                        throw new InvalidOperationException("No repitas un ítem en la orden parcial.");
                    var seleccionadas = dto.Lineas?.ToDictionary(x => x.SolicitudCotizacionItemId, x => x.Cantidad);
                    if (seleccionadas is not null && (seleccionadas.Count == 0
                        || seleccionadas.Keys.Any(itemId => solicitud.Items.All(i => i.Id != itemId))))
                        throw new InvalidOperationException("Selecciona líneas válidas de la solicitud de cotización.");

                    var nuevas = new List<OrdenCompraDetalleGuardarDto>();
                    var pendienteTotal = false;
                    foreach (var item in solicitud.Items.OrderBy(i => i.NumeroLinea))
                    {
                        var comprado = previas.SelectMany(o => o.Detalles)
                            .Where(d => d.SolicitudCotizacionItemId == item.Id
                                || (d.SolicitudCotizacionItemId is null
                                    && (item.ProductoId is not null && d.ProductoId == item.ProductoId
                                        || item.ProductoId is null && d.Descripcion == item.Descripcion)))
                            .Sum(d => d.CantidadOrdenada);
                        var saldo = item.CantidadTotal - comprado;
                        if (saldo < 0) throw new InvalidOperationException("Las órdenes existentes exceden la cantidad solicitada.");
                        var cantidad = seleccionadas is null ? saldo : seleccionadas.GetValueOrDefault(item.Id);
                        if (cantidad != decimal.Truncate(cantidad))
                            throw new InvalidOperationException("Las cantidades de la orden deben ser unidades enteras.");
                        if (cantidad < 0 || cantidad > saldo)
                            throw new InvalidOperationException($"La cantidad de {item.Descripcion} excede el saldo pendiente ({saldo}).");
                        if (cantidad > 0)
                        {
                            var detalle = guardar.Detalles.First(d => d.SolicitudCotizacionItemId == item.Id);
                            detalle.CantidadOrdenada = cantidad;
                            nuevas.Add(detalle);
                        }
                        if (cantidad < saldo) pendienteTotal = true;
                    }
                    if (nuevas.Count == 0)
                        throw new InvalidOperationException("La cotización no tiene cantidades pendientes para la nueva orden.");
                    guardar.Detalles = nuevas;
                    var orden = await _daOrdenCompra.CrearAsync(guardar, actorId);

                    solicitud.OrdenCompraId ??= orden.OrdenCompraId;
                    solicitud.Estado = pendienteTotal
                        ? EstadoSolicitudCotizacion.Adjudicada : EstadoSolicitudCotizacion.ConOrdenCompra;
                    solicitud.FechaModificacion = DateTime.UtcNow;

                    var pedidoIds = solicitud.Solicitudes.Select(b => b.SolicitudPedidoId).ToList();

                    var pedidos = await _context.SolicitudPedido
                        .Where(s => pedidoIds.Contains(s.Id))
                        .ToListAsync();

                    foreach (var p in pedidos.Where(_ => !pendienteTotal))
                    {
                        p.Estado = EstadoSolicitudPedido.ConOrdenCompra;
                        p.FechaModificacion = DateTime.UtcNow;
                    }

                    await _context.SaveChangesAsync();
                    await transaccion.CommitAsync();

                    return (await _daOrdenCompra.ObtenerAsync(orden.OrdenCompraId))!;
                }
                catch
                {
                    await transaccion.RollbackAsync();
                    throw;
                }
            });
        }

        public async Task<object?> ObtenerSaldoOrdenAsync(long id)
        {
            var solicitud = await _context.SolicitudCotizacion.AsNoTracking()
                .Include(s => s.Items).Include(s => s.Solicitudes).ThenInclude(x => x.SolicitudPedido)
                .FirstOrDefaultAsync(s => s.Id == id && s.Habilitado);
            if (solicitud is null) return null;
            await ValidarAlcanceSolicitudAsync(solicitud, operacion: false);
            var previas = await _context.OrdenCompra.AsNoTracking().Include(o => o.Detalles)
                .Where(o => (o.SolicitudCotizacionId == id || o.Id == solicitud.OrdenCompraId)
                            && o.Estado != EstadoOC.Anulada).ToListAsync();
            return new
            {
                solicitud.Id,
                solicitud.Numero,
                solicitud.Estado,
                TipoCompra = solicitud.Solicitudes.FirstOrDefault()?.SolicitudPedido.Tipo,
                Lineas = solicitud.Items.OrderBy(i => i.NumeroLinea).Select(i => new
                {
                    SolicitudCotizacionItemId = i.Id,
                    i.Descripcion,
                    i.Unidad,
                    i.CantidadTotal,
                    CantidadPendiente = i.CantidadTotal - previas.SelectMany(o => o.Detalles)
                        .Where(d => d.SolicitudCotizacionItemId == i.Id
                            || d.SolicitudCotizacionItemId == null && (
                                i.ProductoId != null && d.ProductoId == i.ProductoId
                                || i.ProductoId == null && d.Descripcion == i.Descripcion))
                        .Sum(d => d.CantidadOrdenada)
                }).ToList()
            };
        }

        // ---------- Auxiliares ----------

        private async Task<string> GenerarNumeroAsync(int anio)
        {
            var prefijo = $"SC-{anio}-";

            var ultimo = await _context.SolicitudCotizacion
                .AsNoTracking()
                .Where(s => s.Numero.StartsWith(prefijo))
                .OrderByDescending(s => s.Numero)
                .Select(s => s.Numero)
                .FirstOrDefaultAsync();

            return ComprasUtil.SiguienteNumero(prefijo, ultimo);
        }

        private async Task ValidarAlcanceSolicitudAsync(SolicitudCotizacion solicitud, bool operacion)
        {
            if (_sucursalScope is null) return;

            var sucursales = solicitud.Solicitudes
                .Select(x => x.SolicitudPedido.SucursalId)
                .Distinct()
                .ToList();

            if (sucursales.Count == 0 || sucursales.Any(s => !s.HasValue))
            {
                var alcance = await _sucursalScope.ObtenerAlcanceActualAsync();
                var permitido = operacion ? alcance.AlcanceGlobalOperacion : alcance.AlcanceGlobalConsulta;
                if (!permitido)
                {
                    throw new AlcanceSucursalException(
                        TipoErrorAlcanceSucursal.AccesoDenegado,
                        "No tiene permiso para acceder a esta solicitud de cotización.");
                }
            }

            foreach (var suc in sucursales.Where(s => s.HasValue).Select(s => s!.Value))
            {
                if (operacion) await _sucursalScope.ValidarOperacionSucursalAsync(suc);
                else await _sucursalScope.ValidarConsultaSucursalAsync(suc);
            }
        }
    }
}

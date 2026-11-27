using ERP_ONEMASS_BACKEND.Models.DTOs.Distribucion;
using ERP_ONEMASS_BACKEND.Models.Entidades.Distribucion;
using ERP_ONEMASS_BACKEND.Models.Entidades.Logistica.Transporte;
using ERP_ONEMASS_BACKEND.Models.Entidades.Inventario;
using ERP_ONEMASS_BACKEND.Models.Entidades.Costos;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Distribucion
{
    /// <summary>
    /// Guía de remisión, transporte, despacho y recepción en tienda (PO.01 - Etapa 5).
    /// Asignar camión / despachar / llegada se guardan en SolicitudTransporte y ProgramacionTransporte
    /// (módulo de transporte PA.07). Vehículo, conductor y ruta solo se CONSULTAN.
    /// Estados: POR_DESPACHAR -> EN_RUTA -> ENTREGADO
    /// </summary>
    public class DADespacho
    {
        private const string MotivoPorDefecto = "Traslado entre establecimientos de la misma empresa";
        private const string SerieGuia = "T001";

        private readonly ApplicationDbContext _context;
        private readonly ILogger<DADespacho> _logger;
        private readonly ISucursalScopeService _sucursalScope;

        public DADespacho(ApplicationDbContext context, ISucursalScopeService sucursalScope, ILogger<DADespacho> logger)
        {
            _context = context;
            _sucursalScope = sucursalScope;
            _logger = logger;
        }

        // ---------- Emitir guía de remisión ----------

        public async Task<GuiaRemisionDto?> ObtenerGuiaAsync(long pedidoId)
        {
            var meta = await _context.PedidoReposicion.AsNoTracking()
                .Where(p => p.Id == pedidoId && p.Habilitado)
                .Select(p => new { p.AlmacenOrigenId, p.AlmacenDestinoId })
                .FirstOrDefaultAsync();
            if (meta is not null)
                await ValidarAlcancePedidoConsultaAsync(meta.AlmacenOrigenId, meta.AlmacenDestinoId);

            var guia = await _context.GuiaRemision
                .AsNoTracking()
                .Include(g => g.Detalles)
                .FirstOrDefaultAsync(g => g.PedidoReposicionId == pedidoId && g.Habilitado);

            if (guia is null) return null;

            return new GuiaRemisionDto(
                guia.Id,
                guia.Serie,
                guia.Numero,
                $"{guia.Serie}-{guia.Numero}",
                guia.PedidoReposicionId,
                guia.FechaEmision,
                guia.FechaInicioTraslado,
                guia.MotivoTraslado,
                guia.ModalidadTransporte,
                guia.PuntoPartida,
                guia.PuntoLlegada,
                guia.CantidadBultos,
                guia.PesoBrutoTotalKg,
                guia.EstadoSunat,
                guia.Placa,
                guia.ConductorNombre,
                guia.ConductorLicencia,
                guia.Detalles
                    .OrderBy(d => d.NumeroLinea)
                    .Select(d => new GuiaRemisionDetalleDto(
                        d.NumeroLinea, d.ProductoId, d.Descripcion, d.Unidad, d.Cantidad))
                    .ToList());
        }

        public async Task<GuiaRemisionDto?> EmitirGuiaAsync(long pedidoId, EmitirGuiaDto dto)
        {
            var pedido = await _context.PedidoReposicion
                .Include(p => p.AlmacenOrigen)
                .Include(p => p.AlmacenDestino)
                .FirstOrDefaultAsync(p => p.Id == pedidoId && p.Habilitado);

            if (pedido is null) return null;

            await _sucursalScope.ValidarOperacionAlmacenAsync(pedido.AlmacenOrigenId);

            if (pedido.Estado != EstadoPedidoReposicion.PorDespachar)
            {
                throw new InvalidOperationException(
                    "Solo se emite la guía de un pedido empacado y verificado (POR_DESPACHAR).");
            }

            if (await _context.GuiaRemision.AnyAsync(g => g.PedidoReposicionId == pedidoId))
            {
                throw new InvalidOperationException("El pedido ya tiene guía de remisión.");
            }

            var empaque = await _context.EmpaquePedido
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.PedidoReposicionId == pedidoId && e.Verificado);

            if (empaque is null)
            {
                throw new InvalidOperationException("Falta el empaque verificado del pedido.");
            }

            // Bienes a trasladar: lo realmente recolectado, agrupado por producto.
            var recolectado = await _context.HojaPickingDetalle
                .AsNoTracking()
                .Include(d => d.Producto).ThenInclude(p => p.UnidadMedida)
                .Where(d => d.HojaPicking.PedidoReposicionId == pedidoId)
                .ToListAsync();

            var hoy = DistribucionUtil.HoyPeru();

            var guia = new GuiaRemision
            {
                Serie = SerieGuia,
                Numero = await GenerarNumeroGuiaAsync(),
                PedidoReposicionId = pedidoId,
                FechaEmision = hoy,
                FechaInicioTraslado = hoy,
                MotivoTraslado = DistribucionUtil.Normalizar(dto.MotivoTraslado) ?? MotivoPorDefecto,
                ModalidadTransporte = "PRIVADO",
                PuntoPartida = DistribucionUtil.Truncar(
                    $"{pedido.AlmacenOrigen.Nombre} - {pedido.AlmacenOrigen.Direccion}", 250),
                PuntoLlegada = DistribucionUtil.Truncar(
                    $"{pedido.AlmacenDestino.Nombre} - {pedido.AlmacenDestino.Direccion}", 250),
                CantidadBultos = empaque.CantidadBultos,
                PesoBrutoTotalKg = empaque.PesoTotalKg,
                EstadoSunat = "ACEPTADA_SIMULADA",
                Habilitado = true,
                FechaCreacion = DateTime.UtcNow
            };

            var linea = 1;
            foreach (var grupo in recolectado.GroupBy(d => d.ProductoId).OrderBy(g => g.Key))
            {
                var producto = grupo.First().Producto;

                guia.Detalles.Add(new GuiaRemisionDetalle
                {
                    NumeroLinea = linea++,
                    ProductoId = grupo.Key,
                    Descripcion = DistribucionUtil.Truncar(producto.Nombre, 200),
                    Unidad = producto.UnidadMedida?.Abreviatura ?? "UND",
                    Cantidad = grupo.Sum(x => x.CantidadRecolectada)
                });
            }

            _context.GuiaRemision.Add(guia);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                throw new InvalidOperationException("No se pudo emitir la guía. Inténtalo de nuevo.");
            }

            return await ObtenerGuiaAsync(pedidoId);
        }

        // ---------- Asignar camión ----------

        public async Task<TransporteDto?> ObtenerTransporteAsync(long pedidoId)
        {
            var pedido = await _context.PedidoReposicion
                .AsNoTracking()
                .Include(p => p.ProgramacionTransporte).ThenInclude(t => t!.Vehiculo)
                .Include(p => p.ProgramacionTransporte).ThenInclude(t => t!.Conductor)
                .Include(p => p.ProgramacionTransporte).ThenInclude(t => t!.Ruta)
                .AsSplitQuery()
                .FirstOrDefaultAsync(p => p.Id == pedidoId && p.Habilitado);

            var programacion = pedido?.ProgramacionTransporte;
            if (pedido is null || programacion is null) return null;

            await ValidarAlcancePedidoConsultaAsync(pedido.AlmacenOrigenId, pedido.AlmacenDestinoId);

            return new TransporteDto(
                pedido.Id,
                programacion.IdProgramacionTransporte,
                programacion.Vehiculo.Placa,
                $"{programacion.Conductor.Nombres} {programacion.Conductor.Apellidos}",
                programacion.Ruta.NombreRuta,
                programacion.FechaSalidaProgramada,
                programacion.FechaLlegadaEstimada,
                programacion.FechaSalidaReal,
                programacion.FechaLlegadaReal,
                programacion.Estado);
        }

        public async Task<TransporteDto?> AsignarTransporteAsync(long pedidoId, AsignarTransporteDto dto)
        {
            var pedido = await _context.PedidoReposicion
                .Include(p => p.AlmacenOrigen)
                .Include(p => p.AlmacenDestino)
                .FirstOrDefaultAsync(p => p.Id == pedidoId && p.Habilitado);

            if (pedido is null) return null;

            await _sucursalScope.ValidarOperacionAlmacenAsync(pedido.AlmacenOrigenId);

            if (pedido.Estado != EstadoPedidoReposicion.PorDespachar)
            {
                throw new InvalidOperationException("Solo se asigna camión a un pedido POR_DESPACHAR.");
            }

            if (pedido.ProgramacionTransporteId is not null)
            {
                throw new InvalidOperationException("El pedido ya tiene un camión asignado.");
            }

            var guia = await _context.GuiaRemision
                .FirstOrDefaultAsync(g => g.PedidoReposicionId == pedidoId);

            if (guia is null)
            {
                throw new InvalidOperationException("Primero emite la guía de remisión.");
            }

            // Vehículo, conductor y ruta: maestros de PA.07 (solo consulta).
            var vehiculo = await _context.Vehiculo
                .FirstOrDefaultAsync(v => v.IdVehiculo == dto.VehiculoId && v.Habilitado)
                ?? throw new InvalidOperationException("El vehículo no existe.");

            var conductor = await _context.Conductor
                .FirstOrDefaultAsync(c => c.IdConductor == dto.ConductorId && c.Habilitado)
                ?? throw new InvalidOperationException("El conductor no existe.");

            var ruta = await _context.Ruta
                .FirstOrDefaultAsync(r => r.IdRuta == dto.RutaId && r.Habilitado)
                ?? throw new InvalidOperationException("La ruta no existe.");

            var hoy = DateTime.UtcNow.Date;

            if (vehiculo.Estado != "Disponible")
            {
                throw new InvalidOperationException($"El vehículo {vehiculo.Placa} no está disponible ({vehiculo.Estado}).");
            }

            if (vehiculo.CapacidadKg < guia.PesoBrutoTotalKg)
            {
                throw new InvalidOperationException(
                    $"El vehículo {vehiculo.Placa} no tiene capacidad: carga {guia.PesoBrutoTotalKg} kg, capacidad {vehiculo.CapacidadKg} kg.");
            }

            if (vehiculo.FechaVencimientoSoat is not null && vehiculo.FechaVencimientoSoat.Value.Date < hoy)
            {
                throw new InvalidOperationException($"El SOAT del vehículo {vehiculo.Placa} está vencido.");
            }

            if (vehiculo.FechaVencimientoRevisionTecnica is not null
                && vehiculo.FechaVencimientoRevisionTecnica.Value.Date < hoy)
            {
                throw new InvalidOperationException($"La revisión técnica del vehículo {vehiculo.Placa} está vencida.");
            }

            if (conductor.Estado != "Activo")
            {
                throw new InvalidOperationException("El conductor no está activo.");
            }

            if (conductor.FechaVencimientoLicencia.Date < hoy)
            {
                throw new InvalidOperationException("La licencia del conductor está vencida.");
            }

            if (ruta.Estado != "Activa")
            {
                throw new InvalidOperationException("La ruta no está activa.");
            }

            var viajeActivo = await _context.ProgramacionTransporte.AnyAsync(t =>
                (t.IdVehiculo == dto.VehiculoId || t.IdConductor == dto.ConductorId)
                && (t.Estado == EstadoTransporte.Programada || t.Estado == EstadoTransporte.EnRuta));

            if (viajeActivo)
            {
                throw new InvalidOperationException("El vehículo o el conductor ya tiene un viaje activo.");
            }

            var salida = dto.FechaSalidaProgramada ?? DateTime.UtcNow;
            var llegada = dto.FechaLlegadaEstimada
                ?? salida.AddMinutes(ruta.TiempoEstimadoMinutos ?? 60);

            if (llegada < salida)
            {
                throw new InvalidOperationException("La llegada estimada no puede ser anterior a la salida.");
            }

            try
            {
                var solicitud = new SolicitudTransporte
                {
                    CodigoSolicitud = await GenerarCodigoSolicitudTransporteAsync(),
                    FechaSolicitud = DateTime.UtcNow,
                    FechaRequerida = salida,
                    Origen = DistribucionUtil.Truncar(pedido.AlmacenOrigen.Nombre, 200),
                    Destino = DistribucionUtil.Truncar(pedido.AlmacenDestino.Nombre, 200),
                    TipoCarga = "Mercadería general",
                    // Un producto sin peso maestro puede producir una guía de 0 kg.
                    // La solicitud admite peso desconocido, pero no un peso cero.
                    PesoEstimadoKg = guia.PesoBrutoTotalKg > 0 ? guia.PesoBrutoTotalKg : null,
                    RequiereRefrigeracion = false,
                    Estado = EstadoTransporte.Programada,
                    Observaciones = DistribucionUtil.Truncar($"Pedido de reposición {pedido.Numero}", 300)
                };
                _context.SolicitudTransporte.Add(solicitud);

                var programacion = new ProgramacionTransporte
                {
                    SolicitudTransporte = solicitud,
                    IdVehiculo = vehiculo.IdVehiculo,
                    IdConductor = conductor.IdConductor,
                    IdRuta = ruta.IdRuta,
                    FechaSalidaProgramada = salida,
                    FechaLlegadaEstimada = llegada,
                    Estado = EstadoTransporte.Programada,
                    Observaciones = DistribucionUtil.Truncar($"Guía {guia.Serie}-{guia.Numero}", 300)
                };
                _context.ProgramacionTransporte.Add(programacion);

                // Completa los datos de transporte de la guía.
                guia.VehiculoId = vehiculo.IdVehiculo;
                guia.Placa = vehiculo.Placa;
                guia.ConductorId = conductor.IdConductor;
                guia.ConductorNombre = DistribucionUtil.Truncar($"{conductor.Nombres} {conductor.Apellidos}", 200);
                guia.ConductorLicencia = conductor.NumeroLicencia;
                guia.FechaModificacion = DateTime.UtcNow;

                // Una sola operación de guardado permite que EF aplique la transacción
                // implícita y sea compatible con EnableRetryOnFailure.
                pedido.ProgramacionTransporte = programacion;
                pedido.FechaModificacion = DateTime.UtcNow;

                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Error al asignar transporte al pedido {PedidoId}", pedidoId);
                throw new InvalidOperationException("No se pudo guardar la asignación de transporte. Revisa los datos del vehículo, conductor y ruta; si persiste, consulta el registro del servidor.");
            }

            return await ObtenerTransporteAsync(pedidoId);
        }

        // ---------- Despachar pedido ----------

        public async Task<TransporteDto?> DespacharAsync(long pedidoId)
        {
            var estrategia = _context.Database.CreateExecutionStrategy();
            var encontrado = await estrategia.ExecuteAsync(async () =>
            {
                await using var transaccion = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

                var pedido = await _context.PedidoReposicion
                    .Include(p => p.ProgramacionTransporte)
                    .FirstOrDefaultAsync(p => p.Id == pedidoId && p.Habilitado);

                if (pedido is null) return false;
                await _sucursalScope.ValidarOperacionAlmacenAsync(pedido.AlmacenOrigenId);
                if (pedido.Estado != EstadoPedidoReposicion.PorDespachar)
                    throw new InvalidOperationException("Solo se despacha un pedido POR_DESPACHAR.");

                var programacion = pedido.ProgramacionTransporte
                    ?? throw new InvalidOperationException("Primero asigna un camión al pedido.");
                var guia = await _context.GuiaRemision
                    .AsNoTracking()
                    .Include(g => g.Detalles)
                    .FirstOrDefaultAsync(g => g.PedidoReposicionId == pedidoId && g.Habilitado)
                    ?? throw new InvalidOperationException("Primero emite la guía de remisión.");
                var hoja = await _context.HojaPicking.AsNoTracking()
                    .Include(h => h.Detalles)
                    .FirstOrDefaultAsync(h => h.PedidoReposicionId == pedidoId && h.Habilitado)
                    ?? throw new InvalidOperationException("El pedido no tiene hoja de picking.");

                var almacenId = pedido.AlmacenOrigenId;
                var referencia = $"{guia.Serie}-{guia.Numero}";
                var fecha = DateTime.UtcNow;
                var movimientos = new List<(MovimientoInventario Movimiento, int Saldo, decimal Costo, string? Lote)>();

                foreach (var linea in guia.Detalles.OrderBy(d => d.NumeroLinea))
                {
                    if (linea.Cantidad <= 0 || linea.Cantidad != decimal.Truncate(linea.Cantidad)
                        || linea.Cantidad > int.MaxValue)
                        throw new InvalidOperationException("El inventario solo admite cantidades enteras positivas para el despacho.");

                    var cantidad = (int)linea.Cantidad;
                    var ubicaciones = await _context.StockUbicacion
                        .Include(s => s.Lote)
                        .Where(s => s.AlmacenId == almacenId && s.ProductoId == linea.ProductoId)
                        .OrderBy(s => s.Lote == null ? DateTime.MaxValue : s.Lote.FechaVencimiento)
                        .ThenBy(s => s.Id)
                        .ToListAsync();

                    var asignaciones = hoja.Detalles.Where(d => d.ProductoId == linea.ProductoId)
                        .OrderBy(d => d.NumeroLinea).ToList();
                    if (asignaciones.Sum(d => d.CantidadRecolectada) != linea.Cantidad)
                        throw new InvalidOperationException("La guía no coincide con la cantidad recolectada en picking.");

                    var lotesUsados = new HashSet<int?>();
                    string? codigoLote = null;
                    foreach (var asignacion in asignaciones)
                    {
                        if (asignacion.CantidadRecolectada < 0
                            || asignacion.CantidadRecolectada != decimal.Truncate(asignacion.CantidadRecolectada))
                            throw new InvalidOperationException("Las cantidades recolectadas deben ser enteras.");
                        var pendiente = (int)asignacion.CantidadRecolectada;
                        foreach (var ubicacion in ubicaciones.Where(s => s.UbicacionAnaquelId == asignacion.UbicacionAnaquelId
                                     && s.CantidadDisponible > 0 && s.CantidadFisica > 0
                                     && (s.Lote is null || (s.Lote.Activo && !s.Lote.Bloqueado))))
                        {
                            if (pendiente == 0) break;
                            var tomar = Math.Min(pendiente, Math.Min(ubicacion.CantidadDisponible, ubicacion.CantidadFisica));
                            ubicacion.CantidadDisponible -= tomar;
                            ubicacion.CantidadFisica -= tomar;
                            pendiente -= tomar;
                            lotesUsados.Add(ubicacion.LoteId);
                            codigoLote ??= ubicacion.Lote?.CodigoLote;
                        }
                        if (pendiente > 0)
                            throw new InvalidOperationException($"El stock de la ubicación de picking cambió para {linea.Descripcion}.");
                    }
                    var loteId = lotesUsados.Count == 1 ? lotesUsados.Single() : null;
                    if (lotesUsados.Count != 1) codigoLote = null;

                    var saldo = ubicaciones.Sum(s => s.CantidadFisica);
                    var ultimoKardex = await _context.Kardex.AsNoTracking()
                        .Where(k => k.AlmacenId == almacenId && k.ProductoId == linea.ProductoId)
                        .OrderByDescending(k => k.FechaTransaccion).ThenByDescending(k => k.Id)
                        .FirstOrDefaultAsync();
                    var costo = ultimoKardex?.CostoUnitario ?? 0m;
                    var alcanceActual = await _sucursalScope.ObtenerAlcanceActualAsync();
                    var movimiento = new MovimientoInventario
                    {
                        ProductoId = linea.ProductoId,
                        AlmacenId = almacenId,
                        LoteId = loteId,
                        TipoMovimiento = "SALIDA",
                        Cantidad = cantidad,
                        DocumentoReferencia = referencia,
                        FechaMovimiento = fecha,
                        Observacion = $"Despacho de pedido {pedido.Numero}",
                        FechaCreacion = DateTime.UtcNow,
                        CreadoPorUsuarioId = alcanceActual.UsuarioId
                    };
                    _context.MovimientoInventario.Add(movimiento);
                    _context.Kardex.Add(new Kardex
                    {
                        ProductoId = linea.ProductoId,
                        AlmacenId = almacenId,
                        MovimientoInventario = movimiento,
                        FechaTransaccion = fecha,
                        TipoOperacionSunat = "11",
                        CantidadSalida = cantidad,
                        SaldoFisico = saldo,
                        CostoUnitario = costo,
                        CostoTotal = Math.Round(saldo * costo, 4)
                    });
                    movimientos.Add((movimiento, saldo, costo, codigoLote));
                }

                programacion.FechaSalidaReal = fecha;
                programacion.Estado = EstadoTransporte.EnRuta;
                programacion.FechaModificacion = fecha;
                pedido.Estado = EstadoPedidoReposicion.EnRuta;
                pedido.FechaModificacion = fecha;

                await _context.SaveChangesAsync();

                foreach (var (movimiento, saldo, costo, lote) in movimientos)
                {
                    _context.KardexValorizado.Add(new KardexValorizado
                    {
                        MovimientoInventarioId = movimiento.Id,
                        ProductoId = movimiento.ProductoId,
                        AlmacenId = almacenId,
                        Lote = lote,
                        FechaMovimiento = new DateTimeOffset(fecha, TimeSpan.Zero),
                        TipoMovimientoCodigo = "SALIDA_DESPACHO",
                        CantidadSalida = movimiento.Cantidad,
                        CostoUnitario = costo,
                        ValorMovimiento = Math.Round(movimiento.Cantidad * costo, 2),
                        CantidadSaldo = saldo,
                        ValorSaldo = Math.Round(saldo * costo, 2)
                    });
                }

                await _context.SaveChangesAsync();
                await transaccion.CommitAsync();
                return true;
            });

            if (!encontrado) return null;
            return await ObtenerTransporteAsync(pedidoId);
        }

        // ---------- Monitorear ruta: registro de llegada ----------
        // No hay GPS en el sistema: el seguimiento se limita a salida y llegada reales.

        public async Task<TransporteDto?> RegistrarLlegadaAsync(long pedidoId)
        {
            var pedido = await _context.PedidoReposicion
                .Include(p => p.ProgramacionTransporte)
                .FirstOrDefaultAsync(p => p.Id == pedidoId && p.Habilitado);

            if (pedido is null) return null;

            await ValidarAlcancePedidoOperacionAsync(pedido.AlmacenDestinoId, pedido.AlmacenOrigenId);

            if (pedido.Estado != EstadoPedidoReposicion.EnRuta || pedido.ProgramacionTransporte is null)
            {
                throw new InvalidOperationException("Solo se registra la llegada de un pedido EN_RUTA.");
            }

            var programacion = pedido.ProgramacionTransporte;

            if (programacion.FechaLlegadaReal is not null)
            {
                throw new InvalidOperationException("La llegada ya fue registrada.");
            }

            programacion.FechaLlegadaReal = DateTime.UtcNow;
            programacion.Estado = EstadoTransporte.Completada;
            programacion.FechaModificacion = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return await ObtenerTransporteAsync(pedidoId);
        }

        // ---------- Recibir pedido en la tienda ----------

        public async Task<RecepcionTiendaDto?> ObtenerRecepcionAsync(long pedidoId)
        {
            var recepcion = await _context.RecepcionTienda
                .AsNoTracking()
                .Include(r => r.Detalles).ThenInclude(d => d.Producto)
                .AsSplitQuery()
                .FirstOrDefaultAsync(r => r.PedidoReposicionId == pedidoId && r.Habilitado);

            if (recepcion is null) return null;

            var meta = await _context.PedidoReposicion.AsNoTracking()
                .Where(p => p.Id == pedidoId && p.Habilitado)
                .Select(p => new { p.AlmacenOrigenId, p.AlmacenDestinoId })
                .FirstOrDefaultAsync();
            if (meta is not null)
                await ValidarAlcancePedidoConsultaAsync(meta.AlmacenOrigenId, meta.AlmacenDestinoId);

            return new RecepcionTiendaDto(
                recepcion.Id,
                recepcion.PedidoReposicionId,
                recepcion.GuiaRemisionId,
                recepcion.FechaRecepcion,
                recepcion.Estado,
                recepcion.Observacion,
                recepcion.Detalles
                    .OrderBy(d => d.ProductoId)
                    .Select(d => new RecepcionTiendaDetalleDto(
                        d.ProductoId,
                        d.Producto.Nombre,
                        d.CantidadEnviada,
                        d.CantidadRecibida,
                        d.CantidadRecibida - d.CantidadEnviada))
                    .ToList());
        }

        public async Task<RecepcionTiendaDto?> RegistrarRecepcionAsync(long pedidoId, RecepcionTiendaGuardarDto dto)
        {
            var estrategia = _context.Database.CreateExecutionStrategy();
            var encontrado = await estrategia.ExecuteAsync(async () =>
            {
                await using var transaccion = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                var pedido = await _context.PedidoReposicion
                    .Include(p => p.ProgramacionTransporte)
                    .FirstOrDefaultAsync(p => p.Id == pedidoId && p.Habilitado);
                if (pedido is null) return false;

                await _sucursalScope.ValidarOperacionAlmacenAsync(pedido.AlmacenDestinoId);

                if (pedido.Estado != EstadoPedidoReposicion.EnRuta)
                    throw new InvalidOperationException("Solo se recibe un pedido EN_RUTA.");
                if (pedido.ProgramacionTransporte?.FechaLlegadaReal is null)
                    throw new InvalidOperationException("Registra primero la llegada del camión a la tienda.");

                var guia = await _context.GuiaRemision.Include(g => g.Detalles)
                    .FirstOrDefaultAsync(g => g.PedidoReposicionId == pedidoId && g.Habilitado)
                    ?? throw new InvalidOperationException("El pedido no tiene guía de remisión.");
                var enviados = guia.Detalles.ToDictionary(d => d.ProductoId, d => d.Cantidad);
                var contados = dto.Lineas.Select(l => l.ProductoId).ToList();
                if (contados.Count != enviados.Count || contados.Distinct().Count() != enviados.Count
                    || contados.Any(id => !enviados.ContainsKey(id)))
                    throw new InvalidOperationException("Registra el conteo de todos los productos de la guía, una sola vez cada uno.");

                var hayDiferencias = dto.Lineas.Any(l => l.CantidadRecibida != enviados[l.ProductoId]);
                if (hayDiferencias && (string.IsNullOrWhiteSpace(dto.Observacion) || dto.Observacion.Trim().Length < 10))
                    throw new InvalidOperationException("Hay diferencias con la guía: la observación es obligatoria (mínimo 10 caracteres).");

                var ubicacionId = await _context.UbicacionAnaquel.AsNoTracking()
                    .Where(u => u.ZonaAlmacen != null && u.ZonaAlmacen.AlmacenId == pedido.AlmacenDestinoId
                                && u.ZonaAlmacen.Activo && u.Activo && !u.BloqueadoParaConteo)
                    .OrderBy(u => u.Id).Select(u => (int?)u.Id).FirstOrDefaultAsync();
                if (ubicacionId is null)
                    throw new InvalidOperationException("La tienda destino necesita una ubicación de almacén activa para recibir stock.");

                var fecha = DateTime.UtcNow;
                var referencia = $"{guia.Serie}-{guia.Numero}";
                var recepcion = new RecepcionTienda
                {
                    PedidoReposicionId = pedidoId,
                    GuiaRemisionId = guia.Id,
                    FechaRecepcion = fecha,
                    Estado = hayDiferencias ? EstadoRecepcionTienda.ConObservaciones : EstadoRecepcionTienda.Conforme,
                    Observacion = DistribucionUtil.Normalizar(dto.Observacion),
                    Habilitado = true,
                    FechaCreacion = fecha
                };
                var movimientos = new List<(MovimientoInventario Movimiento, int Saldo, decimal Costo)>();

                foreach (var linea in dto.Lineas)
                {
                    if (linea.CantidadRecibida < 0 || linea.CantidadRecibida != decimal.Truncate(linea.CantidadRecibida)
                        || linea.CantidadRecibida > int.MaxValue)
                        throw new InvalidOperationException("El inventario solo admite cantidades enteras no negativas en la recepción.");

                    recepcion.Detalles.Add(new RecepcionTiendaDetalle
                    {
                        ProductoId = linea.ProductoId,
                        CantidadEnviada = enviados[linea.ProductoId],
                        CantidadRecibida = linea.CantidadRecibida
                    });
                    var cantidad = (int)linea.CantidadRecibida;
                    if (cantidad == 0) continue;

                    var stock = await _context.StockUbicacion
                        .FirstOrDefaultAsync(s => s.AlmacenId == pedido.AlmacenDestinoId
                            && s.ProductoId == linea.ProductoId && s.UbicacionAnaquelId == ubicacionId
                            && s.LoteId == null);
                    if (stock is null)
                    {
                        stock = new StockUbicacion
                        {
                            AlmacenId = pedido.AlmacenDestinoId,
                            ProductoId = linea.ProductoId,
                            UbicacionAnaquelId = ubicacionId.Value,
                            Habilitado = true,
                            FechaCreacion = fecha
                        };
                        _context.StockUbicacion.Add(stock);
                    }
                    stock.CantidadFisica += cantidad;
                    stock.CantidadDisponible += cantidad;
                    var saldo = await _context.StockUbicacion.AsNoTracking()
                        .Where(s => s.AlmacenId == pedido.AlmacenDestinoId && s.ProductoId == linea.ProductoId)
                        .SumAsync(s => (int?)s.CantidadFisica) ?? 0;
                    saldo += cantidad;

                    var costo = await _context.Kardex.AsNoTracking()
                        .Where(k => k.AlmacenId == pedido.AlmacenOrigenId && k.ProductoId == linea.ProductoId
                                    && k.MovimientoInventario != null
                                    && k.MovimientoInventario.DocumentoReferencia == referencia)
                        .OrderByDescending(k => k.FechaTransaccion).ThenByDescending(k => k.Id)
                        .Select(k => (decimal?)k.CostoUnitario).FirstOrDefaultAsync() ?? 0m;
                    var alcanceActual = await _sucursalScope.ObtenerAlcanceActualAsync();
                    var movimiento = new MovimientoInventario
                    {
                        ProductoId = linea.ProductoId,
                        AlmacenId = pedido.AlmacenDestinoId,
                        TipoMovimiento = "ENTRADA",
                        Cantidad = cantidad,
                        DocumentoReferencia = referencia,
                        FechaMovimiento = fecha,
                        Observacion = $"Recepción de pedido {pedido.Numero}",
                        FechaCreacion = DateTime.UtcNow,
                        CreadoPorUsuarioId = alcanceActual.UsuarioId
                    };
                    _context.MovimientoInventario.Add(movimiento);
                    _context.Kardex.Add(new Kardex
                    {
                        ProductoId = linea.ProductoId,
                        AlmacenId = pedido.AlmacenDestinoId,
                        MovimientoInventario = movimiento,
                        FechaTransaccion = fecha,
                        TipoOperacionSunat = "11",
                        CantidadEntrada = cantidad,
                        SaldoFisico = saldo,
                        CostoUnitario = costo,
                        CostoTotal = Math.Round(saldo * costo, 4)
                    });
                    movimientos.Add((movimiento, saldo, costo));
                }

                _context.RecepcionTienda.Add(recepcion);
                pedido.Estado = EstadoPedidoReposicion.Entregado;
                pedido.FechaModificacion = fecha;
                await _context.SaveChangesAsync();
                foreach (var (movimiento, saldo, costo) in movimientos)
                    _context.KardexValorizado.Add(new KardexValorizado
                    {
                        MovimientoInventarioId = movimiento.Id,
                        ProductoId = movimiento.ProductoId,
                        AlmacenId = movimiento.AlmacenId,
                        FechaMovimiento = new DateTimeOffset(fecha, TimeSpan.Zero),
                        TipoMovimientoCodigo = "ENTRADA_TRASLADO",
                        CantidadEntrada = movimiento.Cantidad,
                        CostoUnitario = costo,
                        ValorMovimiento = Math.Round(movimiento.Cantidad * costo, 2),
                        CantidadSaldo = saldo,
                        ValorSaldo = Math.Round(saldo * costo, 2)
                    });
                await _context.SaveChangesAsync();
                await transaccion.CommitAsync();
                return true;
            });

            if (!encontrado) return null;
            return await ObtenerRecepcionAsync(pedidoId);
        }

        // ---------- Auxiliares ----------

        private async Task<string> GenerarNumeroGuiaAsync()
        {
            var ultimo = await _context.GuiaRemision
                .AsNoTracking()
                .Where(g => g.Serie == SerieGuia)
                .OrderByDescending(g => g.Numero)
                .Select(g => g.Numero)
                .FirstOrDefaultAsync();

            return DistribucionUtil.SiguienteNumero(string.Empty, ultimo, 8);
        }

        private async Task<string> GenerarCodigoSolicitudTransporteAsync()
        {
            var prefijo = $"ST-{DistribucionUtil.HoyPeru().Year}-";

            var ultimo = await _context.SolicitudTransporte
                .AsNoTracking()
                .Where(s => s.CodigoSolicitud.StartsWith(prefijo))
                .OrderByDescending(s => s.CodigoSolicitud)
                .Select(s => s.CodigoSolicitud)
                .FirstOrDefaultAsync();

            return DistribucionUtil.SiguienteNumero(prefijo, ultimo);
        }

        private async Task ValidarAlcancePedidoConsultaAsync(int almacenOrigenId, int almacenDestinoId)
        {
            try { await _sucursalScope.ValidarConsultaAlmacenAsync(almacenOrigenId); }
            catch (AlcanceSucursalException) { await _sucursalScope.ValidarConsultaAlmacenAsync(almacenDestinoId); }
        }

        private async Task ValidarAlcancePedidoOperacionAsync(int almacenDestinoId, int almacenOrigenId)
        {
            try { await _sucursalScope.ValidarOperacionAlmacenAsync(almacenDestinoId); }
            catch (AlcanceSucursalException) { await _sucursalScope.ValidarOperacionAlmacenAsync(almacenOrigenId); }
        }
    }
}

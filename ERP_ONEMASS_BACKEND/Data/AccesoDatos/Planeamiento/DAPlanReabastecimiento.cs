using ERP_ONEMASS_BACKEND.Models.DTOs.Planeamiento;
using ERP_ONEMASS_BACKEND.Models.Entidades.Planeamiento;
using ERP_ONEMASS_BACKEND.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Planeamiento
{
    // PE.01.04.02 - Emisión y programación de órdenes de compra / transferencia.
    //
    // Flujo del plan:
    //   Borrador -> EnAutorizacion -> Autorizado -> EnviadoAPO01
    //                      \-> Devuelto -> (se ajusta) -> EnAutorizacion
    // Estados de cada orden: Programada -> Emitida (al autorizar) -> EnviadaAPO01 (al enviar) | Anulada.
    //
    // Cómo se arma el plan a partir de las necesidades (PE.01.04.01):
    //   1. Cantidad a reponer = stock máximo - stock proyectado (nunca menos que la necesidad neta).
    //   2. Si el almacén NO es CEDI, primero se cubre con el excedente de los CEDI
    //      (disponible - lo que el propio CEDI necesita) -> orden de TRANSFERENCIA.
    //   3. Lo que falta se compra al proveedor con el precio vigente más bajo -> orden de COMPRA.
    //   4. Se agrupa: compra = proveedor + almacén destino; transferencia = origen + destino.
    //
    // Los métodos de acción devuelven false si el registro no existe (el controller
    // responde 404) y lanzan InvalidOperationException si una regla no se cumple (400).
    public class DAPlanReabastecimiento
    {
        private const int CantidadMaxima = int.MaxValue / 4;

        private readonly ApplicationDbContext _context;

        public DAPlanReabastecimiento(ApplicationDbContext context)
        {
            _context = context;
        }

        // ---------------------------------------------------------------
        // CONSULTAS
        // ---------------------------------------------------------------

        // Devuelve null si el ciclo no existe.
        public async Task<List<PlanReabastecimientoDto>?> ListarPorCicloAsync(int cicloId)
        {
            var existe = await _context.CicloPlaneamiento
                .AsNoTracking()
                .AnyAsync(c => c.Id == cicloId);

            if (!existe)
            {
                return null;
            }

            var filas = await ConsultaBase(
                    _context.PlanReabastecimiento
                        .AsNoTracking()
                        .Where(p => p.CicloPlaneamientoId == cicloId)
                        .OrderByDescending(p => p.Version))
                .ToListAsync();

            return filas.Select(MapearPlan).ToList();
        }

        public async Task<PlanReabastecimientoDto?> ObtenerAsync(int id)
        {
            var fila = await ConsultaBase(
                    _context.PlanReabastecimiento
                        .AsNoTracking()
                        .Where(p => p.Id == id))
                .FirstOrDefaultAsync();

            return fila is null ? null : MapearPlan(fila);
        }

        // Devuelve null si el plan no existe.
        public async Task<List<OrdenReposicionDto>?> ListarOrdenesAsync(int planId)
        {
            var existe = await _context.PlanReabastecimiento
                .AsNoTracking()
                .AnyAsync(p => p.Id == planId);

            if (!existe)
            {
                return null;
            }

            var filas = await _context.OrdenReposicion
                .AsNoTracking()
                .Where(o => o.PlanReabastecimientoId == planId)
                .OrderBy(o => o.Tipo)
                .ThenBy(o => o.AlmacenDestino!.Nombre)
                .ThenBy(o => o.Id)
                .Select(o => new OrdenFila
                {
                    Id = o.Id,
                    PlanReabastecimientoId = o.PlanReabastecimientoId,
                    Tipo = o.Tipo,
                    ProveedorId = o.ProveedorId,
                    Proveedor = o.Proveedor != null ? o.Proveedor.RazonSocial : null,
                    AlmacenOrigenId = o.AlmacenOrigenId,
                    AlmacenOrigen = o.AlmacenOrigen != null ? o.AlmacenOrigen.Nombre : null,
                    AlmacenDestinoId = o.AlmacenDestinoId,
                    AlmacenDestino = o.AlmacenDestino!.Nombre,
                    FechaEmisionProgramada = o.FechaEmisionProgramada,
                    FechaEntregaEstimada = o.FechaEntregaEstimada,
                    Estado = o.Estado,
                    TotalLineas = o.Detalles.Count(),
                    UnidadesSugeridas = o.Detalles.Sum(d => (int?)d.CantidadSugerida) ?? 0,
                    UnidadesAprobadas = o.Detalles.Sum(d => d.CantidadAprobada) ?? 0,
                    MontoEstimado = o.Detalles.Sum(d =>
                        (d.CantidadAprobada ?? d.CantidadSugerida) * d.CostoUnitarioEstimado) ?? 0m
                })
                .ToListAsync();

            return filas.Select(f => new OrdenReposicionDto(
                    f.Id,
                    f.PlanReabastecimientoId,
                    (short)f.Tipo,
                    f.Tipo.ToString(),
                    f.ProveedorId,
                    f.Proveedor,
                    f.AlmacenOrigenId,
                    f.AlmacenOrigen,
                    f.AlmacenDestinoId,
                    f.AlmacenDestino,
                    f.FechaEmisionProgramada,
                    f.FechaEntregaEstimada,
                    (short)f.Estado,
                    f.Estado.ToString(),
                    f.TotalLineas,
                    f.UnidadesSugeridas,
                    f.UnidadesAprobadas,
                    Math.Round(f.MontoEstimado, 2)))
                .ToList();
        }

        // Devuelve null si la orden no existe.
        public async Task<List<OrdenReposicionDetalleDto>?> ListarDetallesAsync(int ordenId)
        {
            var existe = await _context.OrdenReposicion
                .AsNoTracking()
                .AnyAsync(o => o.Id == ordenId);

            if (!existe)
            {
                return null;
            }

            var filas = await _context.OrdenReposicionDetalle
                .AsNoTracking()
                .Where(d => d.OrdenReposicionId == ordenId)
                .OrderBy(d => d.Producto!.SKU)
                .Select(d => new
                {
                    d.Id,
                    d.ProductoId,
                    Sku = d.Producto!.SKU,
                    Producto = d.Producto.Nombre,
                    d.NecesidadReposicionId,
                    d.CantidadSugerida,
                    d.CantidadAprobada,
                    d.CostoUnitarioEstimado
                })
                .ToListAsync();

            return filas.Select(d => new OrdenReposicionDetalleDto(
                    d.Id,
                    d.ProductoId,
                    d.Sku,
                    d.Producto,
                    d.NecesidadReposicionId,
                    d.CantidadSugerida,
                    d.CantidadAprobada,
                    d.CostoUnitarioEstimado,
                    d.CostoUnitarioEstimado.HasValue
                        ? Math.Round((d.CantidadAprobada ?? d.CantidadSugerida) * d.CostoUnitarioEstimado.Value, 2)
                        : null))
                .ToList();
        }

        // ---------------------------------------------------------------
        // GENERAR
        // Crea un plan en Borrador con sus órdenes y líneas.
        // ---------------------------------------------------------------

        public async Task<PlanGeneradoDto> GenerarAsync(GenerarPlanReabastecimientoDto dto, int? usuarioId)
        {
            var usuario = await ValidarUsuarioAsync(usuarioId);

            var ciclo = await _context.CicloPlaneamiento
                .FirstOrDefaultAsync(c => c.Id == dto.CicloPlaneamientoId && c.Habilitado);

            if (ciclo is null)
            {
                throw new InvalidOperationException("El ciclo de planeamiento no existe o está inhabilitado.");
            }

            if (ciclo.Estado == EstadoCicloPlaneamiento.Cerrado)
            {
                throw new InvalidOperationException("El ciclo está cerrado; no se pueden generar planes.");
            }

            var hoy = DateTime.UtcNow.Date;
            var emision = (dto.FechaEmisionProgramada ?? hoy).Date;

            if (emision < hoy)
            {
                throw new InvalidOperationException("La fecha de emisión programada no puede ser anterior a hoy.");
            }

            // Solo un plan en curso por ciclo: se puede elaborar otro únicamente si el anterior fue devuelto
            var hayPlanEnCurso = await _context.PlanReabastecimiento
                .AsNoTracking()
                .AnyAsync(p => p.CicloPlaneamientoId == dto.CicloPlaneamientoId
                               && p.Habilitado
                               && p.Estado != EstadoPlanReabastecimiento.Devuelto);

            if (hayPlanEnCurso)
            {
                throw new InvalidOperationException(
                    "El ciclo ya tiene un plan de reabastecimiento en curso o enviado a PO.01.");
            }

            // 1. Política vigente y necesidades que requieren reposición
            var politicaId = await _context.PoliticaStock
                .AsNoTracking()
                .Where(p => p.CicloPlaneamientoId == dto.CicloPlaneamientoId
                            && p.Habilitado
                            && p.Estado == EstadoPoliticaStock.Vigente)
                .Select(p => (int?)p.Id)
                .FirstOrDefaultAsync();

            if (politicaId is null)
            {
                throw new InvalidOperationException(
                    "El ciclo no tiene una política de stock vigente. Apruébela en PE.01.03.02.");
            }

            var necesidades = await _context.NecesidadReposicion
                .AsNoTracking()
                .Where(n => n.CicloPlaneamientoId == dto.CicloPlaneamientoId && n.RequiereReposicion)
                .Select(n => new NecesidadBase
                {
                    Id = n.Id,
                    PoliticaStockId = n.PoliticaStockId,
                    ProductoId = n.ProductoId,
                    AlmacenId = n.AlmacenId,
                    NecesidadNeta = n.NecesidadNeta,
                    StockProyectado = n.StockProyectado
                })
                .ToListAsync();

            if (necesidades.Count == 0)
            {
                throw new InvalidOperationException(
                    "No hay necesidades que requieran reposición. Calcúlelas en PE.01.04.01.");
            }

            if (necesidades.Any(n => n.PoliticaStockId != politicaId.Value))
            {
                throw new InvalidOperationException(
                    "Las necesidades se calcularon con una política que ya no está vigente. Recalcúlelas en PE.01.04.01.");
            }

            // 2. Stock máximo y lead time de cada SKU y almacén
            var niveles = await _context.PoliticaStockDetalle
                .AsNoTracking()
                .Where(d => d.PoliticaStockId == politicaId.Value)
                .Select(d => new NivelStock
                {
                    ProductoId = d.ProductoId,
                    AlmacenId = d.AlmacenId,
                    StockMaximo = d.StockMaximo,
                    LeadTimeDias = d.LeadTimeDias
                })
                .ToDictionaryAsync(d => (d.ProductoId, d.AlmacenId));

            // 3. Cantidad a reponer por SKU y almacén
            var solicitudes = new List<Solicitud>(necesidades.Count);

            foreach (var n in necesidades)
            {
                niveles.TryGetValue((n.ProductoId, n.AlmacenId), out var nivel);

                var objetivo = nivel is null ? 0m : nivel.StockMaximo;
                var cantidad = Math.Max(
                    Math.Ceiling(objetivo - n.StockProyectado),
                    Math.Ceiling(n.NecesidadNeta));

                if (cantidad <= 0)
                {
                    continue;
                }

                solicitudes.Add(new Solicitud
                {
                    NecesidadId = n.Id,
                    ProductoId = n.ProductoId,
                    AlmacenId = n.AlmacenId,
                    Cantidad = (int)Math.Min(cantidad, CantidadMaxima),
                    LeadTimeDias = nivel?.LeadTimeDias ?? 0m
                });
            }

            if (solicitudes.Count == 0)
            {
                throw new InvalidOperationException("Ninguna necesidad tiene una cantidad positiva por reponer.");
            }

            var productoIds = solicitudes.Select(s => s.ProductoId).Distinct().ToList();

            // 4. Excedente de los CEDI (lo que sobra después de cubrir su propia necesidad)
            var cedis = new List<int>();
            var excedente = new Dictionary<(int Producto, int Cedi), int>();

            if (dto.UsarTransferencias)
            {
                cedis = await _context.Almacen
                    .AsNoTracking()
                    .Where(a => a.Habilitado && a.Activo && a.TipoAlmacen.ToUpper() == TiposAlmacen.Cedi)
                    .Select(a => a.Id)
                    .ToListAsync();
            }

            if (cedis.Count > 0)
            {
                var disponibles = await _context.StockUbicacion
                    .AsNoTracking()
                    .Where(s => s.Habilitado
                                && cedis.Contains(s.AlmacenId)
                                && productoIds.Contains(s.ProductoId))
                    .GroupBy(s => new { s.ProductoId, s.AlmacenId })
                    .Select(g => new
                    {
                        g.Key.ProductoId,
                        g.Key.AlmacenId,
                        Total = g.Sum(x => x.CantidadDisponible)
                    })
                    .ToListAsync();

                var reservas = await _context.NecesidadReposicion
                    .AsNoTracking()
                    .Where(n => n.CicloPlaneamientoId == dto.CicloPlaneamientoId
                                && cedis.Contains(n.AlmacenId)
                                && productoIds.Contains(n.ProductoId))
                    .Select(n => new { n.ProductoId, n.AlmacenId, n.StockMinimo, n.DemandaHorizonte })
                    .ToDictionaryAsync(n => (n.ProductoId, n.AlmacenId));

                foreach (var d in disponibles)
                {
                    var reserva = reservas.TryGetValue((d.ProductoId, d.AlmacenId), out var r)
                        ? Math.Max(r.StockMinimo, (int)Math.Ceiling(r.DemandaHorizonte))
                        : 0;

                    var libre = (int)d.Total - reserva;

                    if (libre > 0)
                    {
                        excedente[(d.ProductoId, d.AlmacenId)] = libre;
                    }
                }
            }

            // 5. Mejor proveedor por SKU: precio vigente más bajo (prefiere PEN para no
            //    comparar monedas distintas), luego menor plazo de entrega.
            var hoyFecha = DateOnly.FromDateTime(hoy);

            var precios = await _context.PrecioProveedorProducto
                .AsNoTracking()
                .Where(p => p.Habilitado
                            && productoIds.Contains(p.ProductoId)
                            && (p.VigenteHasta == null || p.VigenteHasta >= hoyFecha)
                            && p.Proveedor.Habilitado
                            && p.Proveedor.Estado == "ACTIVO")
                .Select(p => new PrecioFila
                {
                    ProductoId = p.ProductoId,
                    ProveedorId = p.ProveedorId,
                    PrecioUnitario = p.PrecioUnitario,
                    MonedaCodigo = p.MonedaCodigo,
                    PlazoEntregaDias = p.PlazoEntregaDias
                })
                .ToListAsync();

            var mejorPrecio = precios
                .GroupBy(p => p.ProductoId)
                .ToDictionary(
                    g => g.Key,
                    g => g.OrderBy(p => p.MonedaCodigo == "PEN" ? 0 : 1)
                          .ThenBy(p => p.PrecioUnitario)
                          .ThenBy(p => p.PlazoEntregaDias)
                          .ThenBy(p => p.ProveedorId)
                          .First());

            // 6. Asignación a órdenes
            var ahora = DateTime.UtcNow;
            var ordenes = new Dictionary<(TipoOrdenReposicion Tipo, int Origen, int Destino), OrdenReposicion>();
            var sinOrigen = new List<(Solicitud Solicitud, int Cantidad)>();

            void AgregarLinea(
                TipoOrdenReposicion tipo,
                int? proveedorId,
                int? origenId,
                int destinoId,
                int diasEntrega,
                Solicitud solicitud,
                int cantidad,
                decimal? costo)
            {
                var clave = (tipo, proveedorId ?? origenId ?? 0, destinoId);
                var entrega = emision.AddDays(Math.Max(0, diasEntrega));

                if (!ordenes.TryGetValue(clave, out var orden))
                {
                    orden = new OrdenReposicion
                    {
                        Tipo = tipo,
                        ProveedorId = proveedorId,
                        AlmacenOrigenId = origenId,
                        AlmacenDestinoId = destinoId,
                        FechaEmisionProgramada = emision,
                        FechaEntregaEstimada = entrega,
                        Estado = EstadoOrdenReposicion.Programada,
                        FechaCreacion = ahora,
                        CreadoPorUsuarioId = usuario,
                        Habilitado = true
                    };

                    ordenes[clave] = orden;
                }
                else if (entrega > orden.FechaEntregaEstimada)
                {
                    // La orden se entrega cuando llega su línea más lenta
                    orden.FechaEntregaEstimada = entrega;
                }

                orden.Detalles.Add(new OrdenReposicionDetalle
                {
                    ProductoId = solicitud.ProductoId,
                    NecesidadReposicionId = solicitud.NecesidadId,
                    CantidadSugerida = cantidad,
                    CostoUnitarioEstimado = costo,
                    FechaCreacion = ahora,
                    CreadoPorUsuarioId = usuario,
                    Habilitado = true
                });
            }

            foreach (var s in solicitudes.OrderBy(x => x.AlmacenId).ThenBy(x => x.ProductoId))
            {
                var pendiente = s.Cantidad;

                // 6.1 Transferencia desde CEDI (un CEDI no se abastece de otro CEDI)
                if (!cedis.Contains(s.AlmacenId))
                {
                    var origenes = cedis
                        .Where(c => excedente.ContainsKey((s.ProductoId, c)))
                        .OrderByDescending(c => excedente[(s.ProductoId, c)])
                        .ToList();

                    foreach (var cedi in origenes)
                    {
                        if (pendiente <= 0)
                        {
                            break;
                        }

                        var tomar = Math.Min(pendiente, excedente[(s.ProductoId, cedi)]);

                        excedente[(s.ProductoId, cedi)] -= tomar;
                        pendiente -= tomar;

                        AgregarLinea(
                            TipoOrdenReposicion.Transferencia, null, cedi, s.AlmacenId,
                            dto.DiasTransferencia, s, tomar, null);
                    }
                }

                // 6.2 El resto se compra
                if (pendiente > 0)
                {
                    if (mejorPrecio.TryGetValue(s.ProductoId, out var precio))
                    {
                        var dias = precio.PlazoEntregaDias > 0
                            ? precio.PlazoEntregaDias
                            : (int)Math.Ceiling(s.LeadTimeDias);

                        AgregarLinea(
                            TipoOrdenReposicion.Compra, precio.ProveedorId, null, s.AlmacenId,
                            dias, s, pendiente, precio.PrecioUnitario);
                    }
                    else
                    {
                        sinOrigen.Add((s, pendiente));
                    }
                }
            }

            if (ordenes.Count == 0)
            {
                throw new InvalidOperationException(
                    "No se pudo generar ninguna orden: los SKU a reponer no tienen proveedor con precio vigente " +
                    "ni excedente en CEDI. Revise las listas de precios de proveedor.");
            }

            // 7. Guardado: plan + órdenes + líneas y avance del ciclo, en un solo SaveChanges
            var ultimaVersion = await _context.PlanReabastecimiento
                .AsNoTracking()
                .Where(p => p.CicloPlaneamientoId == dto.CicloPlaneamientoId)
                .MaxAsync(p => (int?)p.Version) ?? 0;

            var plan = new PlanReabastecimiento
            {
                CicloPlaneamientoId = dto.CicloPlaneamientoId,
                PoliticaStockId = politicaId.Value,
                Version = ultimaVersion + 1,
                Estado = EstadoPlanReabastecimiento.Borrador,
                ElaboradoPorUsuarioId = usuario,
                FechaCreacion = ahora,
                CreadoPorUsuarioId = usuario,
                Habilitado = true,
                Ordenes = ordenes.Values.ToList()
            };

            _context.PlanReabastecimiento.Add(plan);
            MoverCiclo(ciclo, EstadoCicloPlaneamiento.Reabastecimiento, usuario, ahora);

            await GuardarAsync();

            return new PlanGeneradoDto(
                (await ObtenerAsync(plan.Id))!,
                await ConstruirSinOrigenAsync(sinOrigen));
        }

        // ---------------------------------------------------------------
        // ENVIAR A AUTORIZACIÓN
        // Un plan Borrador (o Devuelto, ya ajustado) con al menos una orden con líneas.
        // ---------------------------------------------------------------

        public async Task<bool> EnviarAAutorizacionAsync(int id, int? usuarioId)
        {
            var plan = await _context.PlanReabastecimiento.FirstOrDefaultAsync(p => p.Id == id);

            if (plan is null)
            {
                return false;
            }

            var usuario = await ValidarUsuarioAsync(usuarioId);

            if (plan.Estado != EstadoPlanReabastecimiento.Borrador
                && plan.Estado != EstadoPlanReabastecimiento.Devuelto)
            {
                throw new InvalidOperationException(
                    "Solo se puede enviar a autorización un plan en Borrador o Devuelto.");
            }

            var hayOrdenes = await _context.OrdenReposicion
                .AsNoTracking()
                .AnyAsync(o => o.PlanReabastecimientoId == id
                               && o.Estado != EstadoOrdenReposicion.Anulada
                               && o.Detalles.Any());

            if (!hayOrdenes)
            {
                throw new InvalidOperationException("El plan no tiene órdenes vigentes con líneas.");
            }

            var ahora = DateTime.UtcNow;

            // Si venía devuelto se limpia la decisión anterior (el nuevo envío la reemplaza)
            plan.Estado = EstadoPlanReabastecimiento.EnAutorizacion;
            plan.AutorizadoPorUsuarioId = null;
            plan.FechaAutorizacion = null;
            plan.ComentarioAutorizacion = null;
            plan.FechaModificacion = ahora;
            plan.ModificadoPorUsuarioId = usuario;

            var ciclo = await _context.CicloPlaneamiento.FirstAsync(c => c.Id == plan.CicloPlaneamientoId);
            MoverCiclo(ciclo, EstadoCicloPlaneamiento.Reabastecimiento, usuario, ahora);

            await GuardarAsync();
            return true;
        }

        // ---------------------------------------------------------------
        // AUTORIZAR
        // Solo un plan EnAutorizacion y por un usuario distinto al que lo elaboró.
        // La cantidad aprobada que no se ajustó queda igual a la sugerida; una orden
        // con todas sus líneas en cero se anula; las demás pasan a Emitida.
        // ---------------------------------------------------------------

        public async Task<bool> AutorizarAsync(int id, int? usuarioId, string? comentario)
        {
            var plan = await _context.PlanReabastecimiento.FirstOrDefaultAsync(p => p.Id == id);

            if (plan is null)
            {
                return false;
            }

            var usuario = await ValidarUsuarioAsync(usuarioId);
            ValidarPendienteDeDecision(plan, usuario);

            var ordenes = await _context.OrdenReposicion
                .Include(o => o.Detalles)
                .Where(o => o.PlanReabastecimientoId == id && o.Estado != EstadoOrdenReposicion.Anulada)
                .ToListAsync();

            var ahora = DateTime.UtcNow;
            var emitidas = 0;

            foreach (var orden in ordenes)
            {
                foreach (var d in orden.Detalles)
                {
                    d.CantidadAprobada ??= d.CantidadSugerida;
                    d.FechaModificacion = ahora;
                    d.ModificadoPorUsuarioId = usuario;
                }

                orden.FechaModificacion = ahora;
                orden.ModificadoPorUsuarioId = usuario;

                if (orden.Detalles.All(d => d.CantidadAprobada == 0))
                {
                    orden.Estado = EstadoOrdenReposicion.Anulada;
                }
                else
                {
                    orden.Estado = EstadoOrdenReposicion.Emitida;
                    emitidas++;
                }
            }

            if (emitidas == 0)
            {
                throw new InvalidOperationException(
                    "Todas las órdenes quedaron con cantidad aprobada cero. Devuelva el plan en lugar de autorizarlo.");
            }

            plan.Estado = EstadoPlanReabastecimiento.Autorizado;
            plan.AutorizadoPorUsuarioId = usuario;
            plan.FechaAutorizacion = ahora;
            plan.ComentarioAutorizacion = LimpiarComentario(comentario);
            plan.FechaModificacion = ahora;
            plan.ModificadoPorUsuarioId = usuario;

            await GuardarAsync();
            return true;
        }

        // ---------------------------------------------------------------
        // DEVOLVER
        // Exige un comentario. AutorizadoPorUsuarioId y FechaAutorizacion guardan
        // quién tomó la decisión y cuándo (igual que en políticas y modelos).
        // ---------------------------------------------------------------

        public async Task<bool> DevolverAsync(int id, int? usuarioId, string? comentario)
        {
            var plan = await _context.PlanReabastecimiento.FirstOrDefaultAsync(p => p.Id == id);

            if (plan is null)
            {
                return false;
            }

            var usuario = await ValidarUsuarioAsync(usuarioId);
            ValidarPendienteDeDecision(plan, usuario);

            var comentarioLimpio = LimpiarComentario(comentario);

            if (comentarioLimpio is null)
            {
                throw new InvalidOperationException("Para devolver un plan debe indicar el motivo.");
            }

            var ahora = DateTime.UtcNow;

            plan.Estado = EstadoPlanReabastecimiento.Devuelto;
            plan.AutorizadoPorUsuarioId = usuario;
            plan.FechaAutorizacion = ahora;
            plan.ComentarioAutorizacion = comentarioLimpio;
            plan.FechaModificacion = ahora;
            plan.ModificadoPorUsuarioId = usuario;

            var ciclo = await _context.CicloPlaneamiento.FirstAsync(c => c.Id == plan.CicloPlaneamientoId);
            MoverCiclo(ciclo, EstadoCicloPlaneamiento.DevueltoParaAjuste, usuario, ahora);

            await GuardarAsync();
            return true;
        }

        // ---------------------------------------------------------------
        // ENVIAR A PO.01
        // Solo un plan Autorizado. Las órdenes Emitida pasan a EnviadaAPO01.
        // OrdenCompraId queda vacío: lo completará PO.01 al generar la OC.
        // ---------------------------------------------------------------

        public async Task<bool> EnviarAPO01Async(int id, int? usuarioId)
        {
            var plan = await _context.PlanReabastecimiento.FirstOrDefaultAsync(p => p.Id == id);

            if (plan is null)
            {
                return false;
            }

            var usuario = await ValidarUsuarioAsync(usuarioId);

            if (plan.Estado != EstadoPlanReabastecimiento.Autorizado)
            {
                throw new InvalidOperationException("Solo se puede enviar a PO.01 un plan Autorizado.");
            }

            var ordenes = await _context.OrdenReposicion
                .Where(o => o.PlanReabastecimientoId == id && o.Estado == EstadoOrdenReposicion.Emitida)
                .ToListAsync();

            if (ordenes.Count == 0)
            {
                throw new InvalidOperationException("El plan no tiene órdenes emitidas para enviar.");
            }

            var ahora = DateTime.UtcNow;

            foreach (var orden in ordenes)
            {
                orden.Estado = EstadoOrdenReposicion.EnviadaAPO01;
                orden.FechaModificacion = ahora;
                orden.ModificadoPorUsuarioId = usuario;
            }

            plan.Estado = EstadoPlanReabastecimiento.EnviadoAPO01;
            plan.FechaEnvioPO01 = ahora;
            plan.FechaModificacion = ahora;
            plan.ModificadoPorUsuarioId = usuario;

            var ciclo = await _context.CicloPlaneamiento.FirstAsync(c => c.Id == plan.CicloPlaneamientoId);
            MoverCiclo(ciclo, EstadoCicloPlaneamiento.EnviadoAPO01, usuario, ahora);

            await GuardarAsync();
            return true;
        }

        // ---------------------------------------------------------------
        // AJUSTES SOBRE ÓRDENES Y LÍNEAS
        // ---------------------------------------------------------------

        // Cambia las fechas de una orden (plan Borrador o Devuelto).
        public async Task<bool> ProgramarOrdenAsync(int ordenId, ProgramarOrdenReposicionDto dto, int? usuarioId)
        {
            var orden = await _context.OrdenReposicion
                .Include(o => o.PlanReabastecimiento)
                .FirstOrDefaultAsync(o => o.Id == ordenId);

            if (orden is null)
            {
                return false;
            }

            var usuario = await ValidarUsuarioAsync(usuarioId);
            ValidarPlanEditable(orden.PlanReabastecimiento!);
            ValidarOrdenNoAnulada(orden);

            var emision = dto.FechaEmisionProgramada.Date;
            var entrega = dto.FechaEntregaEstimada.Date;

            if (emision < DateTime.UtcNow.Date)
            {
                throw new InvalidOperationException("La fecha de emisión no puede ser anterior a hoy.");
            }

            if (entrega < emision)
            {
                throw new InvalidOperationException(
                    "La fecha de entrega estimada no puede ser anterior a la de emisión.");
            }

            orden.FechaEmisionProgramada = emision;
            orden.FechaEntregaEstimada = entrega;
            orden.FechaModificacion = DateTime.UtcNow;
            orden.ModificadoPorUsuarioId = usuario;

            await GuardarAsync();
            return true;
        }

        // Anula una orden (plan Borrador o Devuelto).
        public async Task<bool> AnularOrdenAsync(int ordenId, int? usuarioId)
        {
            var orden = await _context.OrdenReposicion
                .Include(o => o.PlanReabastecimiento)
                .FirstOrDefaultAsync(o => o.Id == ordenId);

            if (orden is null)
            {
                return false;
            }

            var usuario = await ValidarUsuarioAsync(usuarioId);
            ValidarPlanEditable(orden.PlanReabastecimiento!);
            ValidarOrdenNoAnulada(orden);

            orden.Estado = EstadoOrdenReposicion.Anulada;
            orden.FechaModificacion = DateTime.UtcNow;
            orden.ModificadoPorUsuarioId = usuario;

            await GuardarAsync();
            return true;
        }

        // El Comité ajusta la cantidad que realmente autoriza (plan EnAutorizacion).
        // Quien elaboró el plan no puede ajustar: es parte de la decisión.
        public async Task<bool> AprobarCantidadAsync(long detalleId, int cantidad, int? usuarioId)
        {
            var detalle = await _context.OrdenReposicionDetalle
                .Include(d => d.OrdenReposicion)
                    .ThenInclude(o => o!.PlanReabastecimiento)
                .FirstOrDefaultAsync(d => d.Id == detalleId);

            if (detalle is null)
            {
                return false;
            }

            var usuario = await ValidarUsuarioAsync(usuarioId);
            var orden = detalle.OrdenReposicion!;

            ValidarPendienteDeDecision(orden.PlanReabastecimiento!, usuario);
            ValidarOrdenNoAnulada(orden);

            detalle.CantidadAprobada = cantidad;
            detalle.FechaModificacion = DateTime.UtcNow;
            detalle.ModificadoPorUsuarioId = usuario;

            await GuardarAsync();
            return true;
        }

        // ---------------------------------------------------------------
        // AUXILIARES PRIVADOS
        // ---------------------------------------------------------------

        private async Task<List<LineaSinOrigenDto>> ConstruirSinOrigenAsync(
            List<(Solicitud Solicitud, int Cantidad)> sinOrigen)
        {
            if (sinOrigen.Count == 0)
            {
                return new List<LineaSinOrigenDto>();
            }

            var productoIds = sinOrigen.Select(s => s.Solicitud.ProductoId).Distinct().ToList();
            var almacenIds = sinOrigen.Select(s => s.Solicitud.AlmacenId).Distinct().ToList();

            var productos = await _context.Producto
                .AsNoTracking()
                .Where(p => productoIds.Contains(p.Id))
                .Select(p => new { p.Id, p.SKU, p.Nombre })
                .ToDictionaryAsync(p => p.Id);

            var almacenes = await _context.Almacen
                .AsNoTracking()
                .Where(a => almacenIds.Contains(a.Id))
                .Select(a => new { a.Id, a.Nombre })
                .ToDictionaryAsync(a => a.Id);

            return sinOrigen
                .Select(s => new LineaSinOrigenDto(
                    productos.TryGetValue(s.Solicitud.ProductoId, out var p) ? p.SKU : string.Empty,
                    p?.Nombre ?? string.Empty,
                    almacenes.TryGetValue(s.Solicitud.AlmacenId, out var a) ? a.Nombre : string.Empty,
                    s.Cantidad,
                    "Sin proveedor con precio vigente ni excedente en CEDI."))
                .OrderBy(l => l.ProductoSku)
                .ToList();
        }

        // El ciclo solo avanza o se mueve entre los estados de reabastecimiento;
        // un ciclo cerrado no se toca.
        private static void MoverCiclo(
            CicloPlaneamiento ciclo,
            EstadoCicloPlaneamiento nuevoEstado,
            int usuario,
            DateTime ahora)
        {
            if (ciclo.Estado == EstadoCicloPlaneamiento.Cerrado || ciclo.Estado == nuevoEstado)
            {
                return;
            }

            ciclo.Estado = nuevoEstado;
            ciclo.FechaModificacion = ahora;
            ciclo.ModificadoPorUsuarioId = usuario;
        }

        private static void ValidarPendienteDeDecision(PlanReabastecimiento plan, int usuarioId)
        {
            if (plan.Estado != EstadoPlanReabastecimiento.EnAutorizacion)
            {
                throw new InvalidOperationException("Solo se puede decidir sobre un plan En autorización.");
            }

            if (plan.ElaboradoPorUsuarioId == usuarioId)
            {
                throw new InvalidOperationException(
                    "Quien elaboró el plan no puede decidir sobre él. La decisión debe tomarla otro usuario.");
            }
        }

        private static void ValidarPlanEditable(PlanReabastecimiento plan)
        {
            if (plan.Estado != EstadoPlanReabastecimiento.Borrador
                && plan.Estado != EstadoPlanReabastecimiento.Devuelto)
            {
                throw new InvalidOperationException(
                    "Solo se pueden modificar órdenes de un plan en Borrador o Devuelto.");
            }
        }

        private static void ValidarOrdenNoAnulada(OrdenReposicion orden)
        {
            if (orden.Estado == EstadoOrdenReposicion.Anulada)
            {
                throw new InvalidOperationException("La orden está anulada.");
            }
        }

        private async Task<int> ValidarUsuarioAsync(int? usuarioId)
        {
            if (!usuarioId.HasValue)
            {
                throw new InvalidOperationException("No se pudo identificar al usuario de la sesión.");
            }

            var existe = await _context.Usuario
                .AsNoTracking()
                .AnyAsync(u => u.UsuarioId == usuarioId.Value && u.Habilitado);

            if (!existe)
            {
                throw new InvalidOperationException("El usuario no existe o está inhabilitado.");
            }

            return usuarioId.Value;
        }

        private static string? LimpiarComentario(string? comentario)
        {
            return string.IsNullOrWhiteSpace(comentario) ? null : comentario.Trim();
        }

        private async Task GuardarAsync()
        {
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                throw new InvalidOperationException(
                    "No se pudo guardar el cambio. Verifique que el plan no haya sido modificado por otro usuario e intente nuevamente.");
            }
        }

        // Los nombres de los estados (enum) se arman en memoria para no depender
        // de cómo EF traduce Enum.ToString() a SQL.
        private static IQueryable<PlanFila> ConsultaBase(IQueryable<PlanReabastecimiento> consulta)
        {
            return consulta.Select(p => new PlanFila
            {
                Id = p.Id,
                CicloPlaneamientoId = p.CicloPlaneamientoId,
                CicloCodigo = p.CicloPlaneamiento != null ? p.CicloPlaneamiento.Codigo : string.Empty,
                PoliticaStockId = p.PoliticaStockId,
                PoliticaVersion = p.PoliticaStock != null ? p.PoliticaStock.Version : 0,
                Version = p.Version,
                Estado = p.Estado,
                ElaboradoPorUsuarioId = p.ElaboradoPorUsuarioId,
                ElaboradoPorNombre = p.ElaboradoPorUsuario != null
                    ? p.ElaboradoPorUsuario.Nombre + " " + p.ElaboradoPorUsuario.Apellidos
                    : string.Empty,
                AutorizadoPorUsuarioId = p.AutorizadoPorUsuarioId,
                AutorizadoPorNombre = p.AutorizadoPorUsuario != null
                    ? p.AutorizadoPorUsuario.Nombre + " " + p.AutorizadoPorUsuario.Apellidos
                    : null,
                FechaAutorizacion = p.FechaAutorizacion,
                ComentarioAutorizacion = p.ComentarioAutorizacion,
                FechaEnvioPO01 = p.FechaEnvioPO01,
                TotalOrdenes = p.Ordenes.Count(o => o.Estado != EstadoOrdenReposicion.Anulada),
                TotalLineas = p.Ordenes
                    .Where(o => o.Estado != EstadoOrdenReposicion.Anulada)
                    .SelectMany(o => o.Detalles)
                    .Count(),
                FechaCreacion = p.FechaCreacion
            });
        }

        private static PlanReabastecimientoDto MapearPlan(PlanFila f)
        {
            return new PlanReabastecimientoDto(
                f.Id,
                f.CicloPlaneamientoId,
                f.CicloCodigo,
                f.PoliticaStockId,
                f.PoliticaVersion,
                f.Version,
                (short)f.Estado,
                f.Estado.ToString(),
                f.ElaboradoPorUsuarioId,
                f.ElaboradoPorNombre,
                f.AutorizadoPorUsuarioId,
                f.AutorizadoPorNombre,
                f.FechaAutorizacion,
                f.ComentarioAutorizacion,
                f.FechaEnvioPO01,
                f.TotalOrdenes,
                f.TotalLineas,
                f.FechaCreacion);
        }

        // ---------------------------------------------------------------
        // CLASES INTERNAS
        // ---------------------------------------------------------------

        private sealed class NecesidadBase
        {
            public long Id { get; set; }
            public int PoliticaStockId { get; set; }
            public int ProductoId { get; set; }
            public int AlmacenId { get; set; }
            public decimal NecesidadNeta { get; set; }
            public decimal StockProyectado { get; set; }
        }

        private sealed class NivelStock
        {
            public int ProductoId { get; set; }
            public int AlmacenId { get; set; }
            public int StockMaximo { get; set; }
            public decimal LeadTimeDias { get; set; }
        }

        private sealed class Solicitud
        {
            public long NecesidadId { get; set; }
            public int ProductoId { get; set; }
            public int AlmacenId { get; set; }
            public int Cantidad { get; set; }
            public decimal LeadTimeDias { get; set; }
        }

        private sealed class PrecioFila
        {
            public int ProductoId { get; set; }
            public int ProveedorId { get; set; }
            public decimal PrecioUnitario { get; set; }
            public string MonedaCodigo { get; set; } = string.Empty;
            public int PlazoEntregaDias { get; set; }
        }

        private sealed class PlanFila
        {
            public int Id { get; set; }
            public int CicloPlaneamientoId { get; set; }
            public string CicloCodigo { get; set; } = string.Empty;
            public int PoliticaStockId { get; set; }
            public int PoliticaVersion { get; set; }
            public int Version { get; set; }
            public EstadoPlanReabastecimiento Estado { get; set; }
            public int ElaboradoPorUsuarioId { get; set; }
            public string ElaboradoPorNombre { get; set; } = string.Empty;
            public int? AutorizadoPorUsuarioId { get; set; }
            public string? AutorizadoPorNombre { get; set; }
            public DateTime? FechaAutorizacion { get; set; }
            public string? ComentarioAutorizacion { get; set; }
            public DateTime? FechaEnvioPO01 { get; set; }
            public int TotalOrdenes { get; set; }
            public int TotalLineas { get; set; }
            public DateTime FechaCreacion { get; set; }
        }

        private sealed class OrdenFila
        {
            public int Id { get; set; }
            public int PlanReabastecimientoId { get; set; }
            public TipoOrdenReposicion Tipo { get; set; }
            public int? ProveedorId { get; set; }
            public string? Proveedor { get; set; }
            public int? AlmacenOrigenId { get; set; }
            public string? AlmacenOrigen { get; set; }
            public int AlmacenDestinoId { get; set; }
            public string AlmacenDestino { get; set; } = string.Empty;
            public DateTime FechaEmisionProgramada { get; set; }
            public DateTime FechaEntregaEstimada { get; set; }
            public EstadoOrdenReposicion Estado { get; set; }
            public int TotalLineas { get; set; }
            public int UnidadesSugeridas { get; set; }
            public int UnidadesAprobadas { get; set; }
            public decimal MontoEstimado { get; set; }
        }
    }
}
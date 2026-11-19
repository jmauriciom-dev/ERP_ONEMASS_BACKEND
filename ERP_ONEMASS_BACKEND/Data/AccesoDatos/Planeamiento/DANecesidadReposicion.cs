using ERP_ONEMASS_BACKEND.Models.DTOs.Planeamiento;
using ERP_ONEMASS_BACKEND.Models.Entidades.Planeamiento;
using ERP_ONEMASS_BACKEND.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Planeamiento
{
    // PE.01.04.01 - Cálculo de necesidades netas de reposición.
    // Necesidad = demanda del horizonte - stock disponible - stock en tránsito.
    // StockProyectado, NecesidadNeta y RequiereReposicion los calcula la base de datos.
    //
    // Los métodos lanzan InvalidOperationException si una regla no se cumple (400)
    // y devuelven null si el ciclo no existe (404).
    public class DANecesidadReposicion
    {
        private const int TamanoMaximo = 200;
        private const int TamanoPorDefecto = 50;

        private readonly ApplicationDbContext _context;

        public DANecesidadReposicion(ApplicationDbContext context)
        {
            _context = context;
        }

        // ---------------------------------------------------------------
        // CONSULTAS
        // ---------------------------------------------------------------

        // Devuelve null si el ciclo no existe. Si aún no se calculó, todo viene en cero.
        public async Task<NecesidadReposicionResumenDto?> ObtenerResumenAsync(int cicloId)
        {
            if (!await ExisteCicloAsync(cicloId))
            {
                return null;
            }

            var filas = await _context.NecesidadReposicion
                .AsNoTracking()
                .Where(n => n.CicloPlaneamientoId == cicloId)
                .Select(n => new
                {
                    n.RequiereReposicion,
                    n.NecesidadNeta,
                    n.HorizonteDias,
                    n.PoliticaStockId,
                    PoliticaVersion = n.PoliticaStock!.Version,
                    n.FechaCalculo
                })
                .ToListAsync();

            if (filas.Count == 0)
            {
                return new NecesidadReposicionResumenDto(0, 0, 0m, 0, 0, 0, null);
            }

            var primera = filas[0];

            return new NecesidadReposicionResumenDto(
                filas.Count,
                filas.Count(f => f.RequiereReposicion),
                filas.Sum(f => f.NecesidadNeta),
                primera.HorizonteDias,
                primera.PoliticaStockId,
                primera.PoliticaVersion,
                filas.Max(f => f.FechaCalculo));
        }

        // Devuelve null si el ciclo no existe.
        public async Task<List<AlmacenNecesidadDto>?> ListarAlmacenesAsync(int cicloId)
        {
            if (!await ExisteCicloAsync(cicloId))
            {
                return null;
            }

            return await _context.NecesidadReposicion
                .AsNoTracking()
                .Where(n => n.CicloPlaneamientoId == cicloId)
                .Select(n => new AlmacenNecesidadDto(n.AlmacenId, n.Almacen!.Nombre))
                .Distinct()
                .OrderBy(a => a.Nombre)
                .ToListAsync();
        }

        // Devuelve null si el ciclo no existe.
        public async Task<PaginaResultadoDto<NecesidadReposicionDto>?> ListarAsync(
            int cicloId,
            int? almacenId,
            short? claseId,
            bool? soloRequiere,
            int pagina,
            int tamano)
        {
            if (!await ExisteCicloAsync(cicloId))
            {
                return null;
            }

            (pagina, tamano) = Normalizar(pagina, tamano);

            IQueryable<NecesidadReposicion> consulta = _context.NecesidadReposicion
                .AsNoTracking()
                .Where(n => n.CicloPlaneamientoId == cicloId);

            if (almacenId.HasValue)
            {
                consulta = consulta.Where(n => n.AlmacenId == almacenId.Value);
            }

            if (soloRequiere == true)
            {
                consulta = consulta.Where(n => n.RequiereReposicion);
            }

            if (claseId.HasValue)
            {
                var clase = (ClaseAbc)claseId.Value;

                consulta = consulta.Where(n => _context.PoliticaStockDetalle.Any(d =>
                    d.PoliticaStockId == n.PoliticaStockId
                    && d.ProductoId == n.ProductoId
                    && d.AlmacenId == n.AlmacenId
                    && d.ClaseAbc == clase));
            }

            var total = await consulta.CountAsync();

            var filas = await consulta
                .OrderByDescending(n => n.RequiereReposicion)
                .ThenByDescending(n => n.NecesidadNeta)
                .ThenBy(n => n.Producto!.SKU)
                .Skip((pagina - 1) * tamano)
                .Take(tamano)
                .Select(n => new NecesidadFila
                {
                    Id = n.Id,
                    ProductoId = n.ProductoId,
                    ProductoSku = n.Producto!.SKU,
                    Producto = n.Producto.Nombre,
                    AlmacenId = n.AlmacenId,
                    Almacen = n.Almacen!.Nombre,
                    Clase = _context.PoliticaStockDetalle
                        .Where(d => d.PoliticaStockId == n.PoliticaStockId
                                    && d.ProductoId == n.ProductoId
                                    && d.AlmacenId == n.AlmacenId)
                        .Select(d => d.ClaseAbc)
                        .FirstOrDefault(),
                    HorizonteDias = n.HorizonteDias,
                    DemandaHorizonte = n.DemandaHorizonte,
                    StockDisponible = n.StockDisponible,
                    StockEnTransito = n.StockEnTransito,
                    StockMinimo = n.StockMinimo,
                    StockProyectado = n.StockProyectado,
                    NecesidadNeta = n.NecesidadNeta,
                    RequiereReposicion = n.RequiereReposicion
                })
                .ToListAsync();

            var items = filas.Select(Mapear).ToList();
            return new PaginaResultadoDto<NecesidadReposicionDto>(items, total, pagina, tamano);
        }

        // ---------------------------------------------------------------
        // CALCULAR
        // Reemplaza las necesidades del ciclo (índice único ciclo + producto + almacén).
        // ---------------------------------------------------------------

        public async Task<NecesidadReposicionResumenDto> CalcularAsync(CalcularNecesidadesDto dto)
        {
            await ValidarCicloAsync(dto.CicloPlaneamientoId);

            // 1. Política de stock vigente del ciclo
            var politica = await _context.PoliticaStock
                .AsNoTracking()
                .Where(p => p.CicloPlaneamientoId == dto.CicloPlaneamientoId
                            && p.Habilitado
                            && p.Estado == EstadoPoliticaStock.Vigente)
                .Select(p => new { p.Id, p.ModeloDemandaId })
                .FirstOrDefaultAsync();

            if (politica is null)
            {
                throw new InvalidOperationException(
                    "El ciclo no tiene una política de stock vigente. Apruébela en PE.01.03.02 antes de calcular las necesidades.");
            }

            // 2. Si ya hay órdenes creadas desde estas necesidades, no se puede recalcular
            var hayOrdenes = await _context.OrdenReposicionDetalle
                .AsNoTracking()
                .AnyAsync(d => d.NecesidadReposicion!.CicloPlaneamientoId == dto.CicloPlaneamientoId);

            if (hayOrdenes)
            {
                throw new InvalidOperationException(
                    "Ya existen órdenes de reposición generadas a partir de las necesidades de este ciclo; no se pueden recalcular.");
            }

            // 3. SKU y almacenes a calcular, con su stock mínimo
            var niveles = await _context.PoliticaStockDetalle
                .AsNoTracking()
                .Where(d => d.PoliticaStockId == politica.Id)
                .Select(d => new { d.ProductoId, d.AlmacenId, d.StockMinimo })
                .ToListAsync();

            if (niveles.Count == 0)
            {
                throw new InvalidOperationException("La política de stock vigente no tiene detalles.");
            }

            var almacenIds = niveles.Select(n => n.AlmacenId).Distinct().ToList();

            // 4. Horizonte: desde la primera fecha pronosticada a partir de hoy
            var hoy = DateTime.UtcNow.Date;

            var fechas = await _context.PronosticoDemanda
                .AsNoTracking()
                .Where(p => p.ModeloDemandaId == politica.ModeloDemandaId && p.Fecha >= hoy)
                .Select(p => p.Fecha)
                .Distinct()
                .OrderBy(f => f)
                .ToListAsync();

            if (fechas.Count == 0)
            {
                throw new InvalidOperationException(
                    "El modelo de la política no tiene pronósticos desde hoy en adelante.");
            }

            var desde = fechas[0].Date;
            var hasta = desde.AddDays(dto.HorizonteDias - 1);
            var diasCubiertos = fechas.Count(f => f.Date <= hasta);

            if (diasCubiertos < dto.HorizonteDias)
            {
                throw new InvalidOperationException(
                    "El pronóstico solo cubre " + diasCubiertos + " día(s) desde el "
                    + desde.ToString("dd/MM/yyyy") + "; reduzca el horizonte o genere un pronóstico más largo.");
            }

            // 5. Demanda del horizonte por SKU y almacén
            var demanda = await _context.PronosticoDemanda
                .AsNoTracking()
                .Where(p => p.ModeloDemandaId == politica.ModeloDemandaId
                            && p.Fecha >= desde
                            && p.Fecha <= hasta)
                .GroupBy(p => new { p.ProductoId, p.AlmacenId })
                .Select(g => new
                {
                    g.Key.ProductoId,
                    g.Key.AlmacenId,
                    Suma = g.Sum(x => x.DemandaPronosticada)
                })
                .ToDictionaryAsync(x => (x.ProductoId, x.AlmacenId), x => x.Suma);

            // 6. Stock disponible actual
            var disponible = await _context.StockUbicacion
                .AsNoTracking()
                .Where(s => s.Habilitado && almacenIds.Contains(s.AlmacenId))
                .GroupBy(s => new { s.ProductoId, s.AlmacenId })
                .Select(g => new
                {
                    g.Key.ProductoId,
                    g.Key.AlmacenId,
                    Total = g.Sum(x => x.CantidadDisponible)
                })
                .ToDictionaryAsync(x => (x.ProductoId, x.AlmacenId), x => (decimal)x.Total);

            // 7. Stock en tránsito
            var transito = await CalcularTransitoAsync(almacenIds, dto.IncluirOrdenesCompra);

            // 8. Filas nuevas
            var ahora = DateTime.UtcNow;
            var nuevas = new List<NecesidadReposicion>(niveles.Count);

            foreach (var n in niveles)
            {
                demanda.TryGetValue((n.ProductoId, n.AlmacenId), out var demandaHorizonte);
                disponible.TryGetValue((n.ProductoId, n.AlmacenId), out var stockDisponible);
                transito.TryGetValue((n.ProductoId, n.AlmacenId), out var stockEnTransito);

                nuevas.Add(new NecesidadReposicion
                {
                    CicloPlaneamientoId = dto.CicloPlaneamientoId,
                    PoliticaStockId = politica.Id,
                    ProductoId = n.ProductoId,
                    AlmacenId = n.AlmacenId,
                    FechaCalculo = ahora,
                    HorizonteDias = dto.HorizonteDias,
                    DemandaHorizonte = Math.Round(Math.Max(0m, demandaHorizonte), 3),
                    StockDisponible = Math.Round(Math.Max(0m, stockDisponible), 3),
                    StockEnTransito = Math.Round(Math.Max(0m, stockEnTransito), 3),
                    StockMinimo = n.StockMinimo
                });
            }

            // 9. Se reemplaza lo anterior del ciclo en una transacción
            try
            {
                var estrategia = _context.Database.CreateExecutionStrategy();

                await estrategia.ExecuteAsync(async () =>
                {
                    await using var transaccion = await _context.Database.BeginTransactionAsync();

                    await _context.NecesidadReposicion
                        .Where(n => n.CicloPlaneamientoId == dto.CicloPlaneamientoId)
                        .ExecuteDeleteAsync();

                    _context.NecesidadReposicion.AddRange(nuevas);
                    await _context.SaveChangesAsync();

                    await transaccion.CommitAsync();
                });
            }
            catch (DbUpdateException)
            {
                throw new InvalidOperationException(
                    "No se pudieron guardar las necesidades. Intente nuevamente.");
            }

            return (await ObtenerResumenAsync(dto.CicloPlaneamientoId))!;
        }

        // ---------------------------------------------------------------
        // AUXILIARES PRIVADOS
        // ---------------------------------------------------------------

        // Tránsito = pedidos de reposición EN_RUTA hacia el almacén
        //          + (opcional) líneas pendientes de órdenes de compra.
        // La orden de compra apunta a una sucursal, no a un almacén: solo se asigna cuando
        // esa sucursal tiene UN único almacén dentro de la política. Si tiene varios no se
        // reparte, para no inventar el destino.
        private async Task<Dictionary<(int, int), decimal>> CalcularTransitoAsync(
            List<int> almacenIds,
            bool incluirOrdenesCompra)
        {
            var resultado = new Dictionary<(int, int), decimal>();

            var enRuta = await _context.PedidoReposicionDetalle
                .AsNoTracking()
                .Where(d => d.PedidoReposicion.Estado == EstadoPedidoReposicion.EnRuta
                            && almacenIds.Contains(d.PedidoReposicion.AlmacenDestinoId))
                .GroupBy(d => new { d.ProductoId, d.PedidoReposicion.AlmacenDestinoId })
                .Select(g => new
                {
                    g.Key.ProductoId,
                    AlmacenId = g.Key.AlmacenDestinoId,
                    Total = g.Sum(x => x.CantidadSolicitada)
                })
                .ToListAsync();

            foreach (var fila in enRuta)
            {
                Sumar(resultado, fila.ProductoId, fila.AlmacenId, fila.Total);
            }

            if (!incluirOrdenesCompra)
            {
                return resultado;
            }

            var almacenesConSucursal = await _context.Almacen
                .AsNoTracking()
                .Where(a => almacenIds.Contains(a.Id) && a.SucursalId != null)
                .Select(a => new { a.Id, SucursalId = a.SucursalId!.Value })
                .ToListAsync();

            var almacenPorSucursal = almacenesConSucursal
                .GroupBy(a => a.SucursalId)
                .Where(g => g.Count() == 1)
                .ToDictionary(g => g.Key, g => g.First().Id);

            if (almacenPorSucursal.Count == 0)
            {
                return resultado;
            }

            var sucursalIds = almacenPorSucursal.Keys.ToList();

            var pendientes = await _context.OrdenCompraDetalle
                .AsNoTracking()
                .Where(d => d.ProductoId != null
                            && d.Estado != EstadoOC.DetalleAnulado
                            && d.Estado != EstadoOC.DetalleRecibido
                            && d.CantidadOrdenada > d.CantidadRecibida
                            && d.OrdenCompra.SucursalId != null
                            && sucursalIds.Contains(d.OrdenCompra.SucursalId!.Value)
                            && (d.OrdenCompra.Estado == EstadoOC.Emitida
                                || d.OrdenCompra.Estado == EstadoOC.Enviada
                                || d.OrdenCompra.Estado == EstadoOC.RecibidaParcial))
                .GroupBy(d => new { d.ProductoId, d.OrdenCompra.SucursalId })
                .Select(g => new
                {
                    ProductoId = g.Key.ProductoId!.Value,
                    SucursalId = g.Key.SucursalId!.Value,
                    Pendiente = g.Sum(x => x.CantidadOrdenada - x.CantidadRecibida)
                })
                .ToListAsync();

            foreach (var fila in pendientes)
            {
                if (almacenPorSucursal.TryGetValue(fila.SucursalId, out var almacenId))
                {
                    Sumar(resultado, fila.ProductoId, almacenId, fila.Pendiente);
                }
            }

            return resultado;
        }

        private static void Sumar(
            Dictionary<(int, int), decimal> acumulado,
            int productoId,
            int almacenId,
            decimal valor)
        {
            acumulado.TryGetValue((productoId, almacenId), out var actual);
            acumulado[(productoId, almacenId)] = actual + valor;
        }

        private async Task ValidarCicloAsync(int cicloId)
        {
            var existe = await _context.CicloPlaneamiento
                .AsNoTracking()
                .AnyAsync(c => c.Id == cicloId && c.Habilitado);

            if (!existe)
            {
                throw new InvalidOperationException(
                    "El ciclo de planeamiento no existe o está inhabilitado.");
            }
        }

        private Task<bool> ExisteCicloAsync(int cicloId)
        {
            return _context.CicloPlaneamiento
                .AsNoTracking()
                .AnyAsync(c => c.Id == cicloId);
        }

        private static NecesidadReposicionDto Mapear(NecesidadFila f)
        {
            return new NecesidadReposicionDto(
                f.Id,
                f.ProductoId,
                f.ProductoSku,
                f.Producto,
                f.AlmacenId,
                f.Almacen,
                (short)f.Clase,
                f.Clase.ToString(),
                f.HorizonteDias,
                f.DemandaHorizonte,
                f.StockDisponible,
                f.StockEnTransito,
                f.StockMinimo,
                f.StockProyectado,
                f.NecesidadNeta,
                f.RequiereReposicion);
        }

        private static (int Pagina, int Tamano) Normalizar(int pagina, int tamano)
        {
            if (pagina < 1)
            {
                pagina = 1;
            }

            if (tamano < 1)
            {
                tamano = TamanoPorDefecto;
            }

            if (tamano > TamanoMaximo)
            {
                tamano = TamanoMaximo;
            }

            return (pagina, tamano);
        }

        private sealed class NecesidadFila
        {
            public long Id { get; set; }
            public int ProductoId { get; set; }
            public string ProductoSku { get; set; } = string.Empty;
            public string Producto { get; set; } = string.Empty;
            public int AlmacenId { get; set; }
            public string Almacen { get; set; } = string.Empty;
            public ClaseAbc Clase { get; set; }
            public short HorizonteDias { get; set; }
            public decimal DemandaHorizonte { get; set; }
            public decimal StockDisponible { get; set; }
            public decimal StockEnTransito { get; set; }
            public int StockMinimo { get; set; }
            public decimal StockProyectado { get; set; }
            public decimal NecesidadNeta { get; set; }
            public bool RequiereReposicion { get; set; }
        }
    }
}
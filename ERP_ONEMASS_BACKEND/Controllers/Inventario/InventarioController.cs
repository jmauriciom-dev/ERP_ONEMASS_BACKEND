using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Models.Entidades.Inventario;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;

namespace ERP_ONEMASS_BACKEND.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class InventarioController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public InventarioController(ApplicationDbContext context)
        {
            _context = context;
        }

        // =========================================================================
        // 1. OBTENER EL KARDEX (Pestañas 2 y 3 de Angular)
        // GET: api/inventario/kardex
        // =========================================================================
        [HttpGet("kardex")]
        public async Task<IActionResult> ObtenerKardex()
        {
            await AsegurarDatosBaseAsync();

            var registrosKardex = await _context.Set<Kardex>()
                .Include(k => k.Producto)
                    .ThenInclude(p => p!.CategoriaProducto)
                .Include(k => k.Producto)
                    .ThenInclude(p => p!.Lotes)
                .Include(k => k.MovimientoInventario)
                    .ThenInclude(m => m!.Lote)
                .OrderByDescending(k => k.FechaTransaccion)
                .ThenByDescending(k => k.Id)
                .ToListAsync();

            var resultado = registrosKardex.Select(k =>
            {
                var loteAsociado = k.MovimientoInventario?.Lote
                    ?? k.Producto?.Lotes.Where(l => l.Activo).OrderBy(l => l.FechaVencimiento).FirstOrDefault();

                var fechaVenc = loteAsociado?.FechaVencimiento ?? DateTime.Now.AddMonths(6);
                var stock = k.SaldoFisico;
                var stockMin = k.Producto?.StockMinimo ?? 20;

                string estado = "Optimo";
                if (stock <= stockMin)
                    estado = "Quiebre Stock";
                else if ((fechaVenc - DateTime.Now).TotalDays <= 7)
                    estado = "Próximo a Vencer";

                string condicion = k.Producto?.CategoriaProducto?.CondicionAlmacenamientoDefault ?? "SECO";

                return new
                {
                    fecha = k.FechaTransaccion.ToString("yyyy-MM-dd"),
                    docRef = !string.IsNullOrEmpty(k.MovimientoInventario?.DocumentoReferencia)
                        ? k.MovimientoInventario.DocumentoReferencia
                        : $"MOV-{k.Id}",
                    tipo = k.CantidadEntrada > 0 ? "INGRESO" : "SALIDA",
                    sku = k.Producto?.SKU ?? "SIN-SKU",
                    descripcion = k.Producto?.Nombre ?? "Producto sin descripción",
                    precio = k.Producto?.PrecioVentaBase ?? k.CostoUnitario,
                    zona = condicion.ToUpper().Contains("FRIO") ? "frio" : "seco",
                    lote = loteAsociado?.CodigoLote ?? "S/L",
                    vencimiento = fechaVenc.ToString("yyyy-MM-dd"),
                    stockActual = stock,
                    estado = estado
                };
            });

            return Ok(resultado);
        }

        // =========================================================================
        // 2. REGISTRAR INGRESO Y UBICACIÓN (Pestaña 1 de Angular)
        // POST: api/inventario/ubicacion
        // =========================================================================
        [HttpPost("ubicacion")]
        public async Task<IActionResult> RegistrarUbicacion([FromBody] RegistroUbicacionDto dto)
        {
            if (dto.Cantidad <= 0)
                return BadRequest(new { mensaje = "La cantidad debe ser mayor a 0." });

            await AsegurarDatosBaseAsync();

            string condicionZona = dto.Zona.ToLower() == "frio" ? "FRIO" : "SECO";

            // 1. Obtener Almacén, Zona y Anaquel correspondiente
            var almacen = await _context.Set<Almacen>().FirstAsync();
            var zonaAlmacen = await _context.Set<ZonaAlmacen>()
                .FirstOrDefaultAsync(z => z.CondicionAmbiente == condicionZona)
                ?? await _context.Set<ZonaAlmacen>().FirstAsync();

            var anaquel = await _context.Set<UbicacionAnaquel>()
                .FirstOrDefaultAsync(u => u.ZonaAlmacenId == zonaAlmacen.Id)
                ?? await _context.Set<UbicacionAnaquel>().FirstAsync();

            // 2. Buscar o crear el Producto por SKU
            string skuLimpio = dto.Sku.Trim().ToUpper();
            var producto = await _context.Set<Producto>()
                .FirstOrDefaultAsync(p => p.SKU == skuLimpio);

            if (producto == null)
            {
                var categoria = await _context.Set<CategoriaProducto>()
                    .FirstOrDefaultAsync(c => c.CondicionAlmacenamientoDefault == condicionZona)
                    ?? await _context.Set<CategoriaProducto>().FirstAsync();

                var unidad = await _context.Set<UnidadMedida>().FirstAsync();

                producto = new Producto
                {
                    SKU = skuLimpio,
                    CodigoBarras = "775" + Random.Shared.Next(100000000, 999999999).ToString(),
                    Nombre = $"Producto Recibido ({dto.OrdenCompra.ToUpper()})",
                    Descripcion = "Producto registrado desde recepción PO.03",
                    CategoriaProductoId = categoria.Id,
                    UnidadMedidaId = unidad.Id,
                    PesoKg = 1.0m,
                    VolumenM3 = 0.01m,
                    PrecioVentaBase = 4.50m,
                    StockMinimo = 20,
                    StockMaximo = 500,
                    PuntoReorden = 40,
                    Activo = true
                };
                _context.Set<Producto>().Add(producto);
                await _context.SaveChangesAsync();
            }

            // 3. Crear el Lote
            var nuevoLote = new Lote
            {
                CodigoLote = dto.Lote.Trim().ToUpper(),
                ProductoId = producto.Id,
                FechaFabricacion = DateTime.Now,
                FechaVencimiento = dto.Vencimiento,
                EstadoCalidad = "Optimo",
                Bloqueado = false,
                Activo = true
            };
            _context.Set<Lote>().Add(nuevoLote);
            await _context.SaveChangesAsync();

            // 4. Registrar MovimientoInventario
            var movimiento = new MovimientoInventario
            {
                ProductoId = producto.Id,
                AlmacenId = almacen.Id,
                LoteId = nuevoLote.Id,
                TipoMovimiento = "INGRESO",
                Cantidad = dto.Cantidad,
                DocumentoReferencia = dto.OrdenCompra.Trim().ToUpper(),
                FechaMovimiento = DateTime.Now,
                Observacion = $"Asignado a zona {condicionZona} - Anaquel {anaquel.CodigoUbicacion}"
            };
            _context.Set<MovimientoInventario>().Add(movimiento);
            await _context.SaveChangesAsync();

            // 5. Registrar o actualizar StockUbicacion
            var stockUbicacion = await _context.Set<StockUbicacion>()
                .FirstOrDefaultAsync(s => s.ProductoId == producto.Id && s.UbicacionAnaquelId == anaquel.Id && s.LoteId == nuevoLote.Id);

            if (stockUbicacion == null)
            {
                stockUbicacion = new StockUbicacion
                {
                    ProductoId = producto.Id,
                    AlmacenId = almacen.Id,
                    UbicacionAnaquelId = anaquel.Id,
                    LoteId = nuevoLote.Id,
                    CantidadFisica = dto.Cantidad,
                    CantidadReservada = 0,
                    CantidadCuarentena = 0,
                    CantidadDisponible = dto.Cantidad
                };
                _context.Set<StockUbicacion>().Add(stockUbicacion);
            }
            else
            {
                stockUbicacion.CantidadFisica += dto.Cantidad;
                stockUbicacion.CantidadDisponible += dto.Cantidad;
            }

            // 6. Calcular saldo y registrar en Kardex
            var ultimoKardex = await _context.Set<Kardex>()
                .Where(k => k.ProductoId == producto.Id && k.AlmacenId == almacen.Id)
                .OrderByDescending(k => k.FechaTransaccion)
                .ThenByDescending(k => k.Id)
                .FirstOrDefaultAsync();

            int nuevoSaldo = (ultimoKardex?.SaldoFisico ?? 0) + dto.Cantidad;

            var nuevoKardex = new Kardex
            {
                ProductoId = producto.Id,
                AlmacenId = almacen.Id,
                MovimientoInventarioId = movimiento.Id,
                FechaTransaccion = DateTime.Now,
                TipoOperacionSunat = "02",
                CantidadEntrada = dto.Cantidad,
                CantidadSalida = 0,
                SaldoFisico = nuevoSaldo,
                CostoUnitario = producto.PrecioVentaBase,
                CostoTotal = nuevoSaldo * producto.PrecioVentaBase
            };
            _context.Set<Kardex>().Add(nuevoKardex);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                mensaje = $"INGRESO guardado en BD para el SKU {producto.SKU} asociado a la OC {dto.OrdenCompra.ToUpper()}.",
                saldoActual = nuevoSaldo
            });
        }

        // =========================================================================
        // 3. REGULARIZAR MERMAS DE AUDITORÍA (Pestaña 3 de Angular)
        // POST: api/inventario/regularizar-merma
        // =========================================================================
        [HttpPost("regularizar-merma")]
        public async Task<IActionResult> RegularizarMerma([FromBody] RegularizacionMermaDto dto)
        {
            await AsegurarDatosBaseAsync();
            var almacen = await _context.Set<Almacen>().FirstAsync();

            foreach (var item in dto.ItemsConDiferencia)
            {
                var producto = await _context.Set<Producto>()
                    .Include(p => p.Lotes)
                    .FirstOrDefaultAsync(p => p.SKU == item.Sku);

                if (producto == null) continue;

                int cantidadFaltante = Math.Abs(item.Diferencia);
                if (cantidadFaltante == 0) continue;

                var loteActivo = producto.Lotes.FirstOrDefault(l => l.Activo);

                var movimientoMerma = new MovimientoInventario
                {
                    ProductoId = producto.Id,
                    AlmacenId = almacen.Id,
                    LoteId = loteActivo?.Id,
                    TipoMovimiento = "SALIDA",
                    Cantidad = cantidadFaltante,
                    DocumentoReferencia = $"MERMA-{dto.TipoMerma.ToUpper()}",
                    FechaMovimiento = DateTime.Now,
                    Observacion = string.IsNullOrWhiteSpace(dto.Observaciones) ? "Ajuste por auditoría PO.03" : dto.Observaciones
                };
                _context.Set<MovimientoInventario>().Add(movimientoMerma);
                await _context.SaveChangesAsync();

                var nuevoKardex = new Kardex
                {
                    ProductoId = producto.Id,
                    AlmacenId = almacen.Id,
                    MovimientoInventarioId = movimientoMerma.Id,
                    FechaTransaccion = DateTime.Now,
                    TipoOperacionSunat = "13",
                    CantidadEntrada = 0,
                    CantidadSalida = cantidadFaltante,
                    SaldoFisico = item.ConteoFisico,
                    CostoUnitario = producto.PrecioVentaBase,
                    CostoTotal = item.ConteoFisico * producto.PrecioVentaBase
                };
                _context.Set<Kardex>().Add(nuevoKardex);
            }

            await _context.SaveChangesAsync();
            return Ok(new { mensaje = "Ajuste contable registrado en BD y descontado del Kardex." });
        }

        // =========================================================================
        // MÉTODO AUXILIAR: CREA DATOS MAESTROS EN BD SI LAS TABLAS ESTÁN VACÍAS
        // =========================================================================
        private async Task AsegurarDatosBaseAsync()
        {
            if (!await _context.Set<UnidadMedida>().AnyAsync())
            {
                _context.Set<UnidadMedida>().Add(new UnidadMedida
                {
                    CodigoSunat = "NIU",
                    Abreviatura = "UND",
                    Nombre = "Unidades",
                    PermiteDecimales = false,
                    FactorConversionUnidades = 1,
                    Activo = true
                });
                await _context.SaveChangesAsync();
            }

            if (!await _context.Set<CategoriaProducto>().AnyAsync())
            {
                _context.Set<CategoriaProducto>().AddRange(
                    new CategoriaProducto { Codigo = "CAT-FRIO", Nombre = "Lácteos y Refrigerados", Descripcion = "Cadena de frío", CondicionAlmacenamientoDefault = "FRIO", EsPerecedero = true, Activo = true },
                    new CategoriaProducto { Codigo = "CAT-SECO", Nombre = "Abarrotes Secos", Descripcion = "Almacenamiento en rack seco", CondicionAlmacenamientoDefault = "SECO", EsPerecedero = false, Activo = true }
                );
                await _context.SaveChangesAsync();
            }

            if (!await _context.Set<Almacen>().AnyAsync())
            {
                var almacen = new Almacen
                {
                    Codigo = "ALM-MASS01",
                    Nombre = "CEDI / Tienda Local",
                    TipoAlmacen = "TIENDA",
                    Direccion = "Sede Principal Tiendas Mass",
                    Ubigeo = "150801",
                    CapacidadTotalM3 = 500m,
                    Activo = true
                };
                _context.Set<Almacen>().Add(almacen);
                await _context.SaveChangesAsync();

                var zonaFrio = new ZonaAlmacen { AlmacenId = almacen.Id, Codigo = "Z-FRIO", Nombre = "Cámara de Frío", CondicionAmbiente = "FRIO", TemperaturaMinimaC = 2, TemperaturaMaximaC = 8, CapacidadM3 = 150m, Activo = true };
                var zonaSeco = new ZonaAlmacen { AlmacenId = almacen.Id, Codigo = "Z-SECO", Nombre = "Rack Seco / Góndola", CondicionAmbiente = "SECO", CapacidadM3 = 350m, Activo = true };
                _context.Set<ZonaAlmacen>().AddRange(zonaFrio, zonaSeco);
                await _context.SaveChangesAsync();

                _context.Set<UbicacionAnaquel>().AddRange(
                    new UbicacionAnaquel { ZonaAlmacenId = zonaFrio.Id, CodigoUbicacion = "CF-01-01", Pasillo = "01", Rack = "01", Nivel = "01", PesoMaximoKg = 500m, VolumenMaximoM3 = 10m, Activo = true },
                    new UbicacionAnaquel { ZonaAlmacenId = zonaSeco.Id, CodigoUbicacion = "RS-01-01", Pasillo = "02", Rack = "01", Nivel = "01", PesoMaximoKg = 800m, VolumenMaximoM3 = 20m, Activo = true }
                );
                await _context.SaveChangesAsync();
            }

            // Si aún no hay registros en Kardex, sembramos los 3 productos iniciales de Tiendas Mass
            if (!await _context.Set<Kardex>().AnyAsync())
            {
                var unidad = await _context.Set<UnidadMedida>().FirstAsync();
                var catFrio = await _context.Set<CategoriaProducto>().FirstAsync(c => c.CondicionAlmacenamientoDefault == "FRIO");
                var catSeco = await _context.Set<CategoriaProducto>().FirstAsync(c => c.CondicionAlmacenamientoDefault == "SECO");
                var almacen = await _context.Set<Almacen>().FirstAsync();

                var p1 = new Producto { SKU = "MASS-001", CodigoBarras = "775000000001", Nombre = "Leche Fresca Bells 1L", Descripcion = "Leche Fresca", CategoriaProductoId = catFrio.Id, UnidadMedidaId = unidad.Id, PrecioVentaBase = 4.50m, StockMinimo = 20, StockMaximo = 200, PuntoReorden = 30, Activo = true };
                var p2 = new Producto { SKU = "MASS-002", CodigoBarras = "775000000002", Nombre = "Arroz Extra Mass 1Kg", Descripcion = "Arroz Extra", CategoriaProductoId = catSeco.Id, UnidadMedidaId = unidad.Id, PrecioVentaBase = 3.80m, StockMinimo = 20, StockMaximo = 300, PuntoReorden = 50, Activo = true };
                var p3 = new Producto { SKU = "MASS-003", CodigoBarras = "775000000003", Nombre = "Yogurt Fresa 1L", Descripcion = "Yogurt Fresa", CategoriaProductoId = catFrio.Id, UnidadMedidaId = unidad.Id, PrecioVentaBase = 6.20m, StockMinimo = 15, StockMaximo = 150, PuntoReorden = 25, Activo = true };
                _context.Set<Producto>().AddRange(p1, p2, p3);
                await _context.SaveChangesAsync();

                var l1 = new Lote { CodigoLote = "L-8472", ProductoId = p1.Id, FechaFabricacion = DateTime.Now.AddDays(-10), FechaVencimiento = DateTime.Now.AddDays(15), EstadoCalidad = "Optimo", Activo = true };
                var l2 = new Lote { CodigoLote = "L-1102", ProductoId = p2.Id, FechaFabricacion = DateTime.Now.AddDays(-20), FechaVencimiento = DateTime.Now.AddMonths(6), EstadoCalidad = "Optimo", Activo = true };
                var l3 = new Lote { CodigoLote = "L-9932", ProductoId = p3.Id, FechaFabricacion = DateTime.Now.AddDays(-15), FechaVencimiento = DateTime.Now.AddDays(4), EstadoCalidad = "Optimo", Activo = true };
                _context.Set<Lote>().AddRange(l1, l2, l3);
                await _context.SaveChangesAsync();

                var m1 = new MovimientoInventario { ProductoId = p1.Id, AlmacenId = almacen.Id, LoteId = l1.Id, TipoMovimiento = "INGRESO", Cantidad = 15, DocumentoReferencia = "OC-1045", FechaMovimiento = DateTime.Now.AddDays(-1), Observacion = "Carga inicial" };
                var m2 = new MovimientoInventario { ProductoId = p2.Id, AlmacenId = almacen.Id, LoteId = l2.Id, TipoMovimiento = "SALIDA", Cantidad = 10, DocumentoReferencia = "VEN-902", FechaMovimiento = DateTime.Now.AddDays(-2), Observacion = "Venta tienda" };
                var m3 = new MovimientoInventario { ProductoId = p3.Id, AlmacenId = almacen.Id, LoteId = l3.Id, TipoMovimiento = "INGRESO", Cantidad = 18, DocumentoReferencia = "OC-1042", FechaMovimiento = DateTime.Now.AddDays(-1), Observacion = "Carga inicial" };
                _context.Set<MovimientoInventario>().AddRange(m1, m2, m3);
                await _context.SaveChangesAsync();

                _context.Set<Kardex>().AddRange(
                    new Kardex { ProductoId = p1.Id, AlmacenId = almacen.Id, MovimientoInventarioId = m1.Id, FechaTransaccion = m1.FechaMovimiento, TipoOperacionSunat = "02", CantidadEntrada = 15, CantidadSalida = 0, SaldoFisico = 15, CostoUnitario = 4.50m, CostoTotal = 67.50m },
                    new Kardex { ProductoId = p2.Id, AlmacenId = almacen.Id, MovimientoInventarioId = m2.Id, FechaTransaccion = m2.FechaMovimiento, TipoOperacionSunat = "01", CantidadEntrada = 0, CantidadSalida = 10, SaldoFisico = 120, CostoUnitario = 3.80m, CostoTotal = 456.00m },
                    new Kardex { ProductoId = p3.Id, AlmacenId = almacen.Id, MovimientoInventarioId = m3.Id, FechaTransaccion = m3.FechaMovimiento, TipoOperacionSunat = "02", CantidadEntrada = 18, CantidadSalida = 0, SaldoFisico = 18, CostoUnitario = 6.20m, CostoTotal = 111.60m }
                );
                await _context.SaveChangesAsync();
            }
        }
    }

    public class RegistroUbicacionDto
    {
        public string OrdenCompra { get; set; } = string.Empty;
        public string Sku { get; set; } = string.Empty;
        public int Cantidad { get; set; }
        public string Lote { get; set; } = string.Empty;
        public DateTime Vencimiento { get; set; }
        public string Zona { get; set; } = string.Empty;
    }

    public class RegularizacionMermaDto
    {
        public string TipoMerma { get; set; } = string.Empty;
        public string Observaciones { get; set; } = string.Empty;
        public List<ItemMermaDto> ItemsConDiferencia { get; set; } = new();
    }

    public class ItemMermaDto
    {
        public string Sku { get; set; } = string.Empty;
        public int ConteoFisico { get; set; }
        public int Diferencia { get; set; }
    }
}
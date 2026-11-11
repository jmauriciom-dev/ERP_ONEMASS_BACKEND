using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Models.Entidades.Inventario;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Costos;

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
        // 1. OBTENER EL KARDEX VALORIZADO OFICIAL SUNAT (10 Columnas del Profesor)
        // GET: api/inventario/kardex
        // =========================================================================
        [HttpGet("kardex")]
        public async Task<IActionResult> ObtenerKardex()
        {
            await AsegurarDatosBaseAsync();

            var registrosCronologicos = await _context.Set<Kardex>()
                .Include(k => k.Producto)
                    .ThenInclude(p => p!.CategoriaProducto)
                .Include(k => k.Producto)
                    .ThenInclude(p => p!.Lotes)
                .Include(k => k.MovimientoInventario)
                    .ThenInclude(m => m!.Lote)
                .OrderBy(k => k.FechaTransaccion)
                .ThenBy(k => k.Id)
                .ToListAsync();

            var saldosPreviosCant = new Dictionary<int, int>();
            var saldosPreviosSoles = new Dictionary<int, decimal>();

            var listaKardexValorizado = registrosCronologicos.Select(k =>
            {
                var loteAsociado = k.MovimientoInventario?.Lote
                    ?? k.Producto?.Lotes?.Where(l => l.Activo).OrderBy(l => l.FechaVencimiento).FirstOrDefault();

                var fechaVenc = loteAsociado?.FechaVencimiento ?? DateTime.Now.AddMonths(6);
                var stockFinal = k.SaldoFisico;
                var stockMin = k.Producto?.StockMinimo ?? 20;

                string estado = "Optimo";
                if (stockFinal <= stockMin)
                    estado = "Quiebre Stock";
                else if ((fechaVenc - DateTime.Now).TotalDays <= 7)
                    estado = "Próximo a Vencer";

                string condicion = k.Producto?.CategoriaProducto?.CondicionAlmacenamientoDefault ?? "SECO";

                bool esSalida = k.CantidadSalida > 0 ||
                                (k.MovimientoInventario?.TipoMovimiento != null &&
                                 k.MovimientoInventario.TipoMovimiento.ToUpper().Contains("SALIDA"));

                int cantMov = esSalida ? k.CantidadSalida : k.CantidadEntrada;
                decimal costoUnitMov = Math.Round(k.CostoUnitario > 0 ? k.CostoUnitario : (k.Producto?.PrecioVentaBase ?? 0m), 4);
                decimal costoTotalMov = Math.Round(cantMov * costoUnitMov, 2);

                int saldoIniCant = saldosPreviosCant.TryGetValue(k.ProductoId, out int cantAnt)
                    ? cantAnt
                    : (esSalida ? stockFinal + cantMov : Math.Max(0, stockFinal - cantMov));

                decimal saldoFinalSoles = Math.Round(k.CostoTotal > 0 ? k.CostoTotal : (stockFinal * costoUnitMov), 2);
                decimal saldoIniSoles = saldosPreviosSoles.TryGetValue(k.ProductoId, out decimal solesAnt)
                    ? solesAnt
                    : (esSalida ? saldoFinalSoles + costoTotalMov : Math.Max(0m, saldoFinalSoles - costoTotalMov));

                saldosPreviosCant[k.ProductoId] = stockFinal;
                saldosPreviosSoles[k.ProductoId] = saldoFinalSoles;

                string docRef = !string.IsNullOrEmpty(k.MovimientoInventario?.DocumentoReferencia)
                    ? k.MovimientoInventario.DocumentoReferencia
                    : $"MOV-{k.Id:D4}";

                return new
                {
                    id = k.Id,
                    fecha = k.FechaTransaccion.ToString("yyyy-MM-dd"),
                    docRef = docRef,
                    tipo = esSalida ? "SALIDA" : "INGRESO",
                    tipoMovimientoFormal = saldoIniCant == 0 && !esSalida ? "Saldo Inicial" : (esSalida ? "Salida" : "Ingreso por compra"),
                    sku = k.Producto?.SKU ?? "SIN-SKU",
                    descripcion = k.Producto?.Nombre ?? "Producto sin descripción",
                    saldoInicialCant = saldoIniCant,
                    saldoInicialSoles = Math.Round(saldoIniSoles, 2),
                    cantidadMovimiento = cantMov,
                    costoUnitario = Math.Round(costoUnitMov, 4),
                    costoTotalMovimiento = costoTotalMov,
                    saldoFinalCant = stockFinal,
                    saldoFinalSoles = saldoFinalSoles,
                    precio = Math.Round(costoUnitMov, 2),
                    costoTotal = saldoFinalSoles,
                    zona = condicion.ToUpper().Contains("FRIO") ? "frio" : "seco",
                    lote = loteAsociado?.CodigoLote ?? "S/L",
                    vencimiento = fechaVenc.ToString("yyyy-MM-dd"),
                    stockActual = stockFinal,
                    estado = estado
                };
            })
            .OrderByDescending(x => x.id)
            .ToList();

            return Ok(listaKardexValorizado);
        }

        // =========================================================================
        // 2. REGISTRAR INGRESO, UBICACIÓN Y VALORIZACIÓN CPP (Pestaña 1 de Angular)
        // POST: api/inventario/ubicacion
        // =========================================================================
        [HttpPost("ubicacion")]
        public async Task<IActionResult> RegistrarUbicacion([FromBody] RegistroUbicacionDto dto)
        {
            if (dto == null || dto.Cantidad <= 0)
                return BadRequest(new { mensaje = "La cantidad debe ser mayor a 0." });

            if (string.IsNullOrWhiteSpace(dto.Sku))
                return BadRequest(new { mensaje = "El código SKU es obligatorio." });

            await AsegurarDatosBaseAsync();

            string condicionZona = (dto.Zona ?? "seco").Trim().ToLower() == "frio" ? "FRIO" : "SECO";

            // 1. Obtener Almacén, Zona y Anaquel de forma segura
            var almacen = await _context.Set<Almacen>().FirstOrDefaultAsync();
            if (almacen == null)
                return BadRequest(new { mensaje = "No se encontró un almacén activo en la base de datos." });

            var zonaAlmacen = await _context.Set<ZonaAlmacen>()
                .FirstOrDefaultAsync(z => z.CondicionAmbiente != null && z.CondicionAmbiente.ToUpper() == condicionZona)
                ?? await _context.Set<ZonaAlmacen>().FirstOrDefaultAsync();

            if (zonaAlmacen == null)
                return BadRequest(new { mensaje = "No se encontró una zona de almacén configurada." });

            var anaquel = await _context.Set<UbicacionAnaquel>()
                .FirstOrDefaultAsync(u => u.ZonaAlmacenId == zonaAlmacen.Id)
                ?? await _context.Set<UbicacionAnaquel>().FirstOrDefaultAsync();

            if (anaquel == null)
                return BadRequest(new { mensaje = "No se encontró un anaquel configurado en el almacén." });

            // 2. Buscar o crear el Producto por SKU
            string skuLimpio = dto.Sku.Trim().ToUpper();
            string ocLimpia = string.IsNullOrWhiteSpace(dto.OrdenCompra) ? "OC-SINDOC" : dto.OrdenCompra.Trim().ToUpper();

            var producto = await _context.Set<Producto>()
                .FirstOrDefaultAsync(p => p.SKU == skuLimpio);

            if (producto == null)
            {
                var categoria = await _context.Set<CategoriaProducto>()
                    .FirstOrDefaultAsync(c => c.CondicionAlmacenamientoDefault != null && c.CondicionAlmacenamientoDefault.ToUpper() == condicionZona)
                    ?? await _context.Set<CategoriaProducto>().FirstOrDefaultAsync();

                var unidad = await _context.Set<UnidadMedida>().FirstOrDefaultAsync();

                if (categoria == null || unidad == null)
                    return BadRequest(new { mensaje = "Faltan categorías o unidades de medida maestras." });

                string nombreAsignado = skuLimpio switch
                {
                    "MASS-004" => "Aceite Vegetal Bells 1L",
                    "MASS-005" => "Azúcar Rubia Mass 1Kg",
                    "MASS-006" => "Atún en Filete Bells 170g",
                    "MASS-007" => "Queso Edam Laminado 200g",
                    "MASS-008" => "Mantequilla con Sal 200g",
                    _ => $"Producto Recibido ({ocLimpia})"
                };

                decimal precioInicial = dto.CostoUnitario.HasValue && dto.CostoUnitario.Value > 0
                    ? dto.CostoUnitario.Value
                    : 4.50m;

                producto = new Producto
                {
                    SKU = skuLimpio,
                    CodigoBarras = "775" + Random.Shared.Next(100000000, 999999999).ToString(),
                    Nombre = nombreAsignado,
                    Descripcion = "Producto registrado desde recepción PO.03",
                    CategoriaProductoId = categoria.Id,
                    UnidadMedidaId = unidad.Id,
                    PesoKg = 1.0m,
                    VolumenM3 = 0.01m,
                    PrecioVentaBase = precioInicial,
                    StockMinimo = 20,
                    StockMaximo = 500,
                    PuntoReorden = 40,
                    Activo = true
                };
                _context.Set<Producto>().Add(producto);
                await _context.SaveChangesAsync();
            }

            // 3. Buscar o crear el Lote
            string codigoLoteLimpio = string.IsNullOrWhiteSpace(dto.Lote)
                ? $"L-{DateTime.Now:yyyyMMdd}"
                : dto.Lote.Trim().ToUpper();

            var loteExistente = await _context.Set<Lote>()
                .FirstOrDefaultAsync(l => l.ProductoId == producto.Id && l.CodigoLote == codigoLoteLimpio);

            if (loteExistente == null)
            {
                loteExistente = new Lote
                {
                    CodigoLote = codigoLoteLimpio,
                    ProductoId = producto.Id,
                    FechaFabricacion = DateTime.Now,
                    FechaVencimiento = dto.Vencimiento == default ? DateTime.Now.AddMonths(6) : dto.Vencimiento,
                    EstadoCalidad = "Optimo",
                    Bloqueado = false,
                    Activo = true
                };
                _context.Set<Lote>().Add(loteExistente);
                await _context.SaveChangesAsync();
            }

            // 4. Registrar MovimientoInventario
            var movimiento = new MovimientoInventario
            {
                ProductoId = producto.Id,
                AlmacenId = almacen.Id,
                LoteId = loteExistente.Id,
                TipoMovimiento = "INGRESO",
                Cantidad = dto.Cantidad,
                DocumentoReferencia = ocLimpia,
                FechaMovimiento = DateTime.Now,
                Observacion = $"Asignado a zona {condicionZona} - Anaquel {anaquel.CodigoUbicacion}"
            };
            _context.Set<MovimientoInventario>().Add(movimiento);
            await _context.SaveChangesAsync();

            // 5. Registrar o actualizar StockUbicacion
            var stockUbicacion = await _context.Set<StockUbicacion>()
                .FirstOrDefaultAsync(s => s.ProductoId == producto.Id && s.UbicacionAnaquelId == anaquel.Id && s.LoteId == loteExistente.Id);

            if (stockUbicacion == null)
            {
                stockUbicacion = new StockUbicacion
                {
                    ProductoId = producto.Id,
                    AlmacenId = almacen.Id,
                    UbicacionAnaquelId = anaquel.Id,
                    LoteId = loteExistente.Id,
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

            // 6. Calcular Costo Promedio Ponderado (CPP) y registrar en Kardex
            var ultimoKardex = await _context.Set<Kardex>()
                .Where(k => k.ProductoId == producto.Id && k.AlmacenId == almacen.Id)
                .OrderByDescending(k => k.FechaTransaccion)
                .ThenByDescending(k => k.Id)
                .FirstOrDefaultAsync();

            int saldoAnterior = ultimoKardex?.SaldoFisico ?? 0;
            decimal costoUnitarioAnterior = ultimoKardex?.CostoUnitario
                ?? (producto.PrecioVentaBase > 0 ? producto.PrecioVentaBase : 4.50m);
            decimal costoTotalAnterior = ultimoKardex?.CostoTotal ?? (saldoAnterior * costoUnitarioAnterior);

            decimal costoIngresoUnitario = dto.CostoUnitario.HasValue && dto.CostoUnitario.Value > 0
                ? dto.CostoUnitario.Value
                : costoUnitarioAnterior;

            int nuevoSaldo = saldoAnterior + dto.Cantidad;
            decimal costoIngresoTotal = dto.Cantidad * costoIngresoUnitario;

            decimal nuevoCostoTotal = costoTotalAnterior + costoIngresoTotal;
            decimal nuevoCostoPromedio = nuevoSaldo > 0
                ? Math.Round(nuevoCostoTotal / nuevoSaldo, 4)
                : costoIngresoUnitario;

            var nuevoKardex = new Kardex
            {
                ProductoId = producto.Id,
                AlmacenId = almacen.Id,
                MovimientoInventarioId = movimiento.Id,
                FechaTransaccion = DateTime.Now,
                TipoOperacionSunat = "02", // 02: Compra
                CantidadEntrada = dto.Cantidad,
                CantidadSalida = 0,
                SaldoFisico = nuevoSaldo,
                CostoUnitario = nuevoCostoPromedio,
                CostoTotal = Math.Round(nuevoSaldo * nuevoCostoPromedio, 4)
            };
            _context.Set<Kardex>().Add(nuevoKardex);
            await _context.SaveChangesAsync();

            // Sincronizar también en KardexValorizado (si la tabla ya fue migrada por Mauricio)
            await IntentarRegistrarKardexValorizadoAsync(
                movimiento.Id, producto.Id, almacen.Id, loteExistente.CodigoLote,
                "INGRESO_COMPRA", dto.Cantidad, 0m, nuevoCostoPromedio,
                Math.Round(costoIngresoTotal, 2), nuevoSaldo, Math.Round(nuevoKardex.CostoTotal, 2));

            return Ok(new
            {
                mensaje = $"INGRESO guardado en BD para el SKU {producto.SKU} asociado a la OC {ocLimpia}.",
                saldoActual = nuevoSaldo,
                costoPromedioUnitario = Math.Round(nuevoCostoPromedio, 2),
                valorizadoTotal = Math.Round(nuevoKardex.CostoTotal, 2)
            });
        }

        // =========================================================================
        // 3. REGULARIZAR MERMAS DE AUDITORÍA Y ACTUALIZAR STOCKUBICACIÓN (Pestaña 3)
        // POST: api/inventario/regularizar-merma
        // =========================================================================
        [HttpPost("regularizar-merma")]
        public async Task<IActionResult> RegularizarMerma([FromBody] RegularizacionMermaDto dto)
        {
            if (dto?.ItemsConDiferencia == null || !dto.ItemsConDiferencia.Any())
                return BadRequest(new { mensaje = "No se enviaron ítems para regularizar." });

            await AsegurarDatosBaseAsync();
            var almacen = await _context.Set<Almacen>().FirstOrDefaultAsync();
            if (almacen == null)
                return BadRequest(new { mensaje = "No existe almacén configurado." });

            foreach (var item in dto.ItemsConDiferencia)
            {
                string skuItem = (item.Sku ?? "").Trim().ToUpper();
                var producto = await _context.Set<Producto>()
                    .Include(p => p.Lotes)
                    .FirstOrDefaultAsync(p => p.SKU == skuItem);

                if (producto == null) continue;

                int cantidadFaltante = Math.Abs(item.Diferencia);
                if (cantidadFaltante == 0) continue;

                var loteActivo = producto.Lotes?.Where(l => l.Activo).OrderBy(l => l.FechaVencimiento).FirstOrDefault();
                string tipoMermaTexto = string.IsNullOrWhiteSpace(dto.TipoMerma) ? "AUDITORIA" : dto.TipoMerma.Trim().ToUpper();

                // 1. Descontar físicamente de StockUbicacion (empezando por las ubicaciones con stock disponible)
                var ubicacionesProducto = await _context.Set<StockUbicacion>()
                    .Where(s => s.ProductoId == producto.Id && s.AlmacenId == almacen.Id && s.CantidadFisica > 0)
                    .OrderBy(s => s.Id)
                    .ToListAsync();

                int pendienteDescontar = cantidadFaltante;
                foreach (var ub in ubicacionesProducto)
                {
                    if (pendienteDescontar <= 0) break;

                    int descuento = Math.Min(ub.CantidadFisica, pendienteDescontar);
                    ub.CantidadFisica -= descuento;
                    ub.CantidadDisponible = Math.Max(0, ub.CantidadDisponible - descuento);
                    pendienteDescontar -= descuento;
                }

                // 2. Registrar Movimiento de Salida por Merma
                var movimientoMerma = new MovimientoInventario
                {
                    ProductoId = producto.Id,
                    AlmacenId = almacen.Id,
                    LoteId = loteActivo?.Id,
                    TipoMovimiento = "SALIDA",
                    Cantidad = cantidadFaltante,
                    DocumentoReferencia = $"MERMA-{tipoMermaTexto}",
                    FechaMovimiento = DateTime.Now,
                    Observacion = string.IsNullOrWhiteSpace(dto.Observaciones) ? "Ajuste por auditoría PO.03" : dto.Observaciones
                };
                _context.Set<MovimientoInventario>().Add(movimientoMerma);
                await _context.SaveChangesAsync();

                // 3. Obtener el Costo Promedio vigente del Kardex para valorizar la pérdida/merma
                var ultimoKardex = await _context.Set<Kardex>()
                    .Where(k => k.ProductoId == producto.Id && k.AlmacenId == almacen.Id)
                    .OrderByDescending(k => k.FechaTransaccion)
                    .ThenByDescending(k => k.Id)
                    .FirstOrDefaultAsync();

                decimal costoUnitarioVigente = ultimoKardex?.CostoUnitario
                    ?? (producto.PrecioVentaBase > 0 ? producto.PrecioVentaBase : 4.50m);

                var nuevoKardex = new Kardex
                {
                    ProductoId = producto.Id,
                    AlmacenId = almacen.Id,
                    MovimientoInventarioId = movimientoMerma.Id,
                    FechaTransaccion = DateTime.Now,
                    TipoOperacionSunat = "13", // 13: Mermas y desmedros
                    CantidadEntrada = 0,
                    CantidadSalida = cantidadFaltante,
                    SaldoFisico = item.ConteoFisico,
                    CostoUnitario = costoUnitarioVigente,
                    CostoTotal = Math.Round(item.ConteoFisico * costoUnitarioVigente, 4)
                };
                _context.Set<Kardex>().Add(nuevoKardex);
                await _context.SaveChangesAsync();

                await IntentarRegistrarKardexValorizadoAsync(
                    movimientoMerma.Id, producto.Id, almacen.Id, loteActivo?.CodigoLote,
                    "SALIDA_MERMA", 0m, cantidadFaltante, costoUnitarioVigente,
                    Math.Round(cantidadFaltante * costoUnitarioVigente, 2), item.ConteoFisico, Math.Round(nuevoKardex.CostoTotal, 2));
            }

            return Ok(new { mensaje = "Ajuste contable registrado en BD, descontado de StockUbicacion y Kardex." });
        }

        // =========================================================================
        // 4. SALIDA POR DESPACHO / DISTRIBUCIÓN (Integración con módulo de Dylan)
        // POST: api/inventario/salida-despacho
        // =========================================================================
        [HttpPost("salida-despacho")]
        public async Task<IActionResult> RegistrarSalidaDespacho([FromBody] SalidaDespachoDto dto)
        {
            if (dto == null || dto.Cantidad <= 0 || string.IsNullOrWhiteSpace(dto.Sku))
                return BadRequest(new { mensaje = "SKU y cantidad mayor a 0 son obligatorios para el despacho." });

            await AsegurarDatosBaseAsync();

            var almacen = await _context.Set<Almacen>().FirstOrDefaultAsync();
            if (almacen == null)
                return BadRequest(new { mensaje = "No existe almacén configurado." });

            string skuLimpio = dto.Sku.Trim().ToUpper();
            var producto = await _context.Set<Producto>()
                .Include(p => p.Lotes)
                .FirstOrDefaultAsync(p => p.SKU == skuLimpio);

            if (producto == null)
                return NotFound(new { mensaje = $"No se encontró el producto con SKU {skuLimpio}." });

            var ultimoKardex = await _context.Set<Kardex>()
                .Where(k => k.ProductoId == producto.Id && k.AlmacenId == almacen.Id)
                .OrderByDescending(k => k.FechaTransaccion)
                .ThenByDescending(k => k.Id)
                .FirstOrDefaultAsync();

            int stockActual = ultimoKardex?.SaldoFisico ?? 0;
            if (stockActual < dto.Cantidad)
                return BadRequest(new { mensaje = $"Stock insuficiente para {skuLimpio}. Disponible: {stockActual}, Solicitado: {dto.Cantidad}." });

            // Rotación FEFO: tomar el lote activo más próximo a vencer
            var loteFefo = producto.Lotes?
                .Where(l => l.Activo && !l.Bloqueado)
                .OrderBy(l => l.FechaVencimiento)
                .FirstOrDefault();

            // Descontar de StockUbicacion
            var ubicaciones = await _context.Set<StockUbicacion>()
                .Where(s => s.ProductoId == producto.Id && s.AlmacenId == almacen.Id && s.CantidadDisponible > 0)
                .OrderBy(s => s.LoteId == (loteFefo != null ? loteFefo.Id : 0) ? 0 : 1)
                .ToListAsync();

            int restante = dto.Cantidad;
            foreach (var ub in ubicaciones)
            {
                if (restante <= 0) break;
                int descontar = Math.Min(ub.CantidadDisponible, restante);
                ub.CantidadDisponible -= descontar;
                ub.CantidadFisica = Math.Max(0, ub.CantidadFisica - descontar);
                restante -= descontar;
            }

            string docGuia = string.IsNullOrWhiteSpace(dto.DocumentoReferencia)
                ? $"GUIA-{DateTime.Now:yyyyMMdd}"
                : dto.DocumentoReferencia.Trim().ToUpper();

            var movimientoSalida = new MovimientoInventario
            {
                ProductoId = producto.Id,
                AlmacenId = almacen.Id,
                LoteId = loteFefo?.Id,
                TipoMovimiento = "SALIDA",
                Cantidad = dto.Cantidad,
                DocumentoReferencia = docGuia,
                FechaMovimiento = DateTime.Now,
                Observacion = string.IsNullOrWhiteSpace(dto.Destino) ? "Salida por despacho a tienda" : $"Despacho a {dto.Destino}"
            };
            _context.Set<MovimientoInventario>().Add(movimientoSalida);
            await _context.SaveChangesAsync();

            int nuevoSaldo = stockActual - dto.Cantidad;
            decimal costoUnitario = ultimoKardex?.CostoUnitario
                ?? (producto.PrecioVentaBase > 0 ? producto.PrecioVentaBase : 4.50m);

            var kardexSalida = new Kardex
            {
                ProductoId = producto.Id,
                AlmacenId = almacen.Id,
                MovimientoInventarioId = movimientoSalida.Id,
                FechaTransaccion = DateTime.Now,
                TipoOperacionSunat = "11", // 11: Transferencia entre almacenes / Despacho
                CantidadEntrada = 0,
                CantidadSalida = dto.Cantidad,
                SaldoFisico = nuevoSaldo,
                CostoUnitario = costoUnitario,
                CostoTotal = Math.Round(nuevoSaldo * costoUnitario, 4)
            };
            _context.Set<Kardex>().Add(kardexSalida);
            await _context.SaveChangesAsync();

            await IntentarRegistrarKardexValorizadoAsync(
                movimientoSalida.Id, producto.Id, almacen.Id, loteFefo?.CodigoLote,
                "SALIDA_DESPACHO", 0m, dto.Cantidad, costoUnitario,
                Math.Round(dto.Cantidad * costoUnitario, 2), nuevoSaldo, Math.Round(kardexSalida.CostoTotal, 2));

            return Ok(new
            {
                mensaje = $"Despacho {docGuia} registrado con éxito.",
                sku = producto.SKU,
                loteAsignadoFefo = loteFefo?.CodigoLote ?? "S/L",
                cantidadDespachada = dto.Cantidad,
                costoUnitarioSalida = Math.Round(costoUnitario, 2),
                costoTotalDespacho = Math.Round(dto.Cantidad * costoUnitario, 2),
                saldoRestante = nuevoSaldo
            });
        }

        // =========================================================================
        // 5. REGISTRAR COSTO DE ADQUISICIÓN Y DISTRIBUCIÓN / FLETE (Contrato 5)
        // POST: api/inventario/costo-adquisicion
        // =========================================================================
        [HttpPost("costo-adquisicion")]
        public async Task<IActionResult> RegistrarCostoAdquisicion([FromBody] RegistroCostoAdquisicionDto dto)
        {
            if (dto == null || dto.PrecioNetoCompra < 0)
                return BadRequest(new { mensaje = "Datos de costo de adquisición inválidos." });

            decimal costoTotalCalculado = dto.PrecioNetoCompra - dto.Descuentos + dto.CostosAtribuibles + dto.ImpuestosNoRecuperables;

            var costoCabecera = new CostoAdquisicion
            {
                RecepcionId = dto.RecepcionId,
                FechaCalculo = DateTimeOffset.UtcNow,
                MonedaCodigo = string.IsNullOrWhiteSpace(dto.MonedaCodigo) ? "PEN" : dto.MonedaCodigo.Trim().ToUpper(),
                PrecioNetoCompra = dto.PrecioNetoCompra,
                Descuentos = dto.Descuentos,
                CostosAtribuibles = dto.CostosAtribuibles,
                ImpuestosNoRecuperables = dto.ImpuestosNoRecuperables,
                CostoTotal = costoTotalCalculado,
                EstadoCodigo = "CALCULADO"
            };

            foreach (var item in dto.Detalles)
            {
                decimal cantidad = item.Cantidad > 0 ? item.Cantidad : 1m;
                decimal costoTotalProd = (cantidad * item.PrecioNetoUnitario) + item.CostoAdicionalAsignado;
                decimal costoUnitarioFinal = Math.Round(costoTotalProd / cantidad, 6);

                costoCabecera.Detalles.Add(new CostoAdquisicionDetalle
                {
                    ProductoId = item.ProductoId,
                    Cantidad = cantidad,
                    PrecioNetoUnitario = item.PrecioNetoUnitario,
                    CostoAdicionalAsignado = item.CostoAdicionalAsignado,
                    CostoUnitario = costoUnitarioFinal,
                    CostoTotalProducto = Math.Round(costoTotalProd, 2)
                });
            }

            _context.Set<CostoAdquisicion>().Add(costoCabecera);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                mensaje = "Costo de adquisición y flete atribuible registrado correctamente.",
                costoAdquisicionId = costoCabecera.CostoAdquisicionId,
                costoTotal = costoCabecera.CostoTotal
            });
        }

        private async Task IntentarRegistrarKardexValorizadoAsync(
            long movimientoId, long productoId, int almacenId, string? lote,
            string tipoMovimiento, decimal entrada, decimal salida,
            decimal costoUnitario, decimal valorMovimiento, decimal cantidadSaldo, decimal valorSaldo)
        {
            try
            {
                _context.Set<KardexValorizado>().Add(new KardexValorizado
                {
                    MovimientoInventarioId = movimientoId,
                    ProductoId = productoId,
                    AlmacenId = almacenId,
                    Lote = lote,
                    FechaMovimiento = DateTimeOffset.UtcNow,
                    TipoMovimientoCodigo = tipoMovimiento,
                    CantidadEntrada = entrada,
                    CantidadSalida = salida,
                    CostoUnitario = costoUnitario,
                    ValorMovimiento = valorMovimiento,
                    CantidadSaldo = cantidadSaldo,
                    ValorSaldo = valorSaldo
                });
                await _context.SaveChangesAsync();
            }
            catch
            {
                // Si la tabla KardexValorizado aún no ha sido migrada por Mauricio en Azure, no bloquea el flujo principal
            }
        }

        // =========================================================================
        // MÉTODO AUXILIAR: ASEGURA DATOS MAESTROS AUNQUE LAS TABLAS TENGAN OTROS DATOS
        // =========================================================================
        private async Task AsegurarDatosBaseAsync()
        {
            var unidad = await _context.Set<UnidadMedida>().FirstOrDefaultAsync();
            if (unidad == null)
            {
                unidad = new UnidadMedida
                {
                    CodigoSunat = "NIU",
                    Abreviatura = "UND",
                    Nombre = "Unidades",
                    PermiteDecimales = false,
                    FactorConversionUnidades = 1,
                    Activo = true
                };
                _context.Set<UnidadMedida>().Add(unidad);
                await _context.SaveChangesAsync();
            }

            var catFrio = await _context.Set<CategoriaProducto>()
                .FirstOrDefaultAsync(c => c.CondicionAlmacenamientoDefault != null && c.CondicionAlmacenamientoDefault.ToUpper() == "FRIO");

            if (catFrio == null)
            {
                catFrio = new CategoriaProducto
                {
                    Codigo = "CAT-FRIO",
                    Nombre = "Lácteos y Refrigerados",
                    Descripcion = "Cadena de frío",
                    CondicionAlmacenamientoDefault = "FRIO",
                    EsPerecedero = true,
                    Activo = true
                };
                _context.Set<CategoriaProducto>().Add(catFrio);
                await _context.SaveChangesAsync();
            }

            var catSeco = await _context.Set<CategoriaProducto>()
                .FirstOrDefaultAsync(c => c.CondicionAlmacenamientoDefault != null && c.CondicionAlmacenamientoDefault.ToUpper() == "SECO");

            if (catSeco == null)
            {
                catSeco = new CategoriaProducto
                {
                    Codigo = "CAT-SECO",
                    Nombre = "Abarrotes Secos",
                    Descripcion = "Almacenamiento en rack seco",
                    CondicionAlmacenamientoDefault = "SECO",
                    EsPerecedero = false,
                    Activo = true
                };
                _context.Set<CategoriaProducto>().Add(catSeco);
                await _context.SaveChangesAsync();
            }

            var almacen = await _context.Set<Almacen>().FirstOrDefaultAsync();
            if (almacen == null)
            {
                almacen = new Almacen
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
            }

            var zonaFrio = await _context.Set<ZonaAlmacen>()
                .FirstOrDefaultAsync(z => z.CondicionAmbiente != null && z.CondicionAmbiente.ToUpper() == "FRIO");
            if (zonaFrio == null)
            {
                zonaFrio = new ZonaAlmacen
                {
                    AlmacenId = almacen.Id,
                    Codigo = "Z-FRIO",
                    Nombre = "Cámara de Frío",
                    CondicionAmbiente = "FRIO",
                    TemperaturaMinimaC = 2,
                    TemperaturaMaximaC = 8,
                    CapacidadM3 = 150m,
                    Activo = true
                };
                _context.Set<ZonaAlmacen>().Add(zonaFrio);
                await _context.SaveChangesAsync();
            }

            var zonaSeco = await _context.Set<ZonaAlmacen>()
                .FirstOrDefaultAsync(z => z.CondicionAmbiente != null && z.CondicionAmbiente.ToUpper() == "SECO");
            if (zonaSeco == null)
            {
                zonaSeco = new ZonaAlmacen
                {
                    AlmacenId = almacen.Id,
                    Codigo = "Z-SECO",
                    Nombre = "Rack Seco / Góndola",
                    CondicionAmbiente = "SECO",
                    CapacidadM3 = 350m,
                    Activo = true
                };
                _context.Set<ZonaAlmacen>().Add(zonaSeco);
                await _context.SaveChangesAsync();
            }

            if (!await _context.Set<UbicacionAnaquel>().AnyAsync(u => u.ZonaAlmacenId == zonaFrio.Id))
            {
                _context.Set<UbicacionAnaquel>().Add(new UbicacionAnaquel
                {
                    ZonaAlmacenId = zonaFrio.Id,
                    CodigoUbicacion = "CF-01-01",
                    Pasillo = "01",
                    Rack = "01",
                    Nivel = "01",
                    PesoMaximoKg = 500m,
                    VolumenMaximoM3 = 10m,
                    Activo = true
                });
                await _context.SaveChangesAsync();
            }

            if (!await _context.Set<UbicacionAnaquel>().AnyAsync(u => u.ZonaAlmacenId == zonaSeco.Id))
            {
                _context.Set<UbicacionAnaquel>().Add(new UbicacionAnaquel
                {
                    ZonaAlmacenId = zonaSeco.Id,
                    CodigoUbicacion = "RS-01-01",
                    Pasillo = "02",
                    Rack = "01",
                    Nivel = "01",
                    PesoMaximoKg = 800m,
                    VolumenMaximoM3 = 20m,
                    Activo = true
                });
                await _context.SaveChangesAsync();
            }

            if (!await _context.Set<Kardex>().AnyAsync())
            {
                var p1 = await _context.Set<Producto>().FirstOrDefaultAsync(p => p.SKU == "MASS-001");
                if (p1 == null)
                {
                    p1 = new Producto { SKU = "MASS-001", CodigoBarras = "775000000001", Nombre = "Leche Fresca Bells 1L", Descripcion = "Leche Fresca", CategoriaProductoId = catFrio.Id, UnidadMedidaId = unidad.Id, PrecioVentaBase = 4.50m, StockMinimo = 20, StockMaximo = 200, PuntoReorden = 30, Activo = true };
                    _context.Set<Producto>().Add(p1);
                }

                var p2 = await _context.Set<Producto>().FirstOrDefaultAsync(p => p.SKU == "MASS-002");
                if (p2 == null)
                {
                    p2 = new Producto { SKU = "MASS-002", CodigoBarras = "775000000002", Nombre = "Arroz Extra Mass 1Kg", Descripcion = "Arroz Extra", CategoriaProductoId = catSeco.Id, UnidadMedidaId = unidad.Id, PrecioVentaBase = 3.80m, StockMinimo = 20, StockMaximo = 300, PuntoReorden = 50, Activo = true };
                    _context.Set<Producto>().Add(p2);
                }

                var p3 = await _context.Set<Producto>().FirstOrDefaultAsync(p => p.SKU == "MASS-003");
                if (p3 == null)
                {
                    p3 = new Producto { SKU = "MASS-003", CodigoBarras = "775000000003", Nombre = "Yogurt Fresa 1L", Descripcion = "Yogurt Fresa", CategoriaProductoId = catFrio.Id, UnidadMedidaId = unidad.Id, PrecioVentaBase = 6.20m, StockMinimo = 15, StockMaximo = 150, PuntoReorden = 25, Activo = true };
                    _context.Set<Producto>().Add(p3);
                }
                await _context.SaveChangesAsync();

                var l1 = await _context.Set<Lote>().FirstOrDefaultAsync(l => l.CodigoLote == "L-8472" && l.ProductoId == p1.Id);
                if (l1 == null)
                {
                    l1 = new Lote { CodigoLote = "L-8472", ProductoId = p1.Id, FechaFabricacion = DateTime.Now.AddDays(-10), FechaVencimiento = DateTime.Now.AddDays(15), EstadoCalidad = "Optimo", Activo = true };
                    _context.Set<Lote>().Add(l1);
                }

                var l2 = await _context.Set<Lote>().FirstOrDefaultAsync(l => l.CodigoLote == "L-1102" && l.ProductoId == p2.Id);
                if (l2 == null)
                {
                    l2 = new Lote { CodigoLote = "L-1102", ProductoId = p2.Id, FechaFabricacion = DateTime.Now.AddDays(-20), FechaVencimiento = DateTime.Now.AddMonths(6), EstadoCalidad = "Optimo", Activo = true };
                    _context.Set<Lote>().Add(l2);
                }

                var l3 = await _context.Set<Lote>().FirstOrDefaultAsync(l => l.CodigoLote == "L-9932" && l.ProductoId == p3.Id);
                if (l3 == null)
                {
                    l3 = new Lote { CodigoLote = "L-9932", ProductoId = p3.Id, FechaFabricacion = DateTime.Now.AddDays(-15), FechaVencimiento = DateTime.Now.AddDays(4), EstadoCalidad = "Optimo", Activo = true };
                    _context.Set<Lote>().Add(l3);
                }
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
        public DateTime Vencimiento { get; set; } = default;
        public string Zona { get; set; } = string.Empty;
        public decimal? CostoUnitario { get; set; }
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

    public class SalidaDespachoDto
    {
        public string Sku { get; set; } = string.Empty;
        public int Cantidad { get; set; }
        public string DocumentoReferencia { get; set; } = string.Empty;
        public string Destino { get; set; } = string.Empty;
    }

    public class RegistroCostoAdquisicionDto
    {
        public long RecepcionId { get; set; }
        public string MonedaCodigo { get; set; } = "PEN";
        public decimal PrecioNetoCompra { get; set; }
        public decimal Descuentos { get; set; }
        public decimal CostosAtribuibles { get; set; }
        public decimal ImpuestosNoRecuperables { get; set; }
        public List<DetalleCostoDto> Detalles { get; set; } = new();
    }

    public class DetalleCostoDto
    {
        public long ProductoId { get; set; }
        public decimal Cantidad { get; set; }
        public decimal PrecioNetoUnitario { get; set; }
        public decimal CostoAdicionalAsignado { get; set; }
    }
}
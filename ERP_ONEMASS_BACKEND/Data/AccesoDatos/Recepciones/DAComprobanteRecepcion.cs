using System.Text.RegularExpressions;
using ERP_ONEMASS_BACKEND.Models.DTOs.Recepciones;
using ERP_ONEMASS_BACKEND.Models.Entidades;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Recepciones;

public class DAComprobanteRecepcion
{
    private const string EtapaComprobante = "PO.02.04";
    private const decimal Tolerancia = 1.00m;
    private static readonly Regex RegexSerieNumeroSunat = new(@"^[A-Za-z][A-Za-z0-9]{3}-\d{1,8}$", RegexOptions.Compiled);

    private readonly ApplicationDbContext _db;
    private readonly DARecepcion _recepcion;

    public DAComprobanteRecepcion(ApplicationDbContext db, DARecepcion recepcion)
    {
        _db = db;
        _recepcion = recepcion;
    }

    public async Task<ComprobanteRegistradoDto> RegistrarComprobanteAsync(
        long recepcionId, RegistrarComprobanteDto dto, int? usuarioId = null)
    {
        if (dto is null)
            throw new InvalidOperationException("Los datos del comprobante son obligatorios.");

        if (string.IsNullOrWhiteSpace(dto.RucProveedor))
            throw new InvalidOperationException("Ingrese el RUC del proveedor.");

        if (string.IsNullOrWhiteSpace(dto.SerieNumero))
            throw new InvalidOperationException("Ingrese la serie y número del comprobante.");

        if (dto.Importe is null || dto.Importe <= 0)
            throw new InvalidOperationException("El importe total del comprobante debe ser mayor a cero.");

        if (dto.Items is null || dto.Items.Count == 0)
            throw new InvalidOperationException("El comprobante debe contener al menos un producto facturado.");

        var recepcion = await _recepcion.CargarAsync(recepcionId);
        DARecepcion.ExigirEnProceso(recepcion);
        DARecepcion.ExigirGuiaValida(recepcion);

        var detalles = await _recepcion.CargarDetallesAsync(recepcionId, conLineaOC: true);

        if (detalles.Any(d => d.CantidadContada is null))
            throw new InvalidOperationException("Complete el conteo antes de registrar el comprobante.");

        var proveedor = await _db.Proveedor.AsNoTracking()
            .FirstAsync(p => p.ProveedorId == recepcion.ProveedorId);

        var oc = await _db.OrdenCompra.AsNoTracking()
            .FirstAsync(o => o.Id == recepcion.OrdenCompraId);

        var ruc = dto.RucProveedor.Trim();
        if (ruc != proveedor.Ruc)
        {
            var mensaje = $"El RUC {ruc} del comprobante no coincide con el del proveedor de la OC " +
                          $"({proveedor.RazonSocial}). El comprobante se rechaza.";

            _recepcion.RegistrarBitacora(recepcion, "PO.02.04.01", ResultadoActividad.Rechazada, mensaje, usuarioId);
            await _db.SaveChangesAsync();

            throw new InvalidOperationException(mensaje);
        }

        var serieNumeroNormalizado = dto.SerieNumero.Trim().ToUpperInvariant();
        if (!RegexSerieNumeroSunat.IsMatch(serieNumeroNormalizado))
            throw new InvalidOperationException(
                $"El formato de serie y número '{serieNumeroNormalizado}' no es válido. Use el formato SUNAT (ej. F001-0000014).");

        var partes = serieNumeroNormalizado.Split('-', 2);
        var serie = partes[0];
        var numero = partes[1];

        var tipo = await ResolverTipoComprobanteAsync(dto.TipoComprobanteCodigo);

        var emision = UtilTexto.ParsearFecha(dto.FechaEmision, "La fecha de emisión");
        var hoy = HoraPeru.Hoy();

        if (emision > hoy)
            throw new InvalidOperationException("La fecha de emisión no puede ser futura.");

        var total = Math.Round(dto.Importe.Value, 2);
        var subtotal = Math.Round(dto.Subtotal ?? total / 1.18m, 2);

        if (subtotal > total)
            throw new InvalidOperationException("El subtotal no puede ser mayor que el importe total.");

        if (dto.Items.Any(i => string.IsNullOrWhiteSpace(i.Sku)))
            throw new InvalidOperationException("Todos los ítems del comprobante deben indicar su SKU.");

        if (dto.Items.Any(i => i.Cantidad is null || i.Cantidad <= 0))
            throw new InvalidOperationException("Las cantidades facturadas deben ser mayores a cero.");

        var skus = dto.Items.Select(i => i.Sku.Trim()).ToList();

        if (skus.Distinct(StringComparer.OrdinalIgnoreCase).Count() != skus.Count)
            throw new InvalidOperationException("Hay SKU repetidos en el comprobante.");

        var productos = await _db.Producto.AsNoTracking()
            .Where(p => skus.Contains(p.SKU))
            .Select(p => new { p.Id, p.SKU, p.Nombre })
            .ToListAsync();

        var noRegistrados = skus
            .Where(s => !productos.Any(p => string.Equals(p.SKU, s, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        if (noRegistrados.Count > 0)
            throw new InvalidOperationException($"SKU no registrados: {string.Join(", ", noRegistrados)}.");

        return await _recepcion.EjecutarEnTransaccionAsync(async () =>
        {
            var controlExistente = await _db.ControlComprobante
                .Include(c => c.ComprobanteProveedor)
                .ThenInclude(cp => cp.Detalles)
                .Where(c => c.RecepcionId == recepcionId && c.Resultado == ResultadoComprobante.Pendiente)
                .OrderByDescending(c => c.Secuencia)
                .FirstOrDefaultAsync();

            ComprobanteProveedor comprobante;

            if (controlExistente != null)
            {
                comprobante = controlExistente.ComprobanteProveedor;
                var validacionConformeExistente = await _db.ValidacionDocumentaria
                    .AnyAsync(v => v.ComprobanteProveedorId == comprobante.ComprobanteProveedorId
                        && v.ResultadoCodigo == "CONFORME");

                if (validacionConformeExistente)
                    throw new InvalidOperationException(
                        "El comprobante ya fue validado documentalmente como conforme y no puede reemplazarse.");

                var ahoraUtc = DateTime.UtcNow;
                comprobante.TipoComprobanteCodigo = tipo;
                comprobante.Serie = serie;
                comprobante.Numero = numero;
                comprobante.FechaEmision = emision;
                comprobante.Subtotal = subtotal;
                comprobante.Impuesto = total - subtotal;
                comprobante.ImporteTotal = total;
                comprobante.FechaModificacion = ahoraUtc;
                comprobante.ModificadoPorUsuarioId = usuarioId;

                _db.ComprobanteProveedorDetalle.RemoveRange(comprobante.Detalles);
                comprobante.Detalles.Clear();

                controlExistente.ImporteFacturado = total;
                controlExistente.FechaModificacion = ahoraUtc;
                controlExistente.ModificadoPorUsuarioId = usuarioId;
            }
            else
            {
                var ultimo = await _db.ControlComprobante
                    .AsNoTracking()
                    .Where(c => c.RecepcionId == recepcionId)
                    .OrderByDescending(c => c.Secuencia)
                    .FirstOrDefaultAsync();

                if (ultimo?.Resultado == ResultadoComprobante.Conforme)
                    throw new InvalidOperationException("El comprobante de esta recepción ya fue validado como conforme.");

                comprobante = new ComprobanteProveedor
                {
                    ProveedorId = recepcion.ProveedorId,
                    TipoComprobanteCodigo = tipo,
                    Serie = serie,
                    Numero = numero,
                    FechaEmision = emision,
                    FechaRecepcionDocumento = DateTime.UtcNow,
                    MonedaCodigo = oc.MonedaCodigo,
                    Subtotal = subtotal,
                    Impuesto = total - subtotal,
                    ImporteTotal = total,
                    OrdenCompraId = recepcion.OrdenCompraId,
                    RecepcionId = recepcion.Id,
                    FechaCreacion = DateTime.UtcNow,
                    CreadoPorUsuarioId = usuarioId,
                    Habilitado = true
                };

                var control = new ControlComprobante
                {
                    RecepcionId = recepcion.Id,
                    ComprobanteProveedor = comprobante,
                    Secuencia = (ultimo?.Secuencia ?? 0) + 1,
                    RucCoincide = true,
                    SerieNumeroUnico = true,
                    ImporteFacturado = total,
                    Resultado = ResultadoComprobante.Pendiente,
                    FechaCreacion = DateTime.UtcNow,
                    CreadoPorUsuarioId = usuarioId,
                    Habilitado = true
                };

                recepcion.ControlesComprobante.Add(control);
            }

            var respuesta = new ComprobanteRegistradoDto
            {
                RecepcionId = recepcion.Id,
                SerieNumero = $"{serie}-{numero}",
                RucProveedor = ruc,
                FechaEmision = UtilTexto.Fecha(emision),
                Importe = total
            };

            var numeroLinea = 1;

            foreach (var item in dto.Items)
            {
                var sku = item.Sku.Trim();
                var producto = productos.First(p => string.Equals(p.SKU, sku, StringComparison.OrdinalIgnoreCase));
                var linea = detalles.FirstOrDefault(d => d.ProductoId == producto.Id);

                var cantidad = Math.Round(item.Cantidad!.Value, 4);
                var precio = item.PrecioUnitario
                             ?? linea?.PrecioUnitarioOC
                             ?? throw new InvalidOperationException($"Indique el precio unitario de {sku}.");

                var pctIgv = linea?.OrdenCompraDetalle?.PorcentajeImpuesto ?? 18m;
                var subLinea = Math.Round(cantidad * precio, 2);
                var igvLinea = Math.Round(subLinea * (pctIgv / 100m), 2);
                var totalLinea = subLinea + igvLinea;

                comprobante.Detalles.Add(new ComprobanteProveedorDetalle
                {
                    NumeroLinea = numeroLinea++,
                    ProductoId = producto.Id,
                    CodigoProductoProveedor = producto.SKU,
                    Descripcion = UtilTexto.Recortar(producto.Nombre, 300)!,
                    Cantidad = cantidad,
                    PrecioUnitario = precio,
                    Subtotal = subLinea,
                    PorcentajeImpuesto = pctIgv,
                    ImporteImpuesto = igvLinea,
                    ImporteTotal = totalLinea,
                    OrdenCompraDetalleId = linea?.OrdenCompraDetalleId,
                    OrdenCompraDetalle = linea?.OrdenCompraDetalle,
                    RecepcionDetalleId = linea?.Id,
                    RecepcionDetalle = linea
                });

                respuesta.Items.Add(new ComprobanteRegistradoDto.ItemDto
                {
                    Sku = producto.SKU,
                    Producto = producto.Nombre,
                    CantidadFacturada = cantidad
                });
            }

            var validacionPendiente = controlExistente is null
                ? null
                : await _db.ValidacionDocumentaria
                    .Where(v => v.ComprobanteProveedorId == comprobante.ComprobanteProveedorId
                        && v.ResultadoCodigo == "PENDIENTE")
                    .OrderByDescending(v => v.FechaValidacion)
                    .FirstOrDefaultAsync();

            if (validacionPendiente is null)
            {
                validacionPendiente = new ValidacionDocumentaria
                {
                    ComprobanteProveedor = comprobante,
                    FechaValidacion = DateTimeOffset.UtcNow,
                    ExpedienteCompleto = true,
                    ProveedorValido = true,
                    ComprobanteValido = true,
                    ComprobanteDuplicado = false,
                    DocumentosCoincidentes = false,
                    ResultadoCodigo = "PENDIENTE",
                    ObservacionGeneral = "Comprobante registrado desde Recepción. Pendiente de validación documentaria.",
                    FechaCreacion = DateTime.UtcNow,
                    CreadoPorUsuarioId = usuarioId,
                    Habilitado = true
                };
                _db.ValidacionDocumentaria.Add(validacionPendiente);
            }
            else
            {
                var ahoraUtc = DateTime.UtcNow;
                validacionPendiente.FechaValidacion = DateTimeOffset.UtcNow;
                validacionPendiente.ExpedienteCompleto = true;
                validacionPendiente.ProveedorValido = true;
                validacionPendiente.ComprobanteValido = true;
                validacionPendiente.ComprobanteDuplicado = false;
                validacionPendiente.DocumentosCoincidentes = false;
                validacionPendiente.ResultadoCodigo = "PENDIENTE";
                validacionPendiente.ObservacionGeneral = "Comprobante registrado desde Recepción. Pendiente de validación documentaria.";
                validacionPendiente.FechaModificacion = ahoraUtc;
                validacionPendiente.ModificadoPorUsuarioId = usuarioId;
                validacionPendiente.Habilitado = true;
            }

            _recepcion.RegistrarBitacora(
                recepcion, "PO.02.04.01", ResultadoActividad.Completada,
                $"Comprobante {serie}-{numero} por {total:0.00} registrado.", usuarioId);

            await _db.SaveChangesAsync();

            respuesta.ComprobanteProveedorId = comprobante.ComprobanteProveedorId;
            respuesta.Mensaje = "Comprobante registrado. Falta validarlo contra la guía, el conteo y la OC.";
            return respuesta;
        });
    }

    // ---------- PO.02.04.02 Cotejar y PO.02.04.03 Verificar facturación ----------

    public async Task<ComprobanteValidadoDto> ValidarComprobanteAsync(long recepcionId, int? usuarioId = null)
    {
        var recepcion = await _recepcion.CargarAsync(recepcionId);
        DARecepcion.ExigirEnProceso(recepcion);
        DARecepcion.ExigirGuiaValida(recepcion);

        var control = await _db.ControlComprobante
            .Include(c => c.ComprobanteProveedor).ThenInclude(c => c.Detalles)
            .Where(c => c.RecepcionId == recepcionId && c.Resultado == ResultadoComprobante.Pendiente)
            .OrderByDescending(c => c.Secuencia)
            .FirstOrDefaultAsync()
            ?? throw new InvalidOperationException(
                "No hay un comprobante pendiente de validar. Regístrelo primero (PO.02.04.01).");

        var comprobante = control.ComprobanteProveedor;
        var detalles = await _recepcion.CargarDetallesAsync(recepcionId, conLineaOC: true);

        var oc = await _db.OrdenCompra.AsNoTracking().FirstAsync(o => o.Id == recepcion.OrdenCompraId);

        // ----- PO.02.04.02 Cotejo del comprobante -----
        var fechaValida = comprobante.FechaEmision >= oc.FechaEmision;

        var repetidos = await _db.ComprobanteProveedor.CountAsync(c =>
            c.Habilitado
            && c.ProveedorId == comprobante.ProveedorId
            && c.TipoComprobanteCodigo == comprobante.TipoComprobanteCodigo
            && c.Serie == comprobante.Serie
            && c.Numero == comprobante.Numero);

        var serieNumeroUnico = repetidos == 1;

        var facturado = comprobante.Detalles
            .GroupBy(x => (int)x.ProductoId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Cantidad));

        // ----- PO.02.04.03 Facturación contra la OC (manda la OC) -----
        var filas = new List<ComprobanteValidadoDto.FilaDto>();
        decimal esperado = 0m, totalExceso = 0m;
        bool coincideGuia = true, coincideConteo = true;

        foreach (var d in detalles)
        {
            facturado.TryGetValue(d.ProductoId, out var cantidadFacturada);

            var contada = d.CantidadContada ?? 0m;
            var factorIgv = 1m + d.OrdenCompraDetalle.PorcentajeImpuesto / 100m;
            var exceso = Math.Max(0m, cantidadFacturada - d.CantidadOC);

            if (cantidadFacturada != d.CantidadGuia) coincideGuia = false;
            if (cantidadFacturada != contada) coincideConteo = false;

            esperado += Math.Min(contada, d.CantidadOC) * d.PrecioUnitarioOC * factorIgv;
            totalExceso += exceso * d.PrecioUnitarioOC * factorIgv;

            filas.Add(new ComprobanteValidadoDto.FilaDto
            {
                Sku = d.Producto.SKU,
                Producto = d.Producto.Nombre,
                CantidadFacturada = cantidadFacturada,
                CantidadGuia = d.CantidadGuia,
                CantidadContada = contada,
                CantidadOC = d.CantidadOC,
                Cotejo = cantidadFacturada == contada
                    ? "Conforme"
                    : cantidadFacturada > contada ? "Factura más de lo recibido" : "Factura menos de lo recibido",
                ControlOC = exceso > 0 ? "Excede la OC" : "Dentro de la OC",
                Exceso = exceso
            });
        }

        var idsExtra = facturado.Keys.Except(detalles.Select(d => d.ProductoId)).ToList();

        if (idsExtra.Count > 0)
        {
            var extras = await _db.Producto.AsNoTracking()
                .Where(p => idsExtra.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id);

            foreach (var id in idsExtra)
            {
                var linea = comprobante.Detalles.First(x => (int)x.ProductoId == id);
                var valorExceso = facturado[id] * linea.PrecioUnitario * 1.18m;

                totalExceso += valorExceso;
                coincideGuia = false;
                coincideConteo = false;

                filas.Add(new ComprobanteValidadoDto.FilaDto
                {
                    Sku = extras.TryGetValue(id, out var p) ? p.SKU : "",
                    Producto = extras.TryGetValue(id, out var p2) ? p2.Nombre : "(producto no registrado)",
                    CantidadFacturada = facturado[id],
                    CantidadGuia = 0,
                    CantidadContada = 0,
                    CantidadOC = 0,
                    Cotejo = "No recibido",
                    ControlOC = "No ordenado",
                    Exceso = facturado[id]
                });
            }
        }

        esperado = Math.Round(esperado, 2);
        totalExceso = Math.Round(totalExceso, 2);

        var importeFacturado = comprobante.ImporteTotal;
        var diferencia = Math.Round(importeFacturado - esperado, 2);
        var excedeOC = filas.Any(f => f.Exceso > 0);

        // ----- Resultado -----
        var observaciones = new List<string>();

        if (!control.RucCoincide) observaciones.Add("El RUC no coincide con el del proveedor.");
        if (!serieNumeroUnico) observaciones.Add("La serie y número del comprobante están duplicados.");
        if (excedeOC) observaciones.Add($"Se factura más de lo ordenado en la OC (exceso de {totalExceso:0.00}).");
        if (!fechaValida) observaciones.Add("El comprobante tiene fecha anterior a la emisión de la OC.");
        if (!coincideConteo) observaciones.Add("Las cantidades facturadas no coinciden con lo contado.");
        if (Math.Abs(diferencia) > Tolerancia)
            observaciones.Add($"El importe facturado ({importeFacturado:0.00}) difiere del esperado ({esperado:0.00}).");

        var resultado = !control.RucCoincide || !serieNumeroUnico || excedeOC
            ? ResultadoComprobante.Rechazado
            : observaciones.Count > 0 ? ResultadoComprobante.Observado : ResultadoComprobante.Conforme;

        return await _recepcion.EjecutarEnTransaccionAsync(async () =>
        {
            control.FechaValida = fechaValida;
            control.SerieNumeroUnico = serieNumeroUnico;
            control.CantidadesCoincidenConGuia = coincideGuia;
            control.CantidadesCoincidenConConteo = coincideConteo;
            control.ImporteFacturado = importeFacturado;
            control.ImporteEsperado = esperado;
            control.Diferencia = diferencia;
            control.ExcedeOC = excedeOC;
            control.Resultado = resultado;
            control.Observacion = resultado == ResultadoComprobante.Conforme
                ? null
                : UtilTexto.Recortar(string.Join(" ", observaciones), 500);
            control.FechaValidacion = DateTime.UtcNow;
            control.ValidadoPorUsuarioId = usuarioId;
            control.FechaModificacion = DateTime.UtcNow;
            control.ModificadoPorUsuarioId = usuarioId;

            if (resultado == ResultadoComprobante.Rechazado)
            {
                control.RefacturacionSolicitada = true;
                control.FechaSolicitudRefacturacion = DateTime.UtcNow;

                // Un comprobante rechazado no debe llegar a Cuentas por Pagar
                comprobante.Habilitado = false;
            }

            // Discrepancias de facturación: se rehacen con cada validación
            var previas = await _db.Discrepancia
                .Where(x => x.RecepcionId == recepcionId
                    && x.Etapa == EtapaComprobante
                    && x.Origen == OrigenDiscrepancia.Sistema
                    && x.Estado == EstadoDiscrepancia.Abierta)
                .ToListAsync();

            _db.Discrepancia.RemoveRange(previas);

            foreach (var f in filas.Where(x => x.Exceso > 0))
            {
                var d = detalles.FirstOrDefault(x => x.Producto.SKU == f.Sku);

                recepcion.Discrepancias.Add(new Discrepancia
                {
                    RecepcionDetalleId = d?.Id,
                    ProductoId = d?.ProductoId,
                    Etapa = EtapaComprobante,
                    Tipo = TipoDiscrepancia.ExcesoSobreOC,
                    Origen = OrigenDiscrepancia.Sistema,
                    Cantidad = f.Exceso,
                    Accion = AccionDiscrepancia.Refacturar,
                    Detalle = UtilTexto.Recortar(
                        $"Comprobante {comprobante.Serie}-{comprobante.Numero}: {f.Producto} factura " +
                        $"{f.CantidadFacturada:0.###} y la OC autoriza {f.CantidadOC:0.###}.", 300),
                    CreadoPorUsuarioId = usuarioId
                });
            }

            var cotejoOk = control.RucCoincide && fechaValida && serieNumeroUnico && coincideConteo;

            _recepcion.RegistrarBitacora(
                recepcion, "PO.02.04.02",
                cotejoOk ? ResultadoActividad.Completada : ResultadoActividad.ConObservaciones,
                cotejoOk ? "Comprobante cotejado sin observaciones." : "Comprobante cotejado con observaciones.",
                usuarioId);

            _recepcion.RegistrarBitacora(
                recepcion, "PO.02.04.03",
                resultado == ResultadoComprobante.Conforme ? ResultadoActividad.Completada
                    : resultado == ResultadoComprobante.Rechazado ? ResultadoActividad.Rechazada
                    : ResultadoActividad.ConObservaciones,
                $"Facturado {importeFacturado:0.00} vs esperado {esperado:0.00}. Resultado: {resultado}.",
                usuarioId);

            await _db.SaveChangesAsync();

            return new ComprobanteValidadoDto
            {
                RecepcionId = recepcion.Id,
                Secuencia = control.Secuencia,
                Resultado = resultado.ToString(),
                Mensaje = resultado switch
                {
                    ResultadoComprobante.Conforme => "Comprobante conforme con la guía, el conteo y la OC.",
                    ResultadoComprobante.Observado => "Comprobante observado: " + control.Observacion,
                    _ => "Comprobante rechazado: " + control.Observacion + " Se solicitó la refacturación al proveedor."
                },
                RucCoincide = control.RucCoincide,
                FechaValida = fechaValida,
                SerieNumeroUnico = serieNumeroUnico,
                ImporteFacturado = importeFacturado,
                ImporteEsperado = esperado,
                Diferencia = diferencia,
                ExcedeOC = excedeOC,
                TotalExceso = totalExceso,
                RefacturacionSolicitada = control.RefacturacionSolicitada,
                Filas = filas
            };
        });
    }

    private async Task<string> ResolverTipoComprobanteAsync(string? codigo)
    {
        if (!string.IsNullOrWhiteSpace(codigo))
        {
            var tipo = codigo.Trim();

            var valido = await _db.TipoComprobante.AnyAsync(t =>
                t.TipoComprobanteCodigo == tipo && t.Habilitado && t.IncrementaDeuda);

            if (!valido)
                throw new InvalidOperationException(
                    $"El tipo de comprobante '{tipo}' no existe, está deshabilitado o no corresponde a una compra.");

            return tipo;
        }

        var factura = await _db.TipoComprobante.AsNoTracking()
            .Where(t => t.Habilitado && t.IncrementaDeuda && t.CodigoSunat == "01")
            .Select(t => t.TipoComprobanteCodigo)
            .FirstOrDefaultAsync();

        return factura
            ?? throw new InvalidOperationException(
                "No hay un tipo de comprobante Factura (código SUNAT 01) en los maestros. " +
                "Envíe tipoComprobanteCodigo o pida a Finanzas que lo registre.");
    }
}
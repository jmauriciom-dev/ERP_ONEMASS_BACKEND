using ERP_ONEMASS_BACKEND.Models.Dtos;
using ERP_ONEMASS_BACKEND.Models.Entidades;
using ERP_ONEMASS_BACKEND.Models.Enumeraciones;
using Microsoft.EntityFrameworkCore;
using ERP_ONEMASS_BACKEND.Servicios;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos;

public class DARecepcion
{
    private readonly AppDbContext _db;
    private readonly ISunatService _sunat;

    public DARecepcion(AppDbContext db, ISunatService sunat)
    {
        _db = db;
        _sunat = sunat;
    }

    // PO.02.01.01 Recibir transporte
    public async Task<(RecepcionDto? Recepcion, string? Error)> RegistrarLlegadaAsync(RegistrarLlegadaDto dto)
    {
        var numero = dto.NumeroOC.Trim();

        var oc = await _db.OrdenesCompra
            .Include(o => o.Proveedor)
            .Include(o => o.Detalles).ThenInclude(d => d.Producto)
            .FirstOrDefaultAsync(o => o.Numero == numero);

        if (oc == null)
            return (null, $"No existe la orden de compra {numero}.");

        if (oc.Estado == EstadoOrdenCompra.Recibida)
            return (null, $"La orden de compra {numero} ya fue recibida por completo.");

        // Evita registrar dos veces la misma llegada (por ejemplo, por un doble clic)
        var abierta = await _db.Recepciones
            .AnyAsync(r => r.OrdenCompraId == oc.Id && r.Estado == EstadoRecepcion.EnProceso);

        if (abierta)
            return (null, $"La orden {numero} ya tiene una recepción en proceso.");

        // Lo ya aceptado en recepciones anteriores y cerradas de esta misma orden
        var yaAceptado = await _db.RecepcionesDetalle
            .Where(d => d.Recepcion.OrdenCompraId == oc.Id && d.Recepcion.Estado != EstadoRecepcion.EnProceso)
            .GroupBy(d => d.ProductoId)
            .Select(g => new { ProductoId = g.Key, Cantidad = g.Sum(x => x.CantidadAceptada ?? 0) })
            .ToDictionaryAsync(x => x.ProductoId, x => x.Cantidad);

        // CantidadOC = lo que falta recibir de la orden (manda la OC)
        var detalles = oc.Detalles
            .Select(d =>
            {
                yaAceptado.TryGetValue(d.ProductoId, out var aceptado);
                return new RecepcionDetalle
                {
                    ProductoId = d.ProductoId,
                    CantidadOC = Math.Max(0, d.CantidadOrdenada - aceptado)
                };
            })
            .Where(d => d.CantidadOC > 0)
            .ToList();

        if (detalles.Count == 0)
            return (null, $"La orden de compra {numero} no tiene saldo pendiente de recepción.");

        var recepcion = new Recepcion
        {
            OrdenCompraId = oc.Id,
            Placa = dto.Placa.Trim().ToUpper(),
            Transportista = dto.Transportista.Trim(),
            FechaLlegada = dto.FechaLlegada,
            Detalles = detalles
        };

        _db.Recepciones.Add(recepcion);
        await _db.SaveChangesAsync();

        return (await ObtenerAsync(recepcion.Id), null);
    }
    public Task<bool> ExisteAsync(int id) => _db.Recepciones.AnyAsync(r => r.Id == id);

    // PO.02.01.02 Verificar guía + PO.02.01.03 Cotejar documentos
    public async Task<(GuiaVerificadaDto? Resultado, string? Error)> VerificarGuiaAsync(int recepcionId, VerificarGuiaDto dto)
    {
        var recepcion = await _db.Recepciones
            .Include(r => r.Detalles).ThenInclude(d => d.Producto)
            .FirstAsync(r => r.Id == recepcionId);

        if (recepcion.Estado != EstadoRecepcion.EnProceso)
            return (null, $"La recepción {recepcionId} ya está cerrada ({recepcion.Estado}).");

        var serie = dto.Serie.Trim().ToUpper();
        var numero = dto.Numero.Trim();

        // Una guía válida solo puede usarse en una recepción
        var usada = await _db.Recepciones.AnyAsync(r =>
            r.Id != recepcionId &&
            r.EstadoGuia == EstadoGuia.Valida &&
            r.SerieGuia == serie &&
            r.NumeroGuia == numero);

        if (usada)
            return (null, $"La guía {serie}-{numero} ya fue usada en otra recepción.");

        var cantidadesOC = recepcion.Detalles.ToDictionary(d => d.Producto.Sku, d => d.CantidadOC);
        var respuesta = _sunat.ConsultarGuia(serie, numero, cantidadesOC);

        recepcion.SerieGuia = serie;
        recepcion.NumeroGuia = numero;
        recepcion.EstadoGuia = respuesta.Valida ? EstadoGuia.Valida : EstadoGuia.NoValida;

        foreach (var d in recepcion.Detalles)
        {
            d.CantidadGuia = respuesta.CantidadesPorSku != null &&
                             respuesta.CantidadesPorSku.TryGetValue(d.Producto.Sku, out var cant)
                ? cant
                : 0;
        }

        await _db.SaveChangesAsync();

        var resultado = new GuiaVerificadaDto
        {
            RecepcionId = recepcion.Id,
            Guia = $"{serie}-{numero}",
            EstadoGuia = recepcion.EstadoGuia.ToString()
        };

        if (!respuesta.Valida)
        {
            resultado.Mensaje = "La guía no es válida en SUNAT. Sin guía válida no se recepciona: " +
                                "registre el rechazo en el cierre (PO.02.05).";
            return (resultado, null);
        }

        resultado.Cotejo = recepcion.Detalles.Select(d =>
        {
            var dif = d.CantidadGuia - d.CantidadOC;
            return new GuiaVerificadaDto.FilaCotejoDto
            {
                Sku = d.Producto.Sku,
                Producto = d.Producto.Nombre,
                CantidadOC = d.CantidadOC,
                CantidadGuia = d.CantidadGuia,
                Diferencia = dif,
                Estado = dif == 0 ? "Coincide" : dif > 0 ? "Exceso en guía" : "Faltante en guía"
            };
        }).ToList();

        resultado.DocumentosConformes = resultado.Cotejo.All(f => f.Diferencia == 0);
        resultado.Mensaje = resultado.DocumentosConformes
            ? "Guía válida y documentos conformes. Puede continuar con el conteo físico."
            : "Guía válida, pero hay diferencias entre la OC y la guía. La recepción queda observada.";

        return (resultado, null);
    }

    private static readonly string[] Muelles = { "Muelle 1", "Muelle 2", "Muelle 3" };

    // Carga la recepción y valida lo que exigen todas las etapas posteriores a la guía
    private async Task<(Recepcion? Recepcion, string? Error)> CargarRecepcionActivaAsync(int id)
    {
        var r = await _db.Recepciones
            .Include(x => x.Detalles).ThenInclude(d => d.Producto)
            .Include(x => x.Detalles).ThenInclude(d => d.Inspeccion)
            .FirstAsync(x => x.Id == id);

        if (r.Estado != EstadoRecepcion.EnProceso)
            return (null, $"La recepción {id} ya está cerrada ({r.Estado}).");

        if (r.EstadoGuia != EstadoGuia.Valida)
            return (null, "Sin guía válida no se recepciona. Verifique la guía (PO.02.01.02) antes de continuar.");

        return (r, null);
    }


    // PO.02.02.01 Descargar mercadería
    public async Task<(DescargaRegistradaDto? Resultado, string? Error)> RegistrarDescargaAsync(int recepcionId, RegistrarDescargaDto dto)
    {
        var (r, error) = await CargarRecepcionActivaAsync(recepcionId);
        if (r == null) return (null, error);

        var muelle = dto.Muelle.Trim();
        if (!Muelles.Contains(muelle))
            return (null, $"El muelle debe ser uno de: {string.Join(", ", Muelles)}.");

        if (!TimeOnly.TryParseExact(dto.HoraInicio, "HH:mm", out var inicio) ||
            !TimeOnly.TryParseExact(dto.HoraFin, "HH:mm", out var fin))
            return (null, "Las horas deben tener el formato HH:mm, por ejemplo 08:30.");

        if (fin <= inicio)
            return (null, "La hora de fin debe ser posterior a la hora de inicio.");

        r.Muelle = muelle;
        r.HoraInicioDescarga = inicio;
        r.HoraFinDescarga = fin;
        r.Bultos = dto.Bultos;
        await _db.SaveChangesAsync();

        return (new DescargaRegistradaDto
        {
            RecepcionId = r.Id,
            Muelle = muelle,
            HoraInicio = inicio.ToString("HH:mm"),
            HoraFin = fin.ToString("HH:mm"),
            Bultos = dto.Bultos,
            Mensaje = $"Descarga registrada en {muelle}: {dto.Bultos} bulto(s). Puede iniciar el conteo."
        }, null);
    }

    // PO.02.02.02 Contar unidades (conteo ciego: nunca devuelve la cantidad de la guía)
    public async Task<(ConteoRegistradoDto? Resultado, string? Error)> RegistrarConteoAsync(int recepcionId, RegistrarConteoDto dto)
    {
        var (r, error) = await CargarRecepcionActivaAsync(recepcionId);
        if (r == null) return (null, error);

        if (r.HoraInicioDescarga == null)
            return (null, "Registre la hoja de descarga (PO.02.02.01) antes de contar.");

        var repetidos = dto.Items.GroupBy(i => i.Sku.Trim()).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        if (repetidos.Count > 0)
            return (null, $"SKU repetido(s) en el conteo: {string.Join(", ", repetidos)}.");

        var porSku = r.Detalles.ToDictionary(d => d.Producto.Sku);
        var desconocidos = dto.Items.Select(i => i.Sku.Trim()).Where(s => !porSku.ContainsKey(s)).ToList();
        if (desconocidos.Count > 0)
            return (null, $"Los SKU {string.Join(", ", desconocidos)} no pertenecen a esta recepción.");

        foreach (var item in dto.Items)
        {
            var d = porSku[item.Sku.Trim()];
            d.CantidadContada = item.Cantidad;
            d.EstadoConteo = EstadoConteo.Pendiente;   // un conteo nuevo invalida el contraste anterior
        }
        await _db.SaveChangesAsync();

        var completo = r.Detalles.All(d => d.CantidadContada != null);

        return (new ConteoRegistradoDto
        {
            RecepcionId = r.Id,
            Completo = completo,
            Mensaje = completo
                ? "Conteo completo. Puede contrastarlo con la guía."
                : "Conteo guardado. Faltan SKU por contar.",
            Items = r.Detalles.Select(d => new ConteoRegistradoDto.ItemDto
            {
                Sku = d.Producto.Sku,
                Producto = d.Producto.Nombre,
                CantidadContada = d.CantidadContada
            }).ToList()
        }, null);
    }

    // PO.02.02.03 Contrastar conteo contra la guía
    public async Task<(ContrasteConteoDto? Resultado, string? Error)> ContrastarConteoAsync(int recepcionId)
    {
        var (r, error) = await CargarRecepcionActivaAsync(recepcionId);
        if (r == null) return (null, error);

        var sinContar = r.Detalles.Where(d => d.CantidadContada == null).Select(d => d.Producto.Sku).ToList();
        if (sinContar.Count > 0)
            return (null, $"Falta contar: {string.Join(", ", sinContar)}.");

        foreach (var d in r.Detalles)
        {
            var dif = d.CantidadContada!.Value - d.CantidadGuia;
            d.EstadoConteo = dif == 0 ? EstadoConteo.Conforme
                           : dif > 0 ? EstadoConteo.Sobrante
                           : EstadoConteo.Faltante;
        }
        await _db.SaveChangesAsync();

        var filas = r.Detalles.Select(d => new ContrasteConteoDto.FilaDto
        {
            Sku = d.Producto.Sku,
            Producto = d.Producto.Nombre,
            CantidadGuia = d.CantidadGuia,
            CantidadContada = d.CantidadContada!.Value,
            Diferencia = d.CantidadContada!.Value - d.CantidadGuia,
            Estado = d.EstadoConteo.ToString()
        }).ToList();

        var conforme = filas.All(f => f.Diferencia == 0);

        return (new ContrasteConteoDto
        {
            RecepcionId = r.Id,
            ConteoConforme = conforme,
            Filas = filas,
            Mensaje = conforme
                ? "Conteo conforme: coincide con la guía en todos los SKU."
                : $"Hay {filas.Count(f => f.Diferencia != 0)} SKU con diferencia frente a la guía. " +
                  "La recepción queda observada y se registra en el cierre (PO.02.05)."
        }, null);
    }
    // Vida útil mínima para aceptar un lote, en %. Es un supuesto (el mismo del frontend): se confirma y se parametriza.
    private const int VidaUtilMinimaPct = 50;

    private static int DiasRestantes(DateOnly vencimiento) =>
        vencimiento.DayNumber - DateOnly.FromDateTime(DateTime.Today).DayNumber;

    private static int CalcularVidaUtil(int dias, int totalDias)
    {
        if (totalDias <= 0) totalDias = 365;
        return Math.Max(0, (int)Math.Round((double)dias / totalDias * 100, MidpointRounding.AwayFromZero));
    }

    // PO.02.03.01 Inspeccionar calidad + PO.02.03.02 Verificar vencimiento
    public async Task<(InspeccionRegistradaDto? Resultado, string? Error)> RegistrarInspeccionAsync(int recepcionId, RegistrarInspeccionDto dto)
    {
        var (r, error) = await CargarRecepcionActivaAsync(recepcionId);
        if (r == null) return (null, error);

        var repetidos = dto.Items.GroupBy(i => i.Sku.Trim()).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        if (repetidos.Count > 0)
            return (null, $"SKU repetido(s) en la inspección: {string.Join(", ", repetidos)}.");

        var porSku = r.Detalles.ToDictionary(d => d.Producto.Sku);
        var desconocidos = dto.Items.Select(i => i.Sku.Trim()).Where(s => !porSku.ContainsKey(s)).ToList();
        if (desconocidos.Count > 0)
            return (null, $"Los SKU {string.Join(", ", desconocidos)} no pertenecen a esta recepción.");

        // Se valida todo antes de guardar algo
        var fechas = new Dictionary<string, DateOnly>();
        foreach (var item in dto.Items)
        {
            var sku = item.Sku.Trim();
            if (!DateOnly.TryParseExact(item.FechaVencimiento, "yyyy-MM-dd", out var fecha))
                return (null, $"La fecha de vencimiento de {sku} debe tener el formato aaaa-mm-dd, por ejemplo 2026-12-15.");
            fechas[sku] = fecha;
        }

        foreach (var item in dto.Items)
        {
            var sku = item.Sku.Trim();
            var d = porSku[sku];
            var insp = d.Inspeccion ?? (d.Inspeccion = new InspeccionLote());

            insp.Lote = item.Lote.Trim();
            insp.FechaVencimiento = fechas[sku];
            insp.EmpaqueIntegro = item.EmpaqueIntegro!.Value;
            insp.SinDanos = item.SinDanos!.Value;
            insp.VidaUtilPct = CalcularVidaUtil(DiasRestantes(fechas[sku]), d.Producto.VidaUtilTotalDias);
            insp.Resultado = ResultadoLote.Pendiente;   // una inspección nueva invalida la clasificación anterior
        }

        if (dto.Temperatura != null)
            r.Temperatura = dto.Temperatura;

        if (dto.EvidenciaFoto != null)
            r.EvidenciaFoto = string.IsNullOrWhiteSpace(dto.EvidenciaFoto) ? null : dto.EvidenciaFoto.Trim();

        await _db.SaveChangesAsync();

        // Prioridad FEFO: primero en vencer, primero en salir
        var items = r.Detalles
            .Where(d => d.Inspeccion != null)
            .OrderBy(d => d.Inspeccion!.FechaVencimiento).ThenBy(d => d.Producto.Sku)
            .Select((d, i) =>
            {
                var dias = DiasRestantes(d.Inspeccion!.FechaVencimiento);
                return new InspeccionRegistradaDto.ItemDto
                {
                    PrioridadFefo = i + 1,
                    Sku = d.Producto.Sku,
                    Producto = d.Producto.Nombre,
                    Lote = d.Inspeccion.Lote,
                    FechaVencimiento = d.Inspeccion.FechaVencimiento.ToString("yyyy-MM-dd"),
                    DiasRestantes = dias,
                    VidaUtilPct = CalcularVidaUtil(dias, d.Producto.VidaUtilTotalDias)
                };
            }).ToList();

        var completa = r.Detalles.All(d => d.Inspeccion != null);

        return (new InspeccionRegistradaDto
        {
            RecepcionId = r.Id,
            Completa = completa,
            Items = items,
            Mensaje = completa
                ? "Inspección completa. Puede clasificar los lotes."
                : "Inspección guardada. Faltan SKU por inspeccionar."
        }, null);
    }

    // PO.02.03.03 Clasificar lote
    public async Task<(ClasificacionLotesDto? Resultado, string? Error)> ClasificarLotesAsync(int recepcionId)
    {
        var (r, error) = await CargarRecepcionActivaAsync(recepcionId);
        if (r == null) return (null, error);

        var sinInspeccion = r.Detalles.Where(d => d.Inspeccion == null).Select(d => d.Producto.Sku).ToList();
        if (sinInspeccion.Count > 0)
            return (null, $"Falta registrar la inspección de: {string.Join(", ", sinInspeccion)}.");

        var lotes = new List<ClasificacionLotesDto.LoteDto>();

        foreach (var d in r.Detalles.OrderBy(x => x.Inspeccion!.FechaVencimiento).ThenBy(x => x.Producto.Sku))
        {
            var insp = d.Inspeccion!;
            var dias = DiasRestantes(insp.FechaVencimiento);
            var vida = CalcularVidaUtil(dias, d.Producto.VidaUtilTotalDias);

            if (!insp.SinDanos || dias <= 0)
                insp.Resultado = ResultadoLote.Rechazado;
            else if (!insp.EmpaqueIntegro || vida < VidaUtilMinimaPct)
                insp.Resultado = ResultadoLote.Observado;
            else
                insp.Resultado = ResultadoLote.Aprobado;

            insp.VidaUtilPct = vida;

            lotes.Add(new ClasificacionLotesDto.LoteDto
            {
                Sku = d.Producto.Sku,
                Producto = d.Producto.Nombre,
                Lote = insp.Lote,
                FechaVencimiento = insp.FechaVencimiento.ToString("yyyy-MM-dd"),
                DiasRestantes = dias,
                VidaUtilPct = vida,
                Resultado = insp.Resultado.ToString(),
                Fefo = insp.Resultado == ResultadoLote.Aprobado ? "Asignado" : "Bloqueado"
            });
        }

        await _db.SaveChangesAsync();

        var bloqueados = lotes.Count(l => l.Resultado != nameof(ResultadoLote.Aprobado));

        return (new ClasificacionLotesDto
        {
            RecepcionId = r.Id,
            TodosAprobados = bloqueados == 0,
            LotesBloqueados = bloqueados,
            Lotes = lotes,
            Mensaje = bloqueados == 0
                ? "Todos los lotes aprobados. FEFO asignado. Puede continuar al comprobante de pago."
                : $"{bloqueados} lote(s) bloqueado(s) por calidad o vencimiento. " +
                  "La recepción queda observada y se registra en el cierre (PO.02.05)."
        }, null);
    }

    // PO.02.04.01 Recibir comprobante
    public async Task<(ComprobanteRegistradoDto? Resultado, string? Error)> RegistrarComprobanteAsync(int recepcionId, RegistrarComprobanteDto dto)
    {
        var (r, error) = await CargarRecepcionActivaAsync(recepcionId);
        if (r == null) return (null, error);

        var proveedor = await _db.OrdenesCompra
            .Where(o => o.Id == r.OrdenCompraId)
            .Select(o => o.Proveedor)
            .FirstAsync();

        var ruc = dto.RucProveedor.Trim();
        if (ruc != proveedor.Ruc)
            return (null, $"El RUC {ruc} no coincide con el del proveedor de la orden de compra ({proveedor.Ruc}).");

        if (!DateOnly.TryParseExact(dto.FechaEmision, "yyyy-MM-dd", out var emision))
            return (null, "La fecha de emisión debe tener el formato aaaa-mm-dd, por ejemplo 2026-11-04.");

        if (emision > DateOnly.FromDateTime(DateTime.Today))
            return (null, "La fecha de emisión no puede ser posterior a hoy.");

        var serie = dto.SerieNumero.Trim().ToUpper();

        // Un comprobante solo puede respaldar una recepción
        var duplicado = await _db.Comprobantes.AnyAsync(c =>
            c.RecepcionId != r.Id && c.SerieNumero == serie && c.RucProveedor == ruc);
        if (duplicado)
            return (null, $"El comprobante {serie} ya fue registrado en otra recepción.");

        var repetidos = dto.Items.GroupBy(i => i.Sku.Trim()).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        if (repetidos.Count > 0)
            return (null, $"SKU repetido(s) en el comprobante: {string.Join(", ", repetidos)}.");

        var porSku = r.Detalles.ToDictionary(d => d.Producto.Sku);
        var desconocidos = dto.Items.Select(i => i.Sku.Trim()).Where(s => !porSku.ContainsKey(s)).ToList();
        if (desconocidos.Count > 0)
            return (null, $"Los SKU {string.Join(", ", desconocidos)} no pertenecen a esta recepción.");

        var faltantes = porSku.Keys.Except(dto.Items.Select(i => i.Sku.Trim())).ToList();
        if (faltantes.Count > 0)
            return (null, $"Falta la cantidad facturada de: {string.Join(", ", faltantes)}.");

        var comprobante = await _db.Comprobantes.FirstOrDefaultAsync(c => c.RecepcionId == r.Id);
        if (comprobante == null)
        {
            comprobante = new Comprobante { RecepcionId = r.Id };
            _db.Comprobantes.Add(comprobante);
        }

        comprobante.SerieNumero = serie;
        comprobante.RucProveedor = ruc;
        comprobante.FechaEmision = emision;
        comprobante.Importe = dto.Importe;
        comprobante.Resultado = ResultadoComprobante.Pendiente;   // un comprobante nuevo invalida la validación anterior
        comprobante.RefacturacionSolicitada = false;

        foreach (var item in dto.Items)
            porSku[item.Sku.Trim()].CantidadFacturada = item.Cantidad!.Value;

        await _db.SaveChangesAsync();

        return (new ComprobanteRegistradoDto
        {
            RecepcionId = r.Id,
            SerieNumero = serie,
            RucProveedor = ruc,
            FechaEmision = emision.ToString("yyyy-MM-dd"),
            Importe = dto.Importe,
            Mensaje = "Comprobante registrado. Puede validarlo contra la guía, el conteo y la OC.",
            Items = r.Detalles.Select(d => new ComprobanteRegistradoDto.ItemDto
            {
                Sku = d.Producto.Sku,
                Producto = d.Producto.Nombre,
                CantidadFacturada = d.CantidadFacturada ?? 0
            }).ToList()
        }, null);
    }

    // PO.02.04.02 Cotejar comprobante + PO.02.04.03 Verificar facturación
    public async Task<(ComprobanteValidadoDto? Resultado, string? Error)> ValidarComprobanteAsync(int recepcionId)
    {
        var (r, error) = await CargarRecepcionActivaAsync(recepcionId);
        if (r == null) return (null, error);

        var comprobante = await _db.Comprobantes.FirstOrDefaultAsync(c => c.RecepcionId == r.Id);
        if (comprobante == null)
            return (null, "Registre el comprobante (PO.02.04.01) antes de validarlo.");

        var sinContar = r.Detalles.Where(d => d.CantidadContada == null).Select(d => d.Producto.Sku).ToList();
        if (sinContar.Count > 0)
            return (null, $"El comprobante se coteja con el conteo físico: falta contar {string.Join(", ", sinContar)}.");

        var filas = r.Detalles.Select(d =>
        {
            var facturada = d.CantidadFacturada ?? 0;
            var contada = d.CantidadContada!.Value;
            var exceso = Math.Max(0, facturada - d.CantidadOC);          // manda la OC
            var cotejoOk = facturada == d.CantidadGuia && facturada == contada;

            return new ComprobanteValidadoDto.FilaDto
            {
                Sku = d.Producto.Sku,
                Producto = d.Producto.Nombre,
                CantidadFacturada = facturada,
                CantidadGuia = d.CantidadGuia,
                CantidadContada = contada,
                CantidadOC = d.CantidadOC,
                Cotejo = cotejoOk ? "Coincide" : "Difiere",
                ControlOC = exceso > 0 ? $"Excede OC (+{exceso})" : "Dentro de la OC",
                Exceso = exceso
            };
        }).ToList();

        var totalExceso = filas.Sum(f => f.Exceso);
        var cotejoDifiere = filas.Any(f => f.Cotejo == "Difiere");

        // Manda la OC: si se factura más de lo ordenado se rechaza, aunque también difiera de la guía
        comprobante.Resultado = totalExceso > 0 ? ResultadoComprobante.Rechazado
                              : cotejoDifiere ? ResultadoComprobante.Observado
                              : ResultadoComprobante.Conforme;
        await _db.SaveChangesAsync();

        var mensaje = comprobante.Resultado switch
        {
            ResultadoComprobante.Rechazado =>
                $"Comprobante rechazado: factura {totalExceso} unidad(es) por encima de la OC. " +
                "Se exige una nueva factura por las cantidades ordenadas.",
            ResultadoComprobante.Observado =>
                "El comprobante no coincide con la guía y el conteo físico. " +
                "Queda observado y se registra en el cierre (PO.02.05).",
            _ => "Comprobante validado: coincide con la guía, el conteo y la OC."
        };

        return (new ComprobanteValidadoDto
        {
            RecepcionId = r.Id,
            Resultado = comprobante.Resultado.ToString(),
            TotalExceso = totalExceso,
            Mensaje = mensaje,
            Filas = filas
        }, null);
    }

    // Se exige una nueva factura al proveedor cuando la actual queda rechazada
    public async Task<(string? Mensaje, string? Error)> SolicitarRefacturacionAsync(int recepcionId)
    {
        var (r, error) = await CargarRecepcionActivaAsync(recepcionId);
        if (r == null) return (null, error);

        var comprobante = await _db.Comprobantes.FirstOrDefaultAsync(c => c.RecepcionId == r.Id);
        if (comprobante == null || comprobante.Resultado != ResultadoComprobante.Rechazado)
            return (null, "Solo se solicita una nueva factura cuando el comprobante está rechazado por exceder la OC.");

        if (comprobante.RefacturacionSolicitada)
            return (null, "Ya se solicitó la nueva factura al proveedor.");

        comprobante.RefacturacionSolicitada = true;
        await _db.SaveChangesAsync();

        return ("Se solicitó la nueva factura al proveedor por las cantidades ordenadas.", null);
    }

    private static readonly string[] Almacenes = { "Almacén central CEDI Huacho", "Almacén de tránsito" };

    // Para cerrar basta con que la guía haya sido verificada (válida o no): una guía inválida también se cierra, como rechazo
    private async Task<(Recepcion? Recepcion, string? Error)> CargarRecepcionParaCierreAsync(int id)
    {
        var r = await _db.Recepciones
            .Include(x => x.OrdenCompra).ThenInclude(o => o.Detalles)
            .Include(x => x.Detalles).ThenInclude(d => d.Producto)
            .Include(x => x.Detalles).ThenInclude(d => d.Inspeccion)
            .Include(x => x.Comprobante)
            .FirstAsync(x => x.Id == id);

        if (r.Estado != EstadoRecepcion.EnProceso)
            return (null, $"La recepción {id} ya está cerrada ({r.Estado}).");

        if (r.EstadoGuia == EstadoGuia.Pendiente)
            return (null, "Verifique la guía (PO.02.01.02) antes de cerrar la recepción.");

        return (r, null);
    }

    // Arma las discrepancias con lo detectado en los pasos 1 a 4
    private static List<Discrepancias> ArmarDiscrepancias(Recepcion r)
    {
        var lista = new List<Discrepancias>();

        void Agregar(string etapa, int? productoId, TipoDiscrepancia tipo, int cantidad, string detalle) =>
            lista.Add(new Discrepancias
            {
                RecepcionId = r.Id,
                Etapa = etapa,
                ProductoId = productoId,
                Tipo = tipo,
                Cantidad = cantidad,
                Detalle = detalle
            });

        // Sin guía válida no se evalúa nada más
        if (r.EstadoGuia == EstadoGuia.NoValida)
        {
            Agregar("PO.02.01", null, TipoDiscrepancia.GuiaNoValida, 0,
                $"Guía {r.SerieGuia}-{r.NumeroGuia} no válida: sin guía válida no se recepciona");
            return lista;
        }

        // PO.02.01: OC contra guía
        foreach (var d in r.Detalles)
        {
            var dif = d.CantidadGuia - d.CantidadOC;
            if (dif != 0)
                Agregar("PO.02.01", d.ProductoId,
                    dif > 0 ? TipoDiscrepancia.Sobrante : TipoDiscrepancia.Faltante,
                    Math.Abs(dif), $"OC {d.CantidadOC} vs. guía {d.CantidadGuia}");
        }

        // PO.02.02: conteo contra guía
        foreach (var d in r.Detalles.Where(x => x.CantidadContada != null))
        {
            if (d.EstadoConteo == EstadoConteo.Faltante || d.EstadoConteo == EstadoConteo.Sobrante)
                Agregar("PO.02.02", d.ProductoId,
                    d.EstadoConteo == EstadoConteo.Faltante ? TipoDiscrepancia.Faltante : TipoDiscrepancia.Sobrante,
                    Math.Abs(d.CantidadContada!.Value - d.CantidadGuia),
                    $"Contada {d.CantidadContada} vs. guía {d.CantidadGuia}");
        }

        // PO.02.03: lotes observados o rechazados
        foreach (var d in r.Detalles)
        {
            var insp = d.Inspeccion;
            if (insp == null || (insp.Resultado != ResultadoLote.Observado && insp.Resultado != ResultadoLote.Rechazado))
                continue;

            var dias = DiasRestantes(insp.FechaVencimiento);
            var vida = CalcularVidaUtil(dias, d.Producto.VidaUtilTotalDias);

            TipoDiscrepancia tipo;
            string motivo;
            if (!insp.SinDanos) { tipo = TipoDiscrepancia.Danado; motivo = "producto dañado"; }
            else if (dias <= 0) { tipo = TipoDiscrepancia.Vencido; motivo = "producto vencido"; }
            else if (!insp.EmpaqueIntegro) { tipo = TipoDiscrepancia.Danado; motivo = "empaque no íntegro"; }
            else { tipo = TipoDiscrepancia.Otro; motivo = $"vida útil {vida} % menor al mínimo de {VidaUtilMinimaPct} %"; }

            Agregar("PO.02.03", d.ProductoId, tipo, d.CantidadContada ?? d.CantidadGuia,
                $"Lote {insp.Lote}: {motivo} (lote {insp.Resultado.ToString().ToLower()})");
        }

        // PO.02.04: comprobante validado
        if (r.Comprobante != null && r.Comprobante.Resultado != ResultadoComprobante.Pendiente)
        {
            foreach (var d in r.Detalles)
            {
                var facturada = d.CantidadFacturada ?? 0;
                var cotejoOk = facturada == d.CantidadGuia && (d.CantidadContada == null || facturada == d.CantidadContada);

                if (!cotejoOk)
                    Agregar("PO.02.04", d.ProductoId, TipoDiscrepancia.Otro, Math.Abs(facturada - d.CantidadGuia),
                        $"Comprobante difiere: facturado {facturada}, guía {d.CantidadGuia}" +
                        (d.CantidadContada != null ? $", contado {d.CantidadContada}" : ""));

                var exceso = Math.Max(0, facturada - d.CantidadOC);
                if (exceso > 0)
                    Agregar("PO.02.04", d.ProductoId, TipoDiscrepancia.ExcesoSobreOC, exceso,
                        $"Facturado {facturada} vs. OC {d.CantidadOC}");
            }
        }

        return lista;
    }

    // Solo ingresa lo contado y con lote aprobado; nunca más de lo que falta recibir de la OC
    private static List<ItemIngresoDto> CalcularItemsIngreso(Recepcion r)
    {
        return r.Detalles.Select(d =>
        {
            var insp = d.Inspeccion;

            string? motivo = null;
            if (r.EstadoGuia == EstadoGuia.NoValida) motivo = "Guía no válida";
            else if (d.CantidadContada == null) motivo = "Sin conteo físico";
            else if (insp == null || insp.Resultado == ResultadoLote.Pendiente) motivo = "Lote sin clasificar";
            else if (insp.Resultado != ResultadoLote.Aprobado) motivo = $"Lote {insp.Resultado.ToString().ToLower()}";

            var aceptada = motivo != null ? 0 : Math.Min(d.CantidadContada!.Value, d.CantidadOC);
            var estado = motivo != null ? "Bloqueado" : aceptada < d.CantidadOC ? "Aceptado parcial" : "Aceptado";

            return new ItemIngresoDto
            {
                Sku = d.Producto.Sku,
                Producto = d.Producto.Nombre,
                Lote = insp?.Lote ?? "",
                CantidadOC = d.CantidadOC,
                CantidadContada = d.CantidadContada,
                CantidadAceptada = aceptada,
                Estado = estado,
                Motivo = motivo ?? ""
            };
        }).ToList();
    }

    private static DiscrepanciaDto ADto(Discrepancias x, Recepcion r)
    {
        var d = x.ProductoId == null ? null : r.Detalles.FirstOrDefault(y => y.ProductoId == x.ProductoId);

        return new DiscrepanciaDto
        {
            Etapa = x.Etapa,
            Sku = d?.Producto.Sku ?? "—",
            Producto = d?.Producto.Nombre ?? "Guía de remisión",
            Tipo = x.Tipo.ToString(),
            Cantidad = x.Cantidad,
            Detalle = x.Detalle
        };
    }

    private async Task ReemplazarDiscrepanciasAsync(Recepcion r, List<Discrepancias> nuevas)
    {
        var existentes = await _db.Discrepancias.Where(x => x.RecepcionId == r.Id).ToListAsync();
        _db.Discrepancias.RemoveRange(existentes);
        _db.Discrepancias.AddRange(nuevas);
    }

    // PO.02.05.01 Registrar discrepancias
    public async Task<(DiscrepanciasRegistradasDto? Resultado, string? Error)> RegistrarDiscrepanciasAsync(int recepcionId, RegistrarDiscrepanciasDto dto)
    {
        var (r, error) = await CargarRecepcionParaCierreAsync(recepcionId);
        if (r == null) return (null, error);

        // null = no cambiar lo ya registrado; texto vacío = borrarlo
        if (dto.EvidenciaCierre != null)
            r.EvidenciaCierre = string.IsNullOrWhiteSpace(dto.EvidenciaCierre) ? null : dto.EvidenciaCierre.Trim();

        if (dto.Observaciones != null)
            r.Observaciones = string.IsNullOrWhiteSpace(dto.Observaciones) ? null : dto.Observaciones.Trim();

        var nuevas = ArmarDiscrepancias(r);
        await ReemplazarDiscrepanciasAsync(r, nuevas);
        await _db.SaveChangesAsync();

        var hay = nuevas.Count > 0;
        var hayEvidencia = !string.IsNullOrWhiteSpace(r.EvidenciaCierre);

        var mensaje = !hay
            ? "No se detectaron discrepancias en las validaciones realizadas."
            : hayEvidencia
                ? $"Se detectaron {nuevas.Count} discrepancia(s) y la evidencia está registrada. Puede emitir la orden de ingreso."
                : $"Se detectaron {nuevas.Count} discrepancia(s). Registre la referencia de evidencia para poder emitir la orden de ingreso.";

        return (new DiscrepanciasRegistradasDto
        {
            RecepcionId = r.Id,
            HayDiscrepancias = hay,
            RequiereEvidencia = hay,
            EvidenciaRegistrada = hayEvidencia,
            Mensaje = mensaje,
            Discrepancias = nuevas.Select(x => ADto(x, r)).ToList(),
            ItemsIngreso = CalcularItemsIngreso(r)
        }, null);
    }

    // PO.02.05.02 Emitir orden de ingreso + PO.02.05.03 Notificar recepción
    public async Task<(OrdenIngresoEmitidaDto? Resultado, string? Error)> EmitirOrdenIngresoAsync(int recepcionId, EmitirOrdenIngresoDto dto)
    {
        var (r, error) = await CargarRecepcionParaCierreAsync(recepcionId);
        if (r == null) return (null, error);

        var almacen = dto.AlmacenDestino.Trim();
        if (!Almacenes.Contains(almacen))
            return (null, $"El almacén debe ser uno de: {string.Join(", ", Almacenes)}.");

        var nuevas = ArmarDiscrepancias(r);
        if (nuevas.Count > 0 && string.IsNullOrWhiteSpace(r.EvidenciaCierre))
            return (null, "Hay discrepancias: registre la referencia de evidencia para poder emitir la orden de ingreso.");

        await ReemplazarDiscrepanciasAsync(r, nuevas);

        // Cantidades aceptadas
        var items = CalcularItemsIngreso(r);
        foreach (var d in r.Detalles)
            d.CantidadAceptada = items.First(i => i.Sku == d.Producto.Sku).CantidadAceptada;

        var totalAceptado = items.Sum(i => i.CantidadAceptada);
        var totalOrdenado = r.OrdenCompra.Detalles.Sum(o => o.CantidadOrdenada);
        var saldoAntes = r.Detalles.Sum(d => d.CantidadOC);                    // lo que faltaba recibir
        var recibidoTotal = totalOrdenado - (saldoAntes - totalAceptado);       // recibido acumulado de la OC

        // Estados de la recepción y de la OC
        r.Estado = totalAceptado == 0 ? EstadoRecepcion.Rechazada
                 : nuevas.Count > 0 ? EstadoRecepcion.Observada
                 : EstadoRecepcion.Conforme;

        r.OrdenCompra.Estado = recibidoTotal >= totalOrdenado ? EstadoOrdenCompra.Recibida
                             : recibidoTotal > 0 ? EstadoOrdenCompra.RecibidaParcial
                             : EstadoOrdenCompra.SinIngreso;

        // Número correlativo: OI-año-000001, OI-año-000002...
        var ahora = DateTime.Now;
        var prefijo = $"OI-{ahora.Year}-";
        var numeros = await _db.OrdenesIngreso
            .Where(o => o.Numero.StartsWith(prefijo))
            .Select(o => o.Numero)
            .ToListAsync();
        var ultimo = numeros
            .Select(n => int.TryParse(n.Substring(prefijo.Length), out var v) ? v : 0)
            .DefaultIfEmpty(0)
            .Max();
        var numero = $"{prefijo}{ultimo + 1:D6}";

        _db.OrdenesIngreso.Add(new OrdenIngreso
        {
            RecepcionId = r.Id,
            Numero = numero,
            Fecha = ahora,
            AlmacenDestino = almacen,
            AutorizadoPor = dto.AutorizadoPor.Trim()
        });

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return (null, "No se pudo guardar la orden de ingreso (posible número correlativo repetido). Intente de nuevo.");
        }

        var estadoTexto = r.Estado switch
        {
            EstadoRecepcion.Conforme => "conforme",
            EstadoRecepcion.Observada => "con observaciones",
            _ => "rechazada"
        };

        var estadoComprobante = r.Comprobante == null ? "sin registrar" : r.Comprobante.Resultado switch
        {
            ResultadoComprobante.Conforme => "conforme",
            ResultadoComprobante.Observado => "observado",
            ResultadoComprobante.Rechazado => "rechazado",
            _ => "sin validar"
        };

        // Notificación simulada: cuando existan PO.03, PA.03 y PO.01 aquí se les envía el aviso
        var notificaciones = new List<OrdenIngresoEmitidaDto.NotificacionDto>
        {
            new()
            {
                Destino = "PO.03 Almacenamiento y control de inventarios",
                Mensaje = totalAceptado > 0
                    ? $"Orden de ingreso {numero}: {totalAceptado} unidad(es) por almacenar en {almacen}."
                    : $"Orden de ingreso {numero} sin unidades aceptadas: no hay mercadería por almacenar."
            },
            new()
            {
                Destino = "PA.03 Gestión financiera",
                Mensaje = r.Comprobante?.Resultado == ResultadoComprobante.Conforme && totalAceptado > 0
                    ? $"Recepción lista para validar la factura y programar el pago: {totalAceptado} unidad(es) aceptadas en esta recepción."
                    : $"Recepción {estadoTexto}: comprobante {estadoComprobante}. No programar el pago hasta contar con un comprobante conforme."
            },
            new()
            {
                Destino = "PO.01 Flujo de suministro y stock",
                Mensaje = $"Estado de la OC {r.OrdenCompra.Numero} actualizado a {r.OrdenCompra.Estado}."
            }
        };

        return (new OrdenIngresoEmitidaDto
        {
            RecepcionId = r.Id,
            Numero = numero,
            Fecha = ahora.ToString("dd/MM/yyyy"),
            Hora = ahora.ToString("HH:mm"),
            AlmacenDestino = almacen,
            AutorizadoPor = dto.AutorizadoPor.Trim(),
            EstadoRecepcion = r.Estado.ToString(),
            EstadoOC = r.OrdenCompra.Estado.ToString(),
            TotalAceptado = totalAceptado,
            TotalOrdenado = totalOrdenado,
            Mensaje = $"Orden de ingreso {numero} emitida. Recepción {estadoTexto}.",
            Items = items,
            Discrepancias = nuevas.Select(x => ADto(x, r)).ToList(),
            Notificaciones = notificaciones
        }, null);
    }
    public async Task<RecepcionDto?> ObtenerAsync(int id)
    {
        var r = await _db.Recepciones
            .Include(x => x.OrdenCompra).ThenInclude(o => o.Proveedor)
            .Include(x => x.Detalles).ThenInclude(d => d.Producto)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (r == null) return null;

        return new RecepcionDto
        {
            Id = r.Id,
            NumeroOC = r.OrdenCompra.Numero,
            Proveedor = r.OrdenCompra.Proveedor.RazonSocial,
            Placa = r.Placa,
            Transportista = r.Transportista,
            FechaLlegada = r.FechaLlegada,
            Estado = r.Estado.ToString(),
            Items = r.Detalles.Select(d => new RecepcionDto.ItemDto
            {
                Sku = d.Producto.Sku,
                Producto = d.Producto.Nombre,
                CantidadOC = d.CantidadOC
            }).ToList()
        };
    }
}
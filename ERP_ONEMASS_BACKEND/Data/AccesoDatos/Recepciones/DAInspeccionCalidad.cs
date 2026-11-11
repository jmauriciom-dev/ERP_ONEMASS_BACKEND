using ERP_ONEMASS_BACKEND.Models.DTOs.Recepciones;
using ERP_ONEMASS_BACKEND.Models.Entidades;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Recepciones;

public class DAInspeccionCalidad
{
    private const string EtapaCalidad = "PO.02.03";

    private readonly ApplicationDbContext _db;
    private readonly DARecepcion _recepcion;

    public DAInspeccionCalidad(ApplicationDbContext db, DARecepcion recepcion)
    {
        _db = db;
        _recepcion = recepcion;
    }

    // ---------- PO.02.03.01 y .02: inspeccionar y verificar vencimiento ----------

    public async Task<InspeccionRegistradaDto> RegistrarInspeccionAsync(
        long recepcionId, RegistrarInspeccionDto dto, int? usuarioId = null)
    {
        var recepcion = await _recepcion.CargarAsync(recepcionId);
        DARecepcion.ExigirEnProceso(recepcion);
        DARecepcion.ExigirGuiaValida(recepcion);

        var detalles = await _recepcion.CargarDetallesAsync(recepcionId, conInspecciones: true);

        if (detalles.Any(d => d.CantidadContada is null))
            throw new InvalidOperationException(
                "Complete el conteo de todos los SKU antes de la inspección de calidad.");

        if (detalles.Any(d => d.Inspecciones.Any(i => i.Resultado != ResultadoLote.Pendiente)))
            throw new InvalidOperationException(
                "Los lotes ya fueron clasificados: la inspección no se puede modificar.");

        var hoy = HoraPeru.Hoy();
        var hayVencidos = false;

        foreach (var grupo in dto.Items.GroupBy(i => i.Sku.Trim(), StringComparer.OrdinalIgnoreCase))
        {
            var d = detalles.FirstOrDefault(x =>
                        string.Equals(x.Producto.SKU, grupo.Key, StringComparison.OrdinalIgnoreCase))
                    ?? throw new InvalidOperationException($"El SKU {grupo.Key} no pertenece a esta recepción.");

            var contada = d.CantidadContada!.Value;

            if (contada <= 0)
                throw new InvalidOperationException(
                    $"{d.Producto.Nombre} no llegó (conteo 0): no hay nada que inspeccionar.");

            var items = grupo.ToList();

            if (items.Count > 1 && items.Any(i => i.CantidadLote is null))
                throw new InvalidOperationException(
                    $"{d.Producto.Nombre} llega en varios lotes: indique la cantidad de cada lote.");

            var cantidades = items.Select(i => Math.Round(i.CantidadLote ?? contada, 3)).ToList();

            if (cantidades.Sum() != contada)
                throw new InvalidOperationException(
                    $"Los lotes de {d.Producto.Nombre} suman {cantidades.Sum():0.###} " +
                    $"pero se contaron {contada:0.###}.");

            var codigos = items.Select(i => i.Lote.Trim()).ToList();

            if (codigos.Distinct(StringComparer.OrdinalIgnoreCase).Count() != codigos.Count)
                throw new InvalidOperationException($"Hay lotes repetidos para {d.Producto.Nombre}.");

            for (var n = 0; n < items.Count; n++)
            {
                var item = items[n];
                var codigo = codigos[n];
                var cantidadLote = cantidades[n];

                var vence = UtilTexto.ParsearFecha(item.FechaVencimiento, "La fecha de vencimiento");
                var fabrica = UtilTexto.ParsearFechaOpcional(item.FechaFabricacion, "La fecha de fabricación");

                if (fabrica is not null && fabrica > vence)
                    throw new InvalidOperationException(
                        $"Lote {codigo}: la fabricación no puede ser posterior al vencimiento.");

                if (fabrica is not null && fabrica > hoy)
                    throw new InvalidOperationException($"Lote {codigo}: la fabricación no puede ser futura.");

                if (cantidadLote <= 0)
                    throw new InvalidOperationException($"Lote {codigo}: la cantidad debe ser mayor que 0.");

                var danada = Math.Round(item.CantidadDanada, 3);

                if (danada > cantidadLote)
                    throw new InvalidOperationException(
                        $"Lote {codigo}: la cantidad dañada no puede superar la del lote.");

                var insp = d.Inspecciones.FirstOrDefault(x =>
                    string.Equals(x.CodigoLote, codigo, StringComparison.OrdinalIgnoreCase));

                if (insp is null)
                {
                    insp = new InspeccionLote { CodigoLote = codigo, CreadoPorUsuarioId = usuarioId };
                    d.Inspecciones.Add(insp);
                }

                insp.FechaFabricacion = fabrica;
                insp.FechaVencimiento = vence;
                insp.CantidadLote = cantidadLote;
                insp.CantidadDanada = danada;
                insp.EmpaqueIntegro = item.EmpaqueIntegro!.Value;
                insp.SinDanos = item.SinDanos!.Value;
                insp.ObservacionCalidad = string.IsNullOrWhiteSpace(item.Observacion)
                    ? null
                    : item.Observacion.Trim();
                insp.Resultado = ResultadoLote.Pendiente;
                insp.MotivoResultado = null;
                insp.FechaInspeccion = DateTime.UtcNow;
                insp.InspeccionadoPorUsuarioId = usuarioId;

                CalcularVigencia(insp, hoy);

                if (insp.DiasParaVencer <= 0)
                    hayVencidos = true;
            }

            // Lotes del SKU que ya no vienen en el reenvío se retiran
            var retirar = d.Inspecciones
                .Where(x => !codigos.Contains(x.CodigoLote, StringComparer.OrdinalIgnoreCase))
                .ToList();

            _db.InspeccionLote.RemoveRange(retirar);
        }

        // FEFO: dentro de cada SKU, el que vence primero sale primero
        foreach (var d in detalles)
        {
            var lotes = Vigentes(d)
                .OrderBy(x => x.FechaVencimiento)
                .ThenBy(x => x.CodigoLote)
                .ToList();

            for (var i = 0; i < lotes.Count; i++)
                lotes[i].PrioridadFefo = i + 1;
        }

        if (dto.Temperatura is not null)
            recepcion.Temperatura = Math.Round(dto.Temperatura.Value, 2);

        if (!string.IsNullOrWhiteSpace(dto.EvidenciaFoto))
        {
            var url = dto.EvidenciaFoto.Trim();

            var yaExiste = await _db.RecepcionEvidencia.AnyAsync(e =>
                e.RecepcionId == recepcionId && e.CodigoActividad == "PO.02.03.01" && e.UrlArchivo == url);

            if (!yaExiste)
            {
                var nombre = Path.GetFileName(url.Split('?')[0]);

                recepcion.Evidencias.Add(new RecepcionEvidencia
                {
                    CodigoActividad = "PO.02.03.01",
                    Tipo = TipoEvidencia.Foto,
                    NombreArchivo = UtilTexto.Recortar(string.IsNullOrWhiteSpace(nombre) ? "evidencia" : nombre, 200),
                    UrlArchivo = url,
                    Descripcion = "Evidencia fotográfica de la inspección de calidad.",
                    FechaCaptura = DateTime.UtcNow,
                    CapturadaPorUsuarioId = usuarioId,
                    CreadoPorUsuarioId = usuarioId
                });
            }
        }

        recepcion.FechaModificacion = DateTime.UtcNow;
        recepcion.ModificadoPorUsuarioId = usuarioId;

        var conStock = detalles.Where(d => d.CantidadContada > 0).ToList();
        var completa = conStock.All(d => Vigentes(d).Count > 0);

        _recepcion.RegistrarBitacora(
            recepcion, "PO.02.03.01", ResultadoActividad.Completada,
            dto.Temperatura is null
                ? "Inspección de calidad registrada."
                : $"Inspección de calidad registrada. Temperatura {recepcion.Temperatura:0.##} °C.",
            usuarioId);

        _recepcion.RegistrarBitacora(
            recepcion, "PO.02.03.02",
            hayVencidos ? ResultadoActividad.ConObservaciones : ResultadoActividad.Completada,
            hayVencidos ? "Hay lotes vencidos." : "Vencimiento verificado y orden FEFO asignado.",
            usuarioId);

        await _db.SaveChangesAsync();

        var resultado = new InspeccionRegistradaDto
        {
            RecepcionId = recepcion.Id,
            Completa = completa,
            Mensaje = completa
                ? "Inspección completa. Ya puede clasificar los lotes."
                : $"Inspección guardada. Faltan {conStock.Count(d => Vigentes(d).Count == 0)} SKU por inspeccionar."
        };

        foreach (var d in detalles.OrderBy(x => x.Producto.SKU))
        {
            foreach (var l in Vigentes(d).OrderBy(x => x.PrioridadFefo))
            {
                resultado.Items.Add(new InspeccionRegistradaDto.ItemDto
                {
                    PrioridadFefo = l.PrioridadFefo ?? 0,
                    Sku = d.Producto.SKU,
                    Producto = d.Producto.Nombre,
                    Lote = l.CodigoLote,
                    CantidadLote = l.CantidadLote,
                    FechaVencimiento = UtilTexto.Fecha(l.FechaVencimiento),
                    DiasRestantes = l.DiasParaVencer,
                    VidaUtilPct = l.VidaUtilPct
                });
            }
        }

        return resultado;
    }

    // ---------- PO.02.03.03 Clasificar lote ----------

    public async Task<ClasificacionLotesDto> ClasificarLotesAsync(long recepcionId, int? usuarioId = null)
    {
        var recepcion = await _recepcion.CargarAsync(recepcionId);
        DARecepcion.ExigirEnProceso(recepcion);
        DARecepcion.ExigirGuiaValida(recepcion);

        var detalles = await _recepcion.CargarDetallesAsync(recepcionId, conInspecciones: true);

        if (detalles.Any(d => d.CantidadContada is null))
            throw new InvalidOperationException("Complete el conteo antes de clasificar los lotes.");

        if (detalles.Any(d => d.CantidadContada > 0 && d.Inspecciones.Count == 0))
            throw new InvalidOperationException("Inspeccione todos los SKU antes de clasificar los lotes.");

        if (detalles.Any(d => d.Inspecciones.Any(i => i.Resultado != ResultadoLote.Pendiente)))
            throw new InvalidOperationException("Los lotes de esta recepción ya fueron clasificados.");

        var hoy = HoraPeru.Hoy();
        var resultado = new ClasificacionLotesDto { RecepcionId = recepcion.Id };

        foreach (var d in detalles.OrderBy(x => x.Producto.SKU))
        {
            foreach (var l in d.Inspecciones.OrderBy(x => x.PrioridadFefo))
            {
                // Pudo pasar tiempo desde la inspección: se recalcula con la fecha de hoy
                CalcularVigencia(l, hoy);

                var vencido = l.DiasParaVencer <= 0;
                var totalDanado = l.CantidadDanada >= l.CantidadLote;
                var vidaBaja = l.VidaUtilPct is not null && l.VidaUtilPct < l.VidaUtilMinimaPct;
                var sinVida = l.VidaUtilPct is null;
                var empaque = !l.EmpaqueIntegro;
                var danosParciales = l.CantidadDanada > 0 && !totalDanado;
                var danosSinCantidad = !l.SinDanos && l.CantidadDanada == 0;

                var motivos = new List<string>();

                if (vencido) motivos.Add("Lote vencido.");
                if (totalDanado && !vencido) motivos.Add("Todo el lote llegó dañado.");
                if (vidaBaja && !vencido)
                    motivos.Add($"Vida útil restante {l.VidaUtilPct:0.#}% (mínimo {l.VidaUtilMinimaPct:0.#}%).");
                if (sinVida && !vencido)
                    motivos.Add("Sin fecha de fabricación: no se pudo verificar la vida útil mínima.");
                if (empaque && !vencido) motivos.Add("Empaque no íntegro.");
                if (danosParciales && !vencido) motivos.Add($"{l.CantidadDanada:0.###} unidades dañadas.");
                if (danosSinCantidad && !vencido) motivos.Add("Se reportaron daños en el producto.");

                l.Resultado = vencido || totalDanado
                    ? ResultadoLote.Rechazado
                    : motivos.Count > 0 ? ResultadoLote.Observado : ResultadoLote.Aprobado;

                l.MotivoResultado = motivos.Count > 0
                    ? UtilTexto.Recortar(string.Join(" ", motivos), 300)
                    : "Cumple vida útil, empaque y estado.";

                l.FechaModificacion = DateTime.UtcNow;
                l.ModificadoPorUsuarioId = usuarioId;

                // Discrepancias de calidad
                void Agregar(TipoDiscrepancia tipo, decimal cantidad, string texto)
                {
                    recepcion.Discrepancias.Add(new Discrepancia
                    {
                        RecepcionDetalleId = d.Id,
                        InspeccionLote = l,
                        ProductoId = d.ProductoId,
                        Etapa = EtapaCalidad,
                        Tipo = tipo,
                        Origen = OrigenDiscrepancia.Sistema,
                        Cantidad = cantidad,
                        Detalle = UtilTexto.Recortar($"Lote {l.CodigoLote} de {d.Producto.Nombre}: {texto}", 300),
                        CreadoPorUsuarioId = usuarioId
                    });
                }

                if (vencido)
                    Agregar(TipoDiscrepancia.Vencido, l.CantidadLote, "lote vencido.");
                else if (totalDanado)
                    Agregar(TipoDiscrepancia.Danado, l.CantidadLote, "todo el lote llegó dañado.");
                else if (danosParciales)
                    Agregar(TipoDiscrepancia.Danado, l.CantidadDanada, $"{l.CantidadDanada:0.###} unidades dañadas.");

                if (!vencido && !totalDanado && (vidaBaja || empaque || danosSinCantidad))
                {
                    var otros = new List<string>();
                    if (vidaBaja) otros.Add("vida útil bajo el mínimo");
                    if (empaque) otros.Add("empaque no íntegro");
                    if (sinVida) otros.Add("sin fecha de fabricación");
                    if (danosSinCantidad) otros.Add("daños reportados");

                    Agregar(TipoDiscrepancia.Otro, l.CantidadLote, string.Join(", ", otros) + ".");
                }

                resultado.Lotes.Add(new ClasificacionLotesDto.LoteDto
                {
                    Sku = d.Producto.SKU,
                    Producto = d.Producto.Nombre,
                    Lote = l.CodigoLote,
                    CantidadLote = l.CantidadLote,
                    FechaVencimiento = UtilTexto.Fecha(l.FechaVencimiento),
                    DiasRestantes = l.DiasParaVencer,
                    VidaUtilPct = l.VidaUtilPct,
                    Resultado = l.Resultado.ToString(),
                    Motivo = l.MotivoResultado ?? "",
                    Fefo = l.PrioridadFefo == 1 ? "Salida prioritaria (FEFO 1)" : $"FEFO {l.PrioridadFefo}"
                });
            }
        }

        resultado.LotesBloqueados = resultado.Lotes.Count(x => x.Resultado != nameof(ResultadoLote.Aprobado));
        resultado.TodosAprobados = resultado.LotesBloqueados == 0;
        resultado.Mensaje = resultado.TodosAprobados
            ? "Todos los lotes fueron aprobados."
            : $"{resultado.LotesBloqueados} lote(s) no aprobado(s): los observados entran bloqueados " +
              "(cuarentena) y los rechazados no ingresan.";

        _recepcion.RegistrarBitacora(
            recepcion, "PO.02.03.03",
            resultado.TodosAprobados ? ResultadoActividad.Completada : ResultadoActividad.ConObservaciones,
            resultado.Mensaje);

        await _db.SaveChangesAsync();
        return resultado;
    }

    // ---------- Utilitarios ----------

    private List<InspeccionLote> Vigentes(RecepcionDetalle d)
        => d.Inspecciones.Where(x => _db.Entry(x).State != EntityState.Deleted).ToList();

    private static void CalcularVigencia(InspeccionLote l, DateOnly hoy)
    {
        l.DiasParaVencer = l.FechaVencimiento.DayNumber - hoy.DayNumber;

        if (l.FechaFabricacion is DateOnly fabricacion)
        {
            var vidaTotal = fabricacion.DayNumber - l.FechaVencimiento.DayNumber;
            vidaTotal = -vidaTotal; // días entre fabricación y vencimiento

            l.VidaUtilPct = vidaTotal <= 0
                ? null
                : Math.Round(Math.Clamp((decimal)l.DiasParaVencer / vidaTotal * 100m, 0m, 100m), 2);
        }
        else
        {
            l.VidaUtilPct = null;
        }
    }
}
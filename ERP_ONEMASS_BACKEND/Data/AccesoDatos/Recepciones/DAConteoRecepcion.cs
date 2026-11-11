using ERP_ONEMASS_BACKEND.Models.DTOs.Recepciones;
using ERP_ONEMASS_BACKEND.Models.Entidades;
using ERP_ONEMASS_BACKEND.Models.Enumeraciones;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Recepciones;
public class DAConteoRecepcion
{
    private const string EtapaConteo = "PO.02.02";

    private readonly ApplicationDbContext _db;
    private readonly DARecepcion _recepcion;

    public DAConteoRecepcion(ApplicationDbContext db, DARecepcion recepcion)
    {
        _db = db;
        _recepcion = recepcion;
    }
    public async Task<DescargaRegistradaDto> RegistrarDescargaAsync(
        long recepcionId, RegistrarDescargaDto dto, int? usuarioId = null)
    {
        var recepcion = await _recepcion.CargarAsync(recepcionId);
        DARecepcion.ExigirEnProceso(recepcion);
        DARecepcion.ExigirGuiaValida(recepcion);

        if (await HayInspeccionAsync(recepcionId))
            throw new InvalidOperationException(
                "La descarga ya no se puede modificar: la recepción está en inspección de calidad.");

        var inicio = dto.InicioDescarga!.Value;
        var fin = dto.FinDescarga!.Value;

        if (inicio < recepcion.FechaLlegada)
            throw new InvalidOperationException(
                "El inicio de la descarga no puede ser anterior a la llegada del transporte.");

        if (fin <= inicio)
            throw new InvalidOperationException("La hora de fin debe ser posterior al inicio de la descarga.");

        // La hora la digita el operario en hora local (Perú, atrás de UTC)
        if (fin > DateTime.UtcNow.AddMinutes(5))
            throw new InvalidOperationException("La hora de fin de la descarga no puede ser futura.");

        recepcion.Muelle = dto.Muelle.Trim();
        recepcion.Bultos = dto.Bultos!.Value;
        recepcion.InicioDescarga = inicio;
        recepcion.FinDescarga = fin;
        recepcion.FechaModificacion = DateTime.UtcNow;
        recepcion.ModificadoPorUsuarioId = usuarioId;

        var duracion = fin - inicio;

        _recepcion.RegistrarBitacora(
            recepcion, "PO.02.02.01", ResultadoActividad.Completada,
            $"Descarga en muelle {recepcion.Muelle}: {recepcion.Bultos} bultos.",
            usuarioId, (int)duracion.TotalSeconds);

        await _db.SaveChangesAsync();

        var detalles = await _recepcion.CargarDetallesAsync(recepcionId);

        return new DescargaRegistradaDto
        {
            RecepcionId = recepcion.Id,
            Muelle = recepcion.Muelle,
            Bultos = recepcion.Bultos.Value,
            InicioDescarga = inicio,
            FinDescarga = fin,
            DuracionMinutos = (int)Math.Round(duracion.TotalMinutes),
            Mensaje = "Descarga registrada. Ya puede contar las unidades por SKU.",
            Items = detalles.Select(d => new DescargaRegistradaDto.ItemDto
            {
                Sku = d.Producto.SKU,
                Producto = d.Producto.Nombre,
                Unidad = d.Producto.UnidadMedida?.Abreviatura ?? "",
                PermiteDecimales = d.Producto.UnidadMedida?.PermiteDecimales ?? false,
                CantidadGuia = d.CantidadGuia
            }).ToList()
        };
    }

    // ---------- PO.02.02.02 Contar unidades (y .03 al completar) ----------

    public async Task<ConteoRegistradoDto> RegistrarConteoAsync(
        long recepcionId, RegistrarConteoDto dto, int? usuarioId = null)
    {
        var recepcion = await _recepcion.CargarAsync(recepcionId);
        DARecepcion.ExigirEnProceso(recepcion);
        DARecepcion.ExigirGuiaValida(recepcion);

        if (recepcion.FinDescarga is null)
            throw new InvalidOperationException(
                "Registre primero la descarga de la mercadería (PO.02.02.01).");

        if (await HayInspeccionAsync(recepcionId))
            throw new InvalidOperationException(
                "El conteo ya no se puede modificar: la recepción está en inspección de calidad.");

        var skus = dto.Items.Select(i => i.Sku.Trim()).ToList();
        if (skus.Distinct(StringComparer.OrdinalIgnoreCase).Count() != skus.Count)
            throw new InvalidOperationException("Hay SKU repetidos en el conteo.");

        var detalles = await _recepcion.CargarDetallesAsync(recepcionId);

        foreach (var item in dto.Items)
        {
            var sku = item.Sku.Trim();

            var d = detalles.FirstOrDefault(x =>
                    string.Equals(x.Producto.SKU, sku, StringComparison.OrdinalIgnoreCase))
                ?? throw new InvalidOperationException($"El SKU {sku} no pertenece a esta recepción.");

            var cantidad = Math.Round(item.CantidadContada!.Value, 3);
            var permiteDecimales = d.Producto.UnidadMedida?.PermiteDecimales ?? false;

            if (!permiteDecimales && cantidad != Math.Truncate(cantidad))
                throw new InvalidOperationException(
                    $"{d.Producto.Nombre} se cuenta en unidades enteras.");

            d.CantidadContada = cantidad;

            if (!string.IsNullOrWhiteSpace(item.Observacion))
                d.Observacion = item.Observacion.Trim();

            d.FechaModificacion = DateTime.UtcNow;
            d.ModificadoPorUsuarioId = usuarioId;
        }

        var pendientes = detalles.Count(d => d.CantidadContada is null);

        var resultado = new ConteoRegistradoDto
        {
            RecepcionId = recepcion.Id,
            Completo = pendientes == 0,
            Pendientes = pendientes
        };

        _recepcion.RegistrarBitacora(
            recepcion, "PO.02.02.02",
            pendientes == 0 ? ResultadoActividad.Completada : ResultadoActividad.ConObservaciones,
            $"Conteo registrado: {detalles.Count - pendientes} de {detalles.Count} SKU.",
            usuarioId);

        if (pendientes == 0)
        {
            resultado.Contraste = await ContrastarAsync(recepcion, detalles, usuarioId);
            resultado.Mensaje = resultado.Contraste.Mensaje;
        }
        else
        {
            resultado.Mensaje = $"Conteo parcial guardado. Faltan {pendientes} SKU por contar.";
        }

        await _db.SaveChangesAsync();

        resultado.Items = detalles.Select(d => new ConteoRegistradoDto.ItemDto
        {
            Sku = d.Producto.SKU,
            Producto = d.Producto.Nombre,
            CantidadGuia = d.CantidadGuia,
            CantidadContada = d.CantidadContada
        }).ToList();

        return resultado;
    }

    // ---------- PO.02.02.03 Contrastar conteo ----------

    /// <summary>
    /// Compara lo contado contra la guía. Las diferencias quedan como discrepancias
    /// abiertas; si se corrige el conteo, se actualizan o se retiran.
    /// </summary>
    private async Task<ContrasteConteoDto> ContrastarAsync(
        Recepcion recepcion, List<RecepcionDetalle> detalles, int? usuarioId)
    {
        var previas = await _db.Discrepancia
            .Where(x => x.RecepcionId == recepcion.Id
                && x.Etapa == EtapaConteo
                && x.Origen == OrigenDiscrepancia.Sistema
                && x.Estado == EstadoDiscrepancia.Abierta)
            .ToListAsync();

        var contraste = new ContrasteConteoDto { RecepcionId = recepcion.Id };

        foreach (var d in detalles)
        {
            var contada = d.CantidadContada ?? 0m;
            var diferencia = contada - d.CantidadGuia;

            d.EstadoConteo = diferencia == 0
                ? EstadoConteo.Conforme
                : diferencia < 0 ? EstadoConteo.Faltante : EstadoConteo.Sobrante;

            contraste.Filas.Add(new ContrasteConteoDto.FilaDto
            {
                Sku = d.Producto.SKU,
                Producto = d.Producto.Nombre,
                CantidadGuia = d.CantidadGuia,
                CantidadContada = contada,
                Diferencia = diferencia,
                Estado = d.EstadoConteo.ToString()
            });

            var previa = previas.FirstOrDefault(x => x.RecepcionDetalleId == d.Id);

            if (diferencia == 0)
            {
                if (previa is not null)
                    _db.Discrepancia.Remove(previa);

                continue;
            }

            if (diferencia < 0)
                contraste.TotalFaltante += -diferencia;
            else
                contraste.TotalSobrante += diferencia;

            var tipo = diferencia < 0 ? TipoDiscrepancia.Faltante : TipoDiscrepancia.Sobrante;
            var detalle = UtilRecortar(
                $"{d.Producto.Nombre}: se contaron {contada:0.###} y la guía indica {d.CantidadGuia:0.###}.");

            if (previa is not null)
            {
                previa.Tipo = tipo;
                previa.Cantidad = Math.Abs(diferencia);
                previa.Detalle = detalle;
                previa.FechaModificacion = DateTime.UtcNow;
                previa.ModificadoPorUsuarioId = usuarioId;
            }
            else
            {
                recepcion.Discrepancias.Add(new Discrepancia
                {
                    RecepcionDetalle = d,
                    ProductoId = d.ProductoId,
                    Etapa = EtapaConteo,
                    Tipo = tipo,
                    Origen = OrigenDiscrepancia.Sistema,
                    Cantidad = Math.Abs(diferencia),
                    Detalle = detalle,
                    CreadoPorUsuarioId = usuarioId
                });
            }
        }

        contraste.HayDiferencias = contraste.TotalFaltante > 0 || contraste.TotalSobrante > 0;
        contraste.Mensaje = contraste.HayDiferencias
            ? $"Conteo completo con diferencias: faltan {contraste.TotalFaltante:0.###} y sobran " +
              $"{contraste.TotalSobrante:0.###} unidades respecto a la guía. Quedaron registradas como discrepancias."
            : "Conteo completo: coincide con la guía. Puede pasar a la inspección de calidad.";

        _recepcion.RegistrarBitacora(
            recepcion, "PO.02.02.03",
            contraste.HayDiferencias ? ResultadoActividad.ConObservaciones : ResultadoActividad.Completada,
            contraste.HayDiferencias
                ? $"Faltante {contraste.TotalFaltante:0.###}, sobrante {contraste.TotalSobrante:0.###}."
                : "Conteo coincide con la guía.");

        return contraste;
    }

    private Task<bool> HayInspeccionAsync(long recepcionId)
        => _db.InspeccionLote.AnyAsync(i => i.RecepcionDetalle.RecepcionId == recepcionId);

    private static string UtilRecortar(string texto)
        => texto.Length <= 300 ? texto : texto[..300];
}
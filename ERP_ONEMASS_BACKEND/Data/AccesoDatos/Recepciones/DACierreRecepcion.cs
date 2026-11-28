using ERP_ONEMASS_BACKEND.Models.DTOs.Recepciones;
using ERP_ONEMASS_BACKEND.Models.Entidades;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Recepciones;

public class DACierreRecepcion
{
    private const string ActividadDiscrepancias = "PO.02.05.01";

    private readonly ApplicationDbContext _db;
    private readonly DARecepcion _recepcion;
    private readonly ISucursalScopeService _sucursalScope;

    public DACierreRecepcion(
        ApplicationDbContext db,
        DARecepcion recepcion,
        ISucursalScopeService sucursalScope)
    {
        _db = db;
        _recepcion = recepcion;
        _sucursalScope = sucursalScope;
    }

    // ---------- Consultas de apoyo ----------

    public async Task<List<AlmacenOpcionDto>> ListarAlmacenesAsync(int? sucursalId = null)
    {
        var alcance = await _sucursalScope.ObtenerAlcanceActualAsync();

        var consulta = _db.Almacen
            .AsNoTracking()
            .Where(a => a.Habilitado && a.Activo);

        if (sucursalId.HasValue)
        {
            await _sucursalScope.ValidarConsultaSucursalAsync(sucursalId.Value);
            consulta = consulta.Where(a => a.SucursalId == sucursalId.Value);
        }
        else if (!alcance.AlcanceGlobalOperacion)
        {
            var sucursalesPermitidas = alcance.SucursalesOperacionIds;
            var puedeOperarAlmacenesSinSucursal =
                alcance.PuedeOperarAlmacenesSinSucursal;

            consulta = consulta.Where(a =>
                (a.SucursalId.HasValue
                    && sucursalesPermitidas.Contains(a.SucursalId.Value))
                || (!a.SucursalId.HasValue
                    && puedeOperarAlmacenesSinSucursal));
        }

        return await consulta
            .OrderBy(a => a.Nombre)
            .Select(a => new AlmacenOpcionDto
            {
                Id = a.Id,
                Codigo = a.Codigo,
                Nombre = a.Nombre,
                TipoAlmacen = a.TipoAlmacen,
                SucursalId = a.SucursalId
            })
            .ToListAsync();
    }

    public async Task<List<BitacoraItemDto>> ListarBitacoraAsync(long recepcionId)
    {
        var sucursalId = await _db.Recepcion
            .AsNoTracking()
            .Where(r => r.Id == recepcionId && r.Habilitado)
            .Select(r => r.SucursalId)
            .FirstOrDefaultAsync();

        if (!sucursalId.HasValue)
        {
            throw new InvalidOperationException(
                "La recepción no existe o no tiene sucursal asignada.");
        }

        await _sucursalScope.ValidarConsultaSucursalAsync(sucursalId.Value);

        var filas = await _db.BitacoraRecepcion
            .AsNoTracking()
            .Where(b => b.RecepcionId == recepcionId)
            .OrderBy(b => b.FechaRegistro)
            .ThenBy(b => b.Id)
            .Select(b => new
            {
                b.ActividadCodigo,
                Actividad = b.Actividad.Nombre,
                Subproceso = b.Actividad.SubprocesoNombre,
                b.Actividad.Modalidad,
                b.FechaRegistro,
                Usuario = b.Usuario != null ? b.Usuario.UsuarioName : null,
                b.Resultado,
                b.Detalle,
                b.DuracionSegundos
            })
            .ToListAsync();

        return filas.Select(f => new BitacoraItemDto
        {
            Codigo = f.ActividadCodigo,
            Actividad = f.Actividad,
            Subproceso = f.Subproceso,
            Modalidad = f.Modalidad.ToString(),
            FechaRegistro = f.FechaRegistro,
            Usuario = f.Usuario,
            Resultado = f.Resultado.ToString(),
            Detalle = f.Detalle,
            DuracionSegundos = f.DuracionSegundos
        }).ToList();
    }

    /// <summary>Resumen de discrepancias y de lo que ingresaría al almacén.</summary>
    public async Task<DiscrepanciasRegistradasDto> ObtenerResumenAsync(
        long recepcionId)
    {
        var recepcion = await _recepcion.CargarAsync(recepcionId);
        var detalles = await _recepcion.CargarDetallesAsync(
            recepcionId,
            conInspecciones: true);

        var lineas = recepcion.EstadoGuia == EstadoGuia.Valida
            ? CalcularIngreso(detalles)
            : new List<LineaIngreso>();

        return await ArmarResumenAsync(recepcion, lineas);
    }


    public async Task<DiscrepanciasRegistradasDto> RegistrarDiscrepanciasAsync(
        long recepcionId,
        RegistrarDiscrepanciasDto dto,
        int? usuarioId = null)
    {
        var recepcion = await _recepcion.CargarAsync(recepcionId);
        DARecepcion.ExigirEnProceso(recepcion);

        var detalles = await _recepcion.CargarDetallesAsync(
            recepcionId,
            conInspecciones: true);

        var guiaValida = recepcion.EstadoGuia == EstadoGuia.Valida;

        if (guiaValida)
        {
            ExigirListoParaCierre(
                detalles,
                await UltimoControlAsync(recepcionId));
        }
        else
        {
            var yaTiene = await _db.Discrepancia.AnyAsync(x =>
                x.RecepcionId == recepcionId
                && x.Tipo == TipoDiscrepancia.GuiaNoValida);

            if (!yaTiene)
            {
                recepcion.Discrepancias.Add(new Discrepancia
                {
                    Etapa = "PO.02.01",
                    Tipo = TipoDiscrepancia.GuiaNoValida,
                    Origen = OrigenDiscrepancia.Sistema,
                    Cantidad = 0,
                    Detalle =
                        "La guía de remisión no es válida o no fue verificada: no se puede recepcionar.",
                    CreadoPorUsuarioId = usuarioId
                });
            }
        }

        var lineas = guiaValida
            ? CalcularIngreso(detalles)
            : new List<LineaIngreso>();

        if (!string.IsNullOrWhiteSpace(dto.Observaciones))
            recepcion.Observaciones = dto.Observaciones.Trim();

        if (!string.IsNullOrWhiteSpace(dto.EvidenciaCierre))
        {
            var url = dto.EvidenciaCierre.Trim();

            var yaExiste = await _db.RecepcionEvidencia.AnyAsync(e =>
                e.RecepcionId == recepcionId
                && e.CodigoActividad == ActividadDiscrepancias
                && e.UrlArchivo == url);

            if (!yaExiste)
            {
                var limpia = url.Split('?')[0];
                var nombre = Path.GetFileName(limpia);

                recepcion.Evidencias.Add(new RecepcionEvidencia
                {
                    CodigoActividad = ActividadDiscrepancias,
                    Tipo = TipoPorExtension(limpia),
                    NombreArchivo = UtilTexto.Recortar(
                        string.IsNullOrWhiteSpace(nombre) ? "evidencia" : nombre,
                        200),
                    UrlArchivo = url,
                    Descripcion = "Evidencia de cierre de la recepción.",
                    FechaCaptura = DateTime.UtcNow,
                    CapturadaPorUsuarioId = usuarioId,
                    CreadoPorUsuarioId = usuarioId
                });
            }
        }

        recepcion.FechaModificacion = DateTime.UtcNow;
        recepcion.ModificadoPorUsuarioId = usuarioId;

        var hayDiscrepancias = recepcion.Discrepancias.Count > 0
            || await _db.Discrepancia.AnyAsync(x =>
                x.RecepcionId == recepcionId && x.Habilitado);

        _recepcion.RegistrarBitacora(
            recepcion,
            ActividadDiscrepancias,
            hayDiscrepancias
                ? ResultadoActividad.ConObservaciones
                : ResultadoActividad.Completada,
            hayDiscrepancias
                ? "Discrepancias registradas para el cierre."
                : "Sin discrepancias.",
            usuarioId);

        await _db.SaveChangesAsync();

        return await ArmarResumenAsync(recepcion, lineas);
    }

    // ---------- PO.02.05.02 Emitir orden de ingreso y PO.02.05.03 Notificar ----------

    public async Task<OrdenIngresoEmitidaDto> EmitirOrdenIngresoAsync(
        long recepcionId,
        EmitirOrdenIngresoDto dto,
        int? usuarioId = null)
    {
        if (!usuarioId.HasValue || usuarioId.Value <= 0)
        {
            throw new UnauthorizedAccessException(
                "No se pudo identificar al usuario que autoriza el ingreso.");
        }

        if (string.IsNullOrWhiteSpace(dto.AutorizadoPor))
        {
            throw new InvalidOperationException(
                "No se pudo identificar el nombre del usuario autorizador.");
        }

        var recepcion = await _recepcion.CargarAsync(recepcionId);
        DARecepcion.ExigirEnProceso(recepcion);

        if (!recepcion.SucursalId.HasValue)
        {
            throw new InvalidOperationException(
                "La recepción no tiene sucursal asignada. No se puede emitir la orden de ingreso.");
        }

        await _sucursalScope.ValidarOperacionSucursalAsync(
            recepcion.SucursalId.Value);

        if (!await _db.BitacoraRecepcion.AnyAsync(b =>
                b.RecepcionId == recepcionId
                && b.ActividadCodigo == ActividadDiscrepancias))
        {
            throw new InvalidOperationException(
                "Registre las discrepancias (PO.02.05.01) antes de emitir la orden de ingreso.");
        }

        await _sucursalScope.ValidarOperacionAlmacenAsync(
            dto.AlmacenId,
            recepcion.SucursalId.Value);

        var almacen = await _db.Almacen
            .AsNoTracking()
            .FirstOrDefaultAsync(a =>
                a.Id == dto.AlmacenId
                && a.Habilitado
                && a.Activo)
            ?? throw new InvalidOperationException(
                "El almacén de destino no existe o está inactivo.");

        var detalles = await _recepcion.CargarDetallesAsync(
            recepcionId,
            conInspecciones: true,
            conLineaOC: true);

        var guiaValida = recepcion.EstadoGuia == EstadoGuia.Valida;
        var control = await UltimoControlAsync(recepcionId);

        if (guiaValida)
            ExigirListoParaCierre(detalles, control);

        var abiertas = await _db.Discrepancia.CountAsync(x =>
            x.RecepcionId == recepcionId
            && x.Habilitado
            && (x.Estado == EstadoDiscrepancia.Abierta
                || x.Estado == EstadoDiscrepancia.EnReclamo));

        if (abiertas > 0
            && !await _db.RecepcionEvidencia.AnyAsync(e =>
                e.RecepcionId == recepcionId
                && e.CodigoActividad == ActividadDiscrepancias))
        {
            throw new InvalidOperationException(
                "Hay discrepancias abiertas: adjunte la evidencia de cierre (PO.02.05.01) antes de emitir la orden de ingreso.");
        }

        var lineas = guiaValida
            ? CalcularIngreso(detalles)
            : new List<LineaIngreso>();

        var totalAceptado = lineas.Sum(l => l.Aceptada);
        var totalOrdenado = detalles.Sum(d => d.CantidadOC);

        var estadoFinal = !guiaValida || totalAceptado <= 0
            ? EstadoRecepcion.Rechazada
            : abiertas > 0
                || lineas.Any(l => l.Estado != "Disponible")
                || (control is not null && control.Resultado != ResultadoComprobante.Conforme)
                    ? EstadoRecepcion.Observada
                    : EstadoRecepcion.Conforme;

        var oc = await _db.OrdenCompra
            .Include(o => o.Detalles)
            .FirstAsync(o => o.Id == recepcion.OrdenCompraId);

        var autorizadoPor = dto.AutorizadoPor.Trim();

        return await _recepcion.EjecutarEnTransaccionAsync(async () =>
        {
            OrdenIngreso? oi = null;

            if (totalAceptado > 0)
            {
                if (_db.Database.IsSqlServer())
                {
                    await _db.Database.ExecuteSqlRawAsync(
                        @"DECLARE @r int;
                          EXEC @r = sp_getapplock @Resource = 'ORDEN_INGRESO_CORRELATIVO',
                               @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;
                          IF @r < 0 THROW 50000, 'No se pudo generar el correlativo de la orden de ingreso. Intenta de nuevo.', 1;");
                }

                oi = new OrdenIngreso
                {
                    Numero = await SiguienteNumeroAsync(),
                    Recepcion = recepcion,
                    AlmacenId = almacen.Id,
                    Fecha = DateTime.UtcNow,
                    Estado = EstadoOrdenIngreso.Emitida,
                    TotalAceptado = totalAceptado,
                    AutorizadaPorUsuarioId = usuarioId,
                    AutorizadoPorNombre = autorizadoPor,
                    FechaAutorizacion = DateTime.UtcNow,
                    FechaNotificacion = DateTime.UtcNow,
                    Observaciones = recepcion.Observaciones is null
                        ? null
                        : UtilTexto.Recortar(recepcion.Observaciones, 300),
                    CreadoPorUsuarioId = usuarioId
                };

                var numeroLinea = 1;

                foreach (var linea in lineas.Where(
                    x => x.Aceptada > 0 && x.Lote is not null))
                {
                    var lote = await ObtenerOCrearLoteAsync(
                        linea.Lote!,
                        linea.Detalle.ProductoId,
                        usuarioId);

                    oi.Detalles.Add(new OrdenIngresoDetalle
                    {
                        NumeroLinea = numeroLinea++,
                        RecepcionDetalle = linea.Detalle,
                        ProductoId = linea.Detalle.ProductoId,
                        Lote = lote,
                        CodigoLote = linea.Lote!.CodigoLote,
                        FechaVencimiento = linea.Lote.FechaVencimiento,
                        PrioridadFefo = linea.Lote.PrioridadFefo,
                        CantidadAceptada = linea.Aceptada,
                        CostoUnitario = linea.Detalle.PrecioUnitarioOC,
                        Observacion = string.IsNullOrWhiteSpace(linea.Motivo)
                            ? null
                            : UtilTexto.Recortar(linea.Motivo, 300),
                        CreadoPorUsuarioId = usuarioId
                    });
                }

                _db.OrdenIngreso.Add(oi);
                ActualizarOrdenCompra(oc, detalles);
            }

            recepcion.AlmacenId = almacen.Id;
            recepcion.Estado = estadoFinal;
            recepcion.FechaCierre = DateTime.UtcNow;
            recepcion.CerradaPorUsuarioId = usuarioId;
            recepcion.FechaModificacion = DateTime.UtcNow;
            recepcion.ModificadoPorUsuarioId = usuarioId;

            await _db.SaveChangesAsync();

            _recepcion.RegistrarBitacora(
                recepcion,
                "PO.02.05.02",
                oi is null
                    ? ResultadoActividad.Rechazada
                    : estadoFinal == EstadoRecepcion.Conforme
                        ? ResultadoActividad.Completada
                        : ResultadoActividad.ConObservaciones,
                oi is null
                    ? "Sin ingreso al almacén: la recepción se cerró como rechazada."
                    : $"Orden de ingreso {oi.Numero} emitida. Recepción {estadoFinal}.",
                usuarioId,
                referenciaTipo: oi is null ? null : nameof(OrdenIngreso),
                referenciaId: oi?.Id);

            var notificaciones = ArmarNotificaciones(
                oi,
                oc,
                almacen,
                lineas,
                totalAceptado,
                totalOrdenado,
                abiertas);

            _recepcion.RegistrarBitacora(
                recepcion,
                "PO.02.05.03",
                ResultadoActividad.Completada,
                $"Notificada a: {string.Join(", ", notificaciones.Select(n => n.Destino))}.",
                usuarioId);

            await _db.SaveChangesAsync();

            var ahora = HoraPeru.Ahora();

            return new OrdenIngresoEmitidaDto
            {
                RecepcionId = recepcion.Id,
                OrdenIngresoId = oi?.Id ?? 0,
                Numero = oi?.Numero ?? "",
                Fecha = ahora.ToString("yyyy-MM-dd"),
                Hora = ahora.ToString("HH:mm"),
                AlmacenId = almacen.Id,
                AlmacenDestino = almacen.Nombre,
                AutorizadoPor = autorizadoPor,
                EstadoRecepcion = estadoFinal.ToString(),
                EstadoOC = oc.Estado,
                TotalAceptado = totalAceptado,
                TotalOrdenado = totalOrdenado,
                Mensaje = oi is null
                    ? "No ingresa mercadería al almacén: la recepción se cerró como Rechazada y Compras debe gestionar el reclamo."
                    : $"Orden de ingreso {oi.Numero} emitida para {almacen.Nombre}. Recepción {estadoFinal}.",
                Items = lineas.Select(ConvertirItem).ToList(),
                Discrepancias = await ListarDiscrepanciasAsync(recepcion.Id),
                Notificaciones = notificaciones
            };
        });
    }

    // ---------- Cálculo de lo que ingresa ----------

    private sealed class LineaIngreso
    {
        public RecepcionDetalle Detalle { get; init; } = null!;
        public InspeccionLote? Lote { get; init; }
        public decimal Aceptada { get; init; }
        public string Estado { get; init; } = "";
        public string Motivo { get; init; } = "";
    }

    /// <summary>
    /// Por lote: aprobado entra disponible, observado entra bloqueado
    /// y rechazado no entra. Nunca ingresa más que el saldo de la OC.
    /// </summary>
    private static List<LineaIngreso> CalcularIngreso(
        IEnumerable<RecepcionDetalle> detalles)
    {
        var lineas = new List<LineaIngreso>();

        foreach (var detalle in detalles)
        {
            var contada = detalle.CantidadContada ?? 0m;
            var restante = detalle.CantidadOC;
            var aceptadaTotal = 0m;

            var lotes = detalle.Inspecciones
                .OrderBy(i => i.PrioridadFefo ?? int.MaxValue)
                .ThenBy(i => i.FechaVencimiento)
                .ToList();

            if (lotes.Count == 0)
            {
                lineas.Add(new LineaIngreso
                {
                    Detalle = detalle,
                    Estado = "Sin recepción",
                    Motivo = contada == 0
                        ? "No llegó mercadería de este SKU."
                        : "Sin inspección."
                });
            }

            foreach (var lote in lotes)
            {
                var utilizable = lote.CantidadLote - lote.CantidadDanada;

                if (lote.Resultado == ResultadoLote.Rechazado
                    || utilizable <= 0)
                {
                    lineas.Add(new LineaIngreso
                    {
                        Detalle = detalle,
                        Lote = lote,
                        Aceptada = 0m,
                        Estado = "Rechazado",
                        Motivo = lote.MotivoResultado ?? "Lote rechazado."
                    });

                    continue;
                }

                var acepta = Math.Min(utilizable, Math.Max(restante, 0m));
                restante -= acepta;
                aceptadaTotal += acepta;

                var motivo = lote.MotivoResultado ?? "";

                if (acepta < utilizable)
                {
                    motivo =
                        $"{motivo} Excede la OC: se retienen {utilizable - acepta:0.###} u."
                        .Trim();
                }

                lineas.Add(new LineaIngreso
                {
                    Detalle = detalle,
                    Lote = lote,
                    Aceptada = acepta,
                    Estado = acepta == 0m
                        ? "Retenido"
                        : lote.Resultado == ResultadoLote.Aprobado
                            ? "Disponible"
                            : "Bloqueado",
                    Motivo = motivo
                });
            }

            detalle.CantidadAceptada = aceptadaTotal;
            detalle.CantidadRechazada =
                Math.Max(0m, contada - aceptadaTotal);
        }

        return lineas;
    }

    private static ItemIngresoDto ConvertirItem(LineaIngreso linea)
        => new()
        {
            Sku = linea.Detalle.Producto.SKU,
            Producto = linea.Detalle.Producto.Nombre,
            Lote = linea.Lote?.CodigoLote ?? "",
            CantidadOC = linea.Detalle.CantidadOC,
            CantidadContada = linea.Detalle.CantidadContada,
            CantidadAceptada = linea.Aceptada,
            Estado = linea.Estado,
            Motivo = linea.Motivo
        };


    private static void ExigirListoParaCierre(
        List<RecepcionDetalle> detalles,
        ControlComprobante? control)
    {
        var faltantes = new List<string>();

        if (detalles.Any(d => d.CantidadContada is null))
        {
            faltantes.Add("el conteo de todos los SKU (PO.02.02)");
        }
        else if (detalles.Any(d =>
            d.CantidadContada > 0
            && (d.Inspecciones.Count == 0
                || d.Inspecciones.Any(
                    i => i.Resultado == ResultadoLote.Pendiente))))
        {
            faltantes.Add("la inspección y clasificación de lotes (PO.02.03)");
        }

        if (control is not null
            && control.Resultado == ResultadoComprobante.Pendiente)
        {
            faltantes.Add(
                "la validación del comprobante adjunto (PO.02.04)");
        }

        if (faltantes.Count > 0)
        {
            throw new InvalidOperationException(
                "Antes de cerrar falta: "
                + string.Join("; ", faltantes)
                + ".");
        }
    }

    private Task<ControlComprobante?> UltimoControlAsync(long recepcionId)
        => _db.ControlComprobante
            .AsNoTracking()
            .Where(c => c.RecepcionId == recepcionId)
            .OrderByDescending(c => c.Secuencia)
            .FirstOrDefaultAsync();
    private static void ActualizarOrdenCompra(
        OrdenCompra oc,
        List<RecepcionDetalle> detalles)
    {
        foreach (var detalle in detalles.Where(
            x => (x.CantidadAceptada ?? 0m) > 0m))
        {
            var linea = oc.Detalles.First(
                x => x.Id == detalle.OrdenCompraDetalleId);

            linea.CantidadRecibida += detalle.CantidadAceptada!.Value;
            linea.Estado =
                linea.CantidadRecibida >= linea.CantidadOrdenada
                    ? EstadoOC.DetalleRecibido
                    : EstadoOC.DetalleRecibidoParcial;
        }

        var activas = oc.Detalles
            .Where(x => x.Estado != EstadoOC.DetalleAnulado)
            .ToList();

        if (activas.All(
            x => x.CantidadRecibida >= x.CantidadOrdenada))
        {
            oc.Estado = EstadoOC.Recibida;
            oc.FechaCierre = DateTime.UtcNow;
        }
        else
        {
            oc.Estado = EstadoOC.RecibidaParcial;
        }

        oc.FechaModificacion = DateTime.UtcNow;
    }

    private async Task<Lote> ObtenerOCrearLoteAsync(
        InspeccionLote inspeccion,
        int productoId,
        int? usuarioId)
    {
        var lote = await _db.Lote.FirstOrDefaultAsync(l =>
            l.ProductoId == productoId
            && l.CodigoLote == inspeccion.CodigoLote);

        if (lote is null)
        {
            lote = new Lote
            {
                CodigoLote = inspeccion.CodigoLote,
                ProductoId = productoId,
                FechaFabricacion = inspeccion.FechaFabricacion?
                    .ToDateTime(TimeOnly.MinValue),
                FechaVencimiento = inspeccion.FechaVencimiento
                    .ToDateTime(TimeOnly.MinValue),
                EstadoCalidad =
                    inspeccion.Resultado == ResultadoLote.Aprobado
                        ? "Optimo"
                        : "Observado",
                Bloqueado = inspeccion.Resultado != ResultadoLote.Aprobado,
                CreadoPorUsuarioId = usuarioId
            };

            _db.Lote.Add(lote);
        }
        else
        {
            if (DateOnly.FromDateTime(lote.FechaVencimiento)
                != inspeccion.FechaVencimiento)
            {
                throw new InvalidOperationException(
                    $"El lote {inspeccion.CodigoLote} ya existe con otro vencimiento "
                    + $"({UtilTexto.Fecha(DateOnly.FromDateTime(lote.FechaVencimiento))}). "
                    + "Corrija el lote antes de emitir la orden de ingreso.");
            }

            if (inspeccion.Resultado != ResultadoLote.Aprobado)
            {
                lote.Bloqueado = true;
                lote.EstadoCalidad = "Observado";
            }
        }

        inspeccion.Lote = lote;
        return lote;
    }

    private async Task<string> SiguienteNumeroAsync()
    {
        var prefijo = $"OI-{HoraPeru.Ahora().Year}-";

        var ultimo = await _db.OrdenIngreso
            .Where(o => o.Numero.StartsWith(prefijo))
            .OrderByDescending(o => o.Numero)
            .Select(o => o.Numero)
            .FirstOrDefaultAsync();

        var siguiente = 1;

        if (ultimo is not null
            && int.TryParse(ultimo[prefijo.Length..], out var n))
        {
            siguiente = n + 1;
        }

        return $"{prefijo}{siguiente:D6}";
    }


    private static List<OrdenIngresoEmitidaDto.NotificacionDto>
        ArmarNotificaciones(
            OrdenIngreso? ordenIngreso,
            OrdenCompra oc,
            Almacen almacen,
            List<LineaIngreso> lineas,
            decimal totalAceptado,
            decimal totalOrdenado,
            int discrepanciasAbiertas)
    {
        var bloqueadas = lineas.Count(l => l.Estado == "Bloqueado");
        var faltante = Math.Max(0m, totalOrdenado - totalAceptado);

        return new List<OrdenIngresoEmitidaDto.NotificacionDto>
        {
            new()
            {
                Destino = "PO.03",
                Mensaje = ordenIngreso is null
                    ? $"Recepción de la OC {oc.Numero} sin ingreso al almacén."
                    : $"Orden de ingreso {ordenIngreso.Numero} emitida para {almacen.Nombre}: "
                      + $"{totalAceptado:0.###} unidades aceptadas "
                      + $"({bloqueadas} lote(s) en cuarentena). "
                      + "Pendiente de atender en inventario."
            },
            new()
            {
                Destino = "PA.03",
                Mensaje = faltante > 0
                    ? $"OC {oc.Numero}: faltan {faltante:0.###} unidades por reponer."
                    : $"OC {oc.Numero}: recibida completa."
            },
            new()
            {
                Destino = "PO.01",
                Mensaje = $"OC {oc.Numero} en estado {oc.Estado}. "
                          + $"Recibido {totalAceptado:0.###} de "
                          + $"{totalOrdenado:0.###}. "
                          + $"Discrepancias abiertas: {discrepanciasAbiertas}."
            }
        };
    }


    private async Task<DiscrepanciasRegistradasDto> ArmarResumenAsync(
        Recepcion recepcion,
        List<LineaIngreso> lineas)
    {
        var discrepancias =
            await ListarDiscrepanciasAsync(recepcion.Id);

        var evidencia = await _db.RecepcionEvidencia.AnyAsync(e =>
            e.RecepcionId == recepcion.Id
            && e.CodigoActividad == ActividadDiscrepancias);

        var hay = discrepancias.Count > 0;

        return new DiscrepanciasRegistradasDto
        {
            RecepcionId = recepcion.Id,
            HayDiscrepancias = hay,
            RequiereEvidencia = hay,
            EvidenciaRegistrada = evidencia,
            Mensaje = !hay
                ? "Sin discrepancias. Puede emitir la orden de ingreso."
                : evidencia
                    ? $"{discrepancias.Count} discrepancia(s) con evidencia. Puede emitir la orden de ingreso."
                    : $"Hay {discrepancias.Count} discrepancia(s): adjunte la evidencia de cierre para continuar.",
            Discrepancias = discrepancias,
            ItemsIngreso = lineas.Select(ConvertirItem).ToList()
        };
    }

    private async Task<List<DiscrepanciaDto>> ListarDiscrepanciasAsync(
        long recepcionId)
    {
        var filas = await _db.Discrepancia
            .AsNoTracking()
            .Where(x => x.RecepcionId == recepcionId && x.Habilitado)
            .OrderBy(x => x.Id)
            .Select(x => new
            {
                x.Id,
                x.Etapa,
                Sku = x.Producto != null ? x.Producto.SKU : "",
                Producto = x.Producto != null ? x.Producto.Nombre : "",
                x.Tipo,
                x.Origen,
                x.Cantidad,
                x.Detalle,
                x.Estado,
                x.Accion
            })
            .ToListAsync();

        return filas.Select(f => new DiscrepanciaDto
        {
            Id = f.Id,
            Etapa = f.Etapa,
            Sku = f.Sku,
            Producto = f.Producto,
            Tipo = f.Tipo.ToString(),
            Origen = f.Origen.ToString(),
            Cantidad = f.Cantidad,
            Detalle = f.Detalle,
            Estado = f.Estado.ToString(),
            Accion = f.Accion.ToString()
        }).ToList();
    }

    private static TipoEvidencia TipoPorExtension(string ruta)
        => Path.GetExtension(ruta).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" or ".png" or ".webp" or ".heic" =>
                TipoEvidencia.Foto,

            ".pdf" or ".doc" or ".docx" or ".xls" or ".xlsx" =>
                TipoEvidencia.Documento,

            ".mp4" or ".mov" =>
                TipoEvidencia.Video,

            _ => TipoEvidencia.Otro
        };
}
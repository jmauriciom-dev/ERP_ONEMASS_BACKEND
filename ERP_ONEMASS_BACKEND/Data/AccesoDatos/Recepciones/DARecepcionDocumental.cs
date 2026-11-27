using System.Globalization;
using ERP_ONEMASS_BACKEND.Models.DTOs.Recepciones;
using ERP_ONEMASS_BACKEND.Models.Entidades;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Recepciones;

public class DARecepcionDocumental
{
    private static readonly string[] EstadosOCRecibibles =
         { EstadoOC.Enviada, EstadoOC.RecibidaParcial };

    private readonly ApplicationDbContext _db;
    private readonly DARecepcion _recepcion;
    private readonly ISunatService _sunat;
    private readonly ISucursalScopeService _sucursalScope;

    public DARecepcionDocumental(
        ApplicationDbContext db,
        DARecepcion recepcion,
        ISunatService sunat,
        ISucursalScopeService sucursalScope)
    {
        _db = db;
        _recepcion = recepcion;
        _sunat = sunat;
        _sucursalScope = sucursalScope;
    }

    public async Task<List<OrdenPendienteDto>> ListarOrdenesPendientesAsync(int? sucursalId = null)
    {
        var alcance = await _sucursalScope.ObtenerAlcanceActualAsync();

        var consulta = _db.OrdenCompra
            .AsNoTracking()
            .Where(o => o.Habilitado
                && o.SucursalId.HasValue
                && o.TipoCompra != "SERVICIO"
                && EstadosOCRecibibles.Contains(o.Estado)
                && o.Detalles.Any(d => d.CantidadOrdenada > d.CantidadRecibida)
                && !_db.Recepcion.Any(r =>
                    r.OrdenCompraId == o.Id
                    && r.Habilitado
                    && r.Estado == EstadoRecepcion.EnProceso));

        if (sucursalId.HasValue)
        {
            await _sucursalScope.ValidarConsultaSucursalAsync(sucursalId.Value);
            consulta = consulta.Where(o => o.SucursalId == sucursalId.Value);
        }
        else if (!alcance.AlcanceGlobalOperacion)
        {
            var sucursalesPermitidas = alcance.SucursalesOperacionIds;

            consulta = consulta.Where(o =>
                sucursalesPermitidas.Contains(o.SucursalId!.Value));
        }

        return await consulta
            .OrderBy(o => o.FechaEntregaEsperada ?? o.FechaEmision)
            .Select(o => new OrdenPendienteDto
            {
                OrdenCompraId = o.Id,
                Numero = o.Numero,
                SucursalId = o.SucursalId,
                ProveedorId = o.ProveedorId,
                Proveedor = o.Proveedor.RazonSocial,
                RucProveedor = o.Proveedor.Ruc,
                Estado = o.Estado,
                FechaEmision = o.FechaEmision,
                FechaEntregaEsperada = o.FechaEntregaEsperada,
                LineasPendientes = o.Detalles
                    .Count(d => d.CantidadOrdenada > d.CantidadRecibida),
                SaldoPendiente = o.Detalles
                    .Where(d => d.CantidadOrdenada > d.CantidadRecibida)
                    .Sum(d => d.CantidadOrdenada - d.CantidadRecibida)
            })
            .ToListAsync();
    }

    public async Task<RecepcionDto> RegistrarLlegadaAsync(
        RegistrarLlegadaDto dto, int? usuarioId = null)
    {
        if (HoraPeru.ALima(dto.FechaLlegada) > HoraPeru.Ahora().AddMinutes(5))
            throw new InvalidOperationException("La fecha de llegada no puede ser futura.");

        var numeroOc = dto.NumeroOC.Trim();

        var oc = await _db.OrdenCompra
            .Include(o => o.Detalles)
            .FirstOrDefaultAsync(o => o.Numero == numeroOc && o.Habilitado)
            ?? throw new InvalidOperationException($"No existe la orden de compra {numeroOc}.");

        if (oc.TipoCompra == "SERVICIO")
            throw new InvalidOperationException("Las OC de servicios se confirman por conformidad, sin recepción física.");

        if (!oc.SucursalId.HasValue)
        {
            throw new InvalidOperationException(
                "La orden de compra no tiene sucursal destino asignada.");
        }

        await _sucursalScope.ValidarOperacionSucursalAsync(oc.SucursalId.Value);

        if (!EstadosOCRecibibles.Contains(oc.Estado))
            throw new InvalidOperationException(
                $"La orden {oc.Numero} está {oc.Estado}. Solo se reciben órdenes ENVIADAS o con recepción parcial.");

        var lineas = oc.Detalles
            .Where(d => d.CantidadOrdenada > d.CantidadRecibida)
            .OrderBy(d => d.NumeroLinea)
            .ToList();

        if (lineas.Count == 0)
            throw new InvalidOperationException($"La orden {oc.Numero} no tiene saldo por recibir.");

        var yaAbierta = await _db.Recepcion.AnyAsync(r =>
            r.OrdenCompraId == oc.Id && r.Habilitado && r.Estado == EstadoRecepcion.EnProceso);

        if (yaAbierta)
            throw new InvalidOperationException(
                $"La orden {oc.Numero} ya tiene una recepción en proceso. Ciérrala antes de registrar otra.");

        var recepcionId = await _recepcion.EjecutarEnTransaccionAsync(async () =>
        {
            await _db.Database.ExecuteSqlRawAsync(
                @"DECLARE @r int;
                  EXEC @r = sp_getapplock @Resource = 'RECEPCION_CORRELATIVO',
                       @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;
                  IF @r < 0 THROW 50000, 'No se pudo generar el correlativo de la recepción. Intenta de nuevo.', 1;");

            var numero = await SiguienteNumeroAsync();

            var recepcion = new Recepcion
            {
                Numero = numero,
                OrdenCompraId = oc.Id,
                SucursalId = oc.SucursalId,
                ProveedorId = oc.ProveedorId,
                FechaLlegada = HoraPeru.ALima(dto.FechaLlegada),
                Placa = dto.Placa.Trim().ToUpperInvariant(),
                Transportista = dto.Transportista.Trim(),
                RucTransportista = dto.RucTransportista.Trim(),
                ConductorNombre = dto.ConductorNombre.Trim(),
                ConductorDocumento = dto.ConductorDocumento.Trim(),
                EstadoGuia = EstadoGuia.Pendiente,
                Estado = EstadoRecepcion.EnProceso,
                CreadoPorUsuarioId = usuarioId
            };

            var numeroLinea = 1;
            foreach (var d in lineas)
            {
                recepcion.Detalles.Add(new RecepcionDetalle
                {
                    NumeroLinea = numeroLinea++,
                    OrdenCompraDetalleId = d.Id,
                    ProductoId = d.ProductoId!.Value,
                    CantidadOC = d.CantidadOrdenada - d.CantidadRecibida,
                    CantidadGuia = 0,
                    EstadoConteo = EstadoConteo.Pendiente,
                    PrecioUnitarioOC = d.CantidadOrdenada > 0
                        ? Math.Round(d.Subtotal / d.CantidadOrdenada, 4)
                        : d.PrecioUnitario,
                    CreadoPorUsuarioId = usuarioId
                });
            }

            _recepcion.RegistrarBitacora(
                recepcion, "PO.02.01.01", ResultadoActividad.Completada,
                $"Llegada de la OC {oc.Numero}, placa {recepcion.Placa}.", usuarioId);

            _db.Recepcion.Add(recepcion);
            await _db.SaveChangesAsync();

            return recepcion.Id;
        });

        return (await _recepcion.ObtenerAsync(recepcionId))!;
    }

    public async Task<GuiaVerificadaDto> VerificarGuiaAsync(
        long recepcionId, VerificarGuiaDto dto, int? usuarioId = null)
    {
        var recepcion = await _recepcion.CargarAsync(recepcionId);
        DARecepcion.ExigirEnProceso(recepcion);

        if (recepcion.EstadoGuia == EstadoGuia.Valida)
            throw new InvalidOperationException("La guía de esta recepción ya fue verificada.");

        var serie = dto.Serie.Trim().ToUpperInvariant();
        var numero = dto.Numero.Trim();
        var fechaLlegada = DateOnly.FromDateTime(recepcion.FechaLlegada);
        var fechaEmision = ParsearFecha(dto.FechaEmision) ?? fechaLlegada;

        if (fechaEmision > fechaLlegada)
            throw new InvalidOperationException(
                "La fecha de emisión de la guía no puede ser posterior a la llegada.");

        var detalles = await _db.RecepcionDetalle
            .Include(d => d.Producto)
            .Where(d => d.RecepcionId == recepcionId)
            .OrderBy(d => d.NumeroLinea)
            .ToListAsync();

        var guiaUsada = await _db.Recepcion.AnyAsync(r =>
            r.Id != recepcionId
            && r.ProveedorId == recepcion.ProveedorId
            && r.SerieGuia == serie
            && r.NumeroGuia == numero
            && r.EstadoGuia == EstadoGuia.Valida);

        var cantidadesOC = detalles.ToDictionary(d => d.Producto.SKU, d => d.CantidadOC);
        var guia = _sunat.ConsultarGuia(serie, numero, cantidadesOC);

        recepcion.SerieGuia = serie;
        recepcion.NumeroGuia = numero;
        recepcion.FechaEmisionGuia = fechaEmision;
        recepcion.FechaVerificacionGuia = DateTime.UtcNow;
        recepcion.FechaModificacion = DateTime.UtcNow;
        recepcion.ModificadoPorUsuarioId = usuarioId;

        var resultado = new GuiaVerificadaDto
        {
            RecepcionId = recepcion.Id,
            Guia = $"{serie}-{numero}"
        };

        if (!guia.Valida || guiaUsada || guia.CantidadesPorSku is null)
        {
            recepcion.EstadoGuia = EstadoGuia.NoValida;

            resultado.EstadoGuia = EstadoGuia.NoValida.ToString();
            resultado.DocumentosConformes = false;
            resultado.Mensaje = guiaUsada
                ? "La guía ya fue usada en otra recepción de este proveedor."
                : "SUNAT no reconoce la guía de remisión electrónica. Sin guía válida no se recepciona.";

            _recepcion.RegistrarBitacora(
                recepcion, "PO.02.01.02", ResultadoActividad.Rechazada, resultado.Mensaje, usuarioId);

            await _db.SaveChangesAsync();
            return resultado;
        }

        recepcion.EstadoGuia = EstadoGuia.Valida;
        resultado.EstadoGuia = EstadoGuia.Valida.ToString();

        _recepcion.RegistrarBitacora(
            recepcion, "PO.02.01.02", ResultadoActividad.Completada,
            $"Guía {resultado.Guia} válida en SUNAT.", usuarioId);

        var conformes = true;

        foreach (var d in detalles)
        {
            guia.CantidadesPorSku.TryGetValue(d.Producto.SKU, out var cantidadGuia);

            d.CantidadGuia = cantidadGuia;
            d.FechaModificacion = DateTime.UtcNow;
            d.ModificadoPorUsuarioId = usuarioId;

            var diferencia = cantidadGuia - d.CantidadOC;
            var estado = diferencia == 0 ? "Conforme" : diferencia > 0 ? "Sobrante" : "Faltante";

            resultado.Cotejo.Add(new GuiaVerificadaDto.FilaCotejoDto
            {
                Sku = d.Producto.SKU,
                Producto = d.Producto.Nombre,
                CantidadOC = d.CantidadOC,
                CantidadGuia = cantidadGuia,
                Diferencia = diferencia,
                Estado = estado
            });

            if (diferencia == 0)
                continue;

            conformes = false;

            recepcion.Discrepancias.Add(new Discrepancia
            {
                RecepcionDetalle = d,
                ProductoId = d.ProductoId,
                Etapa = "PO.02.01",
                Tipo = diferencia > 0 ? TipoDiscrepancia.ExcesoSobreOC : TipoDiscrepancia.Faltante,
                Origen = OrigenDiscrepancia.Sistema,
                Cantidad = Math.Abs(diferencia),
                Detalle = $"{d.Producto.Nombre}: la guía indica {cantidadGuia:0.###} " +
                          $"y la OC tiene pendiente {d.CantidadOC:0.###}.",
                CreadoPorUsuarioId = usuarioId
            });
        }

        var skusOC = detalles.Select(d => d.Producto.SKU).ToHashSet();
        foreach (var (sku, cantidad) in guia.CantidadesPorSku.Where(x => !skusOC.Contains(x.Key)))
        {
            conformes = false;

            var producto = await _db.Producto
                .AsNoTracking()
                .Where(p => p.SKU == sku)
                .Select(p => new { p.Id, p.Nombre })
                .FirstOrDefaultAsync();

            resultado.Cotejo.Add(new GuiaVerificadaDto.FilaCotejoDto
            {
                Sku = sku,
                Producto = producto?.Nombre ?? "(SKU no registrado)",
                CantidadOC = 0,
                CantidadGuia = cantidad,
                Diferencia = cantidad,
                Estado = "No ordenado"
            });

            if (producto is not null)
            {
                recepcion.Discrepancias.Add(new Discrepancia
                {
                    ProductoId = producto.Id,
                    Etapa = "PO.02.01",
                    Tipo = TipoDiscrepancia.ExcesoSobreOC,
                    Origen = OrigenDiscrepancia.Sistema,
                    Cantidad = cantidad,
                    Detalle = $"{producto.Nombre} viene en la guía pero no está en la OC.",
                    CreadoPorUsuarioId = usuarioId
                });
            }
        }

        resultado.DocumentosConformes = conformes;
        resultado.Mensaje = conformes
            ? "Guía válida y conforme con la OC. Puede pasar al conteo."
            : "Guía válida, pero hay diferencias con la OC. Quedaron registradas como discrepancias; puede continuar al conteo.";

        _recepcion.RegistrarBitacora(
            recepcion, "PO.02.01.03",
            conformes ? ResultadoActividad.Completada : ResultadoActividad.ConObservaciones,
            conformes ? "Guía y OC coinciden." : "Se encontraron diferencias entre la guía y la OC.",
            usuarioId);

        await _db.SaveChangesAsync();
        return resultado;
    }

    private async Task<string> SiguienteNumeroAsync()
    {
        var prefijo = $"REC-{HoraPeru.Ahora().Year}-";

        var ultimo = await _db.Recepcion
            .Where(r => r.Numero.StartsWith(prefijo))
            .OrderByDescending(r => r.Numero)
            .Select(r => r.Numero)
            .FirstOrDefaultAsync();

        var siguiente = 1;
        if (ultimo is not null && int.TryParse(ultimo[prefijo.Length..], out var n))
            siguiente = n + 1;

        return $"{prefijo}{siguiente:D6}";
    }

    private static DateOnly? ParsearFecha(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return null;

        if (DateOnly.TryParseExact(texto.Trim(), "yyyy-MM-dd",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha))
            return fecha;

        throw new InvalidOperationException("La fecha de emisión debe tener el formato aaaa-mm-dd.");
    }
}
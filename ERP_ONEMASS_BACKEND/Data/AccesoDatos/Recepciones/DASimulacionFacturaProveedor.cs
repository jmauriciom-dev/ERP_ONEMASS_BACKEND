using System.Security.Cryptography;
using System.Text;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Models.DTOs.Recepciones;
using ERP_ONEMASS_BACKEND.Models.Entidades;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Recepciones;

public class SimulacionFacturaException : Exception
{
    public int StatusCode { get; }

    public SimulacionFacturaException(int statusCode, string message) : base(message)
    {
        StatusCode = statusCode;
    }
}

public class DASimulacionFacturaProveedor
{
    private readonly ApplicationDbContext _context;
    private readonly ISucursalScopeService _sucursalScope;
    private readonly ILogger<DASimulacionFacturaProveedor> _logger;

    public DASimulacionFacturaProveedor(
        ApplicationDbContext context,
        ISucursalScopeService sucursalScope,
        ILogger<DASimulacionFacturaProveedor> logger)
    {
        _context = context;
        _sucursalScope = sucursalScope;
        _logger = logger;
    }

    public async Task<FacturaProveedorSimuladaRespuestaDto> SimularFacturaAsync(
        long recepcionId,
        SimularFacturaProveedorDto dto,
        int? usuarioId,
        CancellationToken cancellationToken = default)
    {
        if (dto is null)
        {
            throw new SimulacionFacturaException(StatusCodes.Status400BadRequest, "El cuerpo de la solicitud no puede estar vacío.");
        }

        var tipoCodigo = string.IsNullOrWhiteSpace(dto.TipoComprobanteCodigo)
            ? "FACTURA"
            : dto.TipoComprobanteCodigo.Trim().ToUpperInvariant();

        if (string.IsNullOrWhiteSpace(dto.Serie))
        {
            throw new SimulacionFacturaException(StatusCodes.Status400BadRequest, "La serie del comprobante es obligatoria.");
        }

        var serie = dto.Serie.Trim().ToUpperInvariant();

        if (string.IsNullOrWhiteSpace(dto.Numero))
        {
            throw new SimulacionFacturaException(StatusCodes.Status400BadRequest, "El número del comprobante es obligatorio.");
        }

        var numero = dto.Numero.Trim();
        if (int.TryParse(numero, out var numParsed))
        {
            numero = numParsed.ToString("D8");
        }

        var fechaEmision = dto.FechaEmision == default ? HoraPeru.Hoy() : dto.FechaEmision;
        if (fechaEmision > HoraPeru.Hoy())
        {
            throw new SimulacionFacturaException(StatusCodes.Status400BadRequest, "La fecha de emisión no puede ser futura.");
        }

        var recepcion = await _context.Recepcion
            .Include(r => r.OrdenCompra)
                .ThenInclude(oc => oc.Detalles)
                    .ThenInclude(ocd => ocd.Producto)
            .Include(r => r.Detalles)
                .ThenInclude(rd => rd.OrdenCompraDetalle)
            .Include(r => r.Detalles)
                .ThenInclude(rd => rd.Producto)
            .Include(r => r.Proveedor)
            .FirstOrDefaultAsync(r => r.Id == recepcionId, cancellationToken);

        if (recepcion is null || !recepcion.Habilitado)
        {
            throw new SimulacionFacturaException(StatusCodes.Status404NotFound, $"La recepción {recepcionId} no existe o no se encuentra habilitada.");
        }

        if (recepcion.Estado != EstadoRecepcion.Conforme)
        {
            throw new SimulacionFacturaException(StatusCodes.Status422UnprocessableEntity,
                $"La recepción {recepcion.Numero} se encuentra en estado '{recepcion.Estado}'. Solo se pueden simular facturas para recepciones en estado Conforme.");
        }

        var ordenCompra = recepcion.OrdenCompra;
        if (ordenCompra is null || !ordenCompra.Habilitado)
        {
            throw new SimulacionFacturaException(StatusCodes.Status422UnprocessableEntity,
                $"La orden de compra asociada a la recepción {recepcion.Numero} no existe o no se encuentra habilitada.");
        }

        if (recepcion.ProveedorId != ordenCompra.ProveedorId)
        {
            throw new SimulacionFacturaException(StatusCodes.Status422UnprocessableEntity,
                $"El proveedor de la recepción ({recepcion.ProveedorId}) no coincide con el proveedor de la orden de compra ({ordenCompra.ProveedorId}).");
        }

        if (!recepcion.SucursalId.HasValue)
        {
            throw new SimulacionFacturaException(StatusCodes.Status422UnprocessableEntity,
                $"La recepción {recepcion.Numero} no tiene una sucursal asignada.");
        }

        await _sucursalScope.ValidarOperacionSucursalAsync(recepcion.SucursalId.Value, cancellationToken);

        var detallesValidos = recepcion.Detalles.Where(d => d.Habilitado).ToList();
        if (detallesValidos.Count == 0)
        {
            throw new SimulacionFacturaException(StatusCodes.Status422UnprocessableEntity,
                $"La recepción {recepcion.Numero} no cuenta con líneas de detalle habilitadas.");
        }

        var lineasAFacturar = detallesValidos.Where(d => (d.CantidadAceptada ?? 0m) > 0m).ToList();
        if (lineasAFacturar.Count == 0)
        {
            throw new SimulacionFacturaException(StatusCodes.Status422UnprocessableEntity,
                $"La recepción {recepcion.Numero} no tiene cantidades aceptadas para facturar.");
        }

        foreach (var linea in lineasAFacturar)
        {
            var ocDetalle = linea.OrdenCompraDetalle
                ?? ordenCompra.Detalles.FirstOrDefault(od => od.Id == linea.OrdenCompraDetalleId || (od.ProductoId == linea.ProductoId));

            if (ocDetalle is null || ocDetalle.OrdenCompraId != ordenCompra.Id)
            {
                throw new SimulacionFacturaException(StatusCodes.Status422UnprocessableEntity,
                    $"El producto con identificador {linea.ProductoId} no pertenece a la orden de compra {ordenCompra.Numero}.");
            }

            var precio = linea.PrecioUnitarioOC > 0m ? linea.PrecioUnitarioOC : ocDetalle.PrecioUnitario;
            if (precio <= 0m)
            {
                throw new SimulacionFacturaException(StatusCodes.Status422UnprocessableEntity,
                    $"El precio unitario para el producto {linea.ProductoId} debe ser mayor a cero.");
            }
        }

        var comprobanteExistenteRecepcion = await _context.ComprobanteProveedor
            .Include(c => c.Detalles)
            .FirstOrDefaultAsync(c => c.RecepcionId == recepcion.Id && c.Habilitado, cancellationToken);

        if (comprobanteExistenteRecepcion is not null)
        {
            bool esMismoComprobante = string.Equals(comprobanteExistenteRecepcion.TipoComprobanteCodigo, tipoCodigo, StringComparison.OrdinalIgnoreCase)
                && string.Equals(comprobanteExistenteRecepcion.Serie, serie, StringComparison.OrdinalIgnoreCase)
                && string.Equals(comprobanteExistenteRecepcion.Numero, numero, StringComparison.OrdinalIgnoreCase);

            if (esMismoComprobante)
            {
                var validacionExistente = await _context.ValidacionDocumentaria
                    .FirstOrDefaultAsync(v => v.ComprobanteProveedorId == comprobanteExistenteRecepcion.ComprobanteProveedorId && v.Habilitado, cancellationToken);

                return new FacturaProveedorSimuladaRespuestaDto
                {
                    ComprobanteProveedorId = comprobanteExistenteRecepcion.ComprobanteProveedorId,
                    ValidacionDocumentariaId = validacionExistente?.ValidacionDocumentariaId ?? 0,
                    OrdenCompraId = comprobanteExistenteRecepcion.OrdenCompraId ?? ordenCompra.Id,
                    RecepcionId = recepcion.Id,
                    TipoComprobanteCodigo = comprobanteExistenteRecepcion.TipoComprobanteCodigo,
                    Serie = comprobanteExistenteRecepcion.Serie,
                    Numero = comprobanteExistenteRecepcion.Numero,
                    MonedaCodigo = comprobanteExistenteRecepcion.MonedaCodigo,
                    Subtotal = comprobanteExistenteRecepcion.Subtotal,
                    Impuesto = comprobanteExistenteRecepcion.Impuesto,
                    ImporteTotal = comprobanteExistenteRecepcion.ImporteTotal,
                    ResultadoValidacion = validacionExistente?.ResultadoCodigo ?? "PENDIENTE",
                    TipoResultado = "EXISTENTE",
                    Mensaje = "Factura académica simulada ya registrada previamente."
                };
            }
            else
            {
                throw new SimulacionFacturaException(StatusCodes.Status409Conflict,
                    $"La recepción {recepcion.Numero} ya cuenta con una factura activa distinta ({comprobanteExistenteRecepcion.TipoComprobanteCodigo} {comprobanteExistenteRecepcion.Serie}-{comprobanteExistenteRecepcion.Numero}).");
            }
        }

        var comprobanteDuplicadoProveedor = await _context.ComprobanteProveedor
            .AnyAsync(c => c.ProveedorId == recepcion.ProveedorId
                && c.TipoComprobanteCodigo == tipoCodigo
                && c.Serie == serie
                && c.Numero == numero
                && c.Habilitado, cancellationToken);

        if (comprobanteDuplicadoProveedor)
        {
            throw new SimulacionFacturaException(StatusCodes.Status409Conflict,
                $"Ya existe un comprobante registrado con el tipo {tipoCodigo}, serie {serie} y número {numero} para este proveedor en otra recepción.");
        }

        bool recepcionCompleta = lineasAFacturar.Count == ordenCompra.Detalles.Count
            && lineasAFacturar.All(d => (d.CantidadRechazada ?? 0m) == 0m
                && (d.CantidadAceptada ?? 0m) == (d.OrdenCompraDetalle?.CantidadOrdenada
                    ?? ordenCompra.Detalles.FirstOrDefault(od => od.Id == d.OrdenCompraDetalleId || od.ProductoId == d.ProductoId)?.CantidadOrdenada ?? 0m));

        decimal subtotal;
        decimal descuento;
        decimal impuesto;
        decimal total;

        var detallesParaCrear = new List<ComprobanteProveedorDetalle>();
        int numeroLinea = 1;

        if (recepcionCompleta && ordenCompra.Subtotal > 0m && ordenCompra.ImporteTotal > 0m)
        {
            subtotal = Math.Round(ordenCompra.Subtotal, 2);
            descuento = Math.Round(ordenCompra.DescuentoTotal, 2);
            impuesto = Math.Round(ordenCompra.ImpuestoTotal, 2);
            total = Math.Round(ordenCompra.ImporteTotal, 2);

            foreach (var linea in lineasAFacturar)
            {
                var ocDetalle = linea.OrdenCompraDetalle
                    ?? ordenCompra.Detalles.First(od => od.Id == linea.OrdenCompraDetalleId || od.ProductoId == linea.ProductoId);
                var cant = linea.CantidadAceptada!.Value;
                var precio = linea.PrecioUnitarioOC > 0m ? linea.PrecioUnitarioOC : ocDetalle.PrecioUnitario;
                var subLinea = ocDetalle.Subtotal > 0m && cant == ocDetalle.CantidadOrdenada ? ocDetalle.Subtotal : Math.Round(cant * precio, 2);
                var impLinea = ocDetalle.ImporteImpuesto > 0m && cant == ocDetalle.CantidadOrdenada ? ocDetalle.ImporteImpuesto : Math.Round(subLinea * (ocDetalle.PorcentajeImpuesto / 100m), 2);
                var totLinea = ocDetalle.ImporteTotal > 0m && cant == ocDetalle.CantidadOrdenada ? ocDetalle.ImporteTotal : (subLinea + impLinea);

                detallesParaCrear.Add(new ComprobanteProveedorDetalle
                {
                    NumeroLinea = numeroLinea++,
                    ProductoId = linea.ProductoId,
                    OrdenCompraDetalleId = ocDetalle.Id,
                    RecepcionDetalleId = linea.Id,
                    CodigoProductoProveedor = linea.Producto?.SKU ?? ocDetalle.Producto?.SKU ?? string.Empty,
                    Descripcion = linea.Producto?.Nombre ?? ocDetalle.Descripcion ?? "Producto",
                    Cantidad = cant,
                    PrecioUnitario = precio,
                    Subtotal = subLinea,
                    PorcentajeImpuesto = ocDetalle.PorcentajeImpuesto,
                    ImporteImpuesto = impLinea,
                    ImporteTotal = totLinea
                });
            }
        }
        else
        {
            subtotal = 0m;
            descuento = 0m;
            impuesto = 0m;
            total = 0m;

            foreach (var linea in lineasAFacturar)
            {
                var ocDetalle = linea.OrdenCompraDetalle
                    ?? ordenCompra.Detalles.First(od => od.Id == linea.OrdenCompraDetalleId || od.ProductoId == linea.ProductoId);
                var cant = linea.CantidadAceptada!.Value;
                var precio = linea.PrecioUnitarioOC > 0m ? linea.PrecioUnitarioOC : ocDetalle.PrecioUnitario;
                var pctImp = ocDetalle.PorcentajeImpuesto > 0m ? ocDetalle.PorcentajeImpuesto : 18m;
                var pctDesc = ocDetalle.PorcentajeDescuento;

                var subLinea = Math.Round(cant * precio, 2);
                var descLinea = Math.Round(subLinea * (pctDesc / 100m), 2);
                var baseImponible = subLinea - descLinea;
                var impLinea = Math.Round(baseImponible * (pctImp / 100m), 2);
                var totLinea = baseImponible + impLinea;

                subtotal += subLinea;
                descuento += descLinea;
                impuesto += impLinea;
                total += totLinea;

                detallesParaCrear.Add(new ComprobanteProveedorDetalle
                {
                    NumeroLinea = numeroLinea++,
                    ProductoId = linea.ProductoId,
                    OrdenCompraDetalleId = ocDetalle.Id,
                    RecepcionDetalleId = linea.Id,
                    CodigoProductoProveedor = linea.Producto?.SKU ?? ocDetalle.Producto?.SKU ?? string.Empty,
                    Descripcion = linea.Producto?.Nombre ?? ocDetalle.Descripcion ?? "Producto",
                    Cantidad = cant,
                    PrecioUnitario = precio,
                    Subtotal = subLinea,
                    PorcentajeImpuesto = pctImp,
                    ImporteImpuesto = impLinea,
                    ImporteTotal = totLinea
                });
            }
        }

        if (Math.Abs((subtotal - descuento + impuesto) - total) > 0.01m)
        {
            throw new SimulacionFacturaException(StatusCodes.Status422UnprocessableEntity,
                $"Inconsistencia en el cálculo de totales: Subtotal ({subtotal}) - Descuento ({descuento}) + Impuesto ({impuesto}) != Total ({total}). Tolerancia de 0.01 excedida.");
        }

        var ahoraUtc = DateTime.UtcNow;

        var comprobante = new ComprobanteProveedor
        {
            ProveedorId = recepcion.ProveedorId,
            TipoComprobanteCodigo = tipoCodigo,
            Serie = serie,
            Numero = numero,
            FechaEmision = fechaEmision,
            FechaRecepcionDocumento = ahoraUtc,
            MonedaCodigo = string.IsNullOrWhiteSpace(ordenCompra.MonedaCodigo) ? "PEN" : ordenCompra.MonedaCodigo,
            Subtotal = subtotal,
            Impuesto = impuesto,
            ImporteTotal = total,
            OrdenCompraId = ordenCompra.Id,
            RecepcionId = recepcion.Id,
            CanalOrigen = "SIMULADOR",
            EsDocumentoSimulado = true,
            SucursalId = recepcion.SucursalId,
            TipoCambio = ordenCompra.TipoCambio > 0m ? ordenCompra.TipoCambio : 1m,
            CreadoPorUsuarioId = usuarioId,
            FechaCreacion = ahoraUtc,
            Habilitado = true
        };

        foreach (var det in detallesParaCrear)
        {
            det.ComprobanteProveedor = comprobante;
            comprobante.Detalles.Add(det);
        }

        var validacion = new ValidacionDocumentaria
        {
            ComprobanteProveedor = comprobante,
            FechaValidacion = DateTimeOffset.UtcNow,
            ResultadoCodigo = "PENDIENTE",
            ExpedienteCompleto = true,
            ProveedorValido = true,
            ComprobanteValido = true,
            ComprobanteDuplicado = false,
            DocumentosCoincidentes = false,
            ObservacionGeneral = "Factura académica simulada. Pendiente de validación de tres vías.",
            CreadoPorUsuarioId = usuarioId,
            FechaCreacion = ahoraUtc,
            Habilitado = true
        };

        var canonicalKey = $"SIM-FACTURA-{recepcion.Id}-{tipoCodigo}-{serie}-{numero}";
        var xmlContent = $"<FacturaSimulada><RecepcionId>{recepcion.Id}</RecepcionId><Tipo>{tipoCodigo}</Tipo><Serie>{serie}</Serie><Numero>{numero}</Numero><Total>{total:0.00}</Total></FacturaSimulada>";
        var hashSha256 = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(xmlContent))).ToLowerInvariant();

        var docRecibido = new DocumentoProveedorRecibido
        {
            ProveedorId = recepcion.ProveedorId,
            ComprobanteProveedor = comprobante,
            FechaRecepcionUtc = ahoraUtc,
            CanalRecepcion = CanalRecepcionDocumento.ApiProveedor,
            NombreArchivoOriginal = $"SIM-{serie}-{numero}.xml",
            ContenidoXml = xmlContent,
            TipoContenido = "application/xml",
            TamanoBytes = Encoding.UTF8.GetByteCount(xmlContent),
            HashSha256 = hashSha256,
            EstadoProcesamiento = EstadoProcesamientoDocumento.Procesado,
            IdempotencyKey = canonicalKey,
            FechaInicioProcesamientoUtc = ahoraUtc,
            FechaFinProcesamientoUtc = ahoraUtc,
            NumeroIntentosProcesamiento = 1,
            RecibidoPorUsuarioId = usuarioId,
            FechaCreacion = ahoraUtc,
            FechaModificacion = ahoraUtc,
            RowVersion = [1, 2, 3, 4, 5, 6, 7, 8]
        };

        var estrategia = _context.Database.CreateExecutionStrategy();
        await estrategia.ExecuteAsync(async () =>
        {
            var usaTransaccion = !_context.Database.ProviderName?.Contains("InMemory", StringComparison.OrdinalIgnoreCase) ?? true;
            Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? transaccion = null;
            if (usaTransaccion)
            {
                transaccion = await _context.Database.BeginTransactionAsync(cancellationToken);
            }

            try
            {
                _context.ComprobanteProveedor.Add(comprobante);
                _context.ValidacionDocumentaria.Add(validacion);
                _context.DocumentoProveedorRecibido.Add(docRecibido);

                var ultimoControl = await _context.ControlComprobante
                    .Where(c => c.RecepcionId == recepcion.Id)
                    .OrderByDescending(c => c.Secuencia)
                    .FirstOrDefaultAsync(cancellationToken);

                var control = new ControlComprobante
                {
                    RecepcionId = recepcion.Id,
                    ComprobanteProveedor = comprobante,
                    Secuencia = (ultimoControl?.Secuencia ?? 0) + 1,
                    RucCoincide = true,
                    FechaValida = true,
                    SerieNumeroUnico = true,
                    CantidadesCoincidenConGuia = true,
                    CantidadesCoincidenConConteo = true,
                    ImporteFacturado = total,
                    ImporteEsperado = total,
                    Diferencia = 0m,
                    ExcedeOC = false,
                    Resultado = ResultadoComprobante.Pendiente,
                    Observacion = dto.Observacion ?? "Factura académica simulada.",
                    FechaCreacion = ahoraUtc,
                    CreadoPorUsuarioId = usuarioId,
                    Habilitado = true
                };
                _context.ControlComprobante.Add(control);

                await _context.SaveChangesAsync(cancellationToken);
                if (transaccion != null)
                {
                    await transaccion.CommitAsync(cancellationToken);
                }
            }
            catch (DbUpdateException dbEx)
            {
                if (transaccion != null)
                {
                    await transaccion.RollbackAsync(cancellationToken);
                }

                _logger.LogError(dbEx, "Error de base de datos al registrar factura académica simulada para la recepción {RecepcionId}.", recepcion.Id);
                throw new SimulacionFacturaException(StatusCodes.Status409Conflict,
                    "No se pudo guardar la factura simulada. Verifique si ya existe un comprobante con los mismos datos clave.");
            }
            catch
            {
                if (transaccion != null)
                {
                    await transaccion.RollbackAsync(cancellationToken);
                }
                throw;
            }
            finally
            {
                if (transaccion != null)
                {
                    await transaccion.DisposeAsync();
                }
            }
        });

        return new FacturaProveedorSimuladaRespuestaDto
        {
            ComprobanteProveedorId = comprobante.ComprobanteProveedorId,
            ValidacionDocumentariaId = validacion.ValidacionDocumentariaId,
            OrdenCompraId = ordenCompra.Id,
            RecepcionId = recepcion.Id,
            TipoComprobanteCodigo = tipoCodigo,
            Serie = serie,
            Numero = numero,
            MonedaCodigo = string.IsNullOrWhiteSpace(ordenCompra.MonedaCodigo) ? "PEN" : ordenCompra.MonedaCodigo,
            Subtotal = subtotal,
            Impuesto = impuesto,
            ImporteTotal = total,
            ResultadoValidacion = validacion.ResultadoCodigo,
            TipoResultado = "CREADO",
            Mensaje = "Factura académica simulada registrada correctamente."
        };
    }
}

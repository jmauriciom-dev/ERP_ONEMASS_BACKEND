using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Models.DTOs.Integraciones;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Services.Comprobantes;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Controllers.Integraciones
{
    [ApiController]
    [Route("api/integraciones/proveedores/facturas")]
    public class FacturasProveedorIntegracionController
        : ControllerBase
    {
        private const int TamanoMaximoBytes =
            5 * 1024 * 1024;

        private readonly ApplicationDbContext _context;

        private readonly LectorFacturaXmlService
            _lectorXml;

        public FacturasProveedorIntegracionController(
            ApplicationDbContext context,
            LectorFacturaXmlService lectorXml)
        {
            _context = context;
            _lectorXml = lectorXml;
        }

        // =====================================================
        // POST: RECIBIR FACTURA XML
        // =====================================================

        [HttpPost]
        public async Task<IActionResult> Recibir(
            [FromBody] RecibirFacturaXmlDto dto,
            CancellationToken cancellationToken)
        {
            var errorValidacion =
                ValidarSolicitud(dto);

            if (errorValidacion is not null)
            {
                return BadRequest(new
                {
                    mensaje = errorValidacion
                });
            }

            var nombreArchivo = Path.GetFileName(
                dto.NombreArchivo.Trim()
            );

            var idempotencyKey =
                dto.IdempotencyKey.Trim();

            var contenidoXml =
                dto.ContenidoXml.Trim();

            var tamanoBytes =
                Encoding.UTF8.GetByteCount(
                    contenidoXml
                );

            if (tamanoBytes > TamanoMaximoBytes)
            {
                return BadRequest(new
                {
                    mensaje =
                        "El XML supera el límite de 5 MB."
                });
            }

            /*
             * Evita procesar nuevamente la misma solicitud
             * cuando el sistema proveedor realiza un reintento.
             */
            var documentoPorIdempotencia =
                await _context.DocumentoProveedorRecibido
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        x =>
                            x.IdempotencyKey ==
                            idempotencyKey,
                        cancellationToken
                    );

            if (documentoPorIdempotencia is not null)
            {
                return Conflict(new
                {
                    mensaje =
                        "La transmisión ya fue recibida.",

                    documentoProveedorRecibidoId =
                        documentoPorIdempotencia
                            .DocumentoProveedorRecibidoId,

                    estadoProcesamiento =
                        documentoPorIdempotencia
                            .EstadoProcesamiento
                            .ToString(),

                    idempotencyKey =
                        documentoPorIdempotencia
                            .IdempotencyKey
                });
            }

            var hash = CalcularSha256(
                contenidoXml
            );

            /*
             * Evita guardar el mismo contenido XML con
             * otra clave de idempotencia.
             */
            var documentoPorHash =
                await _context.DocumentoProveedorRecibido
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        x => x.HashSha256 == hash,
                        cancellationToken
                    );

            if (documentoPorHash is not null)
            {
                return Conflict(new
                {
                    mensaje =
                        "El mismo XML ya fue recibido.",

                    documentoProveedorRecibidoId =
                        documentoPorHash
                            .DocumentoProveedorRecibidoId,

                    estadoProcesamiento =
                        documentoPorHash
                            .EstadoProcesamiento
                            .ToString(),

                    hashSha256 =
                        documentoPorHash.HashSha256
                });
            }

            /*
             * El lector valida la estructura XML, impide DTD
             * y extrae la información de la factura.
             */
            FacturaXmlExtraida factura;

            try
            {
                await using var streamXml =
                    new MemoryStream(
                        Encoding.UTF8.GetBytes(
                            contenidoXml
                        )
                    );

                factura = await _lectorXml.LeerAsync(
                    streamXml,
                    cancellationToken
                );
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new
                {
                    mensaje = ex.Message
                });
            }

            /*
             * Identificación real del proveedor por RUC.
             */
            var proveedor = await _context.Proveedor
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x =>
                        x.Ruc == factura.RucEmisor &&
                        x.Habilitado,
                    cancellationToken
                );

            /*
             * Obtiene los productos reales usando el SKU
             * indicado en cada detalle del XML.
             */
            var codigosProducto = factura.Detalles
                .Select(x => x.CodigoProducto)
                .Where(x =>
                    !string.IsNullOrWhiteSpace(x)
                )
                .Distinct()
                .ToList();

            var productosEncontrados =
                await _context.Producto
                    .AsNoTracking()
                    .Where(x =>
                        codigosProducto.Contains(x.SKU) &&
                        x.Habilitado
                    )
                    .Select(x => new
                    {
                        ProductoId = x.Id,
                        x.SKU,
                        x.Nombre
                    })
                    .ToListAsync(cancellationToken);

            var hayProductosNoIdentificados =
                factura.Detalles.Any(detalle =>
                    !productosEncontrados.Any(
                        producto =>
                            producto.SKU ==
                            detalle.CodigoProducto
                    )
                );

            var ahoraUtc = DateTime.UtcNow;

            var estadoProcesamiento =
                DeterminarEstadoProcesamiento(
                    proveedor is not null,
                    hayProductosNoIdentificados
                );

            var mensajeError =
                CrearMensajeError(
                    proveedor is not null,
                    factura.RucEmisor,
                    hayProductosNoIdentificados
                );

            var documento =
                new DocumentoProveedorRecibido
                {
                    ProveedorId =
                        proveedor?.ProveedorId,

                    ComprobanteProveedorId = null,

                    FechaRecepcionUtc = ahoraUtc,

                    CanalRecepcion =
                        CanalRecepcionDocumento.ApiProveedor,

                    NombreArchivoOriginal =
                        nombreArchivo,

                    NombreArchivoAlmacenado = null,

                    RutaAlmacenamientoXml = null,

                    RutaAlmacenamientoPdf = null,

                    RutaAlmacenamientoCdr = null,

                    ContenidoXml = contenidoXml,

                    TipoContenido =
                        "application/xml",

                    TamanoBytes =
                        tamanoBytes,

                    HashSha256 =
                        hash,

                    EstadoProcesamiento =
                        estadoProcesamiento,

                    MensajeError =
                        mensajeError,

                    IdempotencyKey =
                        idempotencyKey,

                    IdentificadorExterno = null,

                    FechaInicioProcesamientoUtc =
                        ahoraUtc,

                    FechaFinProcesamientoUtc =
                        DateTime.UtcNow,

                    NumeroIntentosProcesamiento = 1,

                    RecibidoPorUsuarioId = null,

                    FechaCreacion =
                        ahoraUtc,

                    FechaModificacion =
                        DateTime.UtcNow
                };

            _context.DocumentoProveedorRecibido.Add(
                documento
            );

            try
            {
                await _context.SaveChangesAsync(
                    cancellationToken
                );
            }
            catch (DbUpdateException)
            {
                /*
                 * Protege también contra solicitudes simultáneas
                 * que intenten insertar el mismo hash o clave.
                 */
                return Conflict(new
                {
                    mensaje =
                        "El documento ya fue registrado " +
                        "por otra solicitud."
                });
            }

            var detallesRespuesta = factura.Detalles
                .Select(detalle =>
                {
                    var producto =
                        productosEncontrados
                            .FirstOrDefault(
                                x =>
                                    x.SKU ==
                                    detalle.CodigoProducto
                            );

                    return new
                    {
                        productoId =
                            producto?.ProductoId,

                        sku =
                            detalle.CodigoProducto,

                        producto =
                            producto?.Nombre
                            ?? detalle.Descripcion,

                        descripcionXml =
                            detalle.Descripcion,

                        productoEncontrado =
                            producto is not null,

                        cantidad =
                            detalle.Cantidad,

                        precioUnitario =
                            detalle.PrecioUnitario,

                        importeTotal =
                            detalle.ImporteTotal
                    };
                })
                .ToList();

            return Accepted(new
            {
                documentoProveedorRecibidoId =
                    documento
                        .DocumentoProveedorRecibidoId,

                estadoProcesamiento =
                    documento.EstadoProcesamiento
                        .ToString(),

                fechaRecepcionUtc =
                    documento.FechaRecepcionUtc,

                nombreArchivo =
                    documento.NombreArchivoOriginal,

                tamanoBytes =
                    documento.TamanoBytes,

                proveedor = proveedor is null
                    ? null
                    : new
                    {
                        proveedor.ProveedorId,
                        proveedor.Ruc,
                        proveedor.RazonSocial,
                        proveedor.NombreComercial
                    },

                comprobante = new
                {
                    factura.TipoComprobanteCodigo,
                    factura.Serie,
                    factura.Numero,
                    factura.FechaEmision,
                    factura.MonedaCodigo,
                    factura.NumeroOrdenCompra,
                    factura.NumeroRecepcion,
                    factura.Subtotal,
                    factura.Impuesto,
                    factura.ImporteTotal
                },

                detalles =
                    detallesRespuesta,

                hashSha256 =
                    documento.HashSha256,

                idempotencyKey =
                    documento.IdempotencyKey,

                canalRecepcion =
                    documento.CanalRecepcion
                        .ToString(),

                mensaje = CrearMensajeRespuesta(
                    proveedor is not null,
                    hayProductosNoIdentificados,
                    documento.MensajeError
                )
            });
        }

        // =====================================================
        // GET: LISTAR DOCUMENTOS RECIBIDOS
        // =====================================================

        [HttpGet]
        public async Task<IActionResult> Listar(
            CancellationToken cancellationToken)
        {
            var documentos =
                await _context.DocumentoProveedorRecibido
                    .AsNoTracking()
                    .OrderByDescending(
                        x => x.FechaRecepcionUtc
                    )
                    .Select(x => new
                    {
                        x.DocumentoProveedorRecibidoId,

                        x.ProveedorId,

                        proveedorRuc =
                            x.Proveedor != null
                                ? x.Proveedor.Ruc
                                : null,

                        proveedorNombre =
                            x.Proveedor != null
                                ? x.Proveedor.RazonSocial
                                : null,

                        x.ComprobanteProveedorId,

                        x.FechaRecepcionUtc,

                        x.NombreArchivoOriginal,

                        x.TamanoBytes,

                        EstadoProcesamiento =
                            x.EstadoProcesamiento
                                .ToString(),

                        CanalRecepcion =
                            x.CanalRecepcion
                                .ToString(),

                        x.IdempotencyKey,

                        x.MensajeError
                    })
                    .ToListAsync(cancellationToken);

            return Ok(documentos);
        }

        // =====================================================
        // GET: DETALLE DEL DOCUMENTO RECIBIDO
        // =====================================================

        [HttpGet("{id:long}")]
        public async Task<IActionResult> ObtenerPorId(
            long id,
            CancellationToken cancellationToken)
        {
            var documento =
                await _context.DocumentoProveedorRecibido
                    .AsNoTracking()
                    .Include(x => x.Proveedor)
                    .FirstOrDefaultAsync(
                        x =>
                            x.DocumentoProveedorRecibidoId ==
                            id,
                        cancellationToken
                    );

            if (documento is null)
            {
                return NotFound(new
                {
                    mensaje =
                        "El documento recibido no existe."
                });
            }

            FacturaXmlExtraida factura;

            try
            {
                await using var streamXml =
                    new MemoryStream(
                        Encoding.UTF8.GetBytes(
                            documento.ContenidoXml
                        )
                    );

                factura = await _lectorXml.LeerAsync(
                    streamXml,
                    cancellationToken
                );
            }
            catch (InvalidOperationException ex)
            {
                return UnprocessableEntity(new
                {
                    mensaje =
                        "No fue posible interpretar " +
                        "el XML almacenado.",

                    detalle =
                        ex.Message
                });
            }

            var codigosProducto = factura.Detalles
                .Select(x => x.CodigoProducto)
                .Distinct()
                .ToList();

            var productos =
                await _context.Producto
                    .AsNoTracking()
                    .Where(x =>
                        codigosProducto.Contains(x.SKU)
                    )
                    .Select(x => new
                    {
                        ProductoId = x.Id,
                        x.SKU,
                        x.Nombre
                    })
                    .ToListAsync(cancellationToken);

            var detalles = factura.Detalles
                .Select(detalle =>
                {
                    var producto = productos
                        .FirstOrDefault(
                            x =>
                                x.SKU ==
                                detalle.CodigoProducto
                        );

                    return new
                    {
                        productoId =
                            producto?.ProductoId,

                        sku =
                            detalle.CodigoProducto,

                        producto =
                            producto?.Nombre
                            ?? detalle.Descripcion,

                        descripcionXml =
                            detalle.Descripcion,

                        productoEncontrado =
                            producto is not null,

                        cantidad =
                            detalle.Cantidad,

                        precioUnitario =
                            detalle.PrecioUnitario,

                        importeTotal =
                            detalle.ImporteTotal
                    };
                })
                .ToList();

            return Ok(new
            {
                documento.DocumentoProveedorRecibidoId,

                documento.ProveedorId,

                documento.ComprobanteProveedorId,

                documento.FechaRecepcionUtc,

                documento.NombreArchivoOriginal,

                documento.TamanoBytes,

                estadoProcesamiento =
                    documento.EstadoProcesamiento
                        .ToString(),

                canalRecepcion =
                    documento.CanalRecepcion
                        .ToString(),

                documento.HashSha256,

                documento.IdempotencyKey,

                documento.MensajeError,

                proveedor =
                    documento.Proveedor is null
                        ? null
                        : new
                        {
                            documento.Proveedor
                                .ProveedorId,

                            documento.Proveedor.Ruc,

                            documento.Proveedor
                                .RazonSocial,

                            documento.Proveedor
                                .NombreComercial
                        },

                comprobante = new
                {
                    factura.TipoComprobanteCodigo,
                    factura.Serie,
                    factura.Numero,
                    factura.FechaEmision,
                    factura.MonedaCodigo,
                    factura.NumeroOrdenCompra,
                    factura.NumeroRecepcion,
                    factura.Subtotal,
                    factura.Impuesto,
                    factura.ImporteTotal
                },

                detalles
            });
        }

        // =====================================================
        // VALIDACIONES PRIVADAS
        // =====================================================

        private static string? ValidarSolicitud(
            RecibirFacturaXmlDto dto)
        {
            if (dto is null)
            {
                return "La solicitud es obligatoria.";
            }

            if (string.IsNullOrWhiteSpace(
                dto.NombreArchivo))
            {
                return "El nombre del archivo es obligatorio.";
            }

            var extension = Path.GetExtension(
                dto.NombreArchivo
            );

            if (!string.Equals(
                extension,
                ".xml",
                StringComparison.OrdinalIgnoreCase))
            {
                return "Solo se permiten archivos XML.";
            }

            if (string.IsNullOrWhiteSpace(
                dto.IdempotencyKey))
            {
                return "La clave de idempotencia es obligatoria.";
            }

            if (dto.IdempotencyKey.Trim().Length > 150)
            {
                return "La clave de idempotencia supera " +
                       "los 150 caracteres.";
            }

            if (string.IsNullOrWhiteSpace(
                dto.ContenidoXml))
            {
                return "El contenido XML es obligatorio.";
            }

            return null;
        }

        private static string CalcularSha256(
            string contenido)
        {
            var bytes =
                Encoding.UTF8.GetBytes(contenido);

            var hash =
                SHA256.HashData(bytes);

            return Convert
                .ToHexString(hash)
                .ToLowerInvariant();
        }

        private static EstadoProcesamientoDocumento
            DeterminarEstadoProcesamiento(
                bool proveedorEncontrado,
                bool hayProductosNoIdentificados)
        {
            if (!proveedorEncontrado)
            {
                return EstadoProcesamientoDocumento
                    .ProveedorNoIdentificado;
            }

            /*
             * Aunque exista algún producto todavía no identificado,
             * el documento puede pasar a asociación para revisión.
             */
            return EstadoProcesamientoDocumento
                .PendienteAsociacion;
        }

        private static string? CrearMensajeError(
            bool proveedorEncontrado,
            string rucEmisor,
            bool hayProductosNoIdentificados)
        {
            if (!proveedorEncontrado)
            {
                return
                    $"No existe un proveedor habilitado " +
                    $"con RUC {rucEmisor}.";
            }

            if (hayProductosNoIdentificados)
            {
                return
                    "Uno o más productos del XML no fueron " +
                    "identificados mediante su SKU.";
            }

            return null;
        }

        private static string CrearMensajeRespuesta(
            bool proveedorEncontrado,
            bool hayProductosNoIdentificados,
            string? mensajeError)
        {
            if (!proveedorEncontrado)
            {
                return mensajeError
                    ?? "El proveedor no fue identificado.";
            }

            if (hayProductosNoIdentificados)
            {
                return
                    "Factura recibida e identificado el proveedor, " +
                    "pero existen productos pendientes de revisión.";
            }

            return
                "Factura recibida, interpretada e identificada " +
                "correctamente.";
        }
    }
}
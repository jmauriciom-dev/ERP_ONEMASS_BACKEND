using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Recepciones;
using ERP_ONEMASS_BACKEND.Models.DTOs.Integraciones;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Services.Comprobantes;
using ERP_ONEMASS_BACKEND.Servicios.Comprobantes;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.AspNetCore.Authorization;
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

        private const string RolesOperacionIngreso =
            "ANALISTA_CXP,OPERADOR_RECEPCION," + RolesErp.AccesoGeneralPruebas;

        private const string RolesLecturaIngreso =
            "ANALISTA_CXP,OPERADOR_RECEPCION,CONTADOR,CONTADOR_GENERAL," +
            RolesErp.Auditor + "," + RolesErp.Gerencia + "," + RolesErp.AccesoGeneralPruebas;

        private readonly ApplicationDbContext _context;

        private readonly LectorFacturaXmlService
            _lectorXml;

        private readonly ISucursalScopeService? _sucursalScope;

        private readonly IIngresoFacturaProveedorService? _ingresoService;

        private readonly DARecepcion? _daRecepcion;

        private readonly IHostEnvironment? _environment;

        public FacturasProveedorIntegracionController(
            ApplicationDbContext context,
            LectorFacturaXmlService lectorXml,
            ISucursalScopeService? sucursalScope = null,
            IIngresoFacturaProveedorService? ingresoService = null,
            DARecepcion? daRecepcion = null,
            IHostEnvironment? environment = null)
        {
            _context = context;
            _lectorXml = lectorXml;
            _sucursalScope = sucursalScope;
            _ingresoService = ingresoService;
            _daRecepcion = daRecepcion;
            _environment = environment;
        }

        private int? UsuarioActualId =>
            int.TryParse(User?.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
                ? id
                : null;

        private int ExigirUsuarioAutenticadoId()
            => UsuarioActualId
                ?? throw new UnauthorizedAccessException("Usuario no autenticado.");

        // =====================================================
        // RECEPCIONES CONFIRMADAS PENDIENTES DE FACTURACIÓN
        // =====================================================

        [HttpGet("recepciones-pendientes")]
        [Authorize(Roles = RolesLecturaIngreso)]
        public async Task<IActionResult> ListarRecepcionesPendientesFacturacion(
            [FromQuery] int? sucursalId = null,
            [FromQuery] int? proveedorId = null,
            [FromQuery] long? ordenCompraId = null,
            [FromQuery] string? monedaCodigo = null,
            CancellationToken cancellationToken = default)
        {
            var daRec = _daRecepcion
                ?? (_sucursalScope is not null ? new DARecepcion(_context, _sucursalScope) : null);

            if (daRec is null)
                return StatusCode(StatusCodes.Status500InternalServerError, new { mensaje = "Servicio de recepciones no disponible." });

            try
            {
                var lista = await daRec.ListarPendientesFacturacionAsync(
                    sucursalId,
                    proveedorId,
                    ordenCompraId,
                    monedaCodigo,
                    cancellationToken);

                return Ok(lista);
            }
            catch (AlcanceSucursalException ex)
            {
                return ex.MapearErrorHttp();
            }
        }

        // =====================================================
        // CANAL 1 (PRINCIPAL): SIMULAR DESDE XML (multipart/form-data)
        // =====================================================

        [HttpPost("xml/simular")]
        [Consumes("multipart/form-data")]
        [Authorize(Roles = RolesOperacionIngreso)]
        public async Task<IActionResult> SimularXml(
            [FromForm] IFormFile? archivoXml,
            [FromForm] IFormFile? archivoCdr = null,
            [FromForm] SimularXmlFormularioMetadata? metadata = null,
            CancellationToken cancellationToken = default)
        {
            if (_ingresoService is null)
                return StatusCode(StatusCodes.Status500InternalServerError, new { mensaje = "Motor de ingreso de facturas no configurado." });

            try
            {
                var usuarioId = ExigirUsuarioAutenticadoId();
                var res = await _ingresoService.SimularDesdeXmlAsync(
                    archivoXml,
                    archivoCdr,
                    metadata,
                    usuarioId,
                    cancellationToken);

                return Ok(res);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(new { mensaje = ex.Message });
            }
            catch (AlcanceSucursalException ex)
            {
                return ex.MapearErrorHttp();
            }
            catch (IngresoFacturaProveedorException ex)
            {
                return StatusCode(ex.StatusCode, new { codigoError = ex.CodigoError, mensaje = ex.Message, detalle = ex.DetalleExtra });
            }
        }

        // =====================================================
        // CANAL 2 (SOLO DEV/TESTING): SIMULAR DESDE DTO JSON
        // =====================================================

        [HttpPost("simulador/simular")]
        [Authorize(Roles = RolesErp.AccesoGeneralPruebas)]
        public async Task<IActionResult> SimularJson(
            [FromBody] SimularFacturaDualDto? dto,
            CancellationToken cancellationToken = default)
        {
            if (_environment is not null && !_environment.IsDevelopment() && !_environment.IsEnvironment("Testing"))
            {
                return StatusCode(StatusCodes.Status403Forbidden, new
                {
                    codigoError = "SIMULADOR_BLOQUEADO_ENTORNO",
                    mensaje = "El canal simulador solo está disponible en entornos Development o Testing."
                });
            }

            if (_ingresoService is null)
                return StatusCode(StatusCodes.Status500InternalServerError, new { mensaje = "Motor de ingreso de facturas no configurado." });

            try
            {
                var usuarioId = ExigirUsuarioAutenticadoId();
                var res = await _ingresoService.SimularDesdeJsonAsync(
                    dto,
                    usuarioId,
                    User,
                    cancellationToken);

                return Ok(res);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(new { mensaje = ex.Message });
            }
            catch (AlcanceSucursalException ex)
            {
                return ex.MapearErrorHttp();
            }
            catch (IngresoFacturaProveedorException ex)
            {
                return StatusCode(ex.StatusCode, new { codigoError = ex.CodigoError, mensaje = ex.Message, detalle = ex.DetalleExtra });
            }
        }

        // =====================================================
        // PASO 2 COMPARTIDO: CONFIRMAR SIMULACIÓN VIGENTE
        // =====================================================

        [HttpPost("simulaciones/{simulacionId:guid}/confirmar")]
        [Authorize(Roles = RolesOperacionIngreso)]
        public async Task<IActionResult> ConfirmarSimulacion(
            Guid simulacionId,
            [FromBody] ConfirmarSimulacionFacturaDto? dto,
            CancellationToken cancellationToken = default)
        {
            if (_ingresoService is null)
                return StatusCode(StatusCodes.Status500InternalServerError, new { mensaje = "Motor de ingreso de facturas no configurado." });

            try
            {
                var usuarioId = ExigirUsuarioAutenticadoId();
                var res = await _ingresoService.ConfirmarSimulacionAsync(
                    simulacionId,
                    dto,
                    usuarioId,
                    User,
                    cancellationToken);

                return res.EsIdempotente
                    ? Ok(res)
                    : StatusCode(StatusCodes.Status201Created, res);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(new { mensaje = ex.Message });
            }
            catch (AlcanceSucursalException ex)
            {
                return ex.MapearErrorHttp();
            }
            catch (IngresoFacturaProveedorException ex)
            {
                return StatusCode(ex.StatusCode, new { codigoError = ex.CodigoError, mensaje = ex.Message, detalle = ex.DetalleExtra });
            }
        }

        // =====================================================
        // ADJUNTAR CDR POR SEPARADO
        // =====================================================

        [HttpPost("{id:long}/cdr")]
        [Consumes("multipart/form-data")]
        [Authorize(Roles = RolesOperacionIngreso)]
        public async Task<IActionResult> AdjuntarCdr(
            long id,
            [FromForm] IFormFile? archivoCdr,
            CancellationToken cancellationToken = default)
        {
            if (_ingresoService is null)
                return StatusCode(StatusCodes.Status500InternalServerError, new { mensaje = "Motor de ingreso de facturas no configurado." });

            try
            {
                var usuarioId = ExigirUsuarioAutenticadoId();
                var res = await _ingresoService.AdjuntarCdrAsync(
                    id,
                    archivoCdr,
                    usuarioId,
                    cancellationToken);

                return Ok(res);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(new { mensaje = ex.Message });
            }
            catch (AlcanceSucursalException ex)
            {
                return ex.MapearErrorHttp();
            }
            catch (IngresoFacturaProveedorException ex)
            {
                return StatusCode(ex.StatusCode, new { codigoError = ex.CodigoError, mensaje = ex.Message, detalle = ex.DetalleExtra });
            }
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
            [FromQuery] int? sucursalId = null,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var query = _context.DocumentoProveedorRecibido.AsNoTracking();

                if (_sucursalScope is not null && User?.Identity?.IsAuthenticated == true)
                {
                    if (sucursalId.HasValue)
                    {
                        await _sucursalScope.ValidarConsultaSucursalAsync(sucursalId.Value, cancellationToken);
                        query = query.Where(x =>
                            x.ComprobanteProveedor != null &&
                            ((x.ComprobanteProveedor.Recepcion != null && x.ComprobanteProveedor.Recepcion.SucursalId == sucursalId.Value) ||
                             (x.ComprobanteProveedor.Recepcion == null && x.ComprobanteProveedor.OrdenCompra != null && x.ComprobanteProveedor.OrdenCompra.SucursalId == sucursalId.Value)));
                    }
                    else
                    {
                        var alcance = await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
                        if (!alcance.AlcanceGlobalConsulta)
                        {
                            var permitidas = alcance.SucursalesConsultaIds;
                            query = query.Where(x =>
                                x.ComprobanteProveedor != null &&
                                ((x.ComprobanteProveedor.Recepcion != null && x.ComprobanteProveedor.Recepcion.SucursalId.HasValue && permitidas.Contains(x.ComprobanteProveedor.Recepcion.SucursalId.Value)) ||
                                 (x.ComprobanteProveedor.Recepcion == null && x.ComprobanteProveedor.OrdenCompra != null && x.ComprobanteProveedor.OrdenCompra.SucursalId.HasValue && permitidas.Contains(x.ComprobanteProveedor.OrdenCompra.SucursalId.Value))));
                        }
                    }
                }
                else if (sucursalId.HasValue)
                {
                    query = query.Where(x =>
                        x.ComprobanteProveedor != null &&
                        ((x.ComprobanteProveedor.Recepcion != null && x.ComprobanteProveedor.Recepcion.SucursalId == sucursalId.Value) ||
                         (x.ComprobanteProveedor.Recepcion == null && x.ComprobanteProveedor.OrdenCompra != null && x.ComprobanteProveedor.OrdenCompra.SucursalId == sucursalId.Value)));
                }

                var documentos =
                    await query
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
            catch (AlcanceSucursalException ex)
            {
                return ex.MapearErrorHttp();
            }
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

            if (_sucursalScope is not null && User?.Identity?.IsAuthenticated == true)
            {
                try
                {
                    if (documento.ComprobanteProveedorId.HasValue)
                    {
                        var compSucursalId = await _context.ComprobanteProveedor
                            .AsNoTracking()
                            .Where(c => c.ComprobanteProveedorId == documento.ComprobanteProveedorId.Value)
                            .Select(c => c.Recepcion != null
                                ? c.Recepcion.SucursalId
                                : (c.OrdenCompra != null ? c.OrdenCompra.SucursalId : (int?)null))
                            .FirstOrDefaultAsync(cancellationToken);

                        if (compSucursalId.HasValue)
                            await _sucursalScope.ValidarConsultaSucursalAsync(compSucursalId.Value, cancellationToken);
                        else if (!(await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken)).AlcanceGlobalConsulta)
                            throw new AlcanceSucursalException(TipoErrorAlcanceSucursal.AccesoDenegado, "No tiene alcance sobre este documento.");
                    }
                }
                catch (AlcanceSucursalException ex)
                {
                    return ex.MapearErrorHttp();
                }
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

                documento.ContieneFirmaDigital,

                documento.EstadoFirmaDigital,

                firmaDigitalVerificadaCriptograficamente = false,

                documento.NombreArchivoCdr,

                documento.HashSha256Cdr,

                documento.CodigoRespuestaCdr,

                documento.DescripcionRespuestaCdr,

                documento.EstadoSunatCdr,

                firmaCdrVerificadaCriptograficamente = false,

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

        [HttpPost("{id:long}/confirmar")]
        public async Task<IActionResult> Confirmar(
    long id,
    CancellationToken cancellationToken)
        {
            var strategy = _context.Database.CreateExecutionStrategy();
            object resultado;

            static InvalidOperationException CrearErrorHttp(
                int statusCode,
                string mensaje,
                object respuesta)
            {
                var exception = new InvalidOperationException(mensaje);
                exception.Data["StatusCode"] = statusCode;
                exception.Data["Respuesta"] = respuesta;
                return exception;
            }

            try
            {
                resultado = await strategy.ExecuteAsync<object>(async () =>
                {
                    _context.ChangeTracker.Clear();

                    await using var transaccion =
                        await _context.Database
                            .BeginTransactionAsync(cancellationToken);

                    try
                    {
            var documento =
                await _context.DocumentoProveedorRecibido
                    .FirstOrDefaultAsync(
                        x =>
                            x.DocumentoProveedorRecibidoId == id,
                        cancellationToken
                    );

            if (documento is null)
            {
                throw CrearErrorHttp(
                    StatusCodes.Status404NotFound,
                    "El documento recibido no existe.",
                    new
                {
                    mensaje = "El documento recibido no existe."
                    });
            }

            if (documento.ComprobanteProveedorId.HasValue)
            {
                throw CrearErrorHttp(
                    StatusCodes.Status409Conflict,
                    "La factura ya fue confirmada anteriormente.",
                    new
                {
                    mensaje =
                        "La factura ya fue confirmada anteriormente.",
                    comprobanteProveedorId =
                        documento.ComprobanteProveedorId
                    });
            }

            if (documento.EstadoProcesamiento !=
                EstadoProcesamientoDocumento.PendienteAsociacion)
            {
                throw new InvalidOperationException(
                    "La factura no está pendiente de asociación."
                );
            }

            FacturaXmlExtraida factura;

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

            var proveedor =
                await _context.Proveedor
                    .FirstOrDefaultAsync(
                        x =>
                            x.Ruc == factura.RucEmisor &&
                            x.Habilitado,
                        cancellationToken
                    );

            if (proveedor is null)
            {
                throw new InvalidOperationException(
                    $"No existe un proveedor habilitado con RUC {factura.RucEmisor}."
                );
            }

            var ordenCompra =
                await _context.OrdenCompra
                    .FirstOrDefaultAsync(
                        x =>
                            x.Numero ==
                            factura.NumeroOrdenCompra &&
                            x.ProveedorId ==
                            proveedor.ProveedorId,
                        cancellationToken
                    );

            if (ordenCompra is null)
            {
                throw new InvalidOperationException(
                    "La orden de compra indicada en el XML no existe o no pertenece al proveedor."
                );
            }

            var recepcion =
                await _context.Recepcion
                    .FirstOrDefaultAsync(
                        x =>
                            x.Numero ==
                            factura.NumeroRecepcion &&
                            x.OrdenCompraId ==
                            ordenCompra.Id &&
                            x.ProveedorId ==
                            proveedor.ProveedorId,
                        cancellationToken
                    );

            if (recepcion is null)
            {
                throw new InvalidOperationException(
                    "La recepción indicada no corresponde a la orden y al proveedor."
                );
            }

            if (_sucursalScope is not null && User?.Identity?.IsAuthenticated == true)
            {
                var sucursalDoc = recepcion.SucursalId ?? ordenCompra.SucursalId;
                if (sucursalDoc.HasValue)
                    await _sucursalScope.ValidarOperacionSucursalAsync(sucursalDoc.Value, cancellationToken);
                else if (!(await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken)).AlcanceGlobalOperacion)
                    throw new AlcanceSucursalException(TipoErrorAlcanceSucursal.AccesoDenegado, "No tiene alcance operativo sobre este documento.");
            }

            var tipoComprobanteExiste =
                await _context.TipoComprobante
                    .AnyAsync(
                        x =>
                            x.TipoComprobanteCodigo ==
                            factura.TipoComprobanteCodigo &&
                            x.Habilitado,
                        cancellationToken
                    );

            if (!tipoComprobanteExiste)
            {
                throw new InvalidOperationException(
                    "El tipo de comprobante no está habilitado."
                );
            }

            var monedaExiste =
                await _context.Moneda
                    .AnyAsync(
                        x =>
                            x.MonedaCodigo ==
                            factura.MonedaCodigo,
                        cancellationToken
                    );

            if (!monedaExiste)
            {
                throw new InvalidOperationException(
                    "La moneda del XML no está registrada."
                );
            }

            var comprobanteDuplicado =
                await _context.ComprobanteProveedor
                    .AnyAsync(
                        x =>
                            x.ProveedorId ==
                            proveedor.ProveedorId &&
                            x.TipoComprobanteCodigo ==
                            factura.TipoComprobanteCodigo &&
                            x.Serie ==
                            factura.Serie &&
                            x.Numero ==
                            factura.Numero,
                        cancellationToken
                    );

            if (comprobanteDuplicado)
            {
                throw CrearErrorHttp(
                    StatusCodes.Status409Conflict,
                    "El comprobante ya está registrado.",
                    new { mensaje = "El comprobante ya está registrado." }
                );
            }

            var detallesNuevos =
                new List<ComprobanteProveedorDetalle>();

            var numeroLinea = 1;

            foreach (var detalleXml in factura.Detalles)
            {
                var producto =
                    await _context.Producto
                        .FirstOrDefaultAsync(
                            x =>
                                x.SKU ==
                                detalleXml.CodigoProducto &&
                                x.Habilitado,
                            cancellationToken
                        );

                if (producto is null)
                {
                    throw new InvalidOperationException(
                        $"No existe el producto {detalleXml.CodigoProducto}."
                    );
                }

                var ordenDetalle =
                    await _context.OrdenCompraDetalle
                        .FirstOrDefaultAsync(
                            x =>
                                x.OrdenCompraId ==
                                ordenCompra.Id &&
                                x.ProductoId ==
                                producto.Id,
                            cancellationToken
                        );

                if (ordenDetalle is null)
                {
                    throw new InvalidOperationException(
                        $"El producto {producto.SKU} no pertenece a la orden."
                    );
                }

                var recepcionDetalle =
                    await _context.RecepcionDetalle
                        .FirstOrDefaultAsync(
                            x =>
                                x.RecepcionId ==
                                recepcion.Id &&
                                x.OrdenCompraDetalleId ==
                                ordenDetalle.Id,
                            cancellationToken
                        );

                if (recepcionDetalle is null)
                {
                    throw new InvalidOperationException(
                        $"El producto {producto.SKU} no figura en la recepción."
                    );
                }

                var subtotalLinea =
                    Math.Round(
                        detalleXml.ImporteTotal,
                        2
                    );

                var porcentajeImpuesto =
                    factura.Subtotal > 0
                        ? Math.Round(
                            factura.Impuesto /
                            factura.Subtotal * 100m,
                            4
                        )
                        : 0m;

                var impuestoLinea =
                    Math.Round(
                        subtotalLinea *
                        porcentajeImpuesto / 100m,
                        2
                    );

                detallesNuevos.Add(
                    new ComprobanteProveedorDetalle
                    {
                        NumeroLinea = numeroLinea,
                        ProductoId = producto.Id,
                        OrdenCompraDetalleId =
                            ordenDetalle.Id,
                        RecepcionDetalleId =
                            recepcionDetalle.Id,
                        CodigoProductoProveedor =
                            detalleXml.CodigoProducto,
                        Descripcion =
                            detalleXml.Descripcion,
                        Cantidad =
                            detalleXml.Cantidad,
                        PrecioUnitario =
                            detalleXml.PrecioUnitario,
                        Subtotal =
                            subtotalLinea,
                        PorcentajeImpuesto =
                            porcentajeImpuesto,
                        ImporteImpuesto =
                            impuestoLinea,
                        ImporteTotal =
                            subtotalLinea + impuestoLinea
                    }
                );

                numeroLinea++;
            }

                var ahoraUtc = DateTime.UtcNow;

                var comprobante =
                    new ComprobanteProveedor
                    {
                        ProveedorId =
                            proveedor.ProveedorId,
                        TipoComprobanteCodigo =
                            factura.TipoComprobanteCodigo,
                        Serie =
                            factura.Serie,
                        Numero =
                            factura.Numero,
                        FechaEmision =
                            factura.FechaEmision,
                        FechaRecepcionDocumento =
                            documento.FechaRecepcionUtc,
                        MonedaCodigo =
                            factura.MonedaCodigo,
                        Subtotal =
                            factura.Subtotal,
                        Impuesto =
                            factura.Impuesto,
                        ImporteTotal =
                            factura.ImporteTotal,
                        OrdenCompraId =
                            ordenCompra.Id,
                        RecepcionId =
                            recepcion.Id,
                        FechaCreacion =
                            ahoraUtc,
                        Habilitado =
                            true,
                        Detalles =
                            detallesNuevos
                    };

                _context.ComprobanteProveedor.Add(
                    comprobante
                );

                await _context.SaveChangesAsync(
                    cancellationToken
                );

                var validacion =
                    new ValidacionDocumentaria
                    {
                        ComprobanteProveedorId =
                            comprobante.ComprobanteProveedorId,
                        FechaValidacion =
                            DateTimeOffset.UtcNow,
                        ExpedienteCompleto =
                            true,
                        ProveedorValido =
                            true,
                        ComprobanteValido =
                            true,
                        ComprobanteDuplicado =
                            false,
                        DocumentosCoincidentes =
                            false,
                        ResultadoCodigo =
                            "PENDIENTE",
                        ObservacionGeneral =
                            "Comprobante asociado. Pendiente " +
                            "de validación de tres vías.",
                        FechaCreacion =
                            ahoraUtc,
                        Habilitado =
                            true
                    };

                _context.ValidacionDocumentaria.Add(
                    validacion
                );

                documento.ProveedorId =
                    proveedor.ProveedorId;
                documento.ComprobanteProveedorId =
                    comprobante.ComprobanteProveedorId;
                documento.EstadoProcesamiento =
                    EstadoProcesamientoDocumento.Procesado;
                documento.FechaModificacion =
                    ahoraUtc;
                documento.MensajeError =
                    null;

                await _context.SaveChangesAsync(
                    cancellationToken
                );

                await transaccion.CommitAsync(
                    cancellationToken
                );

                return new
                {
                    mensaje =
                        "Factura asociada y enviada " +
                        "a validación correctamente.",
                    documentoProveedorRecibidoId =
                        documento.DocumentoProveedorRecibidoId,
                    comprobanteProveedorId =
                        comprobante.ComprobanteProveedorId,
                    validacionDocumentariaId =
                        validacion.ValidacionDocumentariaId,
                    estadoDocumento =
                        documento.EstadoProcesamiento.ToString(),
                    resultadoValidacion =
                        validacion.ResultadoCodigo
                };
            }
                    catch
                    {
                        await transaccion.RollbackAsync(cancellationToken);
                        throw;
                    }
                });

                return Ok(resultado);
            }
            catch (AlcanceSucursalException ex)
            {
                return ex.MapearErrorHttp();
            }
            catch (InvalidOperationException ex)
            {
                if (ex.Data["StatusCode"] is int statusCode &&
                    ex.Data["Respuesta"] is object respuesta)
                {
                    return StatusCode(statusCode, respuesta);
                }

                return BadRequest(new
                {
                    mensaje = ex.Message
                });
            }
            catch (Exception ex)
            {
                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new
                    {
                        mensaje =
                            "No fue posible confirmar la factura.",
                        detalle =
                            ex.InnerException?.Message ??
                            ex.Message
                    }
                );
            }
        }
    }
}
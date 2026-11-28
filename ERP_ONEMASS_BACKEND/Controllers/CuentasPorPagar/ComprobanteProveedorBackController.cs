using System.Security.Claims;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Models.DTOs.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Controllers.CuentasPorPagar
{
    [ApiController]
    [Route("api/comprobantes-proveedor")]
    public class ComprobanteProveedorBackController
        : ControllerBase
    {
        private readonly DAComprobanteProveedor
            _daComprobanteProveedor;

        private const string RolesCuentasPorPagar = "ANALISTA_CXP," + RolesErp.AccesoGeneralPruebas;

        private const string RolesLectura =
            "ANALISTA_CXP,PROGRAMADOR_PAGOS,AUTORIZADOR_PAGOS,EJECUTOR_TESORERIA,CONTADOR,CONTADOR_GENERAL," +
            RolesErp.Auditor + "," + RolesErp.Gerencia + "," + RolesErp.AccesoGeneralPruebas;

        private readonly ApplicationDbContext _context;
        private readonly ISucursalScopeService _sucursalScope;

        private int? UsuarioActualId =>
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
                ? id
                : null;

        public ComprobanteProveedorBackController(
            DAComprobanteProveedor daComprobanteProveedor,
            ApplicationDbContext context,
            ISucursalScopeService sucursalScope)
        {
            _daComprobanteProveedor =
                daComprobanteProveedor;

            _context = context;
            _sucursalScope = sucursalScope;
        }

        // =====================================================
        // GET: LISTAR COMPROBANTES
        // =====================================================

        [HttpGet]
        [Authorize(Roles = RolesLectura)]
        [ProducesResponseType(
            typeof(List<ComprobanteProveedorListaDto>),
            StatusCodes.Status200OK
        )]
        public async Task<IActionResult> Listar([FromQuery] int? sucursalId = null)
        {
            try
            {
                var comprobantes =
                    await _daComprobanteProveedor
                        .ListarAsync(sucursalId);

                return Ok(comprobantes);
            }
            catch (AlcanceSucursalException ex)
            {
                return ex.MapearErrorHttp();
            }
        }

        // =====================================================
        // GET: OBTENER COMPROBANTE POR ID
        // =====================================================

        [HttpGet("{id:long}")]
        [Authorize(Roles = RolesLectura)]
        [ProducesResponseType(
            typeof(ComprobanteProveedorListaDto),
            StatusCodes.Status200OK
        )]
        [ProducesResponseType(
            StatusCodes.Status400BadRequest
        )]
        [ProducesResponseType(
            StatusCodes.Status404NotFound
        )]
        public async Task<IActionResult> Obtener(
            long id)
        {
            if (id <= 0)
            {
                return BadRequest(new
                {
                    mensaje =
                        "El identificador no es válido."
                });
            }

            try
            {
                var comprobante =
                    await _daComprobanteProveedor
                        .ObtenerPorIdAsync(id, lanzarSiFueraDeAlcance: true);

                if (comprobante is null)
                {
                    return NotFound(new
                    {
                        mensaje =
                            "Comprobante no encontrado."
                    });
                }

                return Ok(comprobante);
            }
            catch (AlcanceSucursalException ex)
            {
                return ex.MapearErrorHttp();
            }
        }

        // =====================================================
        // POST: VALIDACIÓN DE TRES VÍAS
        // ORDEN DE COMPRA + RECEPCIÓN + FACTURA
        // =====================================================

        // Derivar el alcance territorial por ComprobanteProveedor -> Recepcion -> SucursalId.
        // Antes del FrontEnd, exigir PuedeConsultar para lectura y PuedeOperar para validar y generar CxP.
        [HttpPost("{id:long}/validar")]
        [Authorize(Roles = RolesCuentasPorPagar)]
        [ProducesResponseType(
            StatusCodes.Status200OK
        )]
        [ProducesResponseType(
            StatusCodes.Status400BadRequest
        )]
        [ProducesResponseType(
            StatusCodes.Status404NotFound
        )]
        public async Task<IActionResult> Validar(
            long id,
            CancellationToken cancellationToken)
        {
            if (id <= 0)
            {
                return BadRequest(new
                {
                    mensaje =
                        "El identificador del comprobante " +
                        "no es válido."
                });
            }

            // =================================================
            // OBTENER COMPROBANTE Y DETALLES
            // =================================================

            var comprobante =
                await _context.ComprobanteProveedor
                    .AsNoTracking()
                    .Include(x => x.Detalles)
                    .FirstOrDefaultAsync(
                        x =>
                            x.ComprobanteProveedorId == id,
                        cancellationToken
                    );

            if (comprobante is null)
            {
                return NotFound(new { mensaje = "El comprobante del proveedor no existe." });
            }

            try { await ValidarAlcanceSucursalOrThrowAsync(id, operar: true, cancellationToken); }
            catch (AlcanceSucursalException ex) { return ex.MapearErrorHttp(); }

            if (!comprobante.OrdenCompraId.HasValue ||
                !comprobante.RecepcionId.HasValue)
            {
                return BadRequest(new
                {
                    mensaje =
                        "El comprobante no tiene una orden " +
                        "de compra y una recepción asociadas."
                });
            }

            if (comprobante.Detalles.Count == 0)
            {
                return BadRequest(new
                {
                    mensaje =
                        "El comprobante no contiene detalles."
                });
            }

            // =================================================
            // OBTENER ORDEN DE COMPRA
            // =================================================

            var ordenCompra =
                await _context.OrdenCompra
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        x =>
                            x.Id ==
                            comprobante.OrdenCompraId.Value,
                        cancellationToken
                    );

            if (ordenCompra is null)
            {
                return BadRequest(new
                {
                    mensaje =
                        "La orden de compra asociada no existe."
                });
            }

            // =================================================
            // OBTENER RECEPCIÓN
            // =================================================

            var recepcion =
                await _context.Recepcion
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        x =>
                            x.Id ==
                            comprobante.RecepcionId.Value,
                        cancellationToken
                    );

            if (recepcion is null)
            {
                return BadRequest(new
                {
                    mensaje =
                        "La recepción asociada no existe."
                });
            }

            // =================================================
            // OBTENER VALIDACIÓN PENDIENTE
            // =================================================

            var validacion =
                await _context.ValidacionDocumentaria
                    .OrderByDescending(
                        x => x.FechaValidacion
                    )
                    .FirstOrDefaultAsync(
                        x =>
                            x.ComprobanteProveedorId == id &&
                            x.ResultadoCodigo == "PENDIENTE",
                        cancellationToken
                    );

            if (validacion is null)
            {
                var validacionAnterior =
                    await _context.ValidacionDocumentaria
                        .AsNoTracking()
                        .OrderByDescending(
                            x => x.FechaValidacion
                        )
                        .FirstOrDefaultAsync(
                            x =>
                                x.ComprobanteProveedorId == id,
                            cancellationToken
                        );

                if (validacionAnterior is not null)
                {
                    return BadRequest(new
                    {
                        mensaje =
                            "El comprobante ya fue validado.",

                        resultadoCodigo =
                            validacionAnterior.ResultadoCodigo,

                        observacionGeneral =
                            validacionAnterior
                                .ObservacionGeneral
                    });
                }

                return BadRequest(new
                {
                    mensaje =
                        "No existe una validación pendiente " +
                        "para este comprobante."
                });
            }

            var observaciones =
                new List<string>();

            // =================================================
            // VALIDACIÓN DE CABECERA
            // =================================================

            var proveedorCoincide =
                ordenCompra.ProveedorId ==
                    comprobante.ProveedorId &&
                recepcion.ProveedorId ==
                    comprobante.ProveedorId;

            if (!proveedorCoincide)
            {
                observaciones.Add(
                    "El proveedor no coincide entre la orden, " +
                    "la recepción y la factura."
                );
            }

            var ordenRecepcionCoinciden =
                recepcion.OrdenCompraId ==
                    ordenCompra.Id;

            if (!ordenRecepcionCoinciden)
            {
                observaciones.Add(
                    "La recepción no pertenece a la orden " +
                    "de compra asociada."
                );
            }

            var monedaCoincide =
                string.Equals(
                    ordenCompra.MonedaCodigo,
                    comprobante.MonedaCodigo,
                    StringComparison.OrdinalIgnoreCase
                );

            if (!monedaCoincide)
            {
                observaciones.Add(
                    "La moneda de la factura no coincide " +
                    "con la moneda de la orden de compra."
                );
            }

            // =================================================
            // CONTROL DE DUPLICIDAD
            // =================================================

            var comprobanteDuplicado =
                await _context.ComprobanteProveedor
                    .AsNoTracking()
                    .AnyAsync(
                        x =>
                            x.ComprobanteProveedorId !=
                                comprobante
                                    .ComprobanteProveedorId &&
                            x.ProveedorId ==
                                comprobante.ProveedorId &&
                            x.TipoComprobanteCodigo ==
                                comprobante
                                    .TipoComprobanteCodigo &&
                            x.Serie ==
                                comprobante.Serie &&
                            x.Numero ==
                                comprobante.Numero,
                        cancellationToken
                    );

            if (comprobanteDuplicado)
            {
                observaciones.Add(
                    "Existe otro comprobante registrado " +
                    "con el mismo proveedor, tipo, serie " +
                    "y número."
                );
            }

            // =================================================
            // VALIDACIÓN DE DETALLES
            // =================================================

            var recepcionesPorId = new Dictionary<long, ERP_ONEMASS_BACKEND.Models.Entidades.Recepcion>
            {
                [recepcion.Id] = recepcion
            };
            var recepcionIdsExtra = comprobante.Detalles
                .Where(d => d.RecepcionDetalleId.HasValue)
                .Select(d => d.RecepcionDetalleId!.Value)
                .Distinct()
                .ToList();

            var detallesRecepcionMap = recepcionIdsExtra.Count == 0
                ? new Dictionary<long, ERP_ONEMASS_BACKEND.Models.Entidades.RecepcionDetalle>()
                : await _context.RecepcionDetalle
                    .AsNoTracking()
                    .Include(rd => rd.Recepcion)
                    .Where(rd => recepcionIdsExtra.Contains(rd.Id))
                    .ToDictionaryAsync(rd => rd.Id, cancellationToken);

            var facturadoOtrosMap = recepcionIdsExtra.Count == 0
                ? new Dictionary<long, decimal>()
                : await _context.ComprobanteProveedorDetalle
                    .AsNoTracking()
                    .Where(d => d.RecepcionDetalleId.HasValue
                        && recepcionIdsExtra.Contains(d.RecepcionDetalleId.Value)
                        && d.ComprobanteProveedorId != comprobante.ComprobanteProveedorId
                        && d.ComprobanteProveedor.Habilitado)
                    .GroupBy(d => d.RecepcionDetalleId!.Value)
                    .Select(g => new { Id = g.Key, Cantidad = g.Sum(x => x.Cantidad) })
                    .ToDictionaryAsync(x => x.Id, x => x.Cantidad, cancellationToken);

            foreach (var detalleFactura
                     in comprobante.Detalles)
            {
                if (!detalleFactura
                    .OrdenCompraDetalleId.HasValue)
                {
                    observaciones.Add(
                        $"La línea " +
                        $"{detalleFactura.NumeroLinea} " +
                        "no tiene un detalle de orden asociado."
                    );

                    continue;
                }

                if (!detalleFactura
                    .RecepcionDetalleId.HasValue)
                {
                    observaciones.Add(
                        $"La línea " +
                        $"{detalleFactura.NumeroLinea} " +
                        "no tiene un detalle de recepción asociado."
                    );

                    continue;
                }

                var detalleOrden =
                    await _context.OrdenCompraDetalle
                        .AsNoTracking()
                        .FirstOrDefaultAsync(
                            x =>
                                x.Id ==
                                detalleFactura
                                    .OrdenCompraDetalleId.Value,
                            cancellationToken
                        );

                if (detalleOrden is null)
                {
                    observaciones.Add(
                        $"No existe el detalle de orden " +
                        $"asociado a la línea " +
                        $"{detalleFactura.NumeroLinea}."
                    );

                    continue;
                }

                detallesRecepcionMap.TryGetValue(detalleFactura.RecepcionDetalleId.Value, out var detalleRecepcion);

                if (detalleRecepcion is null)
                {
                    observaciones.Add(
                        $"No existe el detalle de recepción " +
                        $"asociado a la línea " +
                        $"{detalleFactura.NumeroLinea}."
                    );

                    continue;
                }

                // ---------------------------------------------
                // PERTENENCIA A LA ORDEN Y RECEPCIÓN (soporta múltiples recepciones de la misma OC)
                // ---------------------------------------------

                if (detalleOrden.OrdenCompraId !=
                    ordenCompra.Id)
                {
                    observaciones.Add(
                        $"El detalle de orden de la línea " +
                        $"{detalleFactura.NumeroLinea} no " +
                        "pertenece a la orden asociada."
                    );
                }

                var recepcionDeLinea = detalleRecepcion.Recepcion ?? recepcion;
                if (recepcionDeLinea.OrdenCompraId != ordenCompra.Id || recepcionDeLinea.ProveedorId != comprobante.ProveedorId)
                {
                    observaciones.Add(
                        $"El detalle de recepción de la línea " +
                        $"{detalleFactura.NumeroLinea} no " +
                        "pertenece a la orden de compra o proveedor del comprobante."
                    );
                }

                // ---------------------------------------------
                // PRODUCTO
                // ---------------------------------------------

                if (detalleOrden.ProductoId !=
                    detalleFactura.ProductoId)
                {
                    observaciones.Add(
                        $"El producto de la línea " +
                        $"{detalleFactura.NumeroLinea} no " +
                        "coincide con la orden de compra."
                    );
                }

                if (detalleRecepcion
                    .OrdenCompraDetalleId !=
                    detalleOrden.Id)
                {
                    observaciones.Add(
                        $"La recepción de la línea " +
                        $"{detalleFactura.NumeroLinea} no " +
                        "corresponde al detalle de la orden."
                    );
                }

                // ---------------------------------------------
                // CANTIDAD (soporta facturación parcial y múltiples facturas dentro del saldo aceptado)
                // ---------------------------------------------

                var cantidadAceptadaRecepcion = detalleRecepcion.CantidadAceptada ?? detalleOrden.CantidadRecibida;
                var yaFacturadoOtros = facturadoOtrosMap.GetValueOrDefault(detalleRecepcion.Id, 0m);

                if (detalleFactura.Cantidad >
                    detalleOrden.CantidadOrdenada)
                {
                    observaciones.Add(
                        $"La cantidad facturada de la línea " +
                        $"{detalleFactura.NumeroLinea} supera " +
                        "la cantidad ordenada."
                    );
                }

                if (Math.Round(yaFacturadoOtros + detalleFactura.Cantidad, 4) >
                    Math.Round(cantidadAceptadaRecepcion, 4))
                {
                    observaciones.Add(
                        $"La cantidad facturada de la línea " +
                        $"{detalleFactura.NumeroLinea} supera " +
                        "la cantidad aceptada disponible de la recepción."
                    );
                }

                // ---------------------------------------------
                // PRECIO UNITARIO
                // ---------------------------------------------

                if (Math.Round(
                        detalleFactura.PrecioUnitario,
                        6) !=
                    Math.Round(
                        detalleOrden.PrecioUnitario,
                        6))
                {
                    observaciones.Add(
                        $"El precio unitario de la línea " +
                        $"{detalleFactura.NumeroLinea} no " +
                        "coincide con la orden de compra."
                    );
                }

                // ---------------------------------------------
                // SUBTOTAL
                // ---------------------------------------------

                var subtotalCalculado =
                    Math.Round(
                        detalleFactura.Cantidad *
                        detalleFactura.PrecioUnitario,
                        2
                    );

                if (subtotalCalculado !=
                    Math.Round(
                        detalleFactura.Subtotal,
                        2))
                {
                    observaciones.Add(
                        $"El subtotal de la línea " +
                        $"{detalleFactura.NumeroLinea} " +
                        "es inconsistente."
                    );
                }

                // ---------------------------------------------
                // IMPUESTO
                // ---------------------------------------------

                var impuestoCalculado =
                    Math.Round(
                        detalleFactura.Subtotal *
                        detalleFactura
                            .PorcentajeImpuesto /
                        100m,
                        2
                    );

                if (impuestoCalculado !=
                    Math.Round(
                        detalleFactura.ImporteImpuesto,
                        2))
                {
                    observaciones.Add(
                        $"El impuesto de la línea " +
                        $"{detalleFactura.NumeroLinea} " +
                        "es inconsistente."
                    );
                }

                // ---------------------------------------------
                // TOTAL DE LÍNEA
                // ---------------------------------------------

                var totalLineaCalculado =
                    Math.Round(
                        detalleFactura.Subtotal +
                        detalleFactura.ImporteImpuesto,
                        2
                    );

                if (totalLineaCalculado !=
                    Math.Round(
                        detalleFactura.ImporteTotal,
                        2))
                {
                    observaciones.Add(
                        $"El total de la línea " +
                        $"{detalleFactura.NumeroLinea} " +
                        "es inconsistente."
                    );
                }
            }

            // =================================================
            // VALIDACIÓN DE TOTALES DEL COMPROBANTE
            // =================================================

            var subtotalDetalles =
                Math.Round(
                    comprobante.Detalles.Sum(
                        x => x.Subtotal
                    ),
                    2
                );

            var impuestoDetalles =
                Math.Round(
                    comprobante.Detalles.Sum(
                        x => x.ImporteImpuesto
                    ),
                    2
                );

            var totalDetalles =
                Math.Round(
                    comprobante.Detalles.Sum(
                        x => x.ImporteTotal
                    ),
                    2
                );

            var subtotalCoincide =
                subtotalDetalles ==
                Math.Round(
                    comprobante.Subtotal,
                    2
                );

            if (!subtotalCoincide)
            {
                observaciones.Add(
                    "La suma de los subtotales de las líneas " +
                    "no coincide con el subtotal del comprobante."
                );
            }

            var impuestoCoincide =
                impuestoDetalles ==
                Math.Round(
                    comprobante.Impuesto,
                    2
                );

            if (!impuestoCoincide)
            {
                observaciones.Add(
                    "La suma de los impuestos de las líneas " +
                    "no coincide con el impuesto del comprobante."
                );
            }

            var totalCoincide =
                totalDetalles ==
                Math.Round(
                    comprobante.ImporteTotal,
                    2
                );

            if (!totalCoincide)
            {
                observaciones.Add(
                    "La suma de los totales de las líneas " +
                    "no coincide con el total del comprobante."
                );
            }

            // =================================================
            // ACTUALIZAR RESULTADO
            // =================================================

            var ahoraUtc =
                DateTime.UtcNow;

            var expedienteCompleto =
                comprobante.Detalles.Count > 0 &&
                comprobante.OrdenCompraId.HasValue &&
                comprobante.RecepcionId.HasValue &&
                comprobante.Detalles.All(
                    x =>
                        x.OrdenCompraDetalleId.HasValue &&
                        x.RecepcionDetalleId.HasValue
                );

            var comprobanteValido =
                subtotalCoincide &&
                impuestoCoincide &&
                totalCoincide &&
                comprobante.ImporteTotal > 0;

            var documentosCoinciden =
                observaciones.Count == 0;

            validacion.FechaValidacion =
                DateTimeOffset.UtcNow;

            validacion.ExpedienteCompleto =
                expedienteCompleto;

            validacion.ProveedorValido =
                proveedorCoincide;

            validacion.ComprobanteValido =
                comprobanteValido;

            validacion.ComprobanteDuplicado =
                comprobanteDuplicado;

            validacion.DocumentosCoincidentes =
                documentosCoinciden;

            validacion.ResultadoCodigo =
                documentosCoinciden
                    ? "CONFORME"
                    : "OBSERVADO";

            validacion.ObservacionGeneral =
                documentosCoinciden
                    ? "Orden de compra, recepción y factura " +
                      "coinciden en proveedor, moneda, producto, " +
                      "cantidad, precio e importes."
                    : string.Join(
                        " ",
                        observaciones
                    );

            validacion.FechaModificacion =
                ahoraUtc;
            validacion.ModificadoPorUsuarioId =
                UsuarioActualId;

            await _context.SaveChangesAsync(
                cancellationToken
            );

            return Ok(new
            {
                validacionDocumentariaId =
                    validacion.ValidacionDocumentariaId,

                comprobanteProveedorId =
                    validacion.ComprobanteProveedorId,

                resultadoCodigo =
                    validacion.ResultadoCodigo,

                expedienteCompleto =
                    validacion.ExpedienteCompleto,

                proveedorValido =
                    validacion.ProveedorValido,

                comprobanteValido =
                    validacion.ComprobanteValido,

                comprobanteDuplicado =
                    validacion.ComprobanteDuplicado,

                documentosCoincidentes =
                    validacion.DocumentosCoincidentes,

                observacionGeneral =
                    validacion.ObservacionGeneral,

                comparacion = new
                {
                    proveedor = new
                    {
                        ordenCompra =
                            ordenCompra.ProveedorId,

                        recepcion =
                            recepcion.ProveedorId,

                        factura =
                            comprobante.ProveedorId,

                        coincide =
                            proveedorCoincide
                    },

                    moneda = new
                    {
                        ordenCompra =
                            ordenCompra.MonedaCodigo,

                        factura =
                            comprobante.MonedaCodigo,

                        coincide =
                            monedaCoincide
                    },

                    subtotal = new
                    {
                        factura =
                            comprobante.Subtotal,

                        detalles =
                            subtotalDetalles,

                        coincide =
                            subtotalCoincide
                    },

                    impuesto = new
                    {
                        factura =
                            comprobante.Impuesto,

                        detalles =
                            impuestoDetalles,

                        coincide =
                            impuestoCoincide
                    },

                    total = new
                    {
                        factura =
                            comprobante.ImporteTotal,

                        detalles =
                            totalDetalles,

                        coincide =
                            totalCoincide
                    }
                },

                observaciones
            });
        }

        [HttpGet("{id:long}/validacion")]
        [Authorize(Roles = RolesLectura)]
        public async Task<IActionResult> ObtenerValidacion(
    long id,
    CancellationToken cancellationToken)
        {
            if (id <= 0)
            {
                return BadRequest(new
                {
                    mensaje =
                        "El identificador del comprobante no es válido."
                });
            }

            var comprobante =
                await _context.ComprobanteProveedor
                    .AsNoTracking()
                    .Include(x => x.Detalles)
                    .FirstOrDefaultAsync(
                        x => x.ComprobanteProveedorId == id,
                        cancellationToken
                    );

            if (comprobante is null)
            {
                return NotFound(new { mensaje = "El comprobante del proveedor no existe." });
            }

            try { await ValidarAlcanceSucursalOrThrowAsync(id, operar: false, cancellationToken); }
            catch (AlcanceSucursalException ex) { return ex.MapearErrorHttp(); }

            var validacion =
                await _context.ValidacionDocumentaria
                    .AsNoTracking()
                    .OrderByDescending(x => x.FechaValidacion)
                    .FirstOrDefaultAsync(
                        x => x.ComprobanteProveedorId == id,
                        cancellationToken
                    );

            if (validacion is null)
            {
                return NotFound(new
                {
                    mensaje =
                        "El comprobante todavía no tiene validación."
                });
            }

            var ordenCompra =
                await _context.OrdenCompra
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        x => x.Id == comprobante.OrdenCompraId,
                        cancellationToken
                    );

            var recepcion =
                await _context.Recepcion
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        x => x.Id == comprobante.RecepcionId,
                        cancellationToken
                    );

            var lineas = new List<object>();

            foreach (var detalleFactura in comprobante.Detalles)
            {
                var detalleOrden =
                    detalleFactura.OrdenCompraDetalleId.HasValue
                        ? await _context.OrdenCompraDetalle
                            .AsNoTracking()
                            .FirstOrDefaultAsync(
                                x =>
                                    x.Id ==
                                    detalleFactura
                                        .OrdenCompraDetalleId.Value,
                                cancellationToken
                            )
                        : null;

                lineas.Add(new
                {
                    detalleFactura.NumeroLinea,
                    detalleFactura.ProductoId,
                    detalleFactura.CodigoProductoProveedor,
                    detalleFactura.Descripcion,

                    cantidadOrdenada =
                        detalleOrden?.CantidadOrdenada,

                    cantidadRecibida =
                        detalleOrden?.CantidadRecibida,

                    cantidadFacturada =
                        detalleFactura.Cantidad,

                    precioOrden =
                        detalleOrden?.PrecioUnitario,

                    precioFactura =
                        detalleFactura.PrecioUnitario,

                    subtotalFactura =
                        detalleFactura.Subtotal,

                    impuestoFactura =
                        detalleFactura.ImporteImpuesto,

                    totalFactura =
                        detalleFactura.ImporteTotal,

                    productoCoincide =
                        detalleOrden?.ProductoId ==
                        detalleFactura.ProductoId,

                    cantidadCoincide =
                        detalleOrden is not null &&
                        Math.Round(
                            detalleOrden.CantidadRecibida,
                            4
                        ) ==
                        Math.Round(
                            detalleFactura.Cantidad,
                            4
                        ),

                    precioCoincide =
                        detalleOrden is not null &&
                        Math.Round(
                            detalleOrden.PrecioUnitario,
                            6
                        ) ==
                        Math.Round(
                            detalleFactura.PrecioUnitario,
                            6
                        )
                });
            }

            return Ok(new
            {
                validacion.ValidacionDocumentariaId,
                validacion.ComprobanteProveedorId,
                validacion.ResultadoCodigo,
                validacion.FechaValidacion,
                validacion.ExpedienteCompleto,
                validacion.ProveedorValido,
                validacion.ComprobanteValido,
                validacion.ComprobanteDuplicado,
                validacion.DocumentosCoincidentes,
                validacion.ObservacionGeneral,

                factura = new
                {
                    comprobante.Serie,
                    comprobante.Numero,
                    comprobante.ProveedorId,
                    comprobante.MonedaCodigo,
                    comprobante.Subtotal,
                    comprobante.Impuesto,
                    comprobante.ImporteTotal
                },

                ordenCompra = ordenCompra is null
                    ? null
                    : new
                    {
                        ordenCompra.Id,
                        ordenCompra.Numero,
                        ordenCompra.ProveedorId,
                        ordenCompra.MonedaCodigo
                    },

                recepcion = recepcion is null
                    ? null
                    : new
                    {
                        recepcion.Id,
                        recepcion.Numero,
                        recepcion.ProveedorId,
                        recepcion.OrdenCompraId
                    },

                lineas
            });
        }

        // =====================================================
        // GET: CONSULTAR CUENTA POR PAGAR DEL COMPROBANTE
        // =====================================================

        [HttpGet("{id:long}/cuenta-por-pagar")]
        [Authorize(Roles = RolesLectura)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> ObtenerCuentaPorPagar(
            long id,
            CancellationToken cancellationToken)
        {
            if (id <= 0)
            {
                return BadRequest(new
                {
                    mensaje =
                        "El identificador del comprobante no es válido."
                });
            }

            var comprobanteExistePre =
                await _context.ComprobanteProveedor
                    .AsNoTracking()
                    .AnyAsync(
                        x => x.ComprobanteProveedorId == id,
                        cancellationToken
                    );

            if (!comprobanteExistePre)
            {
                return NotFound(new
                {
                    mensaje =
                        "El comprobante del proveedor no existe."
                });
            }

            try { await ValidarAlcanceSucursalOrThrowAsync(id, operar: false, cancellationToken); }
            catch (AlcanceSucursalException ex) { return ex.MapearErrorHttp(); }

            var comprobanteExiste =
                await _context.ComprobanteProveedor
                    .AsNoTracking()
                    .AnyAsync(
                        x => x.ComprobanteProveedorId == id,
                        cancellationToken
                    );

            if (!comprobanteExiste)
            {
                return NotFound(new
                {
                    mensaje =
                        "El comprobante del proveedor no existe."
                });
            }

            var cuenta =
                await _context.CuentaPorPagar
                    .AsNoTracking()
                    .Where(
                        x =>
                            x.ComprobanteProveedorId == id &&
                            x.Habilitado
                    )
                    .Select(x => new
                    {
                        x.CuentaPorPagarId,
                        x.Codigo,
                        x.ProveedorId,
                        x.ComprobanteProveedorId,
                        x.FechaRegistro,
                        x.FechaVencimiento,
                        x.MonedaCodigo,
                        x.TipoCambio,
                        x.ImporteOriginal,
                        x.ImporteMonedaBase,
                        x.SaldoPendiente,

                        estado =
                            x.Estado.ToString(),

                        x.Bloqueada,

                        cantidadCuotas =
                            x.Cuotas.Count,

                        cuotas = x.Cuotas
                            .OrderBy(c => c.NumeroCuota)
                            .Select(c => new
                            {
                                c.CuotaCuentaPorPagarId,
                                c.NumeroCuota,
                                c.FechaVencimiento,
                                c.ImporteCuota,
                                c.SaldoCuota
                            })
                            .ToList()
                    })
                    .FirstOrDefaultAsync(cancellationToken);

            if (cuenta is null)
            {
                return Ok(new
                {
                    existe = false,
                    cuenta = (object?)null
                });
            }

            return Ok(new
            {
                existe = true,
                cuenta
            });
        }


        // =====================================================
        // POST: APROBAR Y GENERAR CUENTA POR PAGAR
        // =====================================================

        [HttpPost(
            "{id:long}/generar-cuenta-por-pagar"
        )]
        [Authorize(Roles = RolesCuentasPorPagar)]
        [ProducesResponseType(
            StatusCodes.Status200OK
        )]
        [ProducesResponseType(
            StatusCodes.Status400BadRequest
        )]
        [ProducesResponseType(
            StatusCodes.Status404NotFound
        )]
        [ProducesResponseType(
            StatusCodes.Status409Conflict
        )]
        public async Task<IActionResult>
            GenerarCuentaPorPagar(
                long id,
                CancellationToken cancellationToken)
        {
            if (id <= 0)
            {
                return BadRequest(new
                {
                    mensaje =
                        "El identificador del comprobante " +
                        "no es válido."
                });
            }
            if (!await _context.ComprobanteProveedor.AsNoTracking().AnyAsync(x => x.ComprobanteProveedorId == id, cancellationToken))
                return NotFound(new { mensaje = "El comprobante del proveedor no existe." });

            try { await ValidarAlcanceSucursalOrThrowAsync(id, operar: true, cancellationToken); }
            catch (AlcanceSucursalException ex) { return ex.MapearErrorHttp(); }

            object? resultadoOperacion = null;

            try
            {
                async Task EjecutarGeneracionCxpAsync()
                {
                    var txPropia = _context.Database.CurrentTransaction is null;
                    Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? transaccion = null;
                    if (txPropia)
                    {
                        transaccion = await _context.Database.BeginTransactionAsync(cancellationToken);
                    }

                    try
                    {
                            // =========================================
                            // COMPROBANTE
                            // =========================================

                            var comprobante =
                                await _context
                                    .ComprobanteProveedor
                                    .FirstOrDefaultAsync(
                                        x =>
                                            x.ComprobanteProveedorId ==
                                            id,
                                        cancellationToken
                                    );

                            if (comprobante is null)
                            {
                                throw new InvalidOperationException(
                                    "El comprobante del proveedor " +
                                    "no existe."
                                );
                            }

                            // =========================================
                            // EVITAR CUENTAS DUPLICADAS
                            // =========================================

                            var cuentaExistente =
                                await _context.CuentaPorPagar
                                    .AsNoTracking()
                                    .FirstOrDefaultAsync(
                                        x =>
                                            x.ComprobanteProveedorId ==
                                            id,
                                        cancellationToken
                                    );

                            if (cuentaExistente is not null)
                            {
                                resultadoOperacion = new
                                {
                                    tipo = "CONFLICTO",

                                    mensaje =
                                        "El comprobante ya tiene " +
                                        "una cuenta por pagar.",

                                    cuentaPorPagarId =
                                        cuentaExistente
                                            .CuentaPorPagarId,

                                    codigo =
                                        cuentaExistente.Codigo
                                };

                                if (transaccion is not null)
                                {
                                    await transaccion.RollbackAsync(
                                        cancellationToken
                                    );
                                }

                                return;
                            }

                            // =========================================
                            // VALIDACIÓN DOCUMENTARIA
                            // =========================================

                            var validacion =
                                await _context
                                    .ValidacionDocumentaria
                                    .AsNoTracking()
                                    .OrderByDescending(
                                        x => x.FechaValidacion
                                    )
                                    .FirstOrDefaultAsync(
                                        x =>
                                            x.ComprobanteProveedorId ==
                                            id,
                                        cancellationToken
                                    );

                            if (validacion is null)
                            {
                                throw new InvalidOperationException(
                                    "El comprobante no tiene una " +
                                    "validación documentaria."
                                );
                            }

                            var validacionConforme =
                                validacion.ResultadoCodigo ==
                                    "CONFORME" &&
                                validacion.ExpedienteCompleto &&
                                validacion.ProveedorValido &&
                                validacion.ComprobanteValido &&
                                !validacion.ComprobanteDuplicado &&
                                validacion.DocumentosCoincidentes;

                            if (!validacionConforme)
                            {
                                throw new InvalidOperationException(
                                    "La cuenta por pagar solo puede " +
                                    "generarse cuando la validación " +
                                    "documentaria está conforme."
                                );
                            }

                            // =========================================
                            // ORDEN Y CONDICIÓN DE PAGO
                            // =========================================

                            if (!comprobante.OrdenCompraId.HasValue)
                            {
                                throw new InvalidOperationException(
                                    "El comprobante no tiene una " +
                                    "orden de compra asociada."
                                );
                            }

                            var ordenCompra =
                                await _context.OrdenCompra
                                    .AsNoTracking()
                                    .FirstOrDefaultAsync(
                                        x =>
                                            x.Id ==
                                            comprobante
                                                .OrdenCompraId.Value,
                                        cancellationToken
                                    );

                            if (ordenCompra is null)
                            {
                                throw new InvalidOperationException(
                                    "La orden de compra asociada " +
                                    "no existe."
                                );
                            }

                            var condicionPago =
                                await _context.CondicionPago
                                    .AsNoTracking()
                                    .FirstOrDefaultAsync(
                                        x =>
                                            x.CondicionPagoId ==
                                            ordenCompra
                                                .CondicionPagoId,
                                        cancellationToken
                                    );

                            if (condicionPago is null)
                            {
                                throw new InvalidOperationException(
                                    "La orden de compra no tiene " +
                                    "una condición de pago válida."
                                );
                            }

                            var diasCredito =
    Math.Max(
        (int)condicionPago.DiasCredito,
        0
    );

                            var cantidadCuotas =
                                condicionPago.CantidadCuotas
                                ?? 1;

                            if (cantidadCuotas <= 0)
                            {
                                cantidadCuotas = 1;
                            }

                            if (cantidadCuotas >
                                short.MaxValue)
                            {
                                throw new InvalidOperationException(
                                    "La cantidad de cuotas supera " +
                                    "el límite permitido."
                                );
                            }

                            // =========================================
                            // IMPORTES Y FECHAS
                            // =========================================

                            var fechaRegistro =
                                DateOnly.FromDateTime(
                                    Servicios.HoraPeru.Ahora()
                                );

                            /*
                             * El vencimiento se calcula desde la
                             * fecha de emisión del comprobante.
                             *
                             * 10/11/2026 + 30 días = 10/12/2026.
                             */
                            var fechaVencimiento =
                                comprobante.FechaEmision
                                    .AddDays(diasCredito) < fechaRegistro ? fechaRegistro : comprobante.FechaEmision.AddDays(diasCredito);

                            decimal tipoCambio = 1m;
                            if (!string.Equals(comprobante.MonedaCodigo, "PEN", StringComparison.OrdinalIgnoreCase))
                            {
                                var tasaTabla = await _context.TipoCambio
                                    .AsNoTracking()
                                    .Where(tc => tc.MonedaOrigenCodigo == comprobante.MonedaCodigo && tc.MonedaDestinoCodigo == "PEN" && tc.Fecha <= comprobante.FechaEmision)
                                    .OrderByDescending(tc => tc.Fecha)
                                    .Select(tc => tc.TasaVenta)
                                    .FirstOrDefaultAsync(cancellationToken);

                                tipoCambio = comprobante.TipoCambio > 1m
                                    ? comprobante.TipoCambio
                                    : (tasaTabla > 0m ? tasaTabla : (ordenCompra.TipoCambio > 0m ? ordenCompra.TipoCambio : 0m));

                                if (tipoCambio <= 0m)
                                {
                                    throw new InvalidOperationException(
                                        $"No se encontró un tipo de cambio válido para la moneda {comprobante.MonedaCodigo}.");
                                }
                            }
                            var importeMonedaBase =
                                Math.Round(
                                    comprobante.ImporteTotal *
                                    tipoCambio,
                                    2
                                );

                            var ahoraUtc =
                                DateTime.UtcNow;

                            // =========================================
                            // CREAR CUENTA POR PAGAR
                            // =========================================

                            var cuenta =
                                new CuentaPorPagar
                                {
                                    /*
                                     * Código temporal único.
                                     * Se reemplaza después de obtener
                                     * CuentaPorPagarId.
                                     */
                                    Codigo =
                                        "TMP-" +
                                        Guid.NewGuid()
                                            .ToString("N")
                                            .Substring(0, 20),

                                    ProveedorId =
                                        comprobante.ProveedorId,

                                    ComprobanteProveedorId =
                                        comprobante
                                            .ComprobanteProveedorId,

                                    FechaRegistro =
                                        fechaRegistro,

                                    FechaVencimiento =
                                        fechaVencimiento,

                                    MonedaCodigo =
                                        comprobante.MonedaCodigo,

                                    TipoCambio =
                                        tipoCambio,

                                    ImporteOriginal =
                                        comprobante.ImporteTotal,

                                    ImporteMonedaBase =
                                        importeMonedaBase,

                                    SaldoPendiente =
                                        comprobante.ImporteTotal,

                                    Estado =
                                        EstadoCuentaPorPagar
                                            .Pendiente,

                                    Bloqueada =
                                        false,

                                    MotivoBloqueo =
                                        null,

                                    FechaBloqueo =
                                        null,

                                    BloqueadaPorUsuarioId =
                                        null,

                                    FechaCreacion =
                                        ahoraUtc,

                                    CreadoPorUsuarioId =
                                        UsuarioActualId,

                                    FechaModificacion =
                                        null,

                                    Habilitado =
                                        true
                                };

                            _context.CuentaPorPagar.Add(
                                cuenta
                            );

                            /*
                             * Primer guardado para obtener
                             * CuentaPorPagarId.
                             */
                            await _context.SaveChangesAsync(
                                cancellationToken
                            );

                            cuenta.Codigo =
                                $"CXP-" +
                                $"{fechaRegistro.Year}-" +
                                $"{cuenta.CuentaPorPagarId:D6}";

                            // =========================================
                            // CREAR CUOTAS
                            // =========================================

                            var importeTotal =
                                Math.Round(
                                    comprobante.ImporteTotal,
                                    2
                                );

                            var importeBaseCuota =
                                Math.Floor(
                                    importeTotal /
                                    cantidadCuotas *
                                    100m
                                ) / 100m;

                            var totalCuotasGenerado = 0m;

                            for (
    var numeroCuota = 1;
    numeroCuota <= cantidadCuotas;
    numeroCuota++
)
                            {
                                var esUltimaCuota =
                                    numeroCuota == cantidadCuotas;

                                var importeCuota =
                                    esUltimaCuota
                                        ? importeTotal - totalCuotasGenerado
                                        : importeBaseCuota;

                                var diasVencimientoCuota =
                                    cantidadCuotas == 1
                                        ? diasCredito
                                        : (int)Math.Round(
                                            diasCredito *
                                            numeroCuota /
                                            (decimal)cantidadCuotas,
                                            MidpointRounding.AwayFromZero
                                        );

                                var cuota =
                                    new CuotaCuentaPorPagar
                                    {
                                        CuentaPorPagarId =
                                            cuenta.CuentaPorPagarId,

                                        NumeroCuota =
                                            checked((short)numeroCuota),

                                        FechaVencimiento =
                                            comprobante.FechaEmision.AddDays(diasVencimientoCuota) < fechaRegistro ? fechaRegistro : comprobante.FechaEmision.AddDays(diasVencimientoCuota),
                                                // Vencimiento alineado >= FechaRegistro


                                        ImporteCuota =
                                            importeCuota,

                                        SaldoCuota =
                                            importeCuota,

                                        FechaCreacion =
                                            ahoraUtc,

                                        CreadoPorUsuarioId =
                                            UsuarioActualId,

                                        FechaModificacion =
                                            null,

                                        Habilitado =
                                            true
                                    };

                                _context.CuotaCuentaPorPagar.Add(
                                    cuota
                                );

                                totalCuotasGenerado += importeCuota;
                            }

                            // =========================================
                            // MOVIMIENTO INICIAL
                            // =========================================

                            var movimiento =
                                new MovimientoCuentaPorPagar
                                {
                                    CuentaPorPagarId =
                                        cuenta.CuentaPorPagarId,

                                    TipoMovimiento =
                                        TipoMovimientoCuentaPorPagar
                                            .RegistroInicial,

                                    FechaMovimiento =
                                        DateTimeOffset.UtcNow,

                                    Importe =
                                        comprobante.ImporteTotal,

                                    SaldoAnterior =
                                        0m,

                                    SaldoPosterior =
                                        comprobante.ImporteTotal,

                                    Descripcion =
                                        "Registro inicial de la " +
                                        "cuenta por pagar generada " +
                                        "desde la validación de tres " +
                                        "vías.",

                                    DocumentoReferencia =
                                        $"{comprobante.Serie}-" +
                                        $"{comprobante.Numero}",

                                    FechaCreacion =
                                        ahoraUtc,

                                    CreadoPorUsuarioId =
                                        UsuarioActualId,

                                    FechaModificacion =
                                        null,

                                    Habilitado =
                                        true
                                };

                            _context
                                .MovimientoCuentaPorPagar
                                .Add(movimiento);

                            await _context.SaveChangesAsync(
                                cancellationToken
                            );

                            if (transaccion is not null)
                            {
                                await transaccion.CommitAsync(
                                    cancellationToken
                                );
                            }

                            resultadoOperacion = new
                            {
                                tipo = "CREADO",

                                mensaje =
                                    "Cuenta por pagar generada " +
                                    "correctamente.",

                                cuentaPorPagarId =
                                    cuenta.CuentaPorPagarId,

                                codigo =
                                    cuenta.Codigo,

                                comprobanteProveedorId =
                                    cuenta
                                        .ComprobanteProveedorId,

                                proveedorId =
                                    cuenta.ProveedorId,

                                monedaCodigo =
                                    cuenta.MonedaCodigo,

                                importeOriginal =
                                    cuenta.ImporteOriginal,

                                saldoPendiente =
                                    cuenta.SaldoPendiente,

                                fechaRegistro =
                                    cuenta.FechaRegistro,

                                fechaVencimiento =
                                    cuenta.FechaVencimiento,

                                cantidadCuotas,

                                estado =
                                    cuenta.Estado.ToString()
                            };
                        }
                        catch
                        {
                            if (transaccion is not null)
                            {
                                await transaccion.RollbackAsync(
                                    cancellationToken
                                );
                            }

                            throw;
                        }
                        finally
                        {
                            if (transaccion is not null)
                                await transaccion.DisposeAsync();
                        }
                    }

                if (_context.Database.CurrentTransaction is not null)
                {
                    await EjecutarGeneracionCxpAsync();
                }
                else
                {
                    var estrategia = _context.Database.CreateExecutionStrategy();
                    await estrategia.ExecuteAsync(EjecutarGeneracionCxpAsync);
                }
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new
                {
                    mensaje = ex.Message
                });
            }
            catch (DbUpdateException ex)
            {
                return Conflict(new
                {
                    mensaje =
                        "No fue posible generar la cuenta por pagar. " +
                        "Verifica que el comprobante no tenga ya " +
                        "una obligación registrada.",

                    detalle =
                        ex.InnerException?.Message ??
                        ex.Message
                });
            }

            if (resultadoOperacion is null)
            {
                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new
                    {
                        mensaje =
                            "No se obtuvo un resultado al generar " +
                            "la cuenta por pagar."
                    }
                );
            }

            var propiedadTipo =
                resultadoOperacion
                    .GetType()
                    .GetProperty("tipo");

            var tipoResultado =
                propiedadTipo?
                    .GetValue(resultadoOperacion)?
                    .ToString();

            if (tipoResultado == "CONFLICTO")
            {
                return Conflict(resultadoOperacion);
            }

            return Ok(resultadoOperacion);
        }

        private async Task ValidarAlcanceSucursalOrThrowAsync(long comprobanteId, bool operar, CancellationToken cancellationToken)
        {
            var meta = await _context.ComprobanteProveedor
                .AsNoTracking()
                .Where(x => x.ComprobanteProveedorId == comprobanteId)
                .Select(x => new
                {
                    SucursalId = x.SucursalId ?? (x.Recepcion != null
                        ? x.Recepcion.SucursalId
                        : (x.OrdenCompra != null ? x.OrdenCompra.SucursalId : (int?)null))
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (meta is null) return;

            if (!meta.SucursalId.HasValue)
            {
                var alcance = await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
                var permitidoGlobal = operar ? alcance.AlcanceGlobalOperacion : alcance.AlcanceGlobalConsulta;
                if (!permitidoGlobal)
                {
                    throw new AlcanceSucursalException(
                        TipoErrorAlcanceSucursal.AccesoDenegado,
                        "No tiene permiso sobre este comprobante sin sucursal asignada.");
                }

                return;
            }

            if (operar)
                await _sucursalScope.ValidarOperacionSucursalAsync(meta.SucursalId.Value, cancellationToken);
            else
                await _sucursalScope.ValidarConsultaSucursalAsync(meta.SucursalId.Value, cancellationToken);
        }
    }
}
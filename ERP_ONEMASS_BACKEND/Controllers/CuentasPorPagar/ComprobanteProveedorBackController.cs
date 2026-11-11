using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Models.DTOs.CuentasPorPagar;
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

        private readonly ApplicationDbContext _context;

        public ComprobanteProveedorBackController(
            DAComprobanteProveedor daComprobanteProveedor,
            ApplicationDbContext context)
        {
            _daComprobanteProveedor =
                daComprobanteProveedor;

            _context = context;
        }

        // =====================================================
        // GET: LISTAR COMPROBANTES
        // =====================================================

        [HttpGet]
        [ProducesResponseType(
            typeof(List<ComprobanteProveedorListaDto>),
            StatusCodes.Status200OK
        )]
        public async Task<IActionResult> Listar()
        {
            var comprobantes =
                await _daComprobanteProveedor
                    .ListarAsync();

            return Ok(comprobantes);
        }

        // =====================================================
        // GET: OBTENER COMPROBANTE POR ID
        // =====================================================

        [HttpGet("{id:long}")]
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

            var comprobante =
                await _daComprobanteProveedor
                    .ObtenerPorIdAsync(id);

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

        // =====================================================
        // POST: VALIDACIÓN DE TRES VÍAS
        // ORDEN DE COMPRA + RECEPCIÓN + FACTURA
        // =====================================================

        [HttpPost("{id:long}/validar")]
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
                return NotFound(new
                {
                    mensaje =
                        "El comprobante del proveedor no existe."
                });
            }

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

                var detalleRecepcion =
                    await _context.RecepcionDetalle
                        .AsNoTracking()
                        .FirstOrDefaultAsync(
                            x =>
                                x.Id ==
                                detalleFactura
                                    .RecepcionDetalleId.Value,
                            cancellationToken
                        );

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
                // PERTENENCIA A LA ORDEN Y RECEPCIÓN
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

                if (detalleRecepcion.RecepcionId !=
                    recepcion.Id)
                {
                    observaciones.Add(
                        $"El detalle de recepción de la línea " +
                        $"{detalleFactura.NumeroLinea} no " +
                        "pertenece a la recepción asociada."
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
                // CANTIDAD
                // ---------------------------------------------

                if (detalleFactura.Cantidad >
                    detalleOrden.CantidadOrdenada)
                {
                    observaciones.Add(
                        $"La cantidad facturada de la línea " +
                        $"{detalleFactura.NumeroLinea} supera " +
                        "la cantidad ordenada."
                    );
                }

                if (detalleFactura.Cantidad >
                    detalleOrden.CantidadRecibida)
                {
                    observaciones.Add(
                        $"La cantidad facturada de la línea " +
                        $"{detalleFactura.NumeroLinea} supera " +
                        "la cantidad recibida."
                    );
                }

                if (Math.Round(
                        detalleFactura.Cantidad,
                        4) !=
                    Math.Round(
                        detalleOrden.CantidadRecibida,
                        4))
                {
                    observaciones.Add(
                        $"La cantidad facturada de la línea " +
                        $"{detalleFactura.NumeroLinea} no " +
                        "coincide exactamente con la cantidad " +
                        "recibida."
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
                return NotFound(new
                {
                    mensaje =
                        "El comprobante del proveedor no existe."
                });
            }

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
    }
}
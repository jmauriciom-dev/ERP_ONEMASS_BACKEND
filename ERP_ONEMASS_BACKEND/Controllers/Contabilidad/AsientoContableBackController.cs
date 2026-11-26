using System.Security.Claims;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.DTOs.Tesoreria;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Contabilidad;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Tesoreria;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace ERP_ONEMASS_BACKEND.Controllers.Contabilidad
{
    [ApiController]
    [Route("api/asientos-contables")]
    public class AsientoContableBackController : ControllerBase
    {
        private const string RolesLecturaAsientos =
            "CONTADOR,CONTADOR_GENERAL," +
            RolesErp.Auditor + "," +
            RolesErp.Gerencia + "," +
            RolesErp.AccesoGeneralPruebas;

        private const string RolesEscrituraAsientos =
            "CONTADOR,CONTADOR_GENERAL," +
            RolesErp.AccesoGeneralPruebas;

        private readonly DAAsientoContable _daAsientoContable;
        private readonly ILogger<AsientoContableBackController> _logger;

        public AsientoContableBackController(
            DAAsientoContable daAsientoContable,
            ILogger<AsientoContableBackController> logger)
        {
            _daAsientoContable = daAsientoContable;
            _logger = logger;
        }

        // =====================================================
        // CONSULTA PAGINADA Y POR ID DE ASIENTOS CONTABLES
        // =====================================================

        /// <summary>
        /// Lista asientos contables paginados con filtros contables, cabecera,
        /// líneas, totales, auditoría y vínculo de reversión.
        /// </summary>
        [HttpGet]
        [Authorize(Roles = RolesLecturaAsientos)]
        [ProducesResponseType(typeof(AsientoContablePaginadoDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> Listar(
            [FromQuery] AsientoContableFiltroDto filtro,
            CancellationToken cancellationToken)
        {
            try
            {
                var resultado = await _daAsientoContable.ListarPaginadoAsync(filtro, cancellationToken);
                return Ok(resultado);
            }
            catch (AlcanceSucursalException ex) { return MapearAlcance(ex); }
            catch (AsientoContableException ex) { return MapearContable(ex); }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error inesperado al listar los asientos contables.");
                return StatusCode(StatusCodes.Status500InternalServerError, new { mensaje = "No fue posible listar los asientos contables." });
            }
        }

        /// <summary>
        /// Obtiene el detalle completo de un asiento contable habilitado.
        /// </summary>
        [HttpGet("{asientoContableId:long}")]
        [Authorize(Roles = RolesLecturaAsientos)]
        [ProducesResponseType(typeof(AsientoContableConsultaDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ObtenerPorId(
            long asientoContableId,
            CancellationToken cancellationToken)
        {
            if (asientoContableId <= 0)
            {
                return BadRequest(new
                {
                    mensaje = "El identificador del asiento contable no es válido."
                });
            }

            try
            {
                var asiento = await _daAsientoContable.ObtenerPorIdAsync(
                    asientoContableId,
                    cancellationToken);

                if (asiento is null)
                {
                    return NotFound(new
                    {
                        mensaje = "Asiento contable no encontrado."
                    });
                }

                return Ok(asiento);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error inesperado al consultar el asiento contable {AsientoContableId}.",
                    asientoContableId);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new { mensaje = "No fue posible consultar el asiento contable." });
            }
        }

        // =====================================================
        // CREACIÓN, EDICIÓN Y REVERSIÓN DE ASIENTOS (FASE 4B)
        // =====================================================

        /// <summary>
        /// Registra un asiento manual (ASIENTO_MANUAL) o ajuste contable (AJUSTE_CONTABLE)
        /// en estado Propuesto.
        /// </summary>
        [HttpPost("manual")]
        [Authorize(Roles = RolesEscrituraAsientos)]
        [ProducesResponseType(typeof(AsientoContableConsultaDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
        public async Task<IActionResult> CrearManual(
            [FromBody] CrearAsientoManualDto dto,
            [FromServices] AsientoManualReversionService servicio,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var claimUsuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(claimUsuarioId, out var usuarioId) || usuarioId <= 0) return Forbid();

            try
            {
                var creado = await servicio.CrearManualAsync(dto, usuarioId, cancellationToken);
                return CreatedAtAction(nameof(ObtenerPorId), new { asientoContableId = creado.AsientoContableId }, creado);
            }
            catch (AlcanceSucursalException ex) { return MapearAlcance(ex); }
            catch (AsientoContableException ex) { return MapearContable(ex); }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error inesperado al crear asiento manual por Usuario {UsuarioId}.", usuarioId);
                return StatusCode(StatusCodes.Status500InternalServerError, new { mensaje = "No fue posible registrar el asiento contable manual." });
            }
        }

        /// <summary>
        /// Edita un asiento manual o ajuste contable únicamente en estado Propuesto
        /// validando RowVersion.
        /// </summary>
        [HttpPut("{asientoContableId:long}/manual")]
        [Authorize(Roles = RolesEscrituraAsientos)]
        [ProducesResponseType(typeof(AsientoContableConsultaDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
        public async Task<IActionResult> EditarManual(
            long asientoContableId,
            [FromBody] EditarAsientoManualDto dto,
            [FromServices] AsientoManualReversionService servicio,
            CancellationToken cancellationToken)
        {
            if (asientoContableId <= 0)
                return BadRequest(new { mensaje = "El identificador del asiento contable no es válido." });
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var claimUsuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(claimUsuarioId, out var usuarioId) || usuarioId <= 0) return Forbid();

            try
            {
                var editado = await servicio.EditarManualAsync(asientoContableId, dto, usuarioId, cancellationToken);
                return Ok(editado);
            }
            catch (AlcanceSucursalException ex) { return MapearAlcance(ex); }
            catch (AsientoContableException ex) { return MapearContable(ex); }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error inesperado al editar el asiento manual {AsientoContableId}.", asientoContableId);
                return StatusCode(StatusCodes.Status500InternalServerError, new { mensaje = "No fue posible editar el asiento contable manual." });
            }
        }

        /// <summary>
        /// Reversa de forma idempotente un asiento Contabilizado creando un asiento espejo
        /// en el período abierto indicado, sin modificar ni eliminar el original.
        /// </summary>
        [HttpPost("{asientoContableId:long}/reversar")]
        [Authorize(Roles = RolesEscrituraAsientos)]
        [ProducesResponseType(typeof(ReversarAsientoRespuestaDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ReversarAsientoRespuestaDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
        public async Task<IActionResult> Reversar(
            long asientoContableId,
            [FromBody] ReversarAsientoContableDto dto,
            [FromServices] AsientoManualReversionService servicio,
            CancellationToken cancellationToken)
        {
            if (asientoContableId <= 0)
                return BadRequest(new { mensaje = "El identificador del asiento contable no es válido." });
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var claimUsuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(claimUsuarioId, out var usuarioId) || usuarioId <= 0) return Forbid();

            try
            {
                var resultado = await servicio.ReversarAsync(asientoContableId, dto, usuarioId, cancellationToken);
                return resultado.TipoResultado == "CREADO"
                    ? StatusCode(StatusCodes.Status201Created, resultado)
                    : Ok(resultado);
            }
            catch (AlcanceSucursalException ex) { return MapearAlcance(ex); }
            catch (AsientoContableException ex) { return MapearContable(ex); }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error inesperado al reversar el asiento {AsientoContableId}.", asientoContableId);
                return StatusCode(StatusCodes.Status500InternalServerError, new { mensaje = "No fue posible reversar el asiento contable." });
            }
        }

        // =====================================================
        // CONTABILIZACIÓN DE ASIENTO CONTABLE (PROPUESTO -> CONTABILIZADO)
        // =====================================================

        /// <summary>
        /// Contabiliza de forma idempotente un AsientoContable en estado Propuesto,
        /// validando cuadratura, periodo abierto y vínculo financiero vigente.
        /// </summary>
        [HttpPost("{asientoContableId:long}/contabilizar")]
        [Authorize(Roles = "CONTADOR,CONTADOR_GENERAL," + RolesErp.AccesoGeneralPruebas)]
        [ProducesResponseType(typeof(ContabilizarAsientoRespuestaDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Contabilizar(
            long asientoContableId,
            [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)]
            ContabilizarAsientoDto? solicitud,
            CancellationToken cancellationToken)
        {
            if (asientoContableId <= 0)
            {
                return BadRequest(new
                {
                    mensaje = "El identificador del asiento contable no es válido."
                });
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var claimUsuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(claimUsuarioId, out var usuarioId) || usuarioId <= 0)
            {
                return Forbid();
            }

            var esContadorGeneral = User.IsInRole(RolesErp.ContadorGeneral) || User.IsInRole(RolesErp.AccesoGeneralPruebas);

            try
            {
                var resultado = await _daAsientoContable.ContabilizarAsync(
                    asientoContableId,
                    usuarioId,
                    solicitud,
                    esContadorGeneral,
                    cancellationToken);

                return Ok(resultado);
            }
            catch (AsientoContableException ex)
            {
                var cuerpo = new { mensaje = ex.Message };

                return ex.Tipo switch
                {
                    TipoErrorAsientoContable.NoEncontrado =>
                        NotFound(cuerpo),

                    TipoErrorAsientoContable.Conflicto =>
                        Conflict(cuerpo),

                    TipoErrorAsientoContable.NoAutorizado =>
                        StatusCode(StatusCodes.Status403Forbidden, cuerpo),

                    TipoErrorAsientoContable.NoProcesable =>
                        UnprocessableEntity(cuerpo),

                    _ => BadRequest(cuerpo)
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error inesperado al contabilizar el asiento {AsientoContableId} por Usuario {UsuarioId}.",
                    asientoContableId,
                    usuarioId);

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new { mensaje = "No fue posible contabilizar el asiento contable." });
            }
        }

        // =====================================================
        // RECONOCIMIENTO CONTABLE DE COMPRA (FACTURA PROVEEDOR)
        // =====================================================

        /// <summary>
        /// Genera de forma idempotente el asiento de reconocimiento de compra
        /// (RECONOCIMIENTO_FACTURA_PROVEEDOR) para un comprobante validado con CxP.
        /// </summary>
        [HttpPost("reconocimiento-compra/{comprobanteProveedorId:long}")]
        [Authorize(Roles = "CONTADOR,CONTADOR_GENERAL," + RolesErp.AccesoGeneralPruebas)]
        [ProducesResponseType(typeof(ReconocimientoCompraRespuestaDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ReconocimientoCompraRespuestaDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
        public async Task<IActionResult> GenerarReconocimientoCompra(
            long comprobanteProveedorId,
            [FromQuery] string? rowVersionCuentaPorPagar,
            [FromServices] ReconocimientoCompraService reconocimientoService,
            CancellationToken cancellationToken)
        {
            if (comprobanteProveedorId <= 0)
                return BadRequest(new { mensaje = "El identificador del comprobante de proveedor no es válido." });

            var claimUsuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(claimUsuarioId, out var usuarioId) || usuarioId <= 0)
                return Forbid();

            try
            {
                var resultado = await reconocimientoService.ReconocerFacturaProveedorAsync(
                    comprobanteProveedorId,
                    usuarioId,
                    rowVersionCuentaPorPagar,
                    cancellationToken);

                return resultado.TipoResultado == "CREADO"
                    ? StatusCode(StatusCodes.Status201Created, resultado)
                    : Ok(resultado);
            }
            catch (AlcanceSucursalException ex)
            {
                return ex.Tipo switch
                {
                    TipoErrorAlcanceSucursal.NoAutenticado => Unauthorized(new { mensaje = ex.Message }),
                    TipoErrorAlcanceSucursal.AccesoDenegado => StatusCode(StatusCodes.Status403Forbidden, new { mensaje = ex.Message }),
                    TipoErrorAlcanceSucursal.NoEncontrado => NotFound(new { mensaje = ex.Message }),
                    _ => BadRequest(new { mensaje = ex.Message })
                };
            }
            catch (AsientoContableException ex)
            {
                var cuerpo = new { mensaje = ex.Message };
                return ex.Tipo switch
                {
                    TipoErrorAsientoContable.NoEncontrado => NotFound(cuerpo),
                    TipoErrorAsientoContable.Conflicto => Conflict(cuerpo),
                    TipoErrorAsientoContable.NoAutorizado => StatusCode(StatusCodes.Status403Forbidden, cuerpo),
                    TipoErrorAsientoContable.NoProcesable => UnprocessableEntity(cuerpo),
                    _ => BadRequest(cuerpo)
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error inesperado al generar reconocimiento de compra para Comprobante {ComprobanteProveedorId}.", comprobanteProveedorId);
                return StatusCode(StatusCodes.Status500InternalServerError, new { mensaje = "No fue posible generar el asiento de reconocimiento de compra." });
            }
        }

        // =====================================================
        // RECONOCIMIENTO CONTABLE DE VENTA (VENTA_MERCADERIA)
        // =====================================================

        [HttpPost("reconocimiento-venta/{comprobanteVentaId:long}")]
        [Authorize(Roles = "CONTADOR,CONTADOR_GENERAL," + RolesErp.AccesoGeneralPruebas)]
        [ProducesResponseType(typeof(ReconocimientoVentaRespuestaDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ReconocimientoVentaRespuestaDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> GenerarReconocimientoVenta(
            long comprobanteVentaId,
            [FromServices] ReconocimientoVentaService servicio,
            CancellationToken cancellationToken)
        {
            if (comprobanteVentaId <= 0)
                return BadRequest(new { mensaje = "El identificador del comprobante de venta no es válido." });
            var claimUsuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(claimUsuarioId, out var usuarioId) || usuarioId <= 0) return Forbid();

            try
            {
                var resultado = await servicio.ReconocerVentaAsync(comprobanteVentaId, usuarioId, cancellationToken);
                return resultado.TipoResultado == "CREADO"
                    ? StatusCode(StatusCodes.Status201Created, resultado)
                    : Ok(resultado);
            }
            catch (AlcanceSucursalException ex) { return MapearAlcance(ex); }
            catch (AsientoContableException ex) { return MapearContable(ex); }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error inesperado al generar reconocimiento de venta para ComprobanteVenta {ComprobanteVentaId}.", comprobanteVentaId);
                return StatusCode(StatusCodes.Status500InternalServerError, new { mensaje = "No fue posible generar el asiento de reconocimiento de venta." });
            }
        }

        // =====================================================
        // COSTO DE VENTA (COSTO_VENTA)
        // =====================================================

        [HttpPost("costo-venta/{ventaId:long}")]
        [Authorize(Roles = "CONTADOR,CONTADOR_GENERAL," + RolesErp.AccesoGeneralPruebas)]
        [ProducesResponseType(typeof(CostoVentaRespuestaDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(CostoVentaRespuestaDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> GenerarCostoVenta(
            long ventaId,
            [FromServices] CostoVentaService servicio,
            CancellationToken cancellationToken)
        {
            if (ventaId <= 0)
                return BadRequest(new { mensaje = "El identificador de la venta no es válido." });
            var claimUsuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(claimUsuarioId, out var usuarioId) || usuarioId <= 0) return Forbid();

            try
            {
                var resultado = await servicio.GenerarCostoVentaAsync(ventaId, usuarioId, cancellationToken);
                return resultado.TipoResultado == "CREADO"
                    ? StatusCode(StatusCodes.Status201Created, resultado)
                    : Ok(resultado);
            }
            catch (AlcanceSucursalException ex) { return MapearAlcance(ex); }
            catch (AsientoContableException ex) { return MapearContable(ex); }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error inesperado al generar costo de venta para Venta {VentaId}.", ventaId);
                return StatusCode(StatusCodes.Status500InternalServerError, new { mensaje = "No fue posible generar el asiento de costo de venta." });
            }
        }

        // =====================================================
        // DESTINO DE COMPRA DE MERCADERÍAS (DESTINO_COMPRA_MERCADERIA)
        // =====================================================

        [HttpPost("destino-compra/{comprobanteProveedorId:long}")]
        [Authorize(Roles = "CONTADOR,CONTADOR_GENERAL," + RolesErp.AccesoGeneralPruebas)]
        [ProducesResponseType(typeof(DestinoCompraRespuestaDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(DestinoCompraRespuestaDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> GenerarDestinoCompra(
            long comprobanteProveedorId,
            [FromServices] DestinoCompraService servicio,
            CancellationToken cancellationToken)
        {
            if (comprobanteProveedorId <= 0)
                return BadRequest(new { mensaje = "El identificador del comprobante de proveedor no es válido." });
            var claimUsuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(claimUsuarioId, out var usuarioId) || usuarioId <= 0) return Forbid();

            try
            {
                var resultado = await servicio.GenerarDestinoCompraAsync(comprobanteProveedorId, usuarioId, cancellationToken);
                return resultado.TipoResultado == "CREADO"
                    ? StatusCode(StatusCodes.Status201Created, resultado)
                    : Ok(resultado);
            }
            catch (AlcanceSucursalException ex) { return MapearAlcance(ex); }
            catch (AsientoContableException ex) { return MapearContable(ex); }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error inesperado al generar destino de compra para Comprobante {ComprobanteProveedorId}.", comprobanteProveedorId);
                return StatusCode(StatusCodes.Status500InternalServerError, new { mensaje = "No fue posible generar el asiento de destino de compra." });
            }
        }

        // =====================================================
        // ASIENTO CONTABLE DE COBRANZA (COBRANZA_CLIENTE)
        // =====================================================

        [HttpPost("cobranza/{cobranzaClienteId:long}")]
        [Authorize(Roles = "CONTADOR,CONTADOR_GENERAL," + RolesErp.AccesoGeneralPruebas)]
        [ProducesResponseType(typeof(AsientoCobranzaRespuestaDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(AsientoCobranzaRespuestaDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> GenerarAsientoCobranza(
            long cobranzaClienteId,
            [FromServices] CobranzaContableService servicio,
            CancellationToken cancellationToken)
        {
            if (cobranzaClienteId <= 0)
                return BadRequest(new { mensaje = "El identificador de la cobranza no es válido." });
            var claimUsuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(claimUsuarioId, out var usuarioId) || usuarioId <= 0) return Forbid();

            try
            {
                var resultado = await servicio.GenerarAsientoCobranzaAsync(cobranzaClienteId, usuarioId, cancellationToken);
                return resultado.TipoResultado == "CREADO"
                    ? StatusCode(StatusCodes.Status201Created, resultado)
                    : Ok(resultado);
            }
            catch (AlcanceSucursalException ex) { return MapearAlcance(ex); }
            catch (AsientoContableException ex) { return MapearContable(ex); }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error inesperado al generar asiento de cobranza para Cobranza {CobranzaClienteId}.", cobranzaClienteId);
                return StatusCode(StatusCodes.Status500InternalServerError, new { mensaje = "No fue posible generar el asiento contable de la cobranza." });
            }
        }

        // =====================================================
        // ASIENTOS CONTABLES FASE 3 (TESORERÍA, CAJA Y BANCOS)
        // =====================================================

        [HttpPost("ingreso-tesoreria/{ingresoTesoreriaId:long}")]
        [Authorize(Roles = "CONTADOR,CONTADOR_GENERAL," + RolesErp.AccesoGeneralPruebas)]
        [ProducesResponseType(typeof(AsientoTesoreriaRespuestaDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(AsientoTesoreriaRespuestaDto), StatusCodes.Status200OK)]
        public Task<IActionResult> GenerarAsientoIngresoTesoreria(
            long ingresoTesoreriaId,
            [FromServices] ContabilidadFase3Service servicio,
            CancellationToken cancellationToken) =>
            EjecutarAsientoTesoreriaAsync(ingresoTesoreriaId, "ingreso de tesorería",
                (id, uid, ct) => servicio.GenerarAsientoIngresoAsync(id, uid, ct), cancellationToken);

        [HttpPost("egreso-tesoreria/{egresoTesoreriaId:long}")]
        [Authorize(Roles = "CONTADOR,CONTADOR_GENERAL," + RolesErp.AccesoGeneralPruebas)]
        [ProducesResponseType(typeof(AsientoTesoreriaRespuestaDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(AsientoTesoreriaRespuestaDto), StatusCodes.Status200OK)]
        public Task<IActionResult> GenerarAsientoEgresoTesoreria(
            long egresoTesoreriaId,
            [FromServices] ContabilidadFase3Service servicio,
            CancellationToken cancellationToken) =>
            EjecutarAsientoTesoreriaAsync(egresoTesoreriaId, "egreso de tesorería",
                (id, uid, ct) => servicio.GenerarAsientoEgresoAsync(id, uid, ct), cancellationToken);

        [HttpPost("cierre-caja-diferencia/{cajaSesionId:long}")]
        [Authorize(Roles = "CONTADOR,CONTADOR_GENERAL," + RolesErp.AccesoGeneralPruebas)]
        [ProducesResponseType(typeof(AsientoTesoreriaRespuestaDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(AsientoTesoreriaRespuestaDto), StatusCodes.Status200OK)]
        public Task<IActionResult> GenerarAsientoDiferenciaCaja(
            long cajaSesionId,
            [FromServices] ContabilidadFase3Service servicio,
            CancellationToken cancellationToken) =>
            EjecutarAsientoTesoreriaAsync(cajaSesionId, "diferencia de cierre de caja",
                (id, uid, ct) => servicio.GenerarAsientoDiferenciaCajaAsync(id, uid, ct), cancellationToken);

        [HttpPost("transferencia-bancaria/{transferenciaBancariaId:long}")]
        [Authorize(Roles = "CONTADOR,CONTADOR_GENERAL," + RolesErp.AccesoGeneralPruebas)]
        [ProducesResponseType(typeof(AsientoTesoreriaRespuestaDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(AsientoTesoreriaRespuestaDto), StatusCodes.Status200OK)]
        public Task<IActionResult> GenerarAsientoTransferenciaBancaria(
            long transferenciaBancariaId,
            [FromServices] ContabilidadFase3Service servicio,
            CancellationToken cancellationToken) =>
            EjecutarAsientoTesoreriaAsync(transferenciaBancariaId, "transferencia bancaria",
                (id, uid, ct) => servicio.GenerarAsientoTransferenciaBancariaAsync(id, uid, ct), cancellationToken);

        [HttpPost("rendicion-fondo/{rendicionFondoFijoId:long}")]
        [Authorize(Roles = "CONTADOR,CONTADOR_GENERAL," + RolesErp.AccesoGeneralPruebas)]
        [ProducesResponseType(typeof(AsientoTesoreriaRespuestaDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(AsientoTesoreriaRespuestaDto), StatusCodes.Status200OK)]
        public Task<IActionResult> GenerarAsientoRendicionFondo(
            long rendicionFondoFijoId,
            [FromServices] ContabilidadFase3Service servicio,
            CancellationToken cancellationToken) =>
            EjecutarAsientoTesoreriaAsync(rendicionFondoFijoId, "rendición de fondo fijo",
                (id, uid, ct) => servicio.GenerarAsientoRendicionFondoAsync(id, uid, ct), cancellationToken);

        [HttpPost("reposicion-fondo/{reposicionFondoFijoId:long}")]
        [Authorize(Roles = "CONTADOR,CONTADOR_GENERAL," + RolesErp.AccesoGeneralPruebas)]
        [ProducesResponseType(typeof(AsientoTesoreriaRespuestaDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(AsientoTesoreriaRespuestaDto), StatusCodes.Status200OK)]
        public Task<IActionResult> GenerarAsientoReposicionFondo(
            long reposicionFondoFijoId,
            [FromServices] ContabilidadFase3Service servicio,
            CancellationToken cancellationToken) =>
            EjecutarAsientoTesoreriaAsync(reposicionFondoFijoId, "reposición de fondo fijo",
                (id, uid, ct) => servicio.GenerarAsientoReposicionFondoAsync(id, uid, ct), cancellationToken);

        [HttpPost("comision-bancaria/{comisionBancariaId:long}")]
        [Authorize(Roles = "CONTADOR,CONTADOR_GENERAL," + RolesErp.AccesoGeneralPruebas)]
        [ProducesResponseType(typeof(AsientoTesoreriaRespuestaDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(AsientoTesoreriaRespuestaDto), StatusCodes.Status200OK)]
        public Task<IActionResult> GenerarAsientoComisionBancaria(
            long comisionBancariaId,
            [FromServices] ContabilidadFase3Service servicio,
            CancellationToken cancellationToken) =>
            EjecutarAsientoTesoreriaAsync(comisionBancariaId, "comisión bancaria",
                (id, uid, ct) => servicio.GenerarAsientoComisionBancariaAsync(id, uid, ct), cancellationToken);

        private async Task<IActionResult> EjecutarAsientoTesoreriaAsync(
            long id,
            string nombreOperacion,
            Func<long, int, CancellationToken, Task<AsientoTesoreriaRespuestaDto>> fn,
            CancellationToken cancellationToken)
        {
            if (id <= 0)
                return BadRequest(new { mensaje = $"El identificador de {nombreOperacion} no es válido." });

            var claimUsuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(claimUsuarioId, out var usuarioId) || usuarioId <= 0) return Forbid();

            try
            {
                var resultado = await fn(id, usuarioId, cancellationToken);
                return resultado.TipoResultado == "CREADO"
                    ? StatusCode(StatusCodes.Status201Created, resultado)
                    : Ok(resultado);
            }
            catch (AlcanceSucursalException ex) { return MapearAlcance(ex); }
            catch (AsientoContableException ex) { return MapearContable(ex); }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error inesperado al generar asiento de {Operacion} para Id {Id}.", nombreOperacion, id);
                return StatusCode(StatusCodes.Status500InternalServerError, new { mensaje = $"No fue posible generar el asiento contable de {nombreOperacion}." });
            }
        }

        private IActionResult MapearAlcance(AlcanceSucursalException ex) => ex.Tipo switch
        {
            TipoErrorAlcanceSucursal.NoAutenticado => Unauthorized(new { mensaje = ex.Message }),
            TipoErrorAlcanceSucursal.AccesoDenegado => StatusCode(StatusCodes.Status403Forbidden, new { mensaje = ex.Message }),
            TipoErrorAlcanceSucursal.NoEncontrado => NotFound(new { mensaje = ex.Message }),
            _ => BadRequest(new { mensaje = ex.Message })
        };

        private IActionResult MapearContable(AsientoContableException ex) => ex.Tipo switch
        {
            TipoErrorAsientoContable.NoEncontrado => NotFound(new { mensaje = ex.Message }),
            TipoErrorAsientoContable.Conflicto => Conflict(new { mensaje = ex.Message }),
            TipoErrorAsientoContable.NoAutorizado => StatusCode(StatusCodes.Status403Forbidden, new { mensaje = ex.Message }),
            TipoErrorAsientoContable.NoProcesable => UnprocessableEntity(new { mensaje = ex.Message }),
            _ => BadRequest(new { mensaje = ex.Message })
        };
    }
}

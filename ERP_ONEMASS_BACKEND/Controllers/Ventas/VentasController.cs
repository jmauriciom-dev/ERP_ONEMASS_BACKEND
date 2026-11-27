using System.Security.Claims;
using ERP_ONEMASS_BACKEND.Models.DTOs.CuentasPorCobrar;
using ERP_ONEMASS_BACKEND.Models.DTOs.Ventas;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.CuentasPorCobrar;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Ventas;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers.Ventas;

[ApiController]
public sealed class VentasController : ControllerBase
{
    private const string RolesLectura =
        "ANALISTA_CXC,VENDEDOR_CAJERO,EJECUTOR_TESORERIA,CONTADOR," +
        RolesErp.Auditor + "," + RolesErp.Gerencia + "," + RolesErp.AccesoGeneralPruebas;

    private const string RolesLecturaComprobantes =
        "ANALISTA_CXC,VENDEDOR_CAJERO,EJECUTOR_TESORERIA,CONTADOR,CONTADOR_GENERAL," +
        RolesErp.Auditor + "," + RolesErp.Gerencia + "," + RolesErp.AccesoGeneralPruebas;

    private const string RolesOperacionVenta =
        "VENDEDOR_CAJERO,ANALISTA_CXC," + RolesErp.AccesoGeneralPruebas;

    private const string RolesGenerarCxc =
        "ANALISTA_CXC," + RolesErp.AccesoGeneralPruebas;

    private readonly VentasService _ventas;
    private readonly ICuentaPorCobrarService _cxc;

    public VentasController(VentasService ventas, ICuentaPorCobrarService cxc)
    {
        _ventas = ventas;
        _cxc = cxc;
    }

    [HttpGet("api/ventas")]
    [Authorize(Roles = RolesLectura)]
    [ProducesResponseType(typeof(List<VentaDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarVentas([FromQuery] int? sucursalId, CancellationToken cancellationToken)
    {
        try { return Ok(await _ventas.ListarVentasAsync(sucursalId, cancellationToken)); }
        catch (AlcanceSucursalException ex) { return MapearAlcance(ex); }
    }

    [HttpGet("api/ventas/{id:long}")]
    [Authorize(Roles = RolesLectura)]
    [ProducesResponseType(typeof(VentaDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerVenta(long id, CancellationToken cancellationToken)
    {
        try
        {
            var venta = await _ventas.ObtenerVentaPorIdAsync(id, cancellationToken);
            return venta is null ? NotFound(new { mensaje = "Venta no encontrada." }) : Ok(venta);
        }
        catch (AlcanceSucursalException ex) { return MapearAlcance(ex); }
    }

    [HttpPost("api/ventas")]
    [Authorize(Roles = RolesOperacionVenta)]
    [ProducesResponseType(typeof(VentaDto), StatusCodes.Status201Created)]
    public async Task<IActionResult> RegistrarVenta([FromBody] CrearVentaDto dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        if (!TryUsuarioId(out var usuarioId)) return Forbid();

        try
        {
            var creada = await _ventas.RegistrarVentaAsync(dto, usuarioId, cancellationToken);
            return CreatedAtAction(nameof(ObtenerVenta), new { id = creada.VentaId }, creada);
        }
        catch (Fase2OperacionException ex) { return MapearError(ex); }
        catch (AlcanceSucursalException ex) { return MapearAlcance(ex); }
    }

    [HttpPost("api/ventas/{id:long}/anular")]
    [Authorize(Roles = RolesOperacionVenta)]
    [ProducesResponseType(typeof(VentaDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> AnularVenta(long id, [FromBody] AnularVentaDto dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        if (!TryUsuarioId(out var usuarioId)) return Forbid();

        try { return Ok(await _ventas.AnularVentaAsync(id, dto, usuarioId, cancellationToken)); }
        catch (Fase2OperacionException ex) { return MapearError(ex); }
        catch (AlcanceSucursalException ex) { return MapearAlcance(ex); }
    }

    [HttpGet("api/comprobantes-venta")]
    [Authorize(Roles = RolesLecturaComprobantes)]
    [ProducesResponseType(typeof(List<ComprobanteVentaDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarComprobantes([FromQuery] int? sucursalId, CancellationToken cancellationToken)
    {
        try { return Ok(await _ventas.ListarComprobantesAsync(sucursalId, cancellationToken)); }
        catch (AlcanceSucursalException ex) { return MapearAlcance(ex); }
    }

    [HttpGet("api/comprobantes-venta/{id:long}")]
    [Authorize(Roles = RolesLecturaComprobantes)]
    [ProducesResponseType(typeof(ComprobanteVentaDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerComprobante(long id, CancellationToken cancellationToken)
    {
        try
        {
            var comp = await _ventas.ObtenerComprobantePorIdAsync(id, cancellationToken);
            return comp is null ? NotFound(new { mensaje = "Comprobante de venta no encontrado." }) : Ok(comp);
        }
        catch (AlcanceSucursalException ex) { return MapearAlcance(ex); }
    }

    [HttpPost("api/comprobantes-venta/{id:long}/generar-cuenta-por-cobrar")]
    [Authorize(Roles = RolesGenerarCxc)]
    [ProducesResponseType(typeof(CuentaPorCobrarDetalleDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> GenerarCuentaPorCobrar(long id, CancellationToken cancellationToken)
    {
        if (!TryUsuarioId(out var usuarioId)) return Forbid();

        try
        {
            var cxc = await _cxc.GenerarDesdeComprobanteAsync(id, usuarioId, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, cxc);
        }
        catch (Fase2OperacionException ex) { return MapearError(ex); }
        catch (AlcanceSucursalException ex) { return MapearAlcance(ex); }
    }

    private bool TryUsuarioId(out int usuarioId)
        => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out usuarioId) && usuarioId > 0;

    private IActionResult MapearError(Fase2OperacionException ex) => ex.Tipo switch
    {
        TipoErrorFase2.NoEncontrado => NotFound(new { mensaje = ex.Message }),
        TipoErrorFase2.NoAutorizado => StatusCode(StatusCodes.Status403Forbidden, new { mensaje = ex.Message }),
        TipoErrorFase2.Conflicto => Conflict(new { mensaje = ex.Message }),
        TipoErrorFase2.NoProcesable => UnprocessableEntity(new { mensaje = ex.Message }),
        _ => BadRequest(new { mensaje = ex.Message })
    };

    private IActionResult MapearAlcance(AlcanceSucursalException ex) => ex.Tipo switch
    {
        TipoErrorAlcanceSucursal.NoAutenticado => Unauthorized(new { mensaje = ex.Message }),
        TipoErrorAlcanceSucursal.AccesoDenegado => StatusCode(StatusCodes.Status403Forbidden, new { mensaje = ex.Message }),
        TipoErrorAlcanceSucursal.NoEncontrado => NotFound(new { mensaje = ex.Message }),
        _ => BadRequest(new { mensaje = ex.Message })
    };
}

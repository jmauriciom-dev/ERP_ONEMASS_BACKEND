using ERP_ONEMASS_BACKEND.Models.DTOs.CuentasPorCobrar;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.CuentasPorCobrar;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Ventas;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers.CuentasPorCobrar;

[ApiController]
[Route("api/cuentas-por-cobrar")]
public sealed class CuentaPorCobrarController : ControllerBase
{
    private const string RolesLectura =
        "ANALISTA_CXC,EJECUTOR_TESORERIA,CONTADOR,CONTADOR_GENERAL," +
        RolesErp.Auditor + "," + RolesErp.Gerencia + "," + RolesErp.AccesoGeneralPruebas;

    private readonly ICuentaPorCobrarService _cxc;

    public CuentaPorCobrarController(ICuentaPorCobrarService cxc) => _cxc = cxc;

    [HttpGet]
    [Authorize(Roles = RolesLectura)]
    [ProducesResponseType(typeof(List<CuentaPorCobrarListaDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar(
        [FromQuery] int? sucursalId,
        [FromQuery] int? clienteId,
        [FromQuery] string? estado,
        CancellationToken cancellationToken)
    {
        try { return Ok(await _cxc.ListarAsync(sucursalId, clienteId, estado, cancellationToken)); }
        catch (AlcanceSucursalException ex) { return MapearAlcance(ex); }
    }

    [HttpGet("{id:long}")]
    [Authorize(Roles = RolesLectura)]
    [ProducesResponseType(typeof(CuentaPorCobrarDetalleDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerPorId(long id, CancellationToken cancellationToken)
    {
        try
        {
            var cxc = await _cxc.ObtenerPorIdAsync(id, cancellationToken);
            return cxc is null ? NotFound(new { mensaje = "Cuenta por Cobrar no encontrada." }) : Ok(cxc);
        }
        catch (AlcanceSucursalException ex) { return MapearAlcance(ex); }
    }

    [HttpGet("{id:long}/movimientos")]
    [Authorize(Roles = RolesLectura)]
    [ProducesResponseType(typeof(List<MovimientoCuentaPorCobrarDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarMovimientos(long id, CancellationToken cancellationToken)
    {
        try { return Ok(await _cxc.ListarMovimientosAsync(id, cancellationToken)); }
        catch (Fase2OperacionException ex) { return MapearError(ex); }
        catch (AlcanceSucursalException ex) { return MapearAlcance(ex); }
    }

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

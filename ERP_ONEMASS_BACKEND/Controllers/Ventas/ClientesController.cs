using System.Security.Claims;
using ERP_ONEMASS_BACKEND.Models.DTOs.Ventas;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Ventas;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers.Ventas;

[ApiController]
[Route("api/clientes")]
public sealed class ClientesController : ControllerBase
{
    private const string RolesLectura =
        "ANALISTA_CXC,VENDEDOR_CAJERO,GESTOR_MAESTROS,EJECUTOR_TESORERIA,CONTADOR,CONTADOR_GENERAL," +
        RolesErp.Auditor + "," + RolesErp.Gerencia + "," + RolesErp.AccesoGeneralPruebas;

    private const string RolesEscritura =
        "ANALISTA_CXC,VENDEDOR_CAJERO,GESTOR_MAESTROS," + RolesErp.AccesoGeneralPruebas;

    private readonly VentasService _ventas;

    public ClientesController(VentasService ventas) => _ventas = ventas;

    [HttpGet]
    [Authorize(Roles = RolesLectura)]
    [ProducesResponseType(typeof(List<ClienteDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
        => Ok(await _ventas.ListarClientesAsync(cancellationToken));

    [HttpPost]
    [Authorize(Roles = RolesEscritura)]
    [ProducesResponseType(typeof(ClienteDto), StatusCodes.Status201Created)]
    public async Task<IActionResult> Crear([FromBody] CrearClienteDto dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        if (!TryUsuarioId(out var usuarioId)) return Forbid();

        try
        {
            var creado = await _ventas.CrearClienteAsync(dto, usuarioId, cancellationToken);
            return CreatedAtAction(nameof(Listar), new { id = creado.ClienteId }, creado);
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

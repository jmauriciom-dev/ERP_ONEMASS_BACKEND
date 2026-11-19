using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros;
using ERP_ONEMASS_BACKEND.Models.DTOs.Maestros;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers;

[ApiController]
[Route("api/proveedores/{proveedorId:int}/precios")]
public sealed class PrecioProveedorProductoBackController(DAPrecioProveedorProducto datos) : ControllerBase
{
    [HttpGet]
    [Authorize(Roles = "GESTOR_MAESTROS,ANALISTA_COMPRAS,ADMIN_ERP,ACCESO_GENERAL_PRUEBAS")]
    public async Task<IActionResult> Listar(int proveedorId, [FromQuery] bool soloVigentes = false)
        => Ok(await datos.ListarAsync(proveedorId, soloVigentes));

    [HttpPut("{productoId:int}")]
    [Authorize(Roles = "GESTOR_MAESTROS,ADMIN_ERP,ACCESO_GENERAL_PRUEBAS")]
    public async Task<IActionResult> Guardar(int proveedorId, int productoId, [FromBody] PrecioProveedorProductoGuardarDto dto)
    {
        try { return Ok(await datos.GuardarAsync(proveedorId, productoId, dto)); }
        catch (InvalidOperationException ex) { return BadRequest(new { mensaje = ex.Message }); }
    }
}

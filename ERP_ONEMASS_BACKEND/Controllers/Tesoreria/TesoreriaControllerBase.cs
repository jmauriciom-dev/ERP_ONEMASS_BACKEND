using System.Security.Claims;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Tesoreria;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers.Tesoreria;

public abstract class TesoreriaControllerBase : ControllerBase
{
    protected bool TryObtenerUsuarioId(out int usuarioId)
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(claim, out usuarioId) && usuarioId > 0;
    }

    protected IActionResult MapearAlcance(AlcanceSucursalException ex) => ex.Tipo switch
    {
        TipoErrorAlcanceSucursal.NoAutenticado => Unauthorized(new { mensaje = ex.Message }),
        TipoErrorAlcanceSucursal.AccesoDenegado => StatusCode(StatusCodes.Status403Forbidden, new { mensaje = ex.Message }),
        TipoErrorAlcanceSucursal.NoEncontrado => NotFound(new { mensaje = ex.Message }),
        _ => BadRequest(new { mensaje = ex.Message })
    };

    protected IActionResult MapearTesoreria(TesoreriaOperacionException ex)
    {
        var cuerpo = new { mensaje = ex.Message };
        return ex.Tipo switch
        {
            TipoErrorTesoreria.NoEncontrado => NotFound(cuerpo),
            TipoErrorTesoreria.Conflicto => Conflict(cuerpo),
            TipoErrorTesoreria.NoAutorizado => StatusCode(StatusCodes.Status403Forbidden, cuerpo),
            TipoErrorTesoreria.NoProcesable => UnprocessableEntity(cuerpo),
            _ => BadRequest(cuerpo)
        };
    }

    protected async Task<IActionResult> EjecutarAsync(
        Func<Task<IActionResult>> accion,
        ILogger logger,
        string mensajeErrorInesperado)
    {
        try
        {
            return await accion();
        }
        catch (AlcanceSucursalException ex)
        {
            return MapearAlcance(ex);
        }
        catch (TesoreriaOperacionException ex)
        {
            return MapearTesoreria(ex);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, mensajeErrorInesperado);
            return StatusCode(StatusCodes.Status500InternalServerError, new { mensaje = mensajeErrorInesperado });
        }
    }
}

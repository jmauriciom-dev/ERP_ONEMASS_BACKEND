using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Compras;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Controllers;

internal static class SolicitudPedidoApiErrores
{
    public static IActionResult Mapear(Exception exception, ILogger logger)
    {
        if (exception is AlcanceSucursalException alcanceException)
        {
            return alcanceException.Tipo switch
            {
                TipoErrorAlcanceSucursal.DatosInvalidos => new BadRequestObjectResult(new { mensaje = alcanceException.Message }),
                TipoErrorAlcanceSucursal.NoAutenticado => new UnauthorizedObjectResult(new { mensaje = alcanceException.Message }),
                TipoErrorAlcanceSucursal.AccesoDenegado => new ObjectResult(new { mensaje = alcanceException.Message })
                {
                    StatusCode = StatusCodes.Status403Forbidden
                },
                TipoErrorAlcanceSucursal.NoEncontrado => new NotFoundObjectResult(new { mensaje = alcanceException.Message }),
                TipoErrorAlcanceSucursal.NoProcesable => new ObjectResult(new { mensaje = alcanceException.Message })
                {
                    StatusCode = StatusCodes.Status422UnprocessableEntity
                },
                _ => new ObjectResult(new { mensaje = "No fue posible procesar la solicitud." })
                {
                    StatusCode = StatusCodes.Status500InternalServerError
                }
            };
        }

        if (exception is SolicitudPedidoConflictoException)
        {
            return new ConflictObjectResult(new { mensaje = exception.Message });
        }

        if (exception is SolicitudPedidoValidacionException)
        {
            return new BadRequestObjectResult(new { mensaje = exception.Message });
        }

        if (exception is DbUpdateConcurrencyException)
        {
            return new ConflictObjectResult(new { mensaje = "La solicitud fue modificada por otro usuario. Vuelve a cargarla e inténtalo de nuevo." });
        }

        logger.LogError(exception, "Error inesperado al procesar una SolicitudPedido.");
        return new ObjectResult(new { mensaje = "Ocurrió un error interno al procesar la solicitud." })
        {
            StatusCode = StatusCodes.Status500InternalServerError
        };
    }
}

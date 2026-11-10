using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros;
using Microsoft.AspNetCore.Mvc;

namespace ERP_ONEMASS_BACKEND.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RecepcionesController : ControllerBase
{
    private readonly DARecepcion _da;

    public RecepcionesController(DARecepcion da)
    {
        _da = da;
    }

   
}

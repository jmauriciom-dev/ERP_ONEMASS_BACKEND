using ERP_ONEMASS_BACKEND.Servicios;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros;

public class DARecepcion
{
    private readonly ApplicationDbContext _db;
    private readonly ISunatService _sunat;

    public DARecepcion(ApplicationDbContext db, ISunatService sunat)
    {
        _db = db;
        _sunat = sunat;
    }

    
}

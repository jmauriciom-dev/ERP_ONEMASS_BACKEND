using ERP_ONEMASS_BACKEND.Models.DTOs.Maestros;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros
{
    public class DACuentaContable
    {
        private readonly ApplicationDbContext _context;

        public DACuentaContable(
            ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<CuentaContableListaDto>>
            ListarAsync()
        {
            return await _context.CuentaContable
                .AsNoTracking()
                .Where(x => x.Habilitado)
                .OrderBy(x => x.Codigo)
                .Select(x => new CuentaContableListaDto(
                    x.CuentaContableId,
                    x.Codigo,
                    x.Nombre,
                    x.NaturalezaCodigo,
                    x.PermiteMovimiento,
                    x.Habilitado
                ))
                .ToListAsync();
        }
    }
}
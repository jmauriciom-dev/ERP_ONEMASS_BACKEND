using ERP_ONEMASS_BACKEND.Models.DTOs.Maestros;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros
{
    public class DAMoneda
    {
        private readonly ApplicationDbContext _context;

        public DAMoneda(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<MonedaListaDto>>
            ListarAsync()
        {
            return await _context.Moneda
                .AsNoTracking()
                .Where(x => x.Habilitada)
                .OrderByDescending(x => x.EsMonedaBase)
                .ThenBy(x => x.Nombre)
                .Select(x => new MonedaListaDto(
                    x.MonedaCodigo,
                    x.Nombre,
                    x.Simbolo,
                    x.EsMonedaBase,
                    x.Habilitada
                ))
                .ToListAsync();
        }
    }
}
using ERP_ONEMASS_BACKEND.Models.DTOs.Maestros;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros
{
    public class DACentroCosto
    {
        private readonly ApplicationDbContext _context;

        public DACentroCosto(
            ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<CentroCostoListaDto>>
            ListarAsync()
        {
            return await _context.CentrosCosto
                .AsNoTracking()
                .Where(x => x.Habilitado)
                .OrderBy(x => x.Codigo)
                .Select(x => new CentroCostoListaDto(
                    x.CentroCostoId,
                    x.Codigo,
                    x.Nombre,
                    x.Descripcion,
                    x.CentroCostoPadreId,
                    x.Habilitado
                ))
                .ToListAsync();
        }
    }
}
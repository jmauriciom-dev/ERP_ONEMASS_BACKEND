using ERP_ONEMASS_BACKEND.Models.DTOs.Maestros;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros
{
    public class DAEntidadBancaria
    {
        private readonly ApplicationDbContext _context;

        public DAEntidadBancaria(
            ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<EntidadBancariaListaDto>>
            ListarAsync()
        {
            return await _context.EntidadBancaria
                .AsNoTracking()
                .Where(x => x.Habilitado)
                .OrderBy(x => x.Nombre)
                .Select(x => new EntidadBancariaListaDto(
                    x.EntidadBancariaId,
                    x.Codigo,
                    x.Nombre,
                    x.Ruc,
                    x.CodigoSbs,
                    x.Habilitado
                ))
                .ToListAsync();
        }
    }
}
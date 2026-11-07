using ERP_ONEMASS_BACKEND.Models.DTOs.Maestros;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros
{
    public class DACondicionPago
    {
        private readonly ApplicationDbContext _context;

        public DACondicionPago(
            ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<CondicionPagoListaDto>>
            ListarAsync()
        {
            return await _context.CondicionPago
                .AsNoTracking()
                .Where(x => x.Habilitado)
                .OrderBy(x => x.DiasCredito)
                .ThenBy(x => x.Nombre)
                .Select(x => new CondicionPagoListaDto(
                    x.CondicionPagoId,
                    x.Codigo,
                    x.Nombre,
                    x.DiasCredito,
                    x.EsContado,
                    x.PermiteCuotas,
                    x.CantidadCuotas,
                    x.Habilitado
                ))
                .ToListAsync();
        }
    }
}
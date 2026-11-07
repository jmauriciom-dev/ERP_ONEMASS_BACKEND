using ERP_ONEMASS_BACKEND.Models.DTOs.Maestros;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros
{
    public class DATipoCambio
    {
        private readonly ApplicationDbContext _context;

        public DATipoCambio(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<TipoCambioListaDto>>
            ListarAsync()
        {
            return await _context.TipoCambio
                .AsNoTracking()
                .OrderByDescending(x => x.Fecha)
                .ThenBy(x => x.MonedaOrigenCodigo)
                .Select(x => new TipoCambioListaDto(
                    x.TipoCambioId,
                    x.Fecha,
                    x.MonedaOrigenCodigo,
                    x.MonedaDestinoCodigo,
                    x.TasaCompra,
                    x.TasaVenta,
                    x.Fuente
                ))
                .ToListAsync();
        }
    }
}
using ERP_ONEMASS_BACKEND.Models.DTOs.Maestros;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros
{
    public class DATipoComprobante
    {
        private readonly ApplicationDbContext _context;

        public DATipoComprobante(
            ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<TipoComprobanteListaDto>>
            ListarAsync()
        {
            return await _context.TipoComprobante
                .AsNoTracking()
                .Where(x => x.Habilitado)
                .OrderBy(x => x.Nombre)
                .Select(x => new TipoComprobanteListaDto(
                    x.TipoComprobanteCodigo,
                    x.Nombre,
                    x.CodigoSunat,
                    x.IncrementaDeuda,
                    x.DisminuyeDeuda,
                    x.RequiereSerie,
                    x.Habilitado
                ))
                .ToListAsync();
        }
    }
}

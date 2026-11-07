using ERP_ONEMASS_BACKEND.Models.DTOs.Maestros;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros
{
    public class DACuentaBancaria
    {
        private readonly ApplicationDbContext _context;

        public DACuentaBancaria(
            ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<CuentaBancariaListaDto>>
            ListarAsync()
        {
            return await _context.CuentaBancaria
                .AsNoTracking()
                .Where(x => x.Habilitado)
                .OrderBy(x => x.EntidadBancaria.Nombre)
                .ThenBy(x => x.NumeroCuenta)
                .Select(x => new CuentaBancariaListaDto(
                    x.CuentaBancariaId,
                    x.EntidadBancariaId,
                    x.EntidadBancaria.Nombre,
                    x.MonedaCodigo,
                    x.Moneda.Nombre,
                    x.NumeroCuenta,
                    x.CodigoCuentaInterbancario,
                    x.Titular,
                    x.TipoCuentaCodigo,
                    x.LimiteOperacion,
                    x.PermitePagos,
                    x.Habilitado
                ))
                .ToListAsync();
        }
    }
}
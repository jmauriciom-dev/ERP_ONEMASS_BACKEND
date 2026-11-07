using ERP_ONEMASS_BACKEND.Models.DTOs.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros
{
    public class DAProveedor
    {
        private readonly ApplicationDbContext _context;

        public DAProveedor(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<ProveedorListaDto>>
            GetProveedorAsync()
        {
            return await ProyectarProveedor(
                    _context.Proveedor
                        .AsNoTracking()
                        .OrderBy(p => p.RazonSocial)
                )
                .ToListAsync();
        }

        public async Task<ProveedorListaDto?>
            GetProveedorPorIdAsync(int proveedorId)
        {
            return await ProyectarProveedor(
                    _context.Proveedor
                        .AsNoTracking()
                        .Where(p =>
                            p.ProveedorId == proveedorId
                        )
                )
                .FirstOrDefaultAsync();
        }

        public async Task<ProveedorListaDto?>
            RegistrarProveedorAsync(
                ProveedorGuardarDto dto)
        {
            var ruc = dto.Ruc.Trim();

            var razonSocial =
                dto.RazonSocial.Trim();

            var monedaCodigo = dto.MonedaCodigo
                .Trim()
                .ToUpperInvariant();

            if (string.IsNullOrWhiteSpace(razonSocial))
            {
                throw new InvalidOperationException(
                    "La razón social es obligatoria."
                );
            }

            var rucDuplicado = await _context.Proveedor
                .AsNoTracking()
                .AnyAsync(p => p.Ruc == ruc);

            if (rucDuplicado)
            {
                return null;
            }

            var monedaExiste = await _context.Moneda
                .AsNoTracking()
                .AnyAsync(m =>
                    m.MonedaCodigo == monedaCodigo &&
                    m.Habilitada
                );

            if (!monedaExiste)
            {
                throw new InvalidOperationException(
                    "La moneda no existe o está inhabilitada."
                );
            }

            var proveedor = new Proveedor
            {
                Ruc = ruc,
                RazonSocial = razonSocial,

                NombreComercial =
                    NormalizarTextoOpcional(
                        dto.NombreComercial
                    ),

                Correo =
                    NormalizarTextoOpcional(
                        dto.Correo
                    ),

                Telefono =
                    NormalizarTextoOpcional(
                        dto.Telefono
                    ),

                Direccion =
                    NormalizarTextoOpcional(
                        dto.Direccion
                    ),

                MonedaCodigo = monedaCodigo,

                CondicionPagoDias =
                    dto.CondicionPagoDias,

                Estado = "ACTIVO",
                Habilitado = true,
                FechaCreacion = DateTime.UtcNow
            };

            _context.Proveedor.Add(proveedor);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                var existeDespuesDelError =
                    await _context.Proveedor
                        .AsNoTracking()
                        .AnyAsync(p => p.Ruc == ruc);

                if (existeDespuesDelError)
                {
                    return null;
                }

                throw;
            }

            return await GetProveedorPorIdAsync(
                proveedor.ProveedorId
            );
        }

        private static IQueryable<ProveedorListaDto>
            ProyectarProveedor(
                IQueryable<Proveedor> consulta)
        {
            return consulta.Select(
                p => new ProveedorListaDto(
                    p.ProveedorId,
                    p.Ruc,
                    p.RazonSocial,
                    p.NombreComercial,
                    p.Correo,
                    p.Telefono,
                    p.Direccion,
                    p.MonedaCodigo,
                    p.Moneda.Nombre,
                    p.CondicionPagoDias,
                    p.Estado,
                    p.Habilitado
                )
            );
        }

        private static string?
            NormalizarTextoOpcional(string? valor)
        {
            return string.IsNullOrWhiteSpace(valor)
                ? null
                : valor.Trim();
        }
    }
}
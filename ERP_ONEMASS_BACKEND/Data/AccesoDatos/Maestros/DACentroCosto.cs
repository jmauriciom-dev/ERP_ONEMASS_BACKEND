using ERP_ONEMASS_BACKEND.Models.DTOs.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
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
            return await _context.CentroCosto
                .AsNoTracking()
                .OrderBy(x => x.Codigo)
                .Select(x => new CentroCostoListaDto(
                    x.CentroCostoId,
                    x.Codigo,
                    x.Nombre,
                    x.Descripcion,
                    x.CentroCostoPadreId
                ))
                .ToListAsync();
        }

        public async Task<(CentroCostoListaDto? Creado, string? Error, bool EsConflicto)> CrearAsync(
            CentroCostoCrearDto dto,
            CancellationToken cancellationToken = default)
        {
            var codigo = dto.Codigo.Trim().ToUpperInvariant();
            if (await _context.CentroCosto.AsNoTracking().AnyAsync(x => x.Codigo == codigo, cancellationToken))
                return (null, $"Ya existe un centro de costo con código '{codigo}'.", true);

            if (dto.CentroCostoPadreId.HasValue)
            {
                var padreExiste = await _context.CentroCosto.AsNoTracking()
                    .AnyAsync(x => x.CentroCostoId == dto.CentroCostoPadreId.Value, cancellationToken);
                if (!padreExiste)
                    return (null, $"El centro de costo padre {dto.CentroCostoPadreId.Value} no existe.", false);
            }

            var entidad = new CentroCosto
            {
                Codigo = codigo,
                Nombre = dto.Nombre.Trim(),
                Descripcion = string.IsNullOrWhiteSpace(dto.Descripcion) ? null : dto.Descripcion.Trim(),
                CentroCostoPadreId = dto.CentroCostoPadreId
            };

            _context.CentroCosto.Add(entidad);
            await _context.SaveChangesAsync(cancellationToken);

            return (new CentroCostoListaDto(
                entidad.CentroCostoId,
                entidad.Codigo,
                entidad.Nombre,
                entidad.Descripcion,
                entidad.CentroCostoPadreId), null, false);
        }
    }
}
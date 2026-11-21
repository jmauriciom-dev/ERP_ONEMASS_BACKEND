using ERP_ONEMASS_BACKEND.Models.DTOs.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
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

        public async Task<(CondicionPagoListaDto? Creada, string? Error, bool EsConflicto)> CrearAsync(
            CondicionPagoCrearDto dto,
            int usuarioId,
            CancellationToken cancellationToken = default)
        {
            var codigo = dto.Codigo.Trim().ToUpperInvariant();
            var nombre = dto.Nombre.Trim();

            if (dto.EsContado && dto.DiasCredito != 0)
                return (null, "Una condición de pago al contado debe tener 0 días de crédito.", false);

            if (!dto.EsContado && dto.DiasCredito <= 0)
                return (null, "Una condición de pago al crédito debe tener al menos 1 día de crédito.", false);

            if (dto.PermiteCuotas && (!dto.CantidadCuotas.HasValue || dto.CantidadCuotas.Value < 2))
                return (null, "Si permite cuotas, debe indicar CantidadCuotas >= 2.", false);

            var existe = await _context.CondicionPago.AsNoTracking()
                .AnyAsync(x => x.Codigo == codigo, cancellationToken);
            if (existe)
                return (null, $"Ya existe una condición de pago con código '{codigo}'.", true);

            var entidad = new CondicionPago
            {
                Codigo = codigo,
                Nombre = nombre,
                DiasCredito = dto.DiasCredito,
                EsContado = dto.EsContado,
                PermiteCuotas = dto.PermiteCuotas,
                CantidadCuotas = dto.PermiteCuotas ? dto.CantidadCuotas : null,
                FechaCreacion = DateTime.UtcNow,
                CreadoPorUsuarioId = usuarioId,
                Habilitado = true,
                RowVersion = [1, 0, 0, 0, 0, 0, 0, 1]
            };

            try
            {
                _context.CondicionPago.Add(entidad);
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException)
            {
                return (null, $"Conflicto de integridad al registrar la condición de pago '{codigo}'.", true);
            }

            return (new CondicionPagoListaDto(
                entidad.CondicionPagoId,
                entidad.Codigo,
                entidad.Nombre,
                entidad.DiasCredito,
                entidad.EsContado,
                entidad.PermiteCuotas,
                entidad.CantidadCuotas,
                entidad.Habilitado), null, false);
        }
    }
}
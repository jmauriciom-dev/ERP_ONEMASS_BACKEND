using ERP_ONEMASS_BACKEND.Models.DTOs.Compras;
using ERP_ONEMASS_BACKEND.Models.Entidades.Compras;
using ERP_ONEMASS_BACKEND.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Compras
{
    /// <summary>
    /// Solicitud de pedido (PO.01 - Etapa 2).
    /// Flujo: PENDIENTE_AUTORIZACION -> APROBADA | RECHAZADA (se corrige y vuelve a PENDIENTE_AUTORIZACION).
    /// </summary>
    public class DASolicitudPedido
    {
        private readonly ApplicationDbContext _context;

        public DASolicitudPedido(ApplicationDbContext context)
        {
            _context = context;
        }

        // ---------- Consultas ----------

        public async Task<List<SolicitudPedidoListaDto>> ListarAsync(string? estado, int? solicitanteId = null)
        {
            var consulta = _context.SolicitudPedido
                .AsNoTracking()
                .Where(s => s.Habilitado);

            if (solicitanteId.HasValue)
                consulta = consulta.Where(s => s.CreadoPorUsuarioId == solicitanteId);

            if (!string.IsNullOrWhiteSpace(estado))
            {
                var e = estado.Trim().ToUpperInvariant();
                consulta = consulta.Where(s => s.Estado == e);
            }

            return await consulta
                .OrderByDescending(s => s.Id)
                .Select(s => new SolicitudPedidoListaDto(
                    s.Id,
                    s.Numero,
                    s.AreaSolicitante,
                    s.Tipo,
                    s.FechaSolicitud,
                    s.Detalles.Count(),
                    s.Estado,
                    _context.SolicitudCotizacionSolicitud
                        .Where(v => v.SolicitudPedidoId == s.Id)
                        .OrderByDescending(v => v.SolicitudCotizacionId)
                        .Select(v => (long?)v.SolicitudCotizacionId)
                        .FirstOrDefault(),
                    _context.OrdenCompra
                        .Where(o => o.Habilitado && o.SolicitudCotizacionId != null &&
                            _context.SolicitudCotizacionSolicitud.Any(v =>
                                v.SolicitudPedidoId == s.Id && v.SolicitudCotizacionId == o.SolicitudCotizacionId))
                        .OrderByDescending(o => o.Id)
                        .Select(o => (long?)o.Id)
                        .FirstOrDefault()))
                .ToListAsync();
        }

        public async Task<SolicitudPedidoDto?> ObtenerAsync(long id, int? solicitanteId = null)
        {
            return await _context.SolicitudPedido
                .AsNoTracking()
                .Where(s => s.Id == id && s.Habilitado
                    && (!solicitanteId.HasValue || s.CreadoPorUsuarioId == solicitanteId))
                .Select(s => new SolicitudPedidoDto(
                    s.Id,
                    s.Numero,
                    s.AreaSolicitante,
                    s.CentroCostoId,
                    s.Tipo,
                    s.FechaSolicitud,
                    s.Observacion,
                    s.Estado,
                    s.FechaDecision,
                    s.MotivoRechazo,
                    s.Detalles
                        .OrderBy(d => d.NumeroLinea)
                        .Select(d => new SolicitudPedidoDetalleDto(
                            d.Id,
                            d.NumeroLinea,
                            d.ProductoId,
                            d.Producto == null ? null : d.Producto.SKU,
                            d.Descripcion,
                            d.Unidad,
                            d.Cantidad))
                        .ToList()))
                .FirstOrDefaultAsync();
        }

        // ---------- Registrar / Corregir ----------

        public async Task<SolicitudPedidoDto> CrearAsync(SolicitudPedidoGuardarDto dto, int? solicitanteId = null)
        {
            var tipo = await ValidarCabeceraAsync(dto);
            var detalles = await ConstruirDetallesAsync(dto, tipo);
            var fecha = dto.FechaSolicitud == default ? ComprasUtil.HoyPeru() : dto.FechaSolicitud;

            var solicitud = new SolicitudPedido
            {
                Numero = await GenerarNumeroAsync(fecha.Year),
                AreaSolicitante = dto.AreaSolicitante.Trim(),
                CreadoPorUsuarioId = solicitanteId,
                CentroCostoId = dto.CentroCostoId,
                Tipo = tipo,
                FechaSolicitud = fecha,
                Observacion = ComprasUtil.Normalizar(dto.Observacion),
                Estado = EstadoSolicitudPedido.PendienteAutorizacion,
                Habilitado = true,
                FechaCreacion = DateTime.UtcNow
            };

            foreach (var d in detalles)
            {
                solicitud.Detalles.Add(d);
            }

            _context.SolicitudPedido.Add(solicitud);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                throw new InvalidOperationException(
                    "No se pudo guardar la solicitud. Revisa los datos e inténtalo de nuevo.");
            }

            return (await ObtenerAsync(solicitud.Id))!;
        }

        // Actividad "Corregir solicitud": solo si la jefatura la rechazó. Vuelve a autorización.
        public async Task<SolicitudPedidoDto?> CorregirAsync(
            long id, SolicitudPedidoGuardarDto dto, int? solicitanteId = null, int? actorId = null)
        {
            var solicitud = await _context.SolicitudPedido
                .FirstOrDefaultAsync(s => s.Id == id && s.Habilitado
                    && (!solicitanteId.HasValue || s.CreadoPorUsuarioId == solicitanteId));

            if (solicitud is null) return null;

            if (solicitud.Estado != EstadoSolicitudPedido.Rechazada)
            {
                throw new InvalidOperationException("Solo se pueden corregir solicitudes RECHAZADAS.");
            }

            var tipo = await ValidarCabeceraAsync(dto);
            var detalles = await ConstruirDetallesAsync(dto, tipo);

            var estrategia = _context.Database.CreateExecutionStrategy();
            var intentos = 0;
            await estrategia.ExecuteAsync(async () =>
            {
                if (++intentos > 1)
                    throw new InvalidOperationException("Se interrumpió la conexión. Comprueba el estado de la solicitud antes de reintentar.");

                await using var transaccion = await _context.Database.BeginTransactionAsync();
                try
                {
                    await _context.SolicitudPedidoDetalle
                        .Where(d => d.SolicitudPedidoId == id)
                        .ExecuteDeleteAsync();

                    solicitud.AreaSolicitante = dto.AreaSolicitante.Trim();
                    solicitud.CentroCostoId = dto.CentroCostoId;
                    solicitud.Tipo = tipo;
                    solicitud.Observacion = ComprasUtil.Normalizar(dto.Observacion);
                    solicitud.Estado = EstadoSolicitudPedido.PendienteAutorizacion;
                    solicitud.MotivoRechazo = null;
                    solicitud.FechaDecision = null;
                    solicitud.FechaModificacion = DateTime.UtcNow;
                    solicitud.ModificadoPorUsuarioId = actorId;

                    foreach (var d in detalles)
                    {
                        solicitud.Detalles.Add(d);
                    }

                    await _context.SaveChangesAsync();
                    await transaccion.CommitAsync();
                }
                catch (DbUpdateException)
                {
                    await transaccion.RollbackAsync();
                    throw new InvalidOperationException(
                        "No se pudo corregir la solicitud. Revisa los datos e inténtalo de nuevo.");
                }
            });

            return await ObtenerAsync(id);
        }

        // ---------- Autorización de la jefatura ----------

        public async Task<SolicitudPedidoDto?> AprobarAsync(long id, int? actorId = null)
        {
            var solicitud = await _context.SolicitudPedido
                .FirstOrDefaultAsync(s => s.Id == id && s.Habilitado);

            if (solicitud is null) return null;

            if (solicitud.Estado != EstadoSolicitudPedido.PendienteAutorizacion)
            {
                throw new InvalidOperationException(
                    "Solo se puede aprobar una solicitud PENDIENTE_AUTORIZACION.");
            }

            solicitud.Estado = EstadoSolicitudPedido.Aprobada;
            solicitud.FechaDecision = DateTime.UtcNow;
            solicitud.MotivoRechazo = null;
            solicitud.FechaModificacion = DateTime.UtcNow;
            solicitud.ModificadoPorUsuarioId = actorId;

            await _context.SaveChangesAsync();
            return await ObtenerAsync(id);
        }

        public async Task<SolicitudPedidoDto?> RechazarAsync(long id, string motivo, int? actorId = null)
        {
            var solicitud = await _context.SolicitudPedido
                .FirstOrDefaultAsync(s => s.Id == id && s.Habilitado);

            if (solicitud is null) return null;

            if (solicitud.Estado != EstadoSolicitudPedido.PendienteAutorizacion)
            {
                throw new InvalidOperationException(
                    "Solo se puede rechazar una solicitud PENDIENTE_AUTORIZACION.");
            }

            solicitud.Estado = EstadoSolicitudPedido.Rechazada;
            solicitud.FechaDecision = DateTime.UtcNow;
            solicitud.MotivoRechazo = motivo.Trim();
            solicitud.FechaModificacion = DateTime.UtcNow;
            solicitud.ModificadoPorUsuarioId = actorId;

            await _context.SaveChangesAsync();
            return await ObtenerAsync(id);
        }

        // ---------- Auxiliares ----------

        // Valida la cabecera y devuelve el tipo normalizado.
        private async Task<string> ValidarCabeceraAsync(SolicitudPedidoGuardarDto dto)
        {
            var tipo = dto.Tipo.Trim().ToUpperInvariant();

            if (tipo != TipoSolicitudPedido.Material && tipo != TipoSolicitudPedido.Activo && tipo != TipoSolicitudPedido.Servicio)
            {
                throw new InvalidOperationException("El tipo debe ser MATERIAL, ACTIVO o SERVICIO.");
            }

            if (string.IsNullOrWhiteSpace(dto.AreaSolicitante))
            {
                throw new InvalidOperationException("El área solicitante es obligatoria.");
            }

            if (dto.Detalles is null || dto.Detalles.Count == 0)
            {
                throw new InvalidOperationException("La solicitud debe tener al menos un ítem.");
            }

            if (dto.CentroCostoId is not null)
            {
                var centroOk = await _context.CentroCosto.AsNoTracking()
                    .AnyAsync(c => c.CentroCostoId == dto.CentroCostoId);

                if (!centroOk)
                {
                    throw new InvalidOperationException("El centro de costo no existe.");
                }
            }

            return tipo;
        }

        private async Task<List<SolicitudPedidoDetalle>> ConstruirDetallesAsync(
            SolicitudPedidoGuardarDto dto, string tipo)
        {
            var detalles = new List<SolicitudPedidoDetalle>();
            var linea = 1;

            if (dto.Detalles.Any(d => d.Cantidad <= 0 || d.Cantidad != decimal.Truncate(d.Cantidad)))
                throw new InvalidOperationException("Las cantidades deben ser unidades enteras mayores que cero.");

            if (tipo == TipoSolicitudPedido.Material || tipo == TipoSolicitudPedido.Activo)
            {
                if (dto.Detalles.Any(d => d.ProductoId is null))
                {
                    throw new InvalidOperationException(
                        "En una solicitud de materiales o activos cada línea debe tener un producto.");
                }

                var ids = dto.Detalles.Select(d => d.ProductoId!.Value).ToList();

                if (ids.Distinct().Count() != ids.Count)
                {
                    throw new InvalidOperationException("No repitas el mismo producto en la solicitud.");
                }

                var productos = await _context.Producto
                    .AsNoTracking()
                    .Include(p => p.UnidadMedida)
                    .Where(p => ids.Contains(p.Id) && p.Activo && p.Habilitado && p.TipoCatalogo == tipo)
                    .ToListAsync();

                if (productos.Count != ids.Count)
                {
                    throw new InvalidOperationException(
                        $"Uno o más artículos no existen, están inactivos o no pertenecen al catálogo {tipo}.");
                }

                foreach (var d in dto.Detalles)
                {
                    var producto = productos.First(p => p.Id == d.ProductoId);

                    detalles.Add(new SolicitudPedidoDetalle
                    {
                        NumeroLinea = linea++,
                        ProductoId = producto.Id,
                        Descripcion = ComprasUtil.Truncar(producto.Nombre, 200),
                        Unidad = producto.UnidadMedida?.Abreviatura ?? "UND",
                        Cantidad = d.Cantidad
                    });
                }
            }
            else
            {
                var servicios = await _context.CatalogoServicio.AsNoTracking()
                    .Where(s => s.Activo && s.Habilitado).Select(s => s.Nombre).ToListAsync();
                foreach (var d in dto.Detalles)
                {
                    if (string.IsNullOrWhiteSpace(d.Descripcion))
                    {
                        throw new InvalidOperationException(
                            "En una solicitud de servicios cada línea necesita una descripción.");
                    }
                    if (d.ProductoId is not null || !servicios.Contains(d.Descripcion.Trim(), StringComparer.OrdinalIgnoreCase))
                        throw new InvalidOperationException("Selecciona un servicio activo del catálogo.");

                    detalles.Add(new SolicitudPedidoDetalle
                    {
                        NumeroLinea = linea++,
                        ProductoId = null,
                        Descripcion = d.Descripcion.Trim(),
                        Unidad = "SERV",
                        Cantidad = d.Cantidad
                    });
                }
            }

            return detalles;
        }

        private async Task<string> GenerarNumeroAsync(int anio)
        {
            var prefijo = $"SP-{anio}-";

            var ultimo = await _context.SolicitudPedido
                .AsNoTracking()
                .Where(s => s.Numero.StartsWith(prefijo))
                .OrderByDescending(s => s.Numero)
                .Select(s => s.Numero)
                .FirstOrDefaultAsync();

            return ComprasUtil.SiguienteNumero(prefijo, ultimo);
        }
    }
}

using ERP_ONEMASS_BACKEND.Models.DTOs.Compras;
using ERP_ONEMASS_BACKEND.Models.Entidades.Compras;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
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
        private readonly ISucursalScopeService _sucursalScope;

        public DASolicitudPedido(ApplicationDbContext context, ISucursalScopeService sucursalScope)
        {
            _context = context;
            _sucursalScope = sucursalScope;
        }

        // ---------- Consultas ----------

        public async Task<List<SolicitudPedidoListaDto>> ListarAsync(
            string? estado,
            int? solicitanteId = null,
            CancellationToken cancellationToken = default,
            int? sucursalId = null)
        {
            var alcance = await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
            var consulta = _context.SolicitudPedido
                .AsNoTracking()
                .Where(s => s.Habilitado);

            if (sucursalId.HasValue)
            {
                await _sucursalScope.ValidarConsultaSucursalAsync(sucursalId.Value, cancellationToken);
                consulta = consulta.Where(s => s.SucursalId == sucursalId.Value);
            }
            else if (!alcance.AlcanceGlobalConsulta)
            {
                var sucursalesConsulta = alcance.SucursalesConsultaIds.ToArray();
                consulta = consulta.Where(s => s.SucursalId.HasValue && sucursalesConsulta.Contains(s.SucursalId.Value));
            }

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
                    s.SucursalId,
                    s.Sucursal == null ? null : s.Sucursal.Codigo,
                    s.Sucursal == null ? null : s.Sucursal.Nombre,
                    s.Sucursal == null ? null : s.Sucursal.TipoSucursal,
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
                        .FirstOrDefault(),
                    s.CreadoPorUsuarioId))
                .ToListAsync(cancellationToken);
        }

        public async Task<SolicitudPedidoDto?> ObtenerAsync(
            long id,
            int? solicitanteId = null,
            CancellationToken cancellationToken = default)
        {
            var solicitud = await _context.SolicitudPedido
                .AsNoTracking()
                .Where(s => s.Id == id && s.Habilitado)
                .FirstOrDefaultAsync(cancellationToken);

            if (solicitud is null)
            {
                return null;
            }

            await ValidarPermisoConsultaAsync(solicitud, cancellationToken);

            if (solicitanteId.HasValue && solicitud.CreadoPorUsuarioId != solicitanteId)
            {
                return null;
            }

            return await _context.SolicitudPedido
                .AsNoTracking()
                .Where(s => s.Id == id && s.Habilitado)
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
                    s.SucursalId,
                    s.Sucursal == null ? null : s.Sucursal.Codigo,
                    s.Sucursal == null ? null : s.Sucursal.Nombre,
                    s.Sucursal == null ? null : s.Sucursal.TipoSucursal,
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
                        .ToList(),
                    s.CreadoPorUsuarioId))
                .FirstOrDefaultAsync(cancellationToken);
        }

        public Task<bool> EsCreadorAsync(long id, int usuarioId, CancellationToken cancellationToken = default) =>
            _context.SolicitudPedido.AsNoTracking()
                .AnyAsync(s => s.Id == id && s.CreadoPorUsuarioId == usuarioId, cancellationToken);

        public async Task<bool> PuedeDecidirAsync(
            long id,
            int usuarioId,
            bool accesoGlobal,
            CancellationToken cancellationToken = default)
        {
            if (accesoGlobal) return true;
            var creador = await _context.SolicitudPedido.AsNoTracking()
                .Where(s => s.Id == id)
                .Select(s => s.CreadoPorUsuarioId)
                .FirstOrDefaultAsync(cancellationToken);
            return creador.HasValue && creador.Value != usuarioId;
        }

        // ---------- Registrar / Corregir ----------

        public async Task<SolicitudPedidoDto> CrearAsync(
            SolicitudPedidoGuardarDto dto,
            CancellationToken cancellationToken = default,
            int? actorId = null)
        {
            if (dto.SucursalId <= 0)
            {
                throw new AlcanceSucursalException(
                    TipoErrorAlcanceSucursal.DatosInvalidos,
                    "La sucursal es obligatoria y debe ser válida.");
            }

            var fecha = dto.FechaSolicitud == default ? ComprasUtil.HoyPeru() : dto.FechaSolicitud;
            var estrategia = _context.Database.CreateExecutionStrategy();
            var intentos = 0;
            long solicitudId = 0;

            await estrategia.ExecuteAsync(async () =>
            {
                if (++intentos > 1)
                {
                    throw new SolicitudPedidoConflictoException(
                        "Se interrumpió la conexión. Comprueba el estado de la solicitud antes de reintentar.");
                }

                await using var transaccion = await _context.Database.BeginTransactionAsync(cancellationToken);
                try
                {
                    var alcance = await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
                    var usuarioId = ResolverActorId(actorId, alcance.UsuarioId);
                    await _sucursalScope.ValidarOperacionSucursalAsync(dto.SucursalId, cancellationToken);

                    var tipo = await ValidarCabeceraAsync(dto, cancellationToken);
                    var detalles = await ConstruirDetallesAsync(dto, tipo, cancellationToken);
                    var numero = await GenerarNumeroAsync(fecha.Year, cancellationToken);
                    var solicitud = new SolicitudPedido
                    {
                        Numero = numero,
                        AreaSolicitante = dto.AreaSolicitante.Trim(),
                        CreadoPorUsuarioId = usuarioId,
                        SucursalId = dto.SucursalId,
                        CentroCostoId = dto.CentroCostoId,
                        Tipo = tipo,
                        FechaSolicitud = fecha,
                        Observacion = ComprasUtil.Normalizar(dto.Observacion),
                        Estado = EstadoSolicitudPedido.PendienteAutorizacion,
                        Habilitado = true,
                        FechaCreacion = DateTime.UtcNow
                    };

                    foreach (var detalle in detalles)
                    {
                        solicitud.Detalles.Add(detalle);
                    }

                    _context.SolicitudPedido.Add(solicitud);
                    await _context.SaveChangesAsync(cancellationToken);
                    solicitudId = solicitud.Id;
                    await transaccion.CommitAsync(cancellationToken);
                }
                catch
                {
                    await transaccion.RollbackAsync(cancellationToken);
                    throw;
                }
            });

            return (await ObtenerAsync(solicitudId, cancellationToken: cancellationToken))!;
        }

        // Actividad "Corregir solicitud": solo si la jefatura la rechazó. Vuelve a autorización.
        public async Task<SolicitudPedidoDto?> CorregirAsync(
            long id,
            SolicitudPedidoGuardarDto dto,
            int? solicitanteId = null,
            CancellationToken cancellationToken = default,
            int? actorId = null)
        {
            var solicitud = await _context.SolicitudPedido
                .FirstOrDefaultAsync(s => s.Id == id && s.Habilitado, cancellationToken);

            if (solicitud is null) return null;

            var alcance = await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
            var usuarioId = ResolverActorId(actorId, alcance.UsuarioId);
            await ValidarPermisoOperacionAsync(solicitud, cancellationToken);

            if (solicitanteId.HasValue && solicitud.CreadoPorUsuarioId != solicitanteId)
            {
                return null;
            }

            if (solicitud.Estado != EstadoSolicitudPedido.Rechazada)
            {
                throw new SolicitudPedidoConflictoException("Solo se pueden corregir solicitudes RECHAZADAS.");
            }

            if (dto.SucursalId != solicitud.SucursalId)
            {
                throw new SolicitudPedidoConflictoException("No se puede cambiar la sucursal de una solicitud existente.");
            }

            var tipo = await ValidarCabeceraAsync(dto, cancellationToken);
            var detalles = await ConstruirDetallesAsync(dto, tipo, cancellationToken);

            var estrategia = _context.Database.CreateExecutionStrategy();
            var intentos = 0;
            await estrategia.ExecuteAsync(async () =>
            {
                if (++intentos > 1)
                    throw new SolicitudPedidoConflictoException("Se interrumpió la conexión. Comprueba el estado de la solicitud antes de reintentar.");

                await using var transaccion = await _context.Database.BeginTransactionAsync(cancellationToken);
                try
                {
                    await ValidarPermisoOperacionAsync(solicitud, cancellationToken);
                    await _context.SolicitudPedidoDetalle
                        .Where(d => d.SolicitudPedidoId == id)
                        .ExecuteDeleteAsync(cancellationToken);

                    solicitud.AreaSolicitante = dto.AreaSolicitante.Trim();
                    solicitud.CentroCostoId = dto.CentroCostoId;
                    solicitud.Tipo = tipo;
                    solicitud.Observacion = ComprasUtil.Normalizar(dto.Observacion);
                    solicitud.Estado = EstadoSolicitudPedido.PendienteAutorizacion;
                    solicitud.MotivoRechazo = null;
                    solicitud.FechaDecision = null;
                    solicitud.FechaModificacion = DateTime.UtcNow;
                    solicitud.ModificadoPorUsuarioId = usuarioId;

                    foreach (var d in detalles)
                    {
                        solicitud.Detalles.Add(d);
                    }

                    await _context.SaveChangesAsync(cancellationToken);
                    await transaccion.CommitAsync(cancellationToken);
                }
                catch (DbUpdateConcurrencyException)
                {
                    await transaccion.RollbackAsync(cancellationToken);
                    throw;
                }
                catch
                {
                    await transaccion.RollbackAsync(cancellationToken);
                    throw;
                }
            });

            return await ObtenerAsync(id, solicitanteId, cancellationToken);
        }

        // ---------- Autorización de la jefatura ----------

        public async Task<SolicitudPedidoDto?> AprobarAsync(
            long id,
            CancellationToken cancellationToken = default,
            int? actorId = null)
        {
            var solicitud = await _context.SolicitudPedido
                .FirstOrDefaultAsync(s => s.Id == id && s.Habilitado, cancellationToken);

            if (solicitud is null) return null;

            var alcance = await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
            var usuarioId = ResolverActorId(actorId, alcance.UsuarioId);
            await ValidarPermisoOperacionAsync(solicitud, cancellationToken);

            if (solicitud.Estado != EstadoSolicitudPedido.PendienteAutorizacion)
            {
                throw new SolicitudPedidoConflictoException(
                    "Solo se puede aprobar una solicitud PENDIENTE_AUTORIZACION.");
            }

            solicitud.Estado = EstadoSolicitudPedido.Aprobada;
            solicitud.FechaDecision = DateTime.UtcNow;
            solicitud.MotivoRechazo = null;
            solicitud.FechaModificacion = DateTime.UtcNow;
            solicitud.ModificadoPorUsuarioId = usuarioId;

            await _context.SaveChangesAsync(cancellationToken);
            return await ObtenerAsync(id, cancellationToken: cancellationToken);
        }

        public async Task<SolicitudPedidoDto?> RechazarAsync(
            long id,
            string motivo,
            CancellationToken cancellationToken = default,
            int? actorId = null)
        {
            var solicitud = await _context.SolicitudPedido
                .FirstOrDefaultAsync(s => s.Id == id && s.Habilitado, cancellationToken);

            if (solicitud is null) return null;

            var alcance = await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
            var usuarioId = ResolverActorId(actorId, alcance.UsuarioId);
            await ValidarPermisoOperacionAsync(solicitud, cancellationToken);

            if (solicitud.Estado != EstadoSolicitudPedido.PendienteAutorizacion)
            {
                throw new SolicitudPedidoConflictoException(
                    "Solo se puede rechazar una solicitud PENDIENTE_AUTORIZACION.");
            }

            solicitud.Estado = EstadoSolicitudPedido.Rechazada;
            solicitud.FechaDecision = DateTime.UtcNow;
            solicitud.MotivoRechazo = motivo.Trim();
            solicitud.FechaModificacion = DateTime.UtcNow;
            solicitud.ModificadoPorUsuarioId = usuarioId;

            await _context.SaveChangesAsync(cancellationToken);
            return await ObtenerAsync(id, cancellationToken: cancellationToken);
        }

        // ---------- Auxiliares ----------

        private static int ResolverActorId(int? actorId, int usuarioId)
        {
            if (actorId.HasValue && actorId.Value != usuarioId)
            {
                throw new AlcanceSucursalException(
                    TipoErrorAlcanceSucursal.AccesoDenegado,
                    "El usuario de auditoría no coincide con la sesión autenticada.");
            }

            return usuarioId;
        }

        private async Task ValidarPermisoConsultaAsync(
            SolicitudPedido solicitud,
            CancellationToken cancellationToken)
        {
            if (solicitud.SucursalId is int sucursalId)
            {
                await _sucursalScope.ValidarConsultaSucursalAsync(sucursalId, cancellationToken);
                return;
            }

            var alcance = await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
            if (!alcance.AlcanceGlobalConsulta)
            {
                throw new AlcanceSucursalException(
                    TipoErrorAlcanceSucursal.AccesoDenegado,
                    "No tiene permiso para consultar una solicitud histórica sin sucursal asignada.");
            }
        }

        private async Task ValidarPermisoOperacionAsync(
            SolicitudPedido solicitud,
            CancellationToken cancellationToken)
        {
            if (solicitud.SucursalId is int sucursalId)
            {
                await _sucursalScope.ValidarOperacionSucursalAsync(sucursalId, cancellationToken);
                return;
            }

            var alcance = await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
            if (!alcance.AlcanceGlobalOperacion)
            {
                throw new AlcanceSucursalException(
                    TipoErrorAlcanceSucursal.AccesoDenegado,
                    "No tiene permiso para operar en la sucursal seleccionada.");
            }
        }

        // Valida la cabecera y devuelve el tipo normalizado.
        private async Task<string> ValidarCabeceraAsync(
            SolicitudPedidoGuardarDto dto,
            CancellationToken cancellationToken)
        {
            var tipo = dto.Tipo.Trim().ToUpperInvariant();

            if (tipo != TipoSolicitudPedido.Material && tipo != TipoSolicitudPedido.Activo && tipo != TipoSolicitudPedido.Servicio)
            {
                throw new SolicitudPedidoValidacionException("El tipo debe ser MATERIAL, ACTIVO o SERVICIO.");
            }

            if (string.IsNullOrWhiteSpace(dto.AreaSolicitante))
            {
                throw new SolicitudPedidoValidacionException("El área solicitante es obligatoria.");
            }

            if (dto.Detalles is null || dto.Detalles.Count == 0)
            {
                throw new SolicitudPedidoValidacionException("La solicitud debe tener al menos un ítem.");
            }

            if (dto.CentroCostoId is not null)
            {
                var centroOk = await _context.CentroCosto.AsNoTracking()
                    .AnyAsync(c => c.CentroCostoId == dto.CentroCostoId, cancellationToken);

                if (!centroOk)
                {
                    throw new SolicitudPedidoValidacionException("El centro de costo no existe.");
                }
            }

            return tipo;
        }

        private async Task<List<SolicitudPedidoDetalle>> ConstruirDetallesAsync(
            SolicitudPedidoGuardarDto dto,
            string tipo,
            CancellationToken cancellationToken)
        {
            var detalles = new List<SolicitudPedidoDetalle>();
            var linea = 1;

            if (dto.Detalles.Any(d => d.Cantidad <= 0 || d.Cantidad != decimal.Truncate(d.Cantidad)))
                throw new SolicitudPedidoValidacionException("Las cantidades deben ser unidades enteras mayores que cero.");

            if (tipo == TipoSolicitudPedido.Material || tipo == TipoSolicitudPedido.Activo)
            {
                if (dto.Detalles.Any(d => d.ProductoId is null))
                {
                    throw new SolicitudPedidoValidacionException(
                        "En una solicitud de materiales o activos cada línea debe tener un producto.");
                }

                var ids = dto.Detalles.Select(d => d.ProductoId!.Value).ToList();

                if (ids.Distinct().Count() != ids.Count)
                {
                    throw new SolicitudPedidoValidacionException("No repitas el mismo producto en la solicitud.");
                }

                var productos = await _context.Producto
                    .AsNoTracking()
                    .Include(p => p.UnidadMedida)
                    .Where(p => ids.Contains(p.Id) && p.Activo && p.Habilitado && p.TipoCatalogo == tipo)
                    .ToListAsync(cancellationToken);

                if (productos.Count != ids.Count)
                {
                    throw new SolicitudPedidoValidacionException(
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
                    .Where(s => s.Activo && s.Habilitado).Select(s => s.Nombre).ToListAsync(cancellationToken);
                foreach (var d in dto.Detalles)
                {
                    if (string.IsNullOrWhiteSpace(d.Descripcion))
                    {
                        throw new SolicitudPedidoValidacionException(
                            "En una solicitud de servicios cada línea necesita una descripción.");
                    }
                    if (d.ProductoId is not null || !servicios.Contains(d.Descripcion.Trim(), StringComparer.OrdinalIgnoreCase))
                        throw new SolicitudPedidoValidacionException("Selecciona un servicio activo del catálogo.");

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

        private async Task<string> GenerarNumeroAsync(int anio, CancellationToken cancellationToken)
        {
            var prefijo = $"SP-{anio}-";

            var ultimo = await _context.SolicitudPedido
                .AsNoTracking()
                .Where(s => s.Numero.StartsWith(prefijo))
                .OrderByDescending(s => s.Numero)
                .Select(s => s.Numero)
                .FirstOrDefaultAsync(cancellationToken);

            return ComprasUtil.SiguienteNumero(prefijo, ultimo);
        }
    }
}

using ERP_ONEMASS_BACKEND.Models.DTOs.Compras;
using ERP_ONEMASS_BACKEND.Models.Entidades;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Compras
{
    public class DAOrdenCompra
    {
        private readonly ApplicationDbContext _context;
        private readonly ISucursalScopeService _sucursalScope;

        public DAOrdenCompra(
            ApplicationDbContext context,
            ISucursalScopeService sucursalScope)
        {
            _context = context;
            _sucursalScope = sucursalScope;
        }

        public async Task<List<OrdenCompraListaDto>> ListarAsync(string? estado, int? sucursalId = null)
        {
            var consulta = _context.OrdenCompra
                .AsNoTracking()
                .Where(o => o.Habilitado);

            if (_sucursalScope is not null)
            {
                if (sucursalId.HasValue)
                {
                    await _sucursalScope.ValidarConsultaSucursalAsync(sucursalId.Value);
                    consulta = consulta.Where(o => o.SucursalId == sucursalId.Value);
                }
                else
                {
                    var alcance = await _sucursalScope.ObtenerAlcanceActualAsync();
                    if (!alcance.AlcanceGlobalConsulta)
                    {
                        var permitidas = alcance.SucursalesConsultaIds;
                        consulta = consulta.Where(o => o.SucursalId.HasValue && permitidas.Contains(o.SucursalId.Value));
                    }
                }
            }
            else if (sucursalId.HasValue)
            {
                consulta = consulta.Where(o => o.SucursalId == sucursalId.Value);
            }

            if (!string.IsNullOrWhiteSpace(estado))
            {
                var e = estado.Trim().ToUpperInvariant();
                consulta = consulta.Where(o => o.Estado == e);
            }

            return await consulta
                .OrderByDescending(o => o.Id)
                .Select(o => new OrdenCompraListaDto(
                    o.Id,
                    o.Numero,
                    o.ProveedorId,
                    o.Proveedor.RazonSocial,
                    o.MonedaCodigo,
                    o.FechaEmision,
                    o.FechaEntregaEsperada,
                    o.ImporteTotal,
                    o.Estado,
                    o.Detalles.Count(),
                    o.TipoCompra)
                {
                    SucursalId = o.SucursalId
                })
                .ToListAsync();
        }

        public async Task<OrdenCompraDto?> ObtenerAsync(long id)
        {
            var meta = await _context.OrdenCompra.AsNoTracking()
                .Where(o => o.Id == id && o.Habilitado)
                .Select(o => new { o.SucursalId })
                .FirstOrDefaultAsync();

            if (meta is null) return null;

            await ValidarAlcanceOrdenAsync(meta.SucursalId, operacion: false);

            var orden = await _context.OrdenCompra
                .AsNoTracking()
                .Where(o => o.Id == id && o.Habilitado)
                .Select(o => new OrdenCompraDto(
                    o.Id,
                    o.Numero,
                    o.ProveedorId,
                    o.Proveedor.RazonSocial,
                    o.Proveedor.Ruc,
                    o.Proveedor.Direccion,
                    o.CondicionPagoId,
                    o.MonedaCodigo,
                    o.TipoCambio,
                    o.FechaEmision,
                    o.FechaEntregaEsperada,
                    o.CentroCostoId,
                    o.Observacion,
                    o.Subtotal,
                    o.DescuentoTotal,
                    o.ImpuestoTotal,
                    o.ImporteTotal,
                    o.Estado,
                    o.FechaEnvioProveedor,
                    o.FechaCierre,
                    o.MotivoAnulacion,
                    o.Detalles
                        .OrderBy(d => d.NumeroLinea)
                        .Select(d => new OrdenCompraDetalleDto(
                            d.Id,
                            d.NumeroLinea,
                            d.ProductoId,
                            d.Producto == null ? "" : d.Producto.SKU,
                            d.Descripcion ?? (d.Producto == null ? "" : d.Producto.Nombre),
                            d.CantidadOrdenada,
                            d.CantidadRecibida,
                            d.PrecioUnitario,
                            d.PorcentajeDescuento,
                            d.PorcentajeImpuesto,
                            d.Subtotal,
                            d.ImporteImpuesto,
                            d.ImporteTotal,
                            d.Estado))
                        .ToList())
                {
                    TipoCompra = o.TipoCompra,
                    SolicitudCotizacionId = o.SolicitudCotizacionId,
                    FechaConformidadServicio = o.FechaConformidadServicio,
                    ObservacionConformidadServicio = o.ObservacionConformidadServicio,
                    SucursalId = o.SucursalId
                })
                .FirstOrDefaultAsync();

            if (orden is null) return null;

            var origen = await _context.SolicitudCotizacion
                .AsNoTracking()
                .Where(s => s.Id == orden.SolicitudCotizacionId || s.OrdenCompraId == id)
                .Select(s => new
                {
                    s.Numero,
                    Solicitudes = s.Solicitudes
                        .Select(x => x.SolicitudPedido.Numero)
                        .ToList()
                })
                .FirstOrDefaultAsync();

            return orden with
            {
                SolicitudCotizacionNumero = origen?.Numero,
                SolicitudesPedido = origen?.Solicitudes ?? []
            };
        }


        public async Task<OrdenCompraDto> CrearAsync(OrdenCompraGuardarDto dto, int? actorId = null)
        {
            if (_context.Database.CurrentTransaction is null)
            {
                var estrategia = _context.Database.CreateExecutionStrategy();
                return await estrategia.ExecuteAsync(async () =>
                {
                    await using var transaccion = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                    var creada = await CrearAsync(dto, actorId);
                    await transaccion.CommitAsync();
                    return creada;
                });
            }
            await ValidarAsync(dto);

            var oc = new OrdenCompra
            {
                Numero = await GenerarNumeroAsync(dto.FechaEmision.Year),
                Estado = EstadoOC.Borrador,
                Habilitado = true,
                FechaCreacion = DateTime.UtcNow,
                CreadoPorUsuarioId = actorId
            };

            Aplicar(oc, dto);
            _context.OrdenCompra.Add(oc);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                throw new InvalidOperationException(
                    "No se pudo guardar la orden de compra. Revisa los datos e inténtalo de nuevo.");
            }

            return (await ObtenerAsync(oc.Id))!;
        }

        public async Task<OrdenCompraDto?> ActualizarAsync(long id, OrdenCompraGuardarDto dto)
        {
            // Sin Include: el detalle se reemplaza completo.
            var oc = await _context.OrdenCompra
                .FirstOrDefaultAsync(o => o.Id == id && o.Habilitado);

            if (oc is null) return null;

            await ValidarAlcanceOrdenAsync(oc.SucursalId, operacion: true);

            if (oc.Estado != EstadoOC.Borrador)
            {
                throw new InvalidOperationException(
                    "Solo se pueden modificar órdenes en estado BORRADOR.");
            }
            if (oc.SolicitudCotizacionId is not null)
                throw new InvalidOperationException("Para cambiar cantidades de una OC generada, anúlala y crea otra desde el saldo de la cotización.");

            await ValidarAsync(dto);

            var estrategia = _context.Database.CreateExecutionStrategy();
            var intentos = 0;
            await estrategia.ExecuteAsync(async () =>
            {
                if (++intentos > 1)
                    throw new InvalidOperationException("Se interrumpió la conexión. Comprueba el estado de la orden antes de reintentar.");

                await using var transaccion = await _context.Database.BeginTransactionAsync();
                try
                {
                    await _context.OrdenCompraDetalle
                        .Where(d => d.OrdenCompraId == id)
                        .ExecuteDeleteAsync();

                    Aplicar(oc, dto);
                    oc.FechaModificacion = DateTime.UtcNow;

                    await _context.SaveChangesAsync();
                    await transaccion.CommitAsync();
                }
                catch (DbUpdateException)
                {
                    await transaccion.RollbackAsync();
                    throw new InvalidOperationException(
                        "No se pudo actualizar la orden de compra. Revisa los datos e inténtalo de nuevo.");
                }
            });

            return await ObtenerAsync(id);
        }

        public async Task<OrdenCompraDto?> EmitirAsync(long id)
        {
            var oc = await _context.OrdenCompra
                .Include(o => o.Detalles)
                .FirstOrDefaultAsync(o => o.Id == id && o.Habilitado);

            if (oc is null) return null;

            await ValidarAlcanceOrdenAsync(oc.SucursalId, operacion: true);

            if (oc.Estado != EstadoOC.Borrador)
            {
                throw new InvalidOperationException("Solo se puede emitir una orden en estado BORRADOR.");
            }

            if (oc.Detalles.Count == 0 || oc.ImporteTotal <= 0)
            {
                throw new InvalidOperationException("La orden debe tener ítems y un importe mayor que cero.");
            }

            oc.Estado = EstadoOC.Emitida;
            oc.FechaModificacion = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return await ObtenerAsync(id);
        }

        public async Task<OrdenCompraDto?> EnviarAsync(long id)
        {
            var oc = await _context.OrdenCompra
                .FirstOrDefaultAsync(o => o.Id == id && o.Habilitado);

            if (oc is null) return null;

            await ValidarAlcanceOrdenAsync(oc.SucursalId, operacion: true);

            if (oc.Estado != EstadoOC.Emitida)
            {
                throw new InvalidOperationException("Solo se puede enviar una orden en estado EMITIDA.");
            }

            oc.Estado = EstadoOC.Enviada;
            oc.FechaEnvioProveedor = DateTime.UtcNow;
            oc.FechaModificacion = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return await ObtenerAsync(id);
        }

        public async Task<OrdenCompraDto?> RegistrarConformidadServicioAsync(long id, string observacion)
        {
            var oc = await _context.OrdenCompra.FirstOrDefaultAsync(o => o.Id == id && o.Habilitado);
            if (oc is null) return null;
            await ValidarAlcanceOrdenAsync(oc.SucursalId, operacion: true);
            if (oc.TipoCompra != TipoSolicitudPedido.Servicio || oc.Estado != EstadoOC.Enviada)
                throw new InvalidOperationException("La conformidad requiere una OC de servicio ENVIADA.");
            if (oc.FechaConformidadServicio is not null)
                throw new InvalidOperationException("La conformidad del servicio ya fue registrada.");
            if (string.IsNullOrWhiteSpace(observacion) || observacion.Trim().Length < 10)
                throw new InvalidOperationException("Describe el servicio recibido (mínimo 10 caracteres).");
            oc.FechaConformidadServicio = DateTime.UtcNow;
            oc.ObservacionConformidadServicio = observacion.Trim();
            oc.FechaModificacion = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            return await ObtenerAsync(id);
        }

        public async Task<OrdenCompraDto?> AnularAsync(long id, string motivo)
        {
            var oc = await _context.OrdenCompra
                .Include(o => o.Detalles)
                .FirstOrDefaultAsync(o => o.Id == id && o.Habilitado);

            if (oc is null) return null;

            await ValidarAlcanceOrdenAsync(oc.SucursalId, operacion: true);

            if (oc.Estado == EstadoOC.Anulada)
            {
                throw new InvalidOperationException("La orden ya está anulada.");
            }
            if (oc.FechaConformidadServicio is not null)
                throw new InvalidOperationException("No se puede anular una OC con conformidad de servicio.");

            // Una orden con recepciones registradas no se puede anular (la usa PO.02).
            var tieneRecepciones = await _context.Recepcion
                .AsNoTracking()
                .AnyAsync(r => r.OrdenCompraId == id);

            if (tieneRecepciones)
            {
                throw new InvalidOperationException(
                    "La orden ya tiene recepciones registradas y no se puede anular.");
            }
            if (await _context.ComprobanteProveedor.AsNoTracking().AnyAsync(c => c.OrdenCompraId == id))
                throw new InvalidOperationException("La orden ya tiene comprobante de proveedor y no se puede anular.");

            oc.Estado = EstadoOC.Anulada;
            oc.MotivoAnulacion = motivo.Trim();
            oc.FechaCierre = DateTime.UtcNow;
            oc.FechaModificacion = DateTime.UtcNow;

            foreach (var d in oc.Detalles)
            {
                d.Estado = EstadoOC.DetalleAnulado;
            }

            await _context.SaveChangesAsync();
            return await ObtenerAsync(id);
        }


        private async Task ValidarAsync(OrdenCompraGuardarDto dto)
        {
            if (dto.FechaEmision == default)
            {
                throw new InvalidOperationException("La fecha de emisión es obligatoria.");
            }

            if (dto.FechaEntregaEsperada is not null && dto.FechaEntregaEsperada < dto.FechaEmision)
            {
                throw new InvalidOperationException(
                    "La fecha de entrega no puede ser anterior a la fecha de emisión.");
            }

            if (dto.Detalles is null || dto.Detalles.Count == 0)
            {
                throw new InvalidOperationException("La orden debe tener al menos un ítem.");
            }
            if (dto.Detalles.Any(d => d.CantidadOrdenada <= 0 || d.CantidadOrdenada != decimal.Truncate(d.CantidadOrdenada)))
                throw new InvalidOperationException("Las cantidades de la orden deben ser unidades enteras mayores que cero.");

            var tipo = dto.TipoCompra.Trim().ToUpperInvariant();
            if (tipo != TipoSolicitudPedido.Material && tipo != TipoSolicitudPedido.Activo && tipo != TipoSolicitudPedido.Servicio)
                throw new InvalidOperationException("El tipo de compra debe ser MATERIAL, ACTIVO o SERVICIO.");

            if (dto.SucursalId.HasValue)
            {
                if (dto.SucursalId.Value <= 0)
                {
                    throw new InvalidOperationException(
                        "Selecciona una sucursal válida.");
                }

                await _sucursalScope.ValidarOperacionSucursalAsync(
                    dto.SucursalId.Value);
            }
            else if (tipo != TipoSolicitudPedido.Servicio)
            {
                throw new InvalidOperationException(
                    "Selecciona la sucursal destino de la orden de compra.");
            }

            var ids = dto.Detalles.Where(d => d.ProductoId.HasValue).Select(d => d.ProductoId!.Value).ToList();
            if (ids.Distinct().Count() != ids.Count)
            {
                throw new InvalidOperationException("No repitas el mismo producto en la orden.");
            }

            var moneda = dto.MonedaCodigo.Trim().ToUpperInvariant();

            var proveedorOk = await _context.Proveedor.AsNoTracking()
                .AnyAsync(p => p.ProveedorId == dto.ProveedorId && p.Habilitado);
            if (!proveedorOk)
            {
                throw new InvalidOperationException("El proveedor no existe o está inhabilitado.");
            }

            var monedaOk = await _context.Moneda.AsNoTracking()
                .AnyAsync(m => m.MonedaCodigo == moneda && m.Habilitada);
            if (!monedaOk)
            {
                throw new InvalidOperationException("La moneda no existe o está inhabilitada.");
            }

            var condicionOk = await _context.CondicionPago.AsNoTracking()
                .AnyAsync(c => c.CondicionPagoId == dto.CondicionPagoId);
            if (!condicionOk)
            {
                throw new InvalidOperationException("La condición de pago no existe.");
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

            var productosValidos = await _context.Producto.AsNoTracking()
                .CountAsync(p => ids.Contains(p.Id) && p.Activo);
            if (productosValidos != ids.Count)
            {
                throw new InvalidOperationException("Uno o más productos no existen o están inactivos.");
            }
            if (tipo == TipoSolicitudPedido.Servicio)
            {
                if (dto.Detalles.Any(d => d.ProductoId is not null || string.IsNullOrWhiteSpace(d.Descripcion)))
                    throw new InvalidOperationException("Cada servicio necesita descripción y no debe tener producto de inventario.");
            }
            else if (dto.Detalles.Any(d => d.ProductoId is null))
                throw new InvalidOperationException("Materiales y activos necesitan un producto del catálogo.");
        }

        // Copia la cabecera, reconstruye el detalle y recalcula los totales.
        private static void Aplicar(OrdenCompra oc, OrdenCompraGuardarDto dto)
        {
            oc.ProveedorId = dto.ProveedorId;
            oc.TipoCompra = dto.TipoCompra.Trim().ToUpperInvariant();
            oc.SolicitudCotizacionId = dto.SolicitudCotizacionId;
            oc.CondicionPagoId = dto.CondicionPagoId;
            oc.MonedaCodigo = dto.MonedaCodigo.Trim().ToUpperInvariant();
            oc.TipoCambio = dto.TipoCambio;
            oc.FechaEmision = dto.FechaEmision;
            oc.FechaEntregaEsperada = dto.FechaEntregaEsperada;
            oc.CentroCostoId = dto.CentroCostoId;
            oc.SucursalId = dto.SucursalId;
            oc.Observacion = string.IsNullOrWhiteSpace(dto.Observacion) ? null : dto.Observacion.Trim();

            var numeroLinea = 1;
            foreach (var d in dto.Detalles)
            {
                var detalle = new OrdenCompraDetalle
                {
                    ProductoId = d.ProductoId,
                    SolicitudCotizacionItemId = d.SolicitudCotizacionItemId,
                    Descripcion = d.Descripcion?.Trim(),
                    Unidad = d.Unidad?.Trim(),
                    NumeroLinea = numeroLinea++,
                    CantidadOrdenada = d.CantidadOrdenada,
                    PrecioUnitario = d.PrecioUnitario,
                    PorcentajeDescuento = d.PorcentajeDescuento,
                    PorcentajeImpuesto = d.PorcentajeImpuesto,
                    Estado = EstadoOC.DetallePendiente,
                    Observacion = string.IsNullOrWhiteSpace(d.Observacion) ? null : d.Observacion.Trim()
                };

                var bruto = detalle.CantidadOrdenada * detalle.PrecioUnitario;
                detalle.ImporteDescuento = Math.Round(bruto * detalle.PorcentajeDescuento / 100m, 2);
                detalle.Subtotal = Math.Round(bruto - detalle.ImporteDescuento, 2);
                detalle.ImporteImpuesto = Math.Round(detalle.Subtotal * detalle.PorcentajeImpuesto / 100m, 2);
                detalle.ImporteTotal = detalle.Subtotal + detalle.ImporteImpuesto;

                oc.Detalles.Add(detalle);
            }

            oc.Subtotal = oc.Detalles.Sum(x => x.Subtotal);
            oc.DescuentoTotal = oc.Detalles.Sum(x => x.ImporteDescuento);
            oc.ImpuestoTotal = oc.Detalles.Sum(x => x.ImporteImpuesto);
            oc.ImporteTotal = oc.Subtotal + oc.ImpuestoTotal;
        }

        // OC-2026-0001, OC-2026-0002... (el índice único de Numero evita duplicados).
        private async Task<string> GenerarNumeroAsync(int anio)
        {
            var prefijo = $"OC-{anio}-";

            var ultimo = await _context.OrdenCompra
                .AsNoTracking()
                .Where(o => o.Numero.StartsWith(prefijo))
                .OrderByDescending(o => o.Numero)
                .Select(o => o.Numero)
                .FirstOrDefaultAsync();

            var siguiente = 1;
            if (ultimo is not null && int.TryParse(ultimo[prefijo.Length..], out var n))
            {
                siguiente = n + 1;
            }

            return $"{prefijo}{siguiente:0000}";
        }

        private async Task ValidarAlcanceOrdenAsync(int? sucursalId, bool operacion)
        {
            if (_sucursalScope is null) return;

            if (sucursalId.HasValue)
            {
                if (operacion) await _sucursalScope.ValidarOperacionSucursalAsync(sucursalId.Value);
                else await _sucursalScope.ValidarConsultaSucursalAsync(sucursalId.Value);
                return;
            }

            var alcance = await _sucursalScope.ObtenerAlcanceActualAsync();
            var permitido = operacion ? alcance.AlcanceGlobalOperacion : alcance.AlcanceGlobalConsulta;
            if (!permitido)
            {
                throw new AlcanceSucursalException(
                    TipoErrorAlcanceSucursal.AccesoDenegado,
                    "No tiene permiso para acceder a esta orden de compra.");
            }
        }
    }
}
using System.Data;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Models.DTOs.Pagos;
using ERP_ONEMASS_BACKEND.Models.Configuracion;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Models.Entidades.Pagos;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Pagos
{
    public class DAProgramacionPago
    {
        private readonly ApplicationDbContext _context;
        private readonly PaymentsOptions _paymentsOptions;
        private readonly ILogger<DAProgramacionPago> _logger;
        private readonly ISucursalScopeService _sucursalScope;

        public DAProgramacionPago(
            ApplicationDbContext context,
            IOptions<PaymentsOptions> paymentsOptions,
            ILogger<DAProgramacionPago> logger,
            ISucursalScopeService sucursalScope)
        {
            _context = context;
            _paymentsOptions = paymentsOptions.Value;
            _logger = logger;
            _sucursalScope = sucursalScope;
        }

        public async Task<List<ProgramacionPagoListaDto>> ListarAsync(
            CancellationToken cancellationToken = default,
            int? sucursalId = null)
        {
            var alcance = await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
            var query = _context.ProgramacionPago.AsNoTracking();

            if (sucursalId.HasValue)
            {
                await _sucursalScope.ValidarConsultaSucursalAsync(sucursalId.Value, cancellationToken);
                query = query.Where(p => p.Detalles.Count > 0 && p.Detalles.All(d =>
                    d.CuentaPorPagar.ComprobanteProveedor.SucursalId == sucursalId.Value ||
                    (!d.CuentaPorPagar.ComprobanteProveedor.SucursalId.HasValue &&
                        ((d.CuentaPorPagar.ComprobanteProveedor.Recepcion != null && d.CuentaPorPagar.ComprobanteProveedor.Recepcion.SucursalId == sucursalId.Value) ||
                         (d.CuentaPorPagar.ComprobanteProveedor.Recepcion == null && d.CuentaPorPagar.ComprobanteProveedor.OrdenCompra != null && d.CuentaPorPagar.ComprobanteProveedor.OrdenCompra.SucursalId == sucursalId.Value)))));
            }
            else if (!alcance.AlcanceGlobalConsulta)
            {
                var permitidas = alcance.SucursalesConsultaIds;
                query = query.Where(p => p.Detalles.Count > 0 && p.Detalles.All(d =>
                    (d.CuentaPorPagar.ComprobanteProveedor.SucursalId.HasValue && permitidas.Contains(d.CuentaPorPagar.ComprobanteProveedor.SucursalId.Value)) ||
                    (!d.CuentaPorPagar.ComprobanteProveedor.SucursalId.HasValue &&
                        ((d.CuentaPorPagar.ComprobanteProveedor.Recepcion != null && d.CuentaPorPagar.ComprobanteProveedor.Recepcion.SucursalId.HasValue && permitidas.Contains(d.CuentaPorPagar.ComprobanteProveedor.Recepcion.SucursalId.Value)) ||
                         (d.CuentaPorPagar.ComprobanteProveedor.Recepcion == null && d.CuentaPorPagar.ComprobanteProveedor.OrdenCompra != null && d.CuentaPorPagar.ComprobanteProveedor.OrdenCompra.SucursalId.HasValue && permitidas.Contains(d.CuentaPorPagar.ComprobanteProveedor.OrdenCompra.SucursalId.Value))))));
            }

            var rows = await query
                .OrderByDescending(x => x.FechaProgramacion)
                .ThenByDescending(x => x.ProgramacionPagoId)
                .Select(x => new
                {
                    x.ProgramacionPagoId,
                    x.Codigo,
                    x.FechaProgramacion,
                    x.FechaPropuestaPago,
                    x.MonedaCodigo,
                    x.ImporteTotal,
                    x.Estado,
                    x.Habilitado,
                    CantidadDetalles = x.Detalles.Count,
                    CantidadProveedores = x.Detalles
                        .Select(d => d.CuentaPorPagar.ProveedorId)
                        .Distinct()
                        .Count()
                })
                .ToListAsync(cancellationToken);

            return rows.Select(x => new ProgramacionPagoListaDto(
                x.ProgramacionPagoId,
                x.Codigo,
                x.FechaProgramacion,
                x.FechaPropuestaPago,
                x.MonedaCodigo,
                x.ImporteTotal,
                x.Estado.ToString(),
                x.CantidadDetalles,
                x.CantidadProveedores,
                x.Habilitado
            )).ToList();
        }

        public async Task<ProgramacionPagoDetalleRespuestaDto?> ObtenerPorIdAsync(
            long id,
            CancellationToken cancellationToken = default)
        {
            if (!await PuedeConsultarProgramacionAsync(id, cancellationToken)) return null;
            var programacion = await _context.ProgramacionPago
                .AsNoTracking()
                .Where(x => x.ProgramacionPagoId == id)
                .Select(x => new
                {
                    x.ProgramacionPagoId,
                    x.Codigo,
                    x.FechaProgramacion,
                    x.FechaPropuestaPago,
                    x.MonedaCodigo,
                    x.ImporteTotal,
                    x.Estado,
                    x.Habilitado
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (programacion is null)
            {
                return null;
            }

            var rows = await _context.ProgramacionPagoDetalle
                .AsNoTracking()
                .Where(x => x.ProgramacionPagoId == id)
                .OrderBy(x => x.Prioridad)
                .ThenBy(x => x.ProgramacionPagoDetalleId)
                .Select(x => new
                {
                    x.ProgramacionPagoDetalleId,
                    x.ImporteProgramado,
                    x.Prioridad,
                    x.DescuentoProntoPago,
                    CuentaPorPagar = new
                    {
                        x.CuentaPorPagar.CuentaPorPagarId,
                        x.CuentaPorPagar.Codigo,
                        x.CuentaPorPagar.Estado,
                        x.CuentaPorPagar.MonedaCodigo,
                        x.CuentaPorPagar.SaldoPendiente,
                        x.CuentaPorPagar.Bloqueada
                    },
                    Cuota = new CuotaProgramacionPagoDto(
                        x.CuotaCuentaPorPagar.CuotaCuentaPorPagarId,
                        x.CuotaCuentaPorPagar.NumeroCuota,
                        x.CuotaCuentaPorPagar.FechaVencimiento,
                        x.CuotaCuentaPorPagar.ImporteCuota,
                        x.CuotaCuentaPorPagar.SaldoCuota
                    ),
                    Proveedor = new ProveedorProgramacionPagoDto(
                        x.CuentaPorPagar.Proveedor.ProveedorId,
                        x.CuentaPorPagar.Proveedor.Ruc,
                        x.CuentaPorPagar.Proveedor.RazonSocial
                    ),
                    Factura = new FacturaProgramacionPagoDto(
                        x.CuentaPorPagar.ComprobanteProveedor.ComprobanteProveedorId,
                        x.CuentaPorPagar.ComprobanteProveedor.TipoComprobanteCodigo,
                        x.CuentaPorPagar.ComprobanteProveedor.Serie,
                        x.CuentaPorPagar.ComprobanteProveedor.Numero,
                        x.CuentaPorPagar.ComprobanteProveedor.FechaEmision,
                        x.CuentaPorPagar.ComprobanteProveedor.ImporteTotal
                    )
                })
                .ToListAsync(cancellationToken);

            var detalles = rows.Select(x => new ProgramacionPagoDetalleDto(
                x.ProgramacionPagoDetalleId,
                new CuentaPorPagarProgramacionDto(
                    x.CuentaPorPagar.CuentaPorPagarId,
                    x.CuentaPorPagar.Codigo,
                    x.CuentaPorPagar.Estado.ToString(),
                    x.CuentaPorPagar.MonedaCodigo,
                    x.CuentaPorPagar.SaldoPendiente,
                    x.CuentaPorPagar.Bloqueada
                ),
                x.Cuota,
                x.Proveedor,
                x.Factura,
                x.ImporteProgramado,
                x.Prioridad,
                x.DescuentoProntoPago
            )).ToList();

            return new ProgramacionPagoDetalleRespuestaDto(
                programacion.ProgramacionPagoId,
                programacion.Codigo,
                programacion.FechaProgramacion,
                programacion.FechaPropuestaPago,
                programacion.MonedaCodigo,
                programacion.ImporteTotal,
                programacion.Estado.ToString(),
                programacion.Habilitado,
                detalles
            );
        }

        public async Task<List<AutorizacionPagoDto>?> ListarAutorizacionesAsync(
            long id,
            CancellationToken cancellationToken = default)
        {
            if (!await PuedeConsultarProgramacionAsync(id, cancellationToken)) return null;
            var existeProgramacion = await _context.ProgramacionPago
                .AsNoTracking()
                .AnyAsync(x => x.ProgramacionPagoId == id, cancellationToken);

            if (!existeProgramacion)
            {
                return null;
            }

            return await _context.AutorizacionPago
                .AsNoTracking()
                .Where(x => x.ProgramacionPagoId == id)
                .OrderBy(x => x.NivelAutorizacion)
                .ThenBy(x => x.AutorizacionPagoId)
                .Select(x => new AutorizacionPagoDto(
                    x.AutorizacionPagoId,
                    x.ProgramacionPagoId,
                    x.NivelAutorizacion,
                    x.Decision.ToString(),
                    x.FechaDecision,
                    x.Comentario,
                    x.Habilitado
                ))
                .ToListAsync(cancellationToken);
        }

        public async Task<DecisionAutorizacionPagoRespuestaDto> DecidirAutorizacionAsync(
            long programacionId,
            long autorizacionId,
            int usuarioId,
            DecidirAutorizacionPagoDto solicitud,
            CancellationToken cancellationToken = default)
        {
            if (solicitud is null)
            {
                throw new ProgramacionPagoException(
                    TipoErrorProgramacionPago.DatosInvalidos,
                    "Debe proporcionar una decisión de autorización."
                );
            }

            if (programacionId <= 0 || autorizacionId <= 0)
            {
                throw new ProgramacionPagoException(
                    TipoErrorProgramacionPago.DatosInvalidos,
                    "Los identificadores deben ser mayores que cero."
                );
            }

            if (solicitud.Decision is null ||
                solicitud.Decision is not DecisionAutorizacionPago.Aprobada and
                not DecisionAutorizacionPago.Rechazada and
                not DecisionAutorizacionPago.Observada)
            {
                throw new ProgramacionPagoException(
                    TipoErrorProgramacionPago.DatosInvalidos,
                    "La decisión debe ser Aprobada, Rechazada u Observada."
                );
            }

            var comentario = string.IsNullOrWhiteSpace(solicitud.Comentario)
                ? null
                : solicitud.Comentario.Trim();
            if (comentario?.Length > 500)
            {
                throw new ProgramacionPagoException(
                    TipoErrorProgramacionPago.DatosInvalidos,
                    "El comentario no puede superar los 500 caracteres."
                );
            }

            if ((solicitud.Decision is DecisionAutorizacionPago.Rechazada or
                 DecisionAutorizacionPago.Observada) &&
                string.IsNullOrWhiteSpace(comentario))
            {
                throw new ProgramacionPagoException(
                    TipoErrorProgramacionPago.DatosInvalidos,
                    "El comentario es obligatorio para rechazar u observar."
                );
            }

            if (usuarioId <= 0)
                throw new ProgramacionPagoException(TipoErrorProgramacionPago.NoAutorizado, "La sesión no contiene una identidad válida.");

            byte[] rowVersionSolicitada;
            try
            {
                rowVersionSolicitada = Convert.FromBase64String(solicitud.RowVersion);
            }
            catch (FormatException)
            {
                throw new ProgramacionPagoException(
                    TipoErrorProgramacionPago.DatosInvalidos,
                    "RowVersion debe ser un valor Base64 válido."
                );
            }

            var strategy = _context.Database.CreateExecutionStrategy();
            var decision = solicitud.Decision.Value;

            try
            {
                return await strategy.ExecuteAsync(async () =>
                {
                    _context.ChangeTracker.Clear();

                    await using var transaction = await _context.Database
                        .BeginTransactionAsync(cancellationToken);

                    try
                    {
                        var programacion = await _context.ProgramacionPago
                            .FirstOrDefaultAsync(
                                x => x.ProgramacionPagoId == programacionId &&
                                     x.Habilitado,
                                cancellationToken
                            );

                        if (programacion is null)
                        {
                            throw new ProgramacionPagoException(
                                TipoErrorProgramacionPago.NoEncontrado,
                                "Programación de pago no encontrada."
                            );
                        }
                        await ValidarOperacionProgramacionAsync(programacionId, cancellationToken);

                        var autorizacion = await _context.AutorizacionPago
                            .FirstOrDefaultAsync(
                                x => x.AutorizacionPagoId == autorizacionId &&
                                     x.Habilitado,
                                cancellationToken
                            );

                        if (autorizacion is null ||
                            autorizacion.ProgramacionPagoId != programacionId)
                        {
                            throw new ProgramacionPagoException(
                                TipoErrorProgramacionPago.NoEncontrado,
                                "Autorización de pago no encontrada para esta programación."
                            );
                        }

                        if (autorizacion.UsuarioAutorizadorId != usuarioId)
                        {
                            throw new ProgramacionPagoException(
                                TipoErrorProgramacionPago.NoAutorizado,
                                "La autorización no está asignada al usuario autenticado."
                            );
                        }

                        if (programacion.CreadoPorUsuarioId == usuarioId)
                        {
                            throw new ProgramacionPagoException(
                                TipoErrorProgramacionPago.NoAutorizado,
                                "El creador de la programación no puede autorizarla."
                            );
                        }

                        if (autorizacion.Decision != DecisionAutorizacionPago.Pendiente)
                        {
                            if (autorizacion.Decision == decision)
                            {
                                return CrearRespuestaDecision(
                                    autorizacion,
                                    programacion,
                                    "La autorización ya tenía esta decisión registrada."
                                );
                            }

                            throw new ProgramacionPagoException(
                                TipoErrorProgramacionPago.Conflicto,
                                "La autorización ya fue decidida con un resultado diferente."
                            );
                        }

                        if (programacion.Estado != EstadoProgramacionPago.EnAutorizacion)
                        {
                            throw new ProgramacionPagoException(
                                TipoErrorProgramacionPago.Conflicto,
                                "La programación ya no está en estado EnAutorizacion."
                            );
                        }

                        if (rowVersionSolicitada is not null &&
                            !CryptographicOperations.FixedTimeEquals(
                                autorizacion.RowVersion,
                                rowVersionSolicitada
                            ))
                        {
                            throw new ProgramacionPagoException(
                                TipoErrorProgramacionPago.Conflicto,
                                "La autorización fue modificada. Recargue los datos e inténtelo de nuevo."
                            );
                        }

                        var fechaDecision = DateTimeOffset.UtcNow;
                        autorizacion.Decision = decision;
                        autorizacion.FechaDecision = fechaDecision;
                        autorizacion.Comentario = comentario;
                        autorizacion.FechaModificacion = fechaDecision.UtcDateTime;
                        autorizacion.ModificadoPorUsuarioId = usuarioId;

                        // El flujo actual configura un único nivel y pasa directamente al estado final.
                        programacion.Estado = decision switch
                        {
                            DecisionAutorizacionPago.Aprobada =>
                                EstadoProgramacionPago.Autorizada,
                            DecisionAutorizacionPago.Rechazada =>
                                EstadoProgramacionPago.Rechazada,
                            DecisionAutorizacionPago.Observada =>
                                EstadoProgramacionPago.Observada,
                            _ => throw new ProgramacionPagoException(
                                TipoErrorProgramacionPago.DatosInvalidos,
                                "La decisión final no es válida."
                            )
                        };
                        programacion.FechaModificacion = fechaDecision.UtcDateTime;
                        programacion.ModificadoPorUsuarioId = usuarioId;

                        await _context.SaveChangesAsync(cancellationToken);
                        await transaction.CommitAsync(cancellationToken);

                        return CrearRespuestaDecision(
                            autorizacion,
                            programacion,
                            "La decisión de autorización se registró correctamente."
                        );
                    }
                    catch
                    {
                        await transaction.RollbackAsync(cancellationToken);
                        throw;
                    }
                });
            }
            catch (DbUpdateConcurrencyException ex)
            {
                _logger.LogError(
                    ex,
                    "Conflicto de concurrencia al decidir la autorización {AutorizacionId} de la programación {ProgramacionId}",
                    autorizacionId,
                    programacionId);

                throw new ProgramacionPagoException(
                    TipoErrorProgramacionPago.Conflicto,
                    "La autorización o programación fue modificada concurrentemente. Recargue los datos e inténtelo de nuevo."
                );
            }
        }

        private async Task ValidarOperacionProgramacionAsync(long id, CancellationToken cancellationToken)
        {
            var sucursales = await _context.ProgramacionPagoDetalle
                .Where(x => x.ProgramacionPagoId == id)
                .Select(x => x.CuentaPorPagar.ComprobanteProveedor.SucursalId ??
                    (x.CuentaPorPagar.ComprobanteProveedor.Recepcion != null
                        ? x.CuentaPorPagar.ComprobanteProveedor.Recepcion.SucursalId
                        : (x.CuentaPorPagar.ComprobanteProveedor.OrdenCompra != null ? x.CuentaPorPagar.ComprobanteProveedor.OrdenCompra.SucursalId : (int?)null)))
                .Distinct()
                .ToListAsync(cancellationToken);
            if (sucursales.Count != 1 || !sucursales[0].HasValue)
                throw new ProgramacionPagoException(TipoErrorProgramacionPago.Conflicto, "La programación debe corresponder a una sola sucursal habilitada.");
            try
            {
                await _sucursalScope.ValidarOperacionSucursalAsync(sucursales[0].GetValueOrDefault(), cancellationToken);
            }
            catch (AlcanceSucursalException)
            {
                throw new ProgramacionPagoException(TipoErrorProgramacionPago.NoAutorizado, "No tiene permiso para operar la sucursal de esta programación.");
            }
        }

        private async Task<bool> PuedeConsultarProgramacionAsync(long id, CancellationToken cancellationToken)
        {
            var existe = await _context.ProgramacionPago.AsNoTracking()
                .AnyAsync(p => p.ProgramacionPagoId == id, cancellationToken);
            if (!existe) return false;

            var alcance = await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
            if (alcance.AlcanceGlobalConsulta) return true;
            var sucursales = await _context.ProgramacionPagoDetalle
                .Where(x => x.ProgramacionPagoId == id)
                .Select(x => x.CuentaPorPagar.ComprobanteProveedor.SucursalId ??
                    (x.CuentaPorPagar.ComprobanteProveedor.Recepcion != null
                        ? x.CuentaPorPagar.ComprobanteProveedor.Recepcion.SucursalId
                        : (x.CuentaPorPagar.ComprobanteProveedor.OrdenCompra != null ? x.CuentaPorPagar.ComprobanteProveedor.OrdenCompra.SucursalId : (int?)null)))
                .Distinct()
                .ToListAsync(cancellationToken);

            var autorizado = sucursales.Count > 0 && sucursales.All(x => x.HasValue && alcance.SucursalesConsultaIds.Contains(x.Value));
            if (!autorizado)
            {
                throw new AlcanceSucursalException(
                    TipoErrorAlcanceSucursal.AccesoDenegado,
                    "No tiene permiso para consultar la programación de pago de esta sucursal.");
            }

            return true;
        }

        private static DecisionAutorizacionPagoRespuestaDto CrearRespuestaDecision(
            AutorizacionPago autorizacion,
            ProgramacionPago programacion,
            string mensaje)
        {
            return new DecisionAutorizacionPagoRespuestaDto(
                autorizacion.AutorizacionPagoId,
                autorizacion.ProgramacionPagoId,
                autorizacion.NivelAutorizacion,
                autorizacion.Decision,
                autorizacion.FechaDecision,
                autorizacion.Comentario,
                programacion.Estado.ToString(),
                autorizacion.RowVersion is not null
                    ? Convert.ToBase64String(autorizacion.RowVersion)
                    : string.Empty,
                mensaje
            );
        }

        public async Task<EnviarAutorizacionProgramacionPagoDto> EnviarAAutorizacionAsync(
            long id,
            int usuarioId,
            CancellationToken cancellationToken = default)
        {
            if (id <= 0 || usuarioId <= 0)
            {
                throw new ProgramacionPagoException(
                    TipoErrorProgramacionPago.DatosInvalidos,
                    "El identificador no es válido."
                );
            }

            var nivelAutorizacion = _paymentsOptions.DefaultAuthorizationLevel;

            if (nivelAutorizacion <= 0)
            {
                throw new ProgramacionPagoException(
                    TipoErrorProgramacionPago.DatosInvalidos,
                    "La configuración del autorizador predeterminado no es válida."
                );
            }

            var strategy = _context.Database.CreateExecutionStrategy();

            return await strategy.ExecuteAsync(async () =>
            {
                _context.ChangeTracker.Clear();

                await using var transaction = await _context.Database
                    .BeginTransactionAsync(
                        IsolationLevel.Serializable,
                        cancellationToken
                    );

                try
                {
                    var programacion = await _context.ProgramacionPago
                        .Include(x => x.Detalles)
                            .ThenInclude(x => x.CuentaPorPagar)
                        .Include(x => x.Detalles)
                            .ThenInclude(x => x.CuotaCuentaPorPagar)
                        .FirstOrDefaultAsync(
                            x => x.ProgramacionPagoId == id,
                            cancellationToken
                        );

                if (programacion is null)
                {
                    throw new ProgramacionPagoException(
                        TipoErrorProgramacionPago.NoEncontrado,
                        "Programación de pago no encontrada."
                    );
                }
                await ValidarOperacionProgramacionAsync(id, cancellationToken);

                if (programacion.Estado == EstadoProgramacionPago.EnAutorizacion ||
                    await _context.AutorizacionPago.AnyAsync(
                         x => x.ProgramacionPagoId == id &&
                              x.NivelAutorizacion == nivelAutorizacion &&
                              x.Decision == DecisionAutorizacionPago.Pendiente,
                         cancellationToken
                     ))
                {
                    throw new ProgramacionPagoException(
                        TipoErrorProgramacionPago.Conflicto,
                        "La programación ya fue enviada o tiene una autorización pendiente para este nivel."
                    );
                }

                if (programacion.CreadoPorUsuarioId != usuarioId)
                    throw new ProgramacionPagoException(TipoErrorProgramacionPago.NoAutorizado, "Solo el creador puede enviar la programación a autorización.");

                var autorizadores = await _context.UsuarioRol
                    .Where(x => x.Rol.Codigo == "AUTORIZADOR_PAGOS" && x.Rol.Activo && x.Usuario.Habilitado && x.UsuarioId != programacion.CreadoPorUsuarioId)
                    .Select(x => x.UsuarioId)
                    .Distinct()
                    .OrderBy(x => x)
                    .ToListAsync(cancellationToken);
                if (autorizadores.Count != 1)
                    throw new ProgramacionPagoException(TipoErrorProgramacionPago.Conflicto, "Debe existir exactamente un usuario autorizador habilitado y distinto del creador.");
                var usuarioAutorizadorId = autorizadores[0];

                if (await _context.AutorizacionPago.AnyAsync(
                    x => x.ProgramacionPagoId == id &&
                         x.UsuarioAutorizadorId == usuarioAutorizadorId &&
                         x.NivelAutorizacion == nivelAutorizacion,
                    cancellationToken
                ))
                {
                    throw new ProgramacionPagoException(
                        TipoErrorProgramacionPago.Conflicto,
                        "Ya existe una autorización para este usuario y nivel en la programación."
                    );
                }

                if (!programacion.Habilitado ||
                    programacion.Estado != EstadoProgramacionPago.Borrador ||
                    programacion.ImporteTotal <= 0 ||
                    programacion.Detalles.Count == 0 ||
                    programacion.Detalles.Any(x => !x.Habilitado))
                {
                    throw new ProgramacionPagoException(
                        TipoErrorProgramacionPago.DatosInvalidos,
                        "La programación debe estar habilitada, en Borrador, tener importe positivo y detalles habilitados."
                    );
                }

                var estadosElegibles = new[]
                {
                    EstadoCuentaPorPagar.Pendiente,
                    EstadoCuentaPorPagar.ParcialmentePagada
                };

                foreach (var detalle in programacion.Detalles)
                {
                    if (detalle.CuentaPorPagar is null ||
                        detalle.CuotaCuentaPorPagar is null)
                    {
                        throw new ProgramacionPagoException(
                            TipoErrorProgramacionPago.NoEncontrado,
                            "No se encontró la cuenta por pagar o la cuota de un detalle."
                        );
                    }

                    var cuenta = detalle.CuentaPorPagar;
                    var cuota = detalle.CuotaCuentaPorPagar;

                    if (!cuenta.Habilitado || cuenta.Bloqueada ||
                        !estadosElegibles.Contains(cuenta.Estado))
                    {
                        throw new ProgramacionPagoException(
                            TipoErrorProgramacionPago.DatosInvalidos,
                            $"La cuenta {cuenta.Codigo} debe estar habilitada, no bloqueada y Pendiente o ParcialmentePagada."
                        );
                    }

                    if (cuota.SaldoCuota <= 0 ||
                        detalle.ImporteProgramado <= 0 ||
                        detalle.ImporteProgramado > cuota.SaldoCuota)
                    {
                        throw new ProgramacionPagoException(
                            TipoErrorProgramacionPago.DatosInvalidos,
                            $"El importe programado para la cuota {cuota.NumeroCuota} debe ser positivo y no superar su saldo."
                        );
                    }
                }

                var ahora = DateTime.UtcNow;
                var autorizacion = new AutorizacionPago
                {
                    ProgramacionPagoId = id,
                    UsuarioAutorizadorId = usuarioAutorizadorId,
                    NivelAutorizacion = nivelAutorizacion,
                    Decision = DecisionAutorizacionPago.Pendiente,
                    FechaDecision = null,
                    Comentario = null,
                    Habilitado = true,
                    FechaCreacion = ahora,
                    CreadoPorUsuarioId = usuarioId
                };

                programacion.Estado = EstadoProgramacionPago.EnAutorizacion;
                programacion.FechaModificacion = ahora;
                programacion.ModificadoPorUsuarioId = usuarioId;
                _context.AutorizacionPago.Add(autorizacion);

                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                return new EnviarAutorizacionProgramacionPagoDto(
                    programacion.ProgramacionPagoId,
                    programacion.Codigo,
                    programacion.Estado.ToString(),
                    autorizacion.AutorizacionPagoId,
                    autorizacion.NivelAutorizacion,
                    autorizacion.Decision.ToString()
                );
                }
                catch
                {
                    await transaction.RollbackAsync(CancellationToken.None);
                    throw;
                }
            });
        }

        public async Task<ProgramacionPagoCreadaDto> CrearAsync(
            CrearProgramacionPagoDto solicitud,
            int usuarioId,
            CancellationToken cancellationToken = default)
        {
            if (usuarioId <= 0)
                throw new ProgramacionPagoException(TipoErrorProgramacionPago.DatosInvalidos, "La sesión no contiene una identidad válida.");

            var strategy = _context.Database.CreateExecutionStrategy();

            return await strategy.ExecuteAsync(async () =>
            {
                _context.ChangeTracker.Clear();

                await using var transaction = await _context.Database
                    .BeginTransactionAsync(
                        IsolationLevel.Serializable,
                        cancellationToken
                    );

                if (solicitud.FechaProgramacion == default ||
                    solicitud.FechaPropuestaPago == default ||
                    string.IsNullOrWhiteSpace(solicitud.MonedaCodigo) ||
                    solicitud.Detalles is null ||
                    solicitud.Detalles.Count == 0)
                {
                    throw new ProgramacionPagoException(
                        TipoErrorProgramacionPago.DatosInvalidos,
                        "La solicitud debe incluir fechas, moneda y al menos una cuota."
                    );
                }

                var fechaActual = DateOnly.FromDateTime(DateTime.UtcNow);
                if (solicitud.FechaPropuestaPago < fechaActual)
                {
                    throw new ProgramacionPagoException(
                        TipoErrorProgramacionPago.DatosInvalidos,
                        "La fecha propuesta de pago no puede ser anterior a la fecha actual."
                    );
                }

                var cuotaIds = solicitud.Detalles
                    .Select(x => x.CuotaCuentaPorPagarId)
                    .ToArray();

                if (cuotaIds.Distinct().Count() != cuotaIds.Length)
                {
                    throw new ProgramacionPagoException(
                        TipoErrorProgramacionPago.DatosInvalidos,
                        "La misma cuota no puede repetirse en la programación."
                    );
                }

                var cuotas = await _context.CuotaCuentaPorPagar
                    .AsNoTracking()
                    .Include(x => x.CuentaPorPagar)
                        .ThenInclude(x => x.ComprobanteProveedor)
                            .ThenInclude(x => x.Recepcion)
                    .Where(x => cuotaIds.Contains(x.CuotaCuentaPorPagarId))
                    .ToDictionaryAsync(
                        x => x.CuotaCuentaPorPagarId,
                        cancellationToken
                    );

                if (cuotas.Count != cuotaIds.Length)
                {
                    throw new ProgramacionPagoException(
                        TipoErrorProgramacionPago.NoEncontrado,
                        "Una o más cuotas no existen."
                    );
                }

                var sucursalIds = cuotas.Values
                    .Select(x => x.CuentaPorPagar.ComprobanteProveedor.Recepcion?.SucursalId)
                    .Distinct()
                    .ToList();
                if (sucursalIds.Count != 1 || !sucursalIds[0].HasValue)
                    throw new ProgramacionPagoException(TipoErrorProgramacionPago.Conflicto, "La programación debe incluir cuotas de una sola sucursal y todas deben estar asociadas a una recepción.");
                try { await _sucursalScope.ValidarOperacionSucursalAsync(sucursalIds[0].GetValueOrDefault(), cancellationToken); }
                catch (AlcanceSucursalException) { throw new ProgramacionPagoException(TipoErrorProgramacionPago.NoAutorizado, "No tiene permiso para operar la sucursal de la programación."); }

                var estadosElegibles = new[]
                {
                    EstadoCuentaPorPagar.Pendiente,
                    EstadoCuentaPorPagar.ParcialmentePagada
                };

                foreach (var detalle in solicitud.Detalles)
                {
                    var cuota = cuotas[detalle.CuotaCuentaPorPagarId];
                    var cuenta = cuota.CuentaPorPagar;

                    if (cuota.CuentaPorPagarId != cuenta.CuentaPorPagarId)
                    {
                        throw new ProgramacionPagoException(
                            TipoErrorProgramacionPago.DatosInvalidos,
                            $"La cuota {cuota.NumeroCuota} no pertenece a la cuenta por pagar asociada."
                        );
                    }

                    if (!cuenta.Habilitado || cuenta.Bloqueada ||
                        !estadosElegibles.Contains(cuenta.Estado))
                    {
                        throw new ProgramacionPagoException(
                            TipoErrorProgramacionPago.DatosInvalidos,
                            $"La cuenta {cuenta.Codigo} debe estar habilitada, no bloqueada y pendiente o parcialmente pagada."
                        );
                    }

                    if (!string.Equals(
                        cuenta.MonedaCodigo,
                        solicitud.MonedaCodigo,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        throw new ProgramacionPagoException(
                            TipoErrorProgramacionPago.DatosInvalidos,
                            $"La moneda de la cuenta {cuenta.Codigo} no coincide con la programación."
                        );
                    }

                    if (cuota.SaldoCuota <= 0 ||
                        detalle.ImporteProgramado <= 0 ||
                        detalle.ImporteProgramado > cuota.SaldoCuota ||
                        detalle.ImporteProgramado != cuota.SaldoCuota ||
                        detalle.DescuentoProntoPago < 0)
                    {
                        throw new ProgramacionPagoException(
                            TipoErrorProgramacionPago.DatosInvalidos,
                            $"El importe programado para la cuota {cuota.NumeroCuota} debe ser igual a su saldo completo positivo."
                        );
                    }
                }

                var estadosActivos = new[]
                {
                    EstadoProgramacionPago.Borrador,
                    EstadoProgramacionPago.Generada,
                    EstadoProgramacionPago.Programada,
                    EstadoProgramacionPago.EnAutorizacion,
                    EstadoProgramacionPago.Autorizada
                };

                var cuotasYaProgramadas = await _context.ProgramacionPagoDetalle
                    .Where(x =>
                        cuotaIds.Contains(x.CuotaCuentaPorPagarId) &&
                        estadosActivos.Contains(x.ProgramacionPago.Estado))
                    .Select(x => x.CuotaCuentaPorPagarId)
                    .Distinct()
                    .ToListAsync(cancellationToken);

                if (cuotasYaProgramadas.Count > 0)
                {
                    throw new ProgramacionPagoException(
                        TipoErrorProgramacionPago.Conflicto,
                        "Una o más cuotas ya tienen una programación activa."
                    );
                }

                var monedaCodigo = cuotas[cuotaIds[0]].CuentaPorPagar.MonedaCodigo;
                var programacion = new ProgramacionPago
                {
                    Codigo = $"TMP-{Guid.NewGuid():N}"[..30],
                    FechaProgramacion = solicitud.FechaProgramacion,
                    FechaPropuestaPago = solicitud.FechaPropuestaPago,
                    MonedaCodigo = monedaCodigo,
                    ImporteTotal = solicitud.Detalles.Sum(x => x.ImporteProgramado),
                    Estado = EstadoProgramacionPago.Borrador,
                    FechaCreacion = DateTime.UtcNow,
                    CreadoPorUsuarioId = usuarioId,
                    Habilitado = true
                };

                _context.ProgramacionPago.Add(programacion);
                await _context.SaveChangesAsync(cancellationToken);

                programacion.Codigo = $"PRG-{DateTime.UtcNow.Year}-{programacion.ProgramacionPagoId:D6}";

                var detalles = solicitud.Detalles.Select(solicitudDetalle =>
                {
                    var cuota = cuotas[solicitudDetalle.CuotaCuentaPorPagarId];
                    return new ProgramacionPagoDetalle
                    {
                        ProgramacionPagoId = programacion.ProgramacionPagoId,
                        CuentaPorPagarId = cuota.CuentaPorPagarId,
                        CuotaCuentaPorPagarId = cuota.CuotaCuentaPorPagarId,
                        ImporteProgramado = solicitudDetalle.ImporteProgramado,
                        Prioridad = solicitudDetalle.Prioridad,
                        DescuentoProntoPago = solicitudDetalle.DescuentoProntoPago,
                        FechaCreacion = DateTime.UtcNow,
                        Habilitado = true
                    };
                }).ToList();

                _context.ProgramacionPagoDetalle.AddRange(detalles);
                await _context.SaveChangesAsync(cancellationToken);

                var cantidadDetallesPersistidos = await _context.ProgramacionPagoDetalle
                    .AsNoTracking()
                    .CountAsync(
                        x => x.ProgramacionPagoId == programacion.ProgramacionPagoId,
                        cancellationToken
                    );

                if (cantidadDetallesPersistidos != detalles.Count)
                {
                    throw new InvalidOperationException(
                        "No se persistieron todos los detalles de la programación de pago."
                    );
                }

                await transaction.CommitAsync(cancellationToken);

                return new ProgramacionPagoCreadaDto(
                    programacion.ProgramacionPagoId,
                    programacion.Codigo,
                    programacion.FechaProgramacion,
                    programacion.FechaPropuestaPago,
                    programacion.MonedaCodigo,
                    programacion.ImporteTotal,
                    programacion.Estado.ToString(),
                    cantidadDetallesPersistidos
                );
            });
        }
    }

    public enum TipoErrorProgramacionPago
    {
        DatosInvalidos,
        NoEncontrado,
        Conflicto,
        NoAutorizado
    }

    public sealed class ProgramacionPagoException : Exception
    {
        public ProgramacionPagoException(
            TipoErrorProgramacionPago tipo,
            string mensaje) : base(mensaje)
        {
            Tipo = tipo;
        }

        public TipoErrorProgramacionPago Tipo { get; }
    }
}

using System.Data;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Models.DTOs.Pagos;
using ERP_ONEMASS_BACKEND.Models.Configuracion;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Models.Entidades.Pagos;
using ERP_ONEMASS_BACKEND.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Pagos
{
    public class DAProgramacionPago
    {
        private readonly ApplicationDbContext _context;
        private readonly PaymentsOptions _paymentsOptions;

        public DAProgramacionPago(
            ApplicationDbContext context,
            IOptions<PaymentsOptions> paymentsOptions)
        {
            _context = context;
            _paymentsOptions = paymentsOptions.Value;
        }

        public async Task<List<ProgramacionPagoListaDto>> ListarAsync(
            CancellationToken cancellationToken = default)
        {
            var rows = await _context.ProgramacionPago
                .AsNoTracking()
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
                    x.UsuarioAutorizadorId,
                    x.UsuarioAutorizador.Nombre +
                        (x.UsuarioAutorizador.Apellidos == string.Empty
                            ? string.Empty
                            : " " + x.UsuarioAutorizador.Apellidos),
                    x.NivelAutorizacion,
                    x.Decision.ToString(),
                    x.FechaDecision,
                    x.Comentario,
                    x.Habilitado
                ))
                .ToListAsync(cancellationToken);
        }

        public async Task<EnviarAutorizacionProgramacionPagoDto> EnviarAAutorizacionAsync(
            long id,
            CancellationToken cancellationToken = default)
        {
            if (id <= 0)
            {
                throw new ProgramacionPagoException(
                    TipoErrorProgramacionPago.DatosInvalidos,
                    "El identificador no es válido."
                );
            }

            var usuarioAutorizadorId = _paymentsOptions.DefaultAuthorizerUserId;
            var nivelAutorizacion = _paymentsOptions.DefaultAuthorizationLevel;

            if (usuarioAutorizadorId <= 0 || nivelAutorizacion <= 0)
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

                var usuarioAutorizador = await _context.Usuario
                    .FirstOrDefaultAsync(
                        x => x.UsuarioId == usuarioAutorizadorId,
                        cancellationToken
                    );

                if (usuarioAutorizador is null)
                {
                    throw new ProgramacionPagoException(
                        TipoErrorProgramacionPago.NoEncontrado,
                        "El usuario autorizador configurado no existe."
                    );
                }

                if (!usuarioAutorizador.Habilitado)
                {
                    throw new ProgramacionPagoException(
                        TipoErrorProgramacionPago.DatosInvalidos,
                        "El usuario autorizador configurado no está habilitado."
                    );
                }

                var autorizacion = new AutorizacionPago
                {
                    ProgramacionPagoId = id,
                    UsuarioAutorizadorId = usuarioAutorizadorId,
                    NivelAutorizacion = nivelAutorizacion,
                    Decision = DecisionAutorizacionPago.Pendiente,
                    FechaDecision = null,
                    Comentario = null,
                    Habilitado = true,
                    FechaCreacion = DateTime.UtcNow
                };

                programacion.Estado = EstadoProgramacionPago.EnAutorizacion;
                programacion.FechaModificacion = DateTime.UtcNow;
                _context.AutorizacionPago.Add(autorizacion);

                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                return new EnviarAutorizacionProgramacionPagoDto(
                    programacion.ProgramacionPagoId,
                    programacion.Codigo,
                    programacion.Estado.ToString(),
                    autorizacion.AutorizacionPagoId,
                    usuarioAutorizador.UsuarioId,
                    string.Join(
                        " ",
                        new[] { usuarioAutorizador.Nombre, usuarioAutorizador.Apellidos }
                            .Where(x => !string.IsNullOrWhiteSpace(x))
                    ),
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
            CancellationToken cancellationToken = default)
        {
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
                    Estado = EstadoProgramacionPago.Borrador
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
        Conflicto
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

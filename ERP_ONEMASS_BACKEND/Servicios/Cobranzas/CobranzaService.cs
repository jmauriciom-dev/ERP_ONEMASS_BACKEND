using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Models.DTOs.Cobranzas;
using ERP_ONEMASS_BACKEND.Models.Entidades.Cobranzas;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorCobrar;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Ventas;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Servicios.Cobranzas;

public sealed class CobranzaService : ICobranzaService
{
    private static readonly string[] MediosBancarios = ["TRANSFERENCIA", "DEPOSITO", "CHEQUE", "TARJETA"];

    private readonly ApplicationDbContext _context;
    private readonly ISucursalScopeService _sucursalScope;

    public CobranzaService(ApplicationDbContext context, ISucursalScopeService sucursalScope)
    {
        _context = context;
        _sucursalScope = sucursalScope;
    }

    public async Task<CobranzaClienteDto> RegistrarAsync(RegistrarCobranzaDto dto, int usuarioId, CancellationToken cancellationToken = default)
    {
        if (usuarioId <= 0)
            throw new Fase2OperacionException(TipoErrorFase2.NoAutorizado, "Usuario autenticado inválido.");
        if (dto.ImporteRecibido <= 0m)
            throw new Fase2OperacionException(TipoErrorFase2.DatosInvalidos, "El importe recibido debe ser mayor que cero.");

        await _sucursalScope.ValidarOperacionSucursalAsync(dto.SucursalId, cancellationToken);
        if (dto.SucursalContableId.HasValue && dto.SucursalContableId.Value != dto.SucursalId)
        {
            await _sucursalScope.ValidarOperacionSucursalAsync(dto.SucursalContableId.Value, cancellationToken);
        }

        var sucursalOk = await _context.Sucursal.AsNoTracking()
            .AnyAsync(s => s.Id == dto.SucursalId && s.Activo && s.Habilitado, cancellationToken);
        if (!sucursalOk)
            throw new Fase2OperacionException(TipoErrorFase2.NoEncontrado, "La sucursal operativa no existe o está inactiva.");

        if (dto.SucursalContableId.HasValue)
        {
            var sucContOk = await _context.Sucursal.AsNoTracking()
                .AnyAsync(s => s.Id == dto.SucursalContableId.Value && s.Activo && s.Habilitado, cancellationToken);
            if (!sucContOk)
                throw new Fase2OperacionException(TipoErrorFase2.NoEncontrado, "La sucursal contable no existe o está inactiva.");
        }

        var clienteOk = await _context.Cliente.AsNoTracking()
            .AnyAsync(c => c.ClienteId == dto.ClienteId && c.Habilitado, cancellationToken);
        if (!clienteOk)
            throw new Fase2OperacionException(TipoErrorFase2.NoEncontrado, "El cliente no existe o está deshabilitado.");

        var monedaCodigo = dto.MonedaCodigo.Trim().ToUpperInvariant();
        var moneda = await _context.Moneda.AsNoTracking()
            .FirstOrDefaultAsync(m => m.MonedaCodigo == monedaCodigo && m.Habilitada, cancellationToken);
        if (moneda is null)
            throw new Fase2OperacionException(TipoErrorFase2.NoProcesable, $"La moneda '{monedaCodigo}' no existe o está deshabilitada.");

        var medio = dto.MedioPagoCodigo.Trim().ToUpperInvariant();
        if (medio == "EFECTIVO")
        {
            throw new Fase2OperacionException(
                TipoErrorFase2.NoProcesable,
                "La cobranza en efectivo requiere una entidad funcional de Caja (planificada para Fase 3); no se permite usar cuentas bancarias (1041) para efectivo.");
        }

        if (!MediosBancarios.Contains(medio, StringComparer.Ordinal))
        {
            throw new Fase2OperacionException(
                TipoErrorFase2.DatosInvalidos,
                $"Medio de pago '{medio}' no soportado en Fase 2. Use: {string.Join(", ", MediosBancarios)}.");
        }

        if (!dto.CuentaBancariaId.HasValue)
        {
            throw new Fase2OperacionException(
                TipoErrorFase2.DatosInvalidos,
                $"La cuenta bancaria es obligatoria para cobranzas con medio de pago '{medio}'.");
        }

        var cuentaBancaria = await _context.CuentaBancaria.AsNoTracking()
            .FirstOrDefaultAsync(b => b.CuentaBancariaId == dto.CuentaBancariaId.Value && b.Habilitado, cancellationToken);
        if (cuentaBancaria is null)
            throw new Fase2OperacionException(TipoErrorFase2.NoEncontrado, "La cuenta bancaria indicada no existe o está deshabilitada.");

        if (!string.Equals(cuentaBancaria.MonedaCodigo, monedaCodigo, StringComparison.OrdinalIgnoreCase))
            throw new Fase2OperacionException(TipoErrorFase2.NoProcesable, $"La moneda de la cobranza ({monedaCodigo}) no coincide con la moneda de la cuenta bancaria ({cuentaBancaria.MonedaCodigo}).");

        if (!cuentaBancaria.CuentaContableId.HasValue)
            throw new Fase2OperacionException(TipoErrorFase2.NoProcesable, "La cuenta bancaria seleccionada no tiene una CuentaContableId configurada.");

        var fechaCobranza = dto.FechaCobranza ?? HoraPeru.Hoy();
        var tipoCambio = await ResolverTipoCambioAsync(moneda, dto.TipoCambio, fechaCobranza, cancellationToken);
        var referencia = NormalizarReferencia(dto.Referencia);

        var strategy = _context.Database.CreateExecutionStrategy();
        var cobranzaId = await strategy.ExecuteAsync(async () =>
        {
            var usaTx = !(_context.Database.ProviderName?.Contains("InMemory", StringComparison.OrdinalIgnoreCase) ?? false);
            Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? tx = null;
            if (usaTx)
                tx = await _context.Database.BeginTransactionAsync(cancellationToken);

            try
            {
                var dupRef = await _context.CobranzaCliente.AsNoTracking()
                    .AnyAsync(c =>
                        c.Habilitado &&
                        c.CuentaBancariaId == cuentaBancaria.CuentaBancariaId &&
                        c.Referencia == referencia &&
                        c.Estado != EstadoCobranzaCliente.Rechazada &&
                        c.Estado != EstadoCobranzaCliente.Revertida,
                        cancellationToken);

                if (dupRef)
                    throw new Fase2OperacionException(
                        TipoErrorFase2.Conflicto,
                        $"Ya existe una cobranza activa con referencia '{referencia}' en la cuenta bancaria seleccionada.");

                var ahoraUtc = DateTime.UtcNow;
                var cobranza = new CobranzaCliente
                {
                    Codigo = $"TMP-COB-{Guid.NewGuid():N}"[..24],
                    ClienteId = dto.ClienteId,
                    SucursalId = dto.SucursalId,
                    SucursalContableId = dto.SucursalContableId ?? dto.SucursalId,
                    MonedaCodigo = monedaCodigo,
                    TipoCambio = tipoCambio,
                    FechaCobranza = fechaCobranza,
                    ImporteRecibido = Math.Round(dto.ImporteRecibido, 2),
                    ImporteAplicado = 0m,
                    MedioPagoCodigo = medio,
                    CuentaBancariaId = cuentaBancaria.CuentaBancariaId,
                    CajaId = null,
                    Referencia = referencia,
                    Estado = EstadoCobranzaCliente.Registrada,
                    Observacion = string.IsNullOrWhiteSpace(dto.Observacion) ? null : dto.Observacion.Trim(),
                    FechaCreacion = ahoraUtc,
                    CreadoPorUsuarioId = usuarioId,
                    Habilitado = true,
                    RowVersion = [1, 0, 0, 0, 0, 0, 0, 1]
                };

                _context.CobranzaCliente.Add(cobranza);
                await _context.SaveChangesAsync(cancellationToken);

                cobranza.Codigo = $"COB-{fechaCobranza.Year}-{cobranza.CobranzaClienteId:D6}";
                await _context.SaveChangesAsync(cancellationToken);

                if (tx is not null)
                    await tx.CommitAsync(cancellationToken);

                return cobranza.CobranzaClienteId;
            }
            catch (DbUpdateException)
            {
                if (tx is not null) { try { await tx.RollbackAsync(cancellationToken); } catch { } }
                throw new Fase2OperacionException(
                    TipoErrorFase2.Conflicto,
                    $"Referencia bancaria duplicada ('{referencia}') o conflicto de integridad al registrar la cobranza.");
            }
            catch
            {
                if (tx is not null) { try { await tx.RollbackAsync(cancellationToken); } catch { } }
                throw;
            }
            finally
            {
                if (tx is not null) await tx.DisposeAsync();
            }
        });

        return (await ObtenerPorIdAsync(cobranzaId, cancellationToken))!;
    }

    public async Task<CobranzaClienteDto> ConfirmarAsync(long cobranzaId, ConfirmarCobranzaDto dto, int usuarioId, CancellationToken cancellationToken = default)
    {
        if (usuarioId <= 0)
            throw new Fase2OperacionException(TipoErrorFase2.NoAutorizado, "Usuario autenticado inválido.");

        var rvSolicitado = DecodificarRowVersion(dto.RowVersion, nameof(dto.RowVersion));

        var cobranza = await _context.CobranzaCliente
            .FirstOrDefaultAsync(c => c.CobranzaClienteId == cobranzaId && c.Habilitado, cancellationToken);
        if (cobranza is null)
            throw new Fase2OperacionException(TipoErrorFase2.NoEncontrado, "Cobranza no encontrada.");

        await _sucursalScope.ValidarOperacionSucursalAsync(cobranza.SucursalId, cancellationToken);

        ValidarRowVersion(cobranza.RowVersion, rvSolicitado, "La cobranza fue modificada concurrentemente. Recargue los datos.");

        // Separación de funciones: quien registra la cobranza no puede confirmarla
        if (cobranza.CreadoPorUsuarioId == usuarioId)
        {
            throw new Fase2OperacionException(
                TipoErrorFase2.NoAutorizado,
                "Separación de funciones: el usuario que registró la cobranza no puede confirmarla.");
        }

        if (cobranza.Estado != EstadoCobranzaCliente.Registrada)
        {
            throw new Fase2OperacionException(
                TipoErrorFase2.Conflicto,
                $"Solo se pueden confirmar cobranzas en estado Registrada. Estado actual: {cobranza.Estado}.");
        }

        var ahoraUtc = DateTime.UtcNow;
        cobranza.Estado = EstadoCobranzaCliente.Confirmada;
        cobranza.ConfirmadoPorUsuarioId = usuarioId;
        cobranza.FechaConfirmacion = ahoraUtc;
        cobranza.FechaModificacion = ahoraUtc;
        cobranza.ModificadoPorUsuarioId = usuarioId;
        if (!string.IsNullOrWhiteSpace(dto.Observacion))
            cobranza.Observacion = dto.Observacion.Trim();

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new Fase2OperacionException(TipoErrorFase2.Conflicto, "La cobranza fue modificada concurrentemente.");
        }

        return (await ObtenerPorIdAsync(cobranzaId, cancellationToken))!;
    }

    public async Task<CobranzaClienteDto> AplicarAsync(long cobranzaId, AplicarCobranzaDto dto, int usuarioId, CancellationToken cancellationToken = default)
    {
        if (usuarioId <= 0)
            throw new Fase2OperacionException(TipoErrorFase2.NoAutorizado, "Usuario autenticado inválido.");
        if (dto.Aplicaciones is null || dto.Aplicaciones.Count == 0)
            throw new Fase2OperacionException(TipoErrorFase2.DatosInvalidos, "Debe especificar al menos una Cuenta por Cobrar para aplicar la cobranza.");

        var rvCobranzaSolicitado = DecodificarRowVersion(dto.RowVersionCobranza, nameof(dto.RowVersionCobranza));

        var strategy = _context.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            var usaTx = !(_context.Database.ProviderName?.Contains("InMemory", StringComparison.OrdinalIgnoreCase) ?? false);
            Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? tx = null;
            if (usaTx)
                tx = await _context.Database.BeginTransactionAsync(cancellationToken);

            try
            {
                var cobranza = await _context.CobranzaCliente
                    .Include(c => c.Aplicaciones)
                    .FirstOrDefaultAsync(c => c.CobranzaClienteId == cobranzaId && c.Habilitado, cancellationToken);

                if (cobranza is null)
                    throw new Fase2OperacionException(TipoErrorFase2.NoEncontrado, "Cobranza no encontrada.");

                await _sucursalScope.ValidarOperacionSucursalAsync(cobranza.SucursalId, cancellationToken);

                ValidarRowVersion(cobranza.RowVersion, rvCobranzaSolicitado, "La cobranza fue modificada concurrentemente. Recargue los datos.");

                if (cobranza.AsientoContableId.HasValue)
                    throw new Fase2OperacionException(TipoErrorFase2.Conflicto, "No se puede modificar ni volver a aplicar una cobranza que ya tiene asiento contable.");

                if (cobranza.Estado == EstadoCobranzaCliente.Aplicada || cobranza.Aplicaciones.Any(a => a.Habilitado))
                    throw new Fase2OperacionException(TipoErrorFase2.Conflicto, "La cobranza ya fue aplicada previamente y no puede aplicarse dos veces.");

                if (cobranza.Estado != EstadoCobranzaCliente.Confirmada)
                    throw new Fase2OperacionException(TipoErrorFase2.Conflicto, $"La cobranza debe estar en estado Confirmada antes de aplicarse. Estado actual: {cobranza.Estado}.");

                var sumaAplicar = Math.Round(dto.Aplicaciones.Sum(a => a.ImporteAplicado), 2);
                if (sumaAplicar <= 0m)
                    throw new Fase2OperacionException(TipoErrorFase2.DatosInvalidos, "El importe total a aplicar debe ser mayor que cero.");

                if (sumaAplicar > cobranza.ImporteRecibido)
                    throw new Fase2OperacionException(TipoErrorFase2.NoProcesable, $"La suma a aplicar ({sumaAplicar:0.00}) excede el importe recibido de la cobranza ({cobranza.ImporteRecibido:0.00}).");

                // Cargar todas las CxC destino y sus cuotas
                var cxcIds = dto.Aplicaciones.Select(a => a.CuentaPorCobrarId).Distinct().ToList();
                var cxcs = await _context.CuentaPorCobrar
                    .Include(c => c.Cuotas)
                    .Where(c => cxcIds.Contains(c.CuentaPorCobrarId) && c.Habilitado)
                    .ToDictionaryAsync(c => c.CuentaPorCobrarId, cancellationToken);

                if (cxcs.Count != cxcIds.Count)
                    throw new Fase2OperacionException(TipoErrorFase2.NoEncontrado, "Una o más Cuentas por Cobrar destino no existen o están deshabilitadas.");

                // Validar RowVersion de cada CxC antes de mutar
                var rvValidados = new HashSet<long>();
                foreach (var item in dto.Aplicaciones)
                {
                    var cxc = cxcs[item.CuentaPorCobrarId];
                    if (rvValidados.Add(cxc.CuentaPorCobrarId))
                    {
                        var rvCxc = DecodificarRowVersion(item.RowVersionCuentaPorCobrar, nameof(item.RowVersionCuentaPorCobrar));
                        ValidarRowVersion(cxc.RowVersion, rvCxc, $"La Cuenta por Cobrar {cxc.Codigo} fue modificada concurrentemente.");
                    }

                    await _sucursalScope.ValidarOperacionSucursalAsync(cxc.SucursalId, cancellationToken);

                    if (cxc.ClienteId != cobranza.ClienteId)
                        throw new Fase2OperacionException(TipoErrorFase2.NoProcesable, $"La Cuenta por Cobrar {cxc.Codigo} pertenece a otro cliente.");

                    if (!string.Equals(cxc.MonedaCodigo, cobranza.MonedaCodigo, StringComparison.OrdinalIgnoreCase))
                        throw new Fase2OperacionException(TipoErrorFase2.NoProcesable, $"La moneda de la Cuenta por Cobrar {cxc.Codigo} ({cxc.MonedaCodigo}) difiere de la cobranza ({cobranza.MonedaCodigo}).");

                    if (cxc.Bloqueada || cxc.Estado == EstadoCuentaPorCobrar.Bloqueada)
                        throw new Fase2OperacionException(TipoErrorFase2.Conflicto, $"La Cuenta por Cobrar {cxc.Codigo} se encuentra bloqueada.");

                    if (cxc.Estado == EstadoCuentaPorCobrar.Anulada)
                        throw new Fase2OperacionException(TipoErrorFase2.Conflicto, $"La Cuenta por Cobrar {cxc.Codigo} se encuentra anulada.");

                    if (cxc.Estado == EstadoCuentaPorCobrar.Cobrada || cxc.SaldoPendiente <= 0m)
                        throw new Fase2OperacionException(TipoErrorFase2.Conflicto, $"La Cuenta por Cobrar {cxc.Codigo} ya se encuentra totalmente cobrada.");
                }

                var ahoraUtc = DateTime.UtcNow;
                var combinacionesUsadas = new HashSet<(long CxcId, long? CuotaId)>();

                foreach (var item in dto.Aplicaciones)
                {
                    var cxc = cxcs[item.CuentaPorCobrarId];
                    var montoItem = Math.Round(item.ImporteAplicado, 2);

                    if (montoItem <= 0m)
                        throw new Fase2OperacionException(TipoErrorFase2.DatosInvalidos, "Cada importe aplicado debe ser mayor que cero.");

                    if (montoItem > cxc.SaldoPendiente)
                        throw new Fase2OperacionException(
                            TipoErrorFase2.NoProcesable,
                            $"El importe aplicado ({montoItem:0.00}) supera el saldo pendiente ({cxc.SaldoPendiente:0.00}) de la Cuenta por Cobrar {cxc.Codigo}.");

                    if (item.CuotaCuentaPorCobrarId.HasValue)
                    {
                        var cuota = cxc.Cuotas.FirstOrDefault(q => q.CuotaCuentaPorCobrarId == item.CuotaCuentaPorCobrarId.Value && q.Habilitado);
                        if (cuota is null)
                            throw new Fase2OperacionException(TipoErrorFase2.NoEncontrado, $"La cuota {item.CuotaCuentaPorCobrarId.Value} no pertenece a la CxC {cxc.Codigo}.");

                        if (!combinacionesUsadas.Add((cxc.CuentaPorCobrarId, cuota.CuotaCuentaPorCobrarId)))
                            throw new Fase2OperacionException(TipoErrorFase2.Conflicto, $"Cuota duplicada en la aplicación de la cobranza para CxC {cxc.Codigo}.");

                        if (montoItem > cuota.SaldoCuota)
                            throw new Fase2OperacionException(
                                TipoErrorFase2.NoProcesable,
                                $"El importe aplicado ({montoItem:0.00}) supera el saldo de la cuota #{cuota.NumeroCuota} ({cuota.SaldoCuota:0.00}).");

                        AplicarSobreCuotaYCxc(cobranza, cxc, cuota, montoItem, usuarioId, ahoraUtc);
                    }
                    else
                    {
                        // Distribuir automáticamente entre cuotas pendientes ordenadas por NumeroCuota
                        var cuotasPendientes = cxc.Cuotas
                            .Where(q => q.Habilitado && q.SaldoCuota > 0m)
                            .OrderBy(q => q.NumeroCuota)
                            .ToList();

                        if (cuotasPendientes.Count == 0)
                            throw new Fase2OperacionException(TipoErrorFase2.Conflicto, $"La CxC {cxc.Codigo} no tiene cuotas con saldo pendiente.");

                        var restante = montoItem;
                        foreach (var cuota in cuotasPendientes)
                        {
                            if (restante <= 0m) break;
                            var abono = Math.Min(restante, cuota.SaldoCuota);
                            if (!combinacionesUsadas.Add((cxc.CuentaPorCobrarId, cuota.CuotaCuentaPorCobrarId)))
                                throw new Fase2OperacionException(TipoErrorFase2.Conflicto, $"Cuota #{cuota.NumeroCuota} de la CxC {cxc.Codigo} ya fue incluida en esta aplicación.");

                            AplicarSobreCuotaYCxc(cobranza, cxc, cuota, abono, usuarioId, ahoraUtc);
                            restante = Math.Round(restante - abono, 2);
                        }

                        if (restante > 0m)
                            throw new Fase2OperacionException(TipoErrorFase2.NoProcesable, $"La suma de saldos de cuotas de la CxC {cxc.Codigo} es insuficiente para cubrir {montoItem:0.00}.");
                    }
                }

                // Verificar invariante final: suma de saldos de cuotas == SaldoPendiente en cada CxC tocada
                foreach (var cxc in cxcs.Values)
                {
                    var sumaCuotas = Math.Round(cxc.Cuotas.Where(q => q.Habilitado).Sum(q => q.SaldoCuota), 2);
                    if (sumaCuotas != cxc.SaldoPendiente)
                    {
                        throw new Fase2OperacionException(
                            TipoErrorFase2.Conflicto,
                            $"Inconsistencia interna en CxC {cxc.Codigo}: suma de saldos de cuotas ({sumaCuotas:0.00}) != saldo pendiente ({cxc.SaldoPendiente:0.00}).");
                    }
                }

                cobranza.ImporteAplicado = sumaAplicar;
                cobranza.Estado = EstadoCobranzaCliente.Aplicada;
                cobranza.AplicadoPorUsuarioId = usuarioId;
                cobranza.FechaAplicacion = ahoraUtc;
                cobranza.FechaModificacion = ahoraUtc;
                cobranza.ModificadoPorUsuarioId = usuarioId;

                await _context.SaveChangesAsync(cancellationToken);

                if (tx is not null)
                    await tx.CommitAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                if (tx is not null) { try { await tx.RollbackAsync(cancellationToken); } catch { } }
                throw new Fase2OperacionException(TipoErrorFase2.Conflicto, "Conflicto de concurrencia (RowVersion) al aplicar la cobranza.");
            }
            catch (DbUpdateException)
            {
                if (tx is not null) { try { await tx.RollbackAsync(cancellationToken); } catch { } }
                throw new Fase2OperacionException(TipoErrorFase2.Conflicto, "Conflicto de integridad al aplicar la cobranza (posible duplicidad o restricción de saldo).");
            }
            catch
            {
                if (tx is not null) { try { await tx.RollbackAsync(cancellationToken); } catch { } }
                throw;
            }
            finally
            {
                if (tx is not null) await tx.DisposeAsync();
            }
        });

        return (await ObtenerPorIdAsync(cobranzaId, cancellationToken))!;
    }

    public async Task<List<CobranzaClienteDto>> ListarAsync(
        int? sucursalId = null,
        int? clienteId = null,
        string? estado = null,
        CancellationToken cancellationToken = default)
    {
        var alcance = await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
        var query = _context.CobranzaCliente
            .AsNoTracking()
            .Include(c => c.Cliente)
            .Include(c => c.Aplicaciones).ThenInclude(a => a.CuentaPorCobrar)
            .Include(c => c.Aplicaciones).ThenInclude(a => a.CuotaCuentaPorCobrar)
            .Where(c => c.Habilitado);

        if (sucursalId.HasValue)
        {
            await _sucursalScope.ValidarConsultaSucursalAsync(sucursalId.Value, cancellationToken);
            query = query.Where(c => c.SucursalId == sucursalId.Value);
        }
        else if (!alcance.AlcanceGlobalConsulta)
        {
            var permitidas = alcance.SucursalesConsultaIds;
            query = query.Where(c => permitidas.Contains(c.SucursalId));
        }

        if (clienteId.HasValue)
            query = query.Where(c => c.ClienteId == clienteId.Value);

        if (!string.IsNullOrWhiteSpace(estado) && Enum.TryParse<EstadoCobranzaCliente>(estado.Trim(), true, out var estEnum))
            query = query.Where(c => c.Estado == estEnum);

        var items = await query.OrderByDescending(c => c.CobranzaClienteId).Take(200).ToListAsync(cancellationToken);
        return items.Select(Mapear).ToList();
    }

    public async Task<CobranzaClienteDto?> ObtenerPorIdAsync(long cobranzaId, CancellationToken cancellationToken = default)
    {
        var c = await _context.CobranzaCliente
            .AsNoTracking()
            .Include(x => x.Cliente)
            .Include(x => x.Aplicaciones).ThenInclude(a => a.CuentaPorCobrar)
            .Include(x => x.Aplicaciones).ThenInclude(a => a.CuotaCuentaPorCobrar)
            .FirstOrDefaultAsync(x => x.CobranzaClienteId == cobranzaId && x.Habilitado, cancellationToken);

        if (c is null) return null;
        await _sucursalScope.ValidarConsultaSucursalAsync(c.SucursalId, cancellationToken);
        return Mapear(c);
    }

    public async Task<List<AplicacionCobranzaDto>> ListarAplicacionesAsync(long cobranzaId, CancellationToken cancellationToken = default)
    {
        var c = await _context.CobranzaCliente.AsNoTracking()
            .FirstOrDefaultAsync(x => x.CobranzaClienteId == cobranzaId && x.Habilitado, cancellationToken);
        if (c is null)
            throw new Fase2OperacionException(TipoErrorFase2.NoEncontrado, "Cobranza no encontrada.");

        await _sucursalScope.ValidarConsultaSucursalAsync(c.SucursalId, cancellationToken);

        return await _context.AplicacionCobranza
            .AsNoTracking()
            .Include(a => a.CuentaPorCobrar)
            .Include(a => a.CuotaCuentaPorCobrar)
            .Where(a => a.CobranzaClienteId == cobranzaId && a.Habilitado)
            .OrderBy(a => a.AplicacionCobranzaId)
            .Select(a => new AplicacionCobranzaDto(
                a.AplicacionCobranzaId,
                a.CobranzaClienteId,
                a.CuentaPorCobrarId,
                a.CuentaPorCobrar.Codigo,
                a.CuotaCuentaPorCobrarId,
                a.CuotaCuentaPorCobrar != null ? a.CuotaCuentaPorCobrar.NumeroCuota : null,
                a.ImporteAplicado,
                a.SaldoAnterior,
                a.SaldoPosterior,
                a.FechaCreacion,
                a.CreadoPorUsuarioId))
            .ToListAsync(cancellationToken);
    }

    // =====================================================
    // HELPERS
    // =====================================================

    private void AplicarSobreCuotaYCxc(
        CobranzaCliente cobranza,
        CuentaPorCobrar cxc,
        CuotaCuentaPorCobrar cuota,
        decimal importe,
        int usuarioId,
        DateTime ahoraUtc)
    {
        var saldoAnteriorCxc = cxc.SaldoPendiente;
        var saldoPosteriorCxc = Math.Round(saldoAnteriorCxc - importe, 2);

        cuota.SaldoCuota = Math.Round(cuota.SaldoCuota - importe, 2);
        cuota.Estado = cuota.SaldoCuota == 0m
            ? EstadoCuotaCuentaPorCobrar.Cobrada
            : EstadoCuotaCuentaPorCobrar.ParcialmenteCobrada;
        cuota.FechaModificacion = ahoraUtc;
        cuota.ModificadoPorUsuarioId = usuarioId;

        cxc.SaldoPendiente = saldoPosteriorCxc;
        cxc.Estado = saldoPosteriorCxc == 0m
            ? EstadoCuentaPorCobrar.Cobrada
            : EstadoCuentaPorCobrar.ParcialmenteCobrada;
        cxc.FechaModificacion = ahoraUtc;
        cxc.ModificadoPorUsuarioId = usuarioId;

        _context.AplicacionCobranza.Add(new AplicacionCobranza
        {
            CobranzaClienteId = cobranza.CobranzaClienteId,
            CuentaPorCobrarId = cxc.CuentaPorCobrarId,
            CuotaCuentaPorCobrarId = cuota.CuotaCuentaPorCobrarId,
            ImporteAplicado = importe,
            SaldoAnterior = saldoAnteriorCxc,
            SaldoPosterior = saldoPosteriorCxc,
            FechaCreacion = ahoraUtc,
            CreadoPorUsuarioId = usuarioId,
            Habilitado = true,
            RowVersion = [1, 0, 0, 0, 0, 0, 0, 1]
        });

        _context.MovimientoCuentaPorCobrar.Add(new MovimientoCuentaPorCobrar
        {
            CuentaPorCobrarId = cxc.CuentaPorCobrarId,
            CuotaCuentaPorCobrarId = cuota.CuotaCuentaPorCobrarId,
            TipoMovimiento = TipoMovimientoCuentaPorCobrar.AplicacionCobranza,
            Importe = importe,
            SaldoAnterior = saldoAnteriorCxc,
            SaldoPosterior = saldoPosteriorCxc,
            Referencia = cobranza.Referencia,
            DocumentoOrigen = $"COBRANZA_CLIENTE:{cobranza.CobranzaClienteId}",
            FechaCreacion = ahoraUtc,
            CreadoPorUsuarioId = usuarioId,
            Habilitado = true,
            RowVersion = [1, 0, 0, 0, 0, 0, 0, 1]
        });
    }

    private async Task<decimal> ResolverTipoCambioAsync(Moneda moneda, decimal? tipoCambioSolicitado, DateOnly fecha, CancellationToken cancellationToken)
    {
        if (moneda.EsMonedaBase) return 1m;
        if (tipoCambioSolicitado.HasValue && tipoCambioSolicitado.Value > 0m) return tipoCambioSolicitado.Value;

        var tc = await _context.TipoCambio.AsNoTracking()
            .Where(t => t.MonedaOrigenCodigo == moneda.MonedaCodigo && t.Fecha <= fecha)
            .OrderByDescending(t => t.Fecha)
            .FirstOrDefaultAsync(cancellationToken);

        if (tc is not null && tc.TasaCompra > 0m) return tc.TasaCompra;

        throw new Fase2OperacionException(
            TipoErrorFase2.NoProcesable,
            $"Se requiere un tipo de cambio vigente mayor que cero para la moneda '{moneda.MonedaCodigo}'.");
    }

    private static string NormalizarReferencia(string referencia)
    {
        var limpia = string.Join(" ", (referencia ?? string.Empty).Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(limpia))
            throw new Fase2OperacionException(TipoErrorFase2.DatosInvalidos, "La referencia de la cobranza es obligatoria.");
        return limpia.Length <= 100 ? limpia : limpia[..100];
    }

    private static byte[] DecodificarRowVersion(string? base64, string campo)
    {
        if (string.IsNullOrWhiteSpace(base64))
            throw new Fase2OperacionException(TipoErrorFase2.DatosInvalidos, $"El campo {campo} es obligatorio.");
        try
        {
            var bytes = Convert.FromBase64String(base64.Trim());
            if (bytes.Length == 0)
                throw new Fase2OperacionException(TipoErrorFase2.DatosInvalidos, $"El campo {campo} es inválido.");
            return bytes;
        }
        catch (FormatException)
        {
            throw new Fase2OperacionException(TipoErrorFase2.DatosInvalidos, $"El campo {campo} debe estar en formato Base64 válido.");
        }
    }

    private static void ValidarRowVersion(byte[] actual, byte[] solicitado, string mensaje)
    {
        if (actual is { Length: > 0 } && !actual.SequenceEqual(solicitado))
            throw new Fase2OperacionException(TipoErrorFase2.Conflicto, mensaje);
    }

    private static CobranzaClienteDto Mapear(CobranzaCliente c) => new(
        c.CobranzaClienteId,
        c.Codigo,
        c.ClienteId,
        c.Cliente?.RazonSocial ?? string.Empty,
        c.SucursalId,
        c.SucursalContableId,
        c.MonedaCodigo,
        c.TipoCambio,
        c.FechaCobranza,
        c.ImporteRecibido,
        c.ImporteAplicado,
        c.MedioPagoCodigo,
        c.CuentaBancariaId,
        c.CajaId,
        c.Referencia,
        c.Estado.ToString(),
        c.AsientoContableId,
        c.CreadoPorUsuarioId,
        c.ConfirmadoPorUsuarioId,
        c.AplicadoPorUsuarioId,
        c.FechaCreacion,
        c.Observacion,
        Convert.ToBase64String(c.RowVersion),
        c.Aplicaciones
            .Where(a => a.Habilitado)
            .OrderBy(a => a.AplicacionCobranzaId)
            .Select(a => new AplicacionCobranzaDto(
                a.AplicacionCobranzaId,
                a.CobranzaClienteId,
                a.CuentaPorCobrarId,
                a.CuentaPorCobrar?.Codigo ?? string.Empty,
                a.CuotaCuentaPorCobrarId,
                a.CuotaCuentaPorCobrar?.NumeroCuota,
                a.ImporteAplicado,
                a.SaldoAnterior,
                a.SaldoPosterior,
                a.FechaCreacion,
                a.CreadoPorUsuarioId))
            .ToList());
}

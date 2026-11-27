using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Servicios.Contabilidad;

/// <summary>
/// Proceso controlado de carga versionada del Plan Contable General Empresarial (PCGE 2019 / PCGE 2026).
/// Nunca elimina ni sobrescribe destructivamente cuentas existentes.
/// </summary>
public sealed class PlanContablePcgeService
{
    private static readonly string[] VersionesSoportadas = ["PCGE_2019", "PCGE_2026"];

    private sealed record CuentaSemilla(
        string Codigo,
        string Nombre,
        string NaturalezaCodigo,
        string TipoCuenta,
        byte Nivel,
        string? CodigoPadre,
        bool PermiteMovimiento,
        bool RequiereTercero = false,
        bool RequiereCentroCosto = false,
        bool RequiereSucursal = false,
        bool RequiereDocumento = false);

    private static readonly CuentaSemilla[] CatalogoMinimoFuncional =
    [
        // ELEMENTO 1: ACTIVO DISPONIBLE Y EXIGIBLE
        new("10", "Efectivo y equivalentes de efectivo", "DEUDORA", "ACTIVO", 2, null, false),
        new("101", "Caja", "DEUDORA", "ACTIVO", 3, "10", false),
        new("1011", "Caja operativa", "DEUDORA", "ACTIVO", 4, "101", true, RequiereSucursal: true),
        new("102", "Fondos fijos", "DEUDORA", "ACTIVO", 3, "10", false),
        new("1021", "Fondo fijo - Caja chica", "DEUDORA", "ACTIVO", 4, "102", true, RequiereSucursal: true),
        new("104", "Cuentas corrientes en instituciones financieras", "DEUDORA", "ACTIVO", 3, "10", false),
        new("1041", "Cuentas corrientes operativas", "DEUDORA", "ACTIVO", 4, "104", true, RequiereSucursal: false),
        new("1042", "Cuentas corrientes para fines específicos", "DEUDORA", "ACTIVO", 4, "104", true, RequiereSucursal: false),
        new("12", "Cuentas por cobrar comerciales - Terceros", "DEUDORA", "ACTIVO", 2, null, false),
        new("121", "Facturas, boletas y otros comprobantes por cobrar", "DEUDORA", "ACTIVO", 3, "12", false),
        new("1212", "Emitidas en cartera", "DEUDORA", "ACTIVO", 4, "121", true, RequiereTercero: true, RequiereDocumento: true),
        new("14", "Cuentas por cobrar al personal, accionistas y directores", "DEUDORA", "ACTIVO", 2, null, false),
        new("141", "Personal", "DEUDORA", "ACTIVO", 3, "14", false),
        new("1413", "Entregas a rendir cuenta", "DEUDORA", "ACTIVO", 4, "141", true, RequiereSucursal: true),
        new("16", "Cuentas por cobrar diversas - Terceros", "DEUDORA", "ACTIVO", 2, null, false),
        new("167", "Tributos por acreditar", "DEUDORA", "ACTIVO", 3, "16", false),
        new("1673", "IGV por acreditar en compras", "DEUDORA", "ACTIVO", 4, "167", true),
        new("1674", "Detracciones por acreditar", "DEUDORA", "ACTIVO", 4, "167", true),
        new("18", "Servicios y otros contratados por anticipado", "DEUDORA", "ACTIVO", 2, null, false),
        new("189", "Otros gastos contratados por anticipado", "DEUDORA", "ACTIVO", 3, "18", true),

        // ELEMENTO 2: ACTIVO REALIZABLE
        new("20", "Mercaderías", "DEUDORA", "ACTIVO", 2, null, false),
        new("201", "Mercaderías manufacturadas", "DEUDORA", "ACTIVO", 3, "20", false),
        new("2011", "Mercaderías - Costo", "DEUDORA", "ACTIVO", 4, "201", true, RequiereSucursal: true),
        new("25", "Materiales auxiliares, suministros y repuestos", "DEUDORA", "ACTIVO", 2, null, false),
        new("252", "Suministros", "DEUDORA", "ACTIVO", 3, "25", true),
        new("29", "Desvalorización de inventarios", "ACREEDORA", "ACTIVO", 2, null, false),
        new("291", "Mercaderías - Desvalorización", "ACREEDORA", "ACTIVO", 3, "29", true),

        // ELEMENTO 3: ACTIVO INMOVILIZADO
        new("33", "Propiedad, planta y equipo", "DEUDORA", "ACTIVO", 2, null, false),
        new("336", "Equipos diversos", "DEUDORA", "ACTIVO", 3, "33", true),
        new("34", "Intangibles", "DEUDORA", "ACTIVO", 2, null, false),
        new("343", "Programas de computadora (software)", "DEUDORA", "ACTIVO", 3, "34", true),
        new("39", "Depreciación y amortización acumulados", "ACREEDORA", "ACTIVO", 2, null, false),
        new("395", "Depreciación acumulada de propiedad, planta y equipo", "ACREEDORA", "ACTIVO", 3, "39", true),

        // ELEMENTO 4: PASIVO
        new("40", "Tributos, contraprestaciones y aportes al sistema público por pagar", "ACREEDORA", "PASIVO", 2, null, false),
        new("401", "Gobierno nacional", "ACREEDORA", "PASIVO", 3, "40", false),
        new("4011", "Impuesto general a las ventas (IGV)", "ACREEDORA", "PASIVO", 4, "401", false),
        new("40111", "IGV - Cuenta propia", "DEUDORA", "PASIVO", 5, "4011", true, RequiereDocumento: true),
        new("40112", "IGV - Débito fiscal", "ACREEDORA", "PASIVO", 5, "4011", true),
        new("40113", "IGV - Crédito fiscal", "DEUDORA", "PASIVO", 5, "4011", true),
        new("40114", "IGV - Por pagar liquidado", "ACREEDORA", "PASIVO", 5, "4011", true),
        new("41", "Remuneraciones y participaciones por pagar", "ACREEDORA", "PASIVO", 2, null, false),
        new("411", "Remuneraciones por pagar", "ACREEDORA", "PASIVO", 3, "41", true),
        new("42", "Cuentas por pagar comerciales - Terceros", "ACREEDORA", "PASIVO", 2, null, false),
        new("421", "Facturas, boletas y otros comprobantes por pagar", "ACREEDORA", "PASIVO", 3, "42", false),
        new("4212", "Emitidas", "ACREEDORA", "PASIVO", 4, "421", true, RequiereTercero: true, RequiereDocumento: true),
        new("4213", "Detracciones por pagar", "ACREEDORA", "PASIVO", 4, "421", true, RequiereTercero: true, RequiereDocumento: true),
        new("422", "Anticipos a proveedores", "DEUDORA", "ACTIVO", 3, "42", true, RequiereTercero: true),
        new("45", "Obligaciones financieras", "ACREEDORA", "PASIVO", 2, null, false),
        new("451", "Préstamos de instituciones financieras", "ACREEDORA", "PASIVO", 3, "45", true),
        new("46", "Cuentas por pagar diversas - Terceros", "ACREEDORA", "PASIVO", 2, null, false),
        new("469", "Otras cuentas por pagar diversas", "ACREEDORA", "PASIVO", 3, "46", true, RequiereTercero: true),

        // ELEMENTO 5: PATRIMONIO
        new("50", "Capital", "ACREEDORA", "PATRIMONIO", 2, null, false),
        new("501", "Capital social", "ACREEDORA", "PATRIMONIO", 3, "50", true),
        new("58", "Reservas", "ACREEDORA", "PATRIMONIO", 2, null, false),
        new("582", "Reserva legal", "ACREEDORA", "PATRIMONIO", 3, "58", true),
        new("59", "Resultados acumulados", "ACREEDORA", "PATRIMONIO", 2, null, false),
        new("591", "Utilidades no distribuidas", "ACREEDORA", "PATRIMONIO", 3, "59", true),

        // ELEMENTO 6: GASTOS POR NATURALEZA
        new("60", "Compras", "DEUDORA", "GASTO", 2, null, false),
        new("601", "Mercaderías", "DEUDORA", "GASTO", 3, "60", false),
        new("6011", "Mercaderías manufacturadas", "DEUDORA", "GASTO", 4, "601", true, RequiereDocumento: true),
        new("61", "Variación de inventarios", "ACREEDORA", "GASTO", 2, null, false),
        new("611", "Mercaderías - Variación", "ACREEDORA", "GASTO", 3, "61", true),
        new("62", "Gastos de personal y directores", "DEUDORA", "GASTO", 2, null, false),
        new("621", "Remuneraciones", "DEUDORA", "GASTO", 3, "62", true, RequiereCentroCosto: true),
        new("63", "Gastos de servicios prestados por terceros", "DEUDORA", "GASTO", 2, null, false),
        new("631", "Transporte, correos y gastos de viaje", "DEUDORA", "GASTO", 3, "63", true, RequiereCentroCosto: true),
        new("636", "Servicios básicos", "DEUDORA", "GASTO", 3, "63", true, RequiereCentroCosto: true),
        new("639", "Otros servicios prestados por terceros", "DEUDORA", "GASTO", 3, "63", false),
        new("6391", "Gastos bancarios", "DEUDORA", "GASTO", 4, "639", true),
        new("64", "Gastos por tributos", "DEUDORA", "GASTO", 2, null, false),
        new("641", "Gobierno nacional - Tributos", "DEUDORA", "GASTO", 3, "64", true),
        new("65", "Otros gastos de gestión", "DEUDORA", "GASTO", 2, null, false),
        new("659", "Otros gastos de gestión diversos", "DEUDORA", "GASTO", 3, "65", true, RequiereCentroCosto: true),
        new("6591", "Faltantes de caja", "DEUDORA", "GASTO", 4, "659", true),
        new("67", "Gastos financieros", "DEUDORA", "GASTO", 2, null, false),
        new("676", "Diferencia de cambio - Pérdida", "DEUDORA", "GASTO", 3, "67", true),
        new("68", "Valuación y deterioro de activos y provisiones", "DEUDORA", "GASTO", 2, null, false),
        new("681", "Depreciación", "DEUDORA", "GASTO", 3, "68", true, RequiereCentroCosto: true),
        new("69", "Costo de ventas", "DEUDORA", "COSTO", 2, null, false),
        new("691", "Mercaderías - Costo de ventas", "DEUDORA", "COSTO", 3, "69", false),
        new("6911", "Mercaderías - Exportación/Local", "DEUDORA", "COSTO", 4, "691", true, RequiereSucursal: true),

        // ELEMENTO 7: INGRESOS
        new("70", "Ventas", "ACREEDORA", "INGRESO", 2, null, false),
        new("701", "Mercaderías - Ventas", "ACREEDORA", "INGRESO", 3, "70", false),
        new("7011", "Mercaderías - Venta local", "ACREEDORA", "INGRESO", 4, "701", true, RequiereSucursal: true),
        new("73", "Descuentos, rebajas y bonificaciones obtenidos", "ACREEDORA", "INGRESO", 2, null, false),
        new("731", "Descuentos obtenidos", "ACREEDORA", "INGRESO", 3, "73", true),
        new("75", "Otros ingresos de gestión", "ACREEDORA", "INGRESO", 2, null, false),
        new("759", "Otros ingresos de gestión diversos", "ACREEDORA", "INGRESO", 3, "75", true),
        new("7591", "Sobrantes de caja", "ACREEDORA", "INGRESO", 4, "759", true),
        new("77", "Ingresos financieros", "ACREEDORA", "INGRESO", 2, null, false),
        new("772", "Rendimientos ganados", "ACREEDORA", "INGRESO", 3, "77", true),
        new("776", "Diferencia en cambio - Ganancia", "ACREEDORA", "INGRESO", 3, "77", true),

        // ELEMENTO 8: SALDOS INTERMEDIARIOS DE GESTIÓN
        new("80", "Margen comercial", "ACREEDORA", "SALDO_INTERMEDIARIO", 2, null, false),
        new("801", "Margen comercial", "ACREEDORA", "SALDO_INTERMEDIARIO", 3, "80", true),
        new("89", "Determinación del resultado del ejercicio", "ACREEDORA", "SALDO_INTERMEDIARIO", 2, null, false),
        new("891", "Utilidad", "ACREEDORA", "SALDO_INTERMEDIARIO", 3, "89", true),

        // ELEMENTO 9: CONTABILIDAD ANALÍTICA DE EXPLOTACIÓN (COSTOS Y GASTOS POR FUNCIÓN)
        new("94", "Gastos administrativos", "DEUDORA", "COSTO", 2, null, false),
        new("941", "Gastos de administración", "DEUDORA", "COSTO", 3, "94", true, RequiereCentroCosto: true),
        new("95", "Gastos de ventas", "DEUDORA", "COSTO", 2, null, false),
        new("951", "Gastos de distribución y ventas", "DEUDORA", "COSTO", 3, "95", true, RequiereCentroCosto: true),

        // ELEMENTO 0: CUENTAS DE ORDEN
        new("01", "Bienes y valores entregados", "DEUDORA", "ORDEN", 2, null, false),
        new("011", "Bienes en préstamo, custodia y no capitalizables", "DEUDORA", "ORDEN", 3, "01", true)
    ];

    private readonly ApplicationDbContext _context;

    public PlanContablePcgeService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<CargarCatalogoPcgeRespuestaDto> CargarCatalogoVersionadoAsync(
        string versionPlanContable,
        int usuarioId,
        CancellationToken cancellationToken = default)
    {
        var version = (versionPlanContable ?? string.Empty).Trim().ToUpperInvariant();
        if (!VersionesSoportadas.Contains(version, StringComparer.Ordinal))
        {
            throw new ContabilidadMantenimientoException(
                TipoErrorContabilidadMantenimiento.DatosInvalidos,
                $"Versión de plan contable no soportada: '{version}'. Use PCGE_2019 o PCGE_2026.");
        }

        if (usuarioId <= 0)
        {
            throw new ContabilidadMantenimientoException(
                TipoErrorContabilidadMantenimiento.DatosInvalidos,
                "El usuario autenticado no posee un identificador válido.");
        }

        var vigenciaDesde = version == "PCGE_2026"
            ? new DateOnly(2026, 1, 1)
            : new DateOnly(2019, 1, 1);

        var strategy = _context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            var usaTransaccion = !(_context.Database.ProviderName?.Contains("InMemory", StringComparison.OrdinalIgnoreCase) ?? false);
            Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? tx = null;
            if (usaTransaccion)
                tx = await _context.Database.BeginTransactionAsync(cancellationToken);

            try
            {
                var existentes = await _context.CuentaContable
                    .ToDictionaryAsync(x => x.Codigo, StringComparer.OrdinalIgnoreCase, cancellationToken);

                var insertadas = 0;
                var actualizadasMetadata = 0;
                var conservadas = 0;
                var ahoraUtc = DateTime.UtcNow;

                // Primera pasada: insertar cuentas faltantes respetando existentes sin destruirlas
                foreach (var item in CatalogoMinimoFuncional)
                {
                    if (!existentes.TryGetValue(item.Codigo, out var cuenta))
                    {
                        cuenta = new CuentaContable
                        {
                            Codigo = item.Codigo,
                            Nombre = item.Nombre,
                            NaturalezaCodigo = item.NaturalezaCodigo,
                            PermiteMovimiento = item.PermiteMovimiento,
                            VersionPlanContable = version,
                            VigenciaDesde = vigenciaDesde,
                            TipoCuenta = item.TipoCuenta,
                            Nivel = item.Nivel,
                            RequiereTercero = item.RequiereTercero,
                            RequiereCentroCosto = item.RequiereCentroCosto,
                            RequiereSucursal = item.RequiereSucursal,
                            RequiereDocumento = item.RequiereDocumento,
                            Estado = "ACTIVA",
                            Habilitado = true,
                            FechaCreacion = ahoraUtc,
                            CreadoPorUsuarioId = usuarioId,
                            RowVersion = [1, 0, 0, 0, 0, 0, 0, 1]
                        };
                        _context.CuentaContable.Add(cuenta);
                        existentes[item.Codigo] = cuenta;
                        insertadas++;
                    }
                    else
                    {
                        conservadas++;
                        // Enriquecer únicamente metadatos vacíos sin alterar Código, Nombre, Naturaleza ni PermiteMovimiento
                        var modificada = false;
                        if (string.IsNullOrWhiteSpace(cuenta.TipoCuenta))
                        {
                            cuenta.TipoCuenta = item.TipoCuenta;
                            modificada = true;
                        }
                        if (cuenta.Nivel <= 1 && item.Nivel > 1)
                        {
                            cuenta.Nivel = item.Nivel;
                            modificada = true;
                        }
                        if (!cuenta.VigenciaDesde.HasValue)
                        {
                            cuenta.VigenciaDesde = vigenciaDesde;
                            modificada = true;
                        }
                        if (modificada)
                        {
                            cuenta.FechaModificacion = ahoraUtc;
                            cuenta.ModificadoPorUsuarioId = usuarioId;
                            actualizadasMetadata++;
                        }
                    }
                }

                await _context.SaveChangesAsync(cancellationToken);

                // Segunda pasada: enlazar jerarquía CuentaPadreId
                var jerarquiaActualizada = false;
                foreach (var item in CatalogoMinimoFuncional)
                {
                    if (item.CodigoPadre is null) continue;
                    if (existentes.TryGetValue(item.Codigo, out var hija) &&
                        existentes.TryGetValue(item.CodigoPadre, out var padre) &&
                        !hija.CuentaPadreId.HasValue &&
                        hija.CuentaContableId != padre.CuentaContableId)
                    {
                        hija.CuentaPadreId = padre.CuentaContableId;
                        jerarquiaActualizada = true;
                    }
                }

                if (jerarquiaActualizada)
                    await _context.SaveChangesAsync(cancellationToken);

                if (tx is not null)
                    await tx.CommitAsync(cancellationToken);

                return new CargarCatalogoPcgeRespuestaDto(
                    version,
                    insertadas,
                    actualizadasMetadata,
                    conservadas,
                    $"Catálogo mínimo funcional {version} aplicado sin destruir cuentas existentes.");
            }
            catch
            {
                if (tx is not null)
                    await tx.RollbackAsync(cancellationToken);
                throw;
            }
            finally
            {
                if (tx is not null)
                    await tx.DisposeAsync();
            }
        });
    }
}

using System.Reflection;
using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;
using ERP_ONEMASS_BACKEND.Controllers;
using ERP_ONEMASS_BACKEND.Controllers.Contabilidad;
using ERP_ONEMASS_BACKEND.Controllers.CuentasPorCobrar;
using ERP_ONEMASS_BACKEND.Controllers.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Controllers.Maestros;
using ERP_ONEMASS_BACKEND.Controllers.Ventas;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Migrations;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorCobrar;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Tesoreria;
using ERP_ONEMASS_BACKEND.Models.Entidades.Ventas;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Contabilidad;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ERP_ONEMASS_BACKEND.Tests;

public sealed class Fase5DDetraccionesTests
{
    private const int UsuarioContador = 931;
    private const int UsuarioContadorGeneral = 932;
    private const int UsuarioTesoreria = 933;

    [Fact]
    public async Task DetraccionCompra_SujetaYNoSujeta_Redondeo_Deposito_AplicacionParcial_PartidaDoble_Y_Reversion()
    {
        await using var fx = await Fase5DFixture.CrearSqliteAsync();
        var param = await fx.CrearParametrizacionDetraccionAsync("037", porcentaje: 12m, minimo: 700m, redondearAEntero: true);

        // 1. Operación NO sujeta (importe 700.00 <= 700.00)
        var compraNoSuj = await fx.CrearCompraYCxpAsync("E001", "000100", 593.22m, 106.78m, 700.00m, new DateOnly(2026, 11, 5));
        var simNo = await fx.Service.SimularAsync(new SimularDetraccionDto
        {
            Ambito = "COMPRA", ComprobanteId = compraNoSuj.CpId, ParametrizacionDetraccionId = param.ParametrizacionDetraccionId
        }, CancellationToken.None);
        Assert.False(simNo.EsSujeta);
        Assert.Equal(0m, simNo.ImporteDetraccionCalculado);

        var exNoSuj = await Assert.ThrowsAsync<AsientoContableException>(() =>
            fx.Service.CalcularIndividualAsync(new GenerarDetraccionIndividualDto
            {
                Ambito = "COMPRA", ComprobanteId = compraNoSuj.CpId, ParametrizacionDetraccionId = param.ParametrizacionDetraccionId
            }, UsuarioContador, CancellationToken.None));
        Assert.Equal(TipoErrorAsientoContable.NoProcesable, exNoSuj.Tipo);

        // 2. Operación SUJETA con redondeo oficial R.S. 183-2004 (1004.50 * 12% = 120.54 -> redondea a entero 121.00)
        var compraSuj = await fx.CrearCompraYCxpAsync("E001", "000200", 851.27m, 153.23m, 1004.50m, new DateOnly(2026, 11, 6));
        var simSi = await fx.Service.SimularAsync(new SimularDetraccionDto
        {
            Ambito = "COMPRA", ComprobanteId = compraSuj.CpId, ParametrizacionDetraccionId = param.ParametrizacionDetraccionId
        }, CancellationToken.None);
        Assert.True(simSi.EsSujeta);
        Assert.Equal(121.00m, simSi.ImporteDetraccionCalculado);

        var det = await fx.Service.CalcularIndividualAsync(new GenerarDetraccionIndividualDto
        {
            Ambito = "COMPRA", ComprobanteId = compraSuj.CpId, ParametrizacionDetraccionId = param.ParametrizacionDetraccionId
        }, UsuarioContador, CancellationToken.None);
        Assert.Equal("CALCULADA", det.Estado);
        Assert.Equal(121.00m, det.ImporteDetraccion);

        // Bloqueo de duplicado para mismo comprobante -> Conflicto (409)
        var exDup = await Assert.ThrowsAsync<AsientoContableException>(() =>
            fx.Service.CalcularIndividualAsync(new GenerarDetraccionIndividualDto
            {
                Ambito = "COMPRA", ComprobanteId = compraSuj.CpId, ParametrizacionDetraccionId = param.ParametrizacionDetraccionId
            }, UsuarioContador, CancellationToken.None));
        Assert.Equal(TipoErrorAsientoContable.Conflicto, exDup.Tipo);

        // 3. Registro de depósito y constancia (Tesorero)
        var detDep = await fx.Service.RegistrarDepositoAsync(det.OperacionDetraccionId, new RegistrarDepositoDetraccionDto
        {
            RowVersion = det.RowVersion,
            NumeroConstancia = "CONST-2026-0001",
            NumeroOperacionBancaria = "OP-BN-99881",
            FechaDeposito = new DateOnly(2026, 11, 8),
            EntidadBancariaId = fx.BancoId,
            CuentaBancariaId = fx.CuentaBancariaDetId,
            Observacion = "Depósito SPOT Banco de la Nación"
        }, UsuarioTesoreria, CancellationToken.None);
        Assert.Equal("DEPOSITADA", detDep.Estado);
        Assert.Equal("CONST-2026-0001", detDep.NumeroConstancia);

        // 4. Aplicación parcial (60.00) y saldo restante (61.00) contra CxP
        var cxpEnt = await fx.Db.CuentaPorPagar.AsNoTracking().FirstAsync(x => x.CuentaPorPagarId == compraSuj.CxpId);
        var appParcial = await fx.Service.AplicarAsync(detDep.OperacionDetraccionId, new AplicarDetraccionDto
        {
            RowVersionDetraccion = detDep.RowVersion,
            RowVersionCuentaOrigen = Convert.ToBase64String(cxpEnt.RowVersion),
            ImporteAplicarSoles = 60.00m,
            Observacion = "Aplicación parcial 1"
        }, UsuarioTesoreria, CancellationToken.None);
        Assert.Equal(60.00m, appParcial.ImporteAplicado);
        Assert.Equal(61.00m, appParcial.SaldoPendienteAplicar);

        var cxpPost1 = await fx.Db.CuentaPorPagar.AsNoTracking().FirstAsync(x => x.CuentaPorPagarId == compraSuj.CxpId);
        Assert.Equal(944.50m, cxpPost1.SaldoPendiente);
        Assert.Equal(EstadoCuentaPorPagar.ParcialmentePagada, cxpPost1.Estado);

        var appResto = await fx.Service.AplicarAsync(appParcial.OperacionDetraccionId, new AplicarDetraccionDto
        {
            RowVersionDetraccion = appParcial.RowVersion,
            RowVersionCuentaOrigen = Convert.ToBase64String(cxpPost1.RowVersion),
            Observacion = "Aplicación saldo restante"
        }, UsuarioTesoreria, CancellationToken.None);
        Assert.Equal("APLICADA", appResto.Estado);
        Assert.Equal(0.00m, appResto.SaldoPendienteAplicar);

        var cxpPost2 = await fx.Db.CuentaPorPagar.AsNoTracking().FirstAsync(x => x.CuentaPorPagarId == compraSuj.CxpId);
        Assert.Equal(883.50m, cxpPost2.SaldoPendiente); // 1004.50 - 121.00

        // 5. Contabilización idempotente (Propuesto) -> Contabilizar -> Reversión espejo y restauración CxP
        var asDet = await fx.Service.ContabilizarAsync(appResto.OperacionDetraccionId, new ContabilizarDetraccionDto { RowVersion = appResto.RowVersion }, UsuarioContador, CancellationToken.None);
        Assert.Equal("CREADO", asDet.TipoResultado);
        Assert.Equal(121.00m, asDet.Asiento.TotalDebe);
        Assert.Equal(121.00m, asDet.Asiento.TotalHaber);
        Assert.Contains(asDet.Asiento.Detalles, d => d.CodigoCuenta == "4212" && d.Debe == 121.00m);
        Assert.Contains(asDet.Asiento.Detalles, d => d.CodigoCuenta == "1042" && d.Haber == 121.00m);

        var asDetDup = await fx.Service.ContabilizarAsync(appResto.OperacionDetraccionId, new ContabilizarDetraccionDto { RowVersion = asDet.Detraccion.RowVersion }, UsuarioContador, CancellationToken.None);
        Assert.Equal("EXISTENTE", asDetDup.TipoResultado);

        await fx.DaAsiento.ContabilizarAsync(asDet.Asiento.AsientoContableId, UsuarioContadorGeneral, new ContabilizarAsientoDto { RowVersion = asDet.Asiento.RowVersion }, CancellationToken.None);
        var detCont = await fx.Service.ObtenerPorIdAsync(appResto.OperacionDetraccionId, CancellationToken.None);
        Assert.Equal("CONTABILIZADA", detCont!.Estado);

        var rev = await fx.Service.RevertirAsync(detCont.OperacionDetraccionId, new RevertirDetraccionDto
        {
            RowVersion = detCont.RowVersion,
            Motivo = "Error en código SUNAT aplicado",
            FechaReversion = new DateOnly(2026, 11, 20),
            PeriodoReversionId = fx.PeriodoNovId
        }, UsuarioContadorGeneral, CancellationToken.None);
        Assert.Equal("REVERTIDO_ESPEJO", rev.AccionAsiento);
        Assert.Equal("ANULADA", rev.Detraccion.Estado);

        var cxpRestaurada = await fx.Db.CuentaPorPagar.AsNoTracking().FirstAsync(x => x.CuentaPorPagarId == compraSuj.CxpId);
        Assert.Equal(1004.50m, cxpRestaurada.SaldoPendiente);
        Assert.Equal(EstadoCuentaPorPagar.Pendiente, cxpRestaurada.Estado);
    }

    [Fact]
    public async Task DetraccionVenta_Masiva_ActualizaCxc_PeriodoCerrado_Csv_Rbac_Y_Migracion()
    {
        await using var fx = await Fase5DFixture.CrearSqliteAsync();
        var param = await fx.CrearParametrizacionDetraccionAsync("012", porcentaje: 10m, minimo: 700m, redondearAEntero: false);

        var vSuj = await fx.CrearVentaYCxcAsync("F001", "000300", 847.46m, 152.54m, 1000.00m, new DateOnly(2026, 11, 10));
        await fx.CrearVentaYCxcAsync("F001", "000301", 400.00m, 72.00m, 472.00m, new DateOnly(2026, 11, 11)); // bajo mínimo

        var masiva = await fx.Service.CalcularMasivoAsync(new GenerarDetraccionMasivaDto
        {
            Anio = 2026, Mes = 11, Ambito = "VENTA", ParametrizacionDetraccionId = param.ParametrizacionDetraccionId, SucursalId = fx.Sucursal1Id
        }, UsuarioContador, CancellationToken.None);
        Assert.Equal(1, masiva.Generados);
        Assert.Equal(100.00m, masiva.TotalDetraidoSoles);

        var op = masiva.Operaciones.Single();
        var cxc = await fx.Db.CuentaPorCobrar.AsNoTracking().FirstAsync(x => x.CuentaPorCobrarId == vSuj.CxcId);
        var app = await fx.Service.AplicarAsync(op.OperacionDetraccionId, new AplicarDetraccionDto
        {
            RowVersionDetraccion = op.RowVersion,
            RowVersionCuentaOrigen = Convert.ToBase64String(cxc.RowVersion)
        }, UsuarioTesoreria, CancellationToken.None);
        Assert.Equal("APLICADA", app.Estado);

        var cxcPost = await fx.Db.CuentaPorCobrar.AsNoTracking().FirstAsync(x => x.CuentaPorCobrarId == vSuj.CxcId);
        Assert.Equal(900.00m, cxcPost.SaldoPendiente);

        var (csvBytes, _) = await fx.Service.ExportarCsvAsync("2026-11", "VENTA", fx.Sucursal1Id, CancellationToken.None);
        Assert.Contains("100.00", Encoding.UTF8.GetString(csvBytes));

        // Período cerrado (2026-09) -> rechazo 422
        var vSep = await fx.CrearVentaYCxcAsync("F001", "000090", 1000m, 180m, 1180m, new DateOnly(2026, 9, 10));
        var exSep = await Assert.ThrowsAsync<AsientoContableException>(() =>
            fx.Service.CalcularIndividualAsync(new GenerarDetraccionIndividualDto
            {
                Ambito = "VENTA", ComprobanteId = vSep.CvId, ParametrizacionDetraccionId = param.ParametrizacionDetraccionId
            }, UsuarioContador, CancellationToken.None));
        Assert.Equal(TipoErrorAsientoContable.NoProcesable, exSep.Tipo);

        // Seguridad RBAC (EJECUTOR_TESORERIA puede deposito y aplicar, NO parametrizacion ni contabilizar)
        var ctrl = typeof(DetraccionesController);
        Assert.Equal(StatusCodes.Status200OK, await AuthorizeActionAsync(ctrl, nameof(DetraccionesController.RegistrarDeposito), UsuarioConRol("EJECUTOR_TESORERIA")));
        Assert.Equal(StatusCodes.Status200OK, await AuthorizeActionAsync(ctrl, nameof(DetraccionesController.Aplicar), UsuarioConRol("EJECUTOR_TESORERIA")));
        Assert.Equal(StatusCodes.Status403Forbidden, await AuthorizeActionAsync(ctrl, nameof(DetraccionesController.Contabilizar), UsuarioConRol("EJECUTOR_TESORERIA")));
        Assert.Equal(StatusCodes.Status403Forbidden, await AuthorizeActionAsync(ctrl, nameof(DetraccionesController.CrearParametrizacion), UsuarioConRol("CONTADOR")));
        Assert.Equal(StatusCodes.Status200OK, await AuthorizeActionAsync(ctrl, nameof(DetraccionesController.CrearParametrizacion), UsuarioConRol(RolesErp.ContadorGeneral)));
        Assert.Equal(StatusCodes.Status403Forbidden, await AuthorizeActionAsync(ctrl, nameof(DetraccionesController.Pendientes), UsuarioConRol(RolesErp.Administrador)));

        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/contabilidad/detracciones/pendientes"), "GET", UsuarioConRol(RolesErp.Administrador), entornoPruebas: true));
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/contabilidad/detracciones/1/deposito"), "POST", UsuarioConRol("EJECUTOR_TESORERIA"), entornoPruebas: false));

        var mig = new Fase5DDetracciones();
        var builder = new MigrationBuilder("Microsoft.EntityFrameworkCore.SqlServer");
        typeof(Fase5DDetracciones).GetMethod("Up", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(mig, [builder]);
        Assert.DoesNotContain(builder.Operations, op => op is DropTableOperation or DropColumnOperation or SqlOperation);
    }

    [Fact]
    public async Task SelectoresHeredadosDetracciones_LecturaAutorizada_SinEscrituraNiAdminErp()
    {
        var rutasSelectores5D = new[]
        {
            "/api/clientes",
            "/api/proveedores",
            "/api/proveedores/1",
            "/api/comprobantes-venta",
            "/api/comprobantes-venta/1",
            "/api/comprobantes-proveedor",
            "/api/comprobantes-proveedor/1",
            "/api/cuentas-por-cobrar",
            "/api/cuentas-por-cobrar/1",
            "/api/cuentas-por-pagar",
            "/api/cuentas-por-pagar/1",
            "/api/entidades-bancarias",
            "/api/entidades-bancarias/1",
            "/api/cuentas-bancarias"
        };

        var accionesLectura = new (Type Controller, string Action)[]
        {
            (typeof(ClientesController), nameof(ClientesController.Listar)),
            (typeof(ProveedorBackController), nameof(ProveedorBackController.Listar)),
            (typeof(ProveedorBackController), nameof(ProveedorBackController.Obtener)),
            (typeof(VentasController), nameof(VentasController.ListarComprobantes)),
            (typeof(VentasController), nameof(VentasController.ObtenerComprobante)),
            (typeof(ComprobanteProveedorBackController), nameof(ComprobanteProveedorBackController.Listar)),
            (typeof(ComprobanteProveedorBackController), nameof(ComprobanteProveedorBackController.Obtener)),
            (typeof(CuentaPorCobrarController), nameof(CuentaPorCobrarController.Listar)),
            (typeof(CuentaPorCobrarController), nameof(CuentaPorCobrarController.ObtenerPorId)),
            (typeof(CuentaPorPagarBackController), nameof(CuentaPorPagarBackController.Listar)),
            (typeof(CuentaPorPagarBackController), nameof(CuentaPorPagarBackController.Obtener)),
            (typeof(EntidadBancariaApiController), nameof(EntidadBancariaApiController.Listar)),
            (typeof(EntidadBancariaApiController), nameof(EntidadBancariaApiController.ObtenerPorId)),
            (typeof(CuentaBancariaApiController), nameof(CuentaBancariaApiController.Listar))
        };

        foreach (var rol in new[] { "CONTADOR", RolesErp.ContadorGeneral, "EJECUTOR_TESORERIA", RolesErp.Auditor, RolesErp.Gerencia })
        {
            var user = UsuarioConRol(rol);
            foreach (var ruta in rutasSelectores5D)
                Assert.True(AccesoModulosApi.Permitido(new PathString(ruta), "GET", user, entornoPruebas: false), $"Debe permitir GET {ruta} para {rol}");

            foreach (var (controller, action) in accionesLectura)
                Assert.Equal(StatusCodes.Status200OK, await AuthorizeActionAsync(controller, action, user));
        }

        // EJECUTOR_TESORERIA queda acotado: bloqueado en precios de proveedor y en Notas de Crédito/Débito (Fase 5B)
        var tesorero = UsuarioConRol("EJECUTOR_TESORERIA");
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/proveedores/1/precios"), "GET", tesorero, entornoPruebas: false));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/contabilidad/notas-credito-debito"), "GET", tesorero, entornoPruebas: false));
        Assert.Equal(StatusCodes.Status403Forbidden, await AuthorizeActionAsync(typeof(PrecioProveedorProductoBackController), nameof(PrecioProveedorProductoBackController.Listar), tesorero));
        Assert.Equal(StatusCodes.Status403Forbidden, await AuthorizeActionAsync(typeof(NotasCreditoDebitoController), nameof(NotasCreditoDebitoController.Listar), tesorero));

        // No se abren escrituras para CONTADOR, CONTADOR_GENERAL, EJECUTOR_TESORERIA, AUDITOR ni GERENCIA
        var escriturasHeredadas = new (string Metodo, string Ruta, Type Controller, string Action)[]
        {
            ("POST", "/api/clientes", typeof(ClientesController), nameof(ClientesController.Crear)),
            ("POST", "/api/proveedores", typeof(ProveedorBackController), nameof(ProveedorBackController.Registrar)),
            ("PUT", "/api/proveedores/1", typeof(ProveedorBackController), nameof(ProveedorBackController.Actualizar)),
            ("POST", "/api/comprobantes-venta/1/generar-cuenta-por-cobrar", typeof(VentasController), nameof(VentasController.GenerarCuentaPorCobrar)),
            ("POST", "/api/comprobantes-proveedor/1/validar", typeof(ComprobanteProveedorBackController), nameof(ComprobanteProveedorBackController.Validar)),
            ("POST", "/api/entidades-bancarias", typeof(EntidadBancariaApiController), nameof(EntidadBancariaApiController.Crear))
        };

        foreach (var rol in new[] { "CONTADOR", RolesErp.ContadorGeneral, "EJECUTOR_TESORERIA", RolesErp.Auditor, RolesErp.Gerencia })
        {
            var user = UsuarioConRol(rol);
            foreach (var (metodo, ruta, controller, action) in escriturasHeredadas)
            {
                Assert.False(AccesoModulosApi.Permitido(new PathString(ruta), metodo, user, entornoPruebas: false));
                Assert.Equal(StatusCodes.Status403Forbidden, await AuthorizeActionAsync(controller, action, user));
            }
        }

        // ADMIN_ERP sin acceso funcional a lectura ni escritura de estos endpoints
        var admin = UsuarioConRol(RolesErp.Administrador);
        foreach (var ruta in rutasSelectores5D.Take(13))
            Assert.False(AccesoModulosApi.Permitido(new PathString(ruta), "GET", admin, entornoPruebas: true));
        foreach (var (controller, action) in accionesLectura.Take(13))
            Assert.Equal(StatusCodes.Status403Forbidden, await AuthorizeActionAsync(controller, action, admin));

        // ACCESO_GENERAL_PRUEBAS únicamente en Development/Testing
        var pruebas = UsuarioConRol(RolesErp.AccesoGeneralPruebas);
        foreach (var ruta in rutasSelectores5D)
        {
            Assert.False(AccesoModulosApi.Permitido(new PathString(ruta), "GET", pruebas, entornoPruebas: false));
            Assert.True(AccesoModulosApi.Permitido(new PathString(ruta), "GET", pruebas, entornoPruebas: true));
        }
    }

    private static ClaimsPrincipal UsuarioConRol(string rol, int id = 993) => new(new ClaimsIdentity(
    [
        new Claim(ClaimTypes.NameIdentifier, id.ToString()),
        new Claim(ClaimTypes.Name, rol),
        new Claim(ClaimTypes.Role, rol)
    ], "TestAuth"));

    private static async Task<int> AuthorizeActionAsync(Type controllerType, string action, ClaimsPrincipal user)
    {
        var method = controllerType.GetMethod(action, BindingFlags.Instance | BindingFlags.Public)!;
        var auth = method.GetCustomAttribute<AuthorizeAttribute>() ?? controllerType.GetCustomAttribute<AuthorizeAttribute>()!;
        var endpoint = new Endpoint(_ => Task.CompletedTask, new EndpointMetadataCollection(auth), action);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAuthorization();
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, Fase5DTestAuthHandler>();
        using var provider = services.BuildServiceProvider();
        var middleware = new AuthorizationMiddleware(_ => Task.CompletedTask, provider.GetRequiredService<IAuthorizationPolicyProvider>());
        var context = new DefaultHttpContext { RequestServices = provider, User = user };
        context.SetEndpoint(endpoint);
        await middleware.Invoke(context);
        return context.Response.StatusCode;
    }

    private sealed class Fase5DTestAuthHandler : IAuthorizationMiddlewareResultHandler
    {
        public Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy, PolicyAuthorizationResult result)
        {
            context.Response.StatusCode = result.Succeeded ? StatusCodes.Status200OK
                : result.Challenged ? StatusCodes.Status401Unauthorized : StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }
    }
}

file sealed class Fase5DFixture : IAsyncDisposable
{
    public ApplicationDbContext Db { get; }
    public SqliteConnection SqliteConnection { get; }
    public DAAsientoContable DaAsiento { get; }
    public DetraccionesService Service { get; }

    public int Sucursal1Id => 1;
    public int Cliente1Id => 1;
    public int Proveedor1Id => 1;
    public int BancoId => 1;
    public int CuentaBancariaDetId => 1;
    public int PeriodoNovId => 2;

    public int Id1042 => 1;
    public int Id1212 => 2;
    public int Id1674 => 3;
    public int Id40111 => 4;
    public int Id4212 => 5;
    public int Id4213 => 6;
    public int Id6011 => 7;
    public int Id7011 => 8;

    private int _seq = 1;

    private Fase5DFixture(ApplicationDbContext db, SqliteConnection conn)
    {
        Db = db;
        SqliteConnection = conn;
        var scope = new Fase5DStubScope();
        DaAsiento = new DAAsientoContable(db, NullLogger<DAAsientoContable>.Instance, scope);
        var manual = new AsientoManualReversionService(db, scope, DaAsiento, NullLogger<AsientoManualReversionService>.Instance);
        Service = new DetraccionesService(db, scope, DaAsiento, manual, NullLogger<DetraccionesService>.Instance);
    }

    public static async Task<Fase5DFixture> CrearSqliteAsync()
    {
        var conn = new SqliteConnection("Data Source=:memory:");
        await conn.OpenAsync();
        var db = new SqliteFase5DDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(conn).Options);
        var bloques = db.Database.GenerateCreateScript().Replace("\r\n", "\n").Split(";\n\n", StringSplitOptions.RemoveEmptyEntries);

        foreach (var bloque in bloques)
        {
            var trimmed = bloque.TrimStart();
            if (trimmed.StartsWith("CREATE TABLE ", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("CREATE UNIQUE INDEX ", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("CREATE INDEX ", StringComparison.OrdinalIgnoreCase))
            {
                var ddl = Regex.Replace(bloque, @",\s*CONSTRAINT ""CK_[^""]+"" CHECK \([^\n]*(?:CONVERT|ISNULL|DATEDIFF|GETDATE|LEN\(|YEAR\(|MONTH\(|TRY_CONVERT)[^\n]*", string.Empty, RegexOptions.IgnoreCase)
                    .Replace("nvarchar(max)", "TEXT", StringComparison.OrdinalIgnoreCase)
                    .Replace("varbinary(max)", "BLOB", StringComparison.OrdinalIgnoreCase)
                    .Replace("\"RowVersion\" BLOB NOT NULL", "\"RowVersion\" BLOB NOT NULL DEFAULT (X'0100000000000001')", StringComparison.OrdinalIgnoreCase);

                await using var cmd = conn.CreateCommand();
                cmd.CommandText = ddl + ";";
                await cmd.ExecuteNonQueryAsync();
            }
        }

        var fx = new Fase5DFixture(db, conn);
        await fx.SembrarAsync();
        return fx;
    }

    private async Task SembrarAsync()
    {
        var ahora = DateTime.UtcNow;
        byte[] rv = [1, 0, 0, 0, 0, 0, 0, 1];

        Db.Usuario.AddRange(
            new Usuario { UsuarioId = 931, Nombre = "Contador", Apellidos = "Uno", Correo = "c5d@tiendasmass.pe", PasswordHash = "H", EstadoCodigo = "ACTIVO", Habilitado = true, FechaCreacion = ahora },
            new Usuario { UsuarioId = 932, Nombre = "Contador", Apellidos = "General", Correo = "cg5d@tiendasmass.pe", PasswordHash = "H", EstadoCodigo = "ACTIVO", Habilitado = true, FechaCreacion = ahora },
            new Usuario { UsuarioId = 933, Nombre = "Tesorero", Apellidos = "ERP", Correo = "tes5d@tiendasmass.pe", PasswordHash = "H", EstadoCodigo = "ACTIVO", Habilitado = true, FechaCreacion = ahora });

        Db.Moneda.Add(new Moneda { MonedaCodigo = "PEN", Nombre = "Sol", Simbolo = "S/", EsMonedaBase = true, Habilitada = true });
        Db.Sucursal.Add(new Sucursal { Id = Sucursal1Id, Codigo = "SUC-01", Nombre = "Sucursal 1", TipoSucursal = "TIENDA", Activo = true, Habilitado = true, FechaCreacion = ahora, RowVersion = rv });
        Db.Almacen.Add(new Almacen { Id = 1, Codigo = "ALM-01", Nombre = "Almacén 1", TipoAlmacen = "TIENDA", SucursalId = Sucursal1Id, Activo = true, Habilitado = true, FechaCreacion = ahora, RowVersion = rv });
        Db.CondicionPago.Add(new CondicionPago { CondicionPagoId = 1, Codigo = "CRED30", Nombre = "Crédito", EsContado = false, DiasCredito = 30, Habilitado = true });
        Db.TipoComprobante.Add(new TipoComprobante { TipoComprobanteCodigo = "FACTURA", Nombre = "Factura", CodigoSunat = "01", IncrementaDeuda = true, Habilitado = true });
        Db.Cliente.Add(new Cliente { ClienteId = Cliente1Id, TipoDocumento = "RUC", NumeroDocumento = "20111222333", RazonSocial = "Cliente 5D SAC", MonedaCodigo = "PEN", Habilitado = true, FechaCreacion = ahora, RowVersion = rv });
        Db.Proveedor.Add(new Proveedor { ProveedorId = Proveedor1Id, Ruc = "20444555663", RazonSocial = "Proveedor 5D SAC", MonedaCodigo = "PEN", Habilitado = true, FechaCreacion = ahora, RowVersion = rv });

        Db.PeriodoContable.AddRange(
            new PeriodoContable { PeriodoContableId = 1, Anio = 2026, Mes = 9, Estado = EstadoPeriodoContable.Cerrado, Habilitado = true, FechaCreacion = ahora, RowVersion = rv },
            new PeriodoContable { PeriodoContableId = PeriodoNovId, Anio = 2026, Mes = 11, Estado = EstadoPeriodoContable.Abierto, Habilitado = true, FechaCreacion = ahora, RowVersion = rv });

        Db.CuentaContable.AddRange(
            Cta(Id1042, "1042", "Cuentas corrientes detracciones", "DEUDORA", "ACTIVO"),
            Cta(Id1212, "1212", "Emitidas en cartera", "DEUDORA", "ACTIVO"),
            Cta(Id1674, "1674", "Detracciones por acreditar", "DEUDORA", "ACTIVO"),
            Cta(Id40111, "40111", "IGV", "DEUDORA", "PASIVO"),
            Cta(Id4212, "4212", "Emitidas por pagar", "ACREEDORA", "PASIVO"),
            Cta(Id4213, "4213", "Detracciones por pagar", "ACREEDORA", "PASIVO"),
            Cta(Id6011, "6011", "Compras", "DEUDORA", "GASTO"),
            Cta(Id7011, "7011", "Ventas", "ACREEDORA", "INGRESO"));

        Db.EntidadBancaria.Add(new EntidadBancaria { EntidadBancariaId = BancoId, Codigo = "BN", Nombre = "Banco de la Nación", CodigoSbs = "0018", Habilitado = true, FechaCreacion = ahora, RowVersion = rv });
        Db.CuentaBancaria.Add(new CuentaBancaria { CuentaBancariaId = CuentaBancariaDetId, EntidadBancariaId = BancoId, MonedaCodigo = "PEN", NumeroCuenta = "00-000-998877", Titular = "MASS S.A.", TipoCuentaCodigo = "DETRACCIONES", LimiteOperacion = 100000m, PermitePagos = true, CuentaContableId = Id1042, Habilitado = true, FechaCreacion = ahora, RowVersion = rv });

        await Db.SaveChangesAsync();
    }

    public Task<ParametrizacionDetraccionDto> CrearParametrizacionDetraccionAsync(string codigoSunat, decimal porcentaje, decimal minimo, bool redondearAEntero) =>
        Service.CrearParametrizacionAsync(new GuardarParametrizacionDetraccionDto
        {
            CodigoBienServicioSunat = codigoSunat,
            Descripcion = $"Bien/Servicio SUNAT {codigoSunat}",
            Porcentaje = porcentaje,
            ImporteMinimoSoles = minimo,
            BaseCalculo = "IMPORTE_TOTAL",
            RedondearAEntero = redondearAEntero,
            CuentaDetraccionPorCobrarId = Id1674,
            CuentaDetraccionPorPagarId = Id4213,
            CuentaBancariaDetraccionesId = CuentaBancariaDetId,
            FechaInicioVigencia = new DateOnly(2026, 1, 1),
            Activo = true
        }, 932, CancellationToken.None);

    public async Task<(long CpId, long CxpId)> CrearCompraYCxpAsync(string serie, string numero, decimal sub, decimal igv, decimal tot, DateOnly fecha)
    {
        var n = ++_seq;
        var ahora = DateTime.UtcNow;
        byte[] rv = [1, 0, 0, 0, 0, 0, 0, 1];
        var asiento = new AsientoContable { NumeroAsiento = $"COM-{fecha.Year}-{n:D8}", FechaContable = fecha, TipoOperacionCodigo = DAParametrizacionContable.ReconocimientoFacturaProveedor, TipoDocumentoOrigen = "COMPROBANTE_PROVEEDOR", DocumentoOrigenId = n, SucursalId = Sucursal1Id, MonedaCodigo = "PEN", TipoCambio = 1m, Glosa = $"C {serie}-{numero}", TotalDebe = tot, TotalHaber = tot, Estado = EstadoAsientoContable.Contabilizado, FechaCreacion = ahora, CreadoPorUsuarioId = 931, Habilitado = true, RowVersion = rv };
        Db.AsientoContable.Add(asiento);
        await Db.SaveChangesAsync();
        Db.AsientoContableDetalle.AddRange(
            new AsientoContableDetalle { AsientoContableId = asiento.AsientoContableId, CuentaContableId = Id6011, Concepto = "BASE", Debe = sub, Haber = 0m },
            new AsientoContableDetalle { AsientoContableId = asiento.AsientoContableId, CuentaContableId = Id40111, Concepto = "IMPUESTO", Debe = igv, Haber = 0m },
            new AsientoContableDetalle { AsientoContableId = asiento.AsientoContableId, CuentaContableId = Id4212, Concepto = "TOTAL", Debe = 0m, Haber = tot });
        var cp = new ComprobanteProveedor { ProveedorId = Proveedor1Id, TipoComprobanteCodigo = "FACTURA", Serie = serie, Numero = numero, FechaEmision = fecha, FechaRecepcionDocumento = ahora, MonedaCodigo = "PEN", Subtotal = sub, Impuesto = igv, ImporteTotal = tot, Habilitado = true, FechaCreacion = ahora, RowVersion = rv };
        Db.ComprobanteProveedor.Add(cp);
        await Db.SaveChangesAsync();
        var cxp = new CuentaPorPagar { Codigo = $"CXP-{n:D6}", ProveedorId = Proveedor1Id, ComprobanteProveedorId = cp.ComprobanteProveedorId, FechaRegistro = fecha, FechaVencimiento = fecha.AddDays(30), MonedaCodigo = "PEN", TipoCambio = 1m, ImporteOriginal = tot, ImporteMonedaBase = tot, SaldoPendiente = tot, Estado = EstadoCuentaPorPagar.Pendiente, AsientoReconocimientoId = asiento.AsientoContableId, Habilitado = true, FechaCreacion = ahora, RowVersion = rv };
        Db.CuentaPorPagar.Add(cxp);
        await Db.SaveChangesAsync();
        return (cp.ComprobanteProveedorId, cxp.CuentaPorPagarId);
    }

    public async Task<(long CvId, long CxcId)> CrearVentaYCxcAsync(string serie, string numero, decimal sub, decimal igv, decimal tot, DateOnly fecha)
    {
        var n = ++_seq;
        var ahora = DateTime.UtcNow;
        byte[] rv = [1, 0, 0, 0, 0, 0, 0, 1];
        var v = new Venta { Codigo = $"VTA-{n:D6}", ClienteId = Cliente1Id, SucursalId = Sucursal1Id, AlmacenId = 1, CondicionPagoId = 1, MonedaCodigo = "PEN", TipoCambio = 1m, FechaVenta = fecha, Subtotal = sub, Impuesto = igv, ImporteTotal = tot, Estado = EstadoVenta.Confirmada, Habilitado = true, FechaCreacion = ahora, RowVersion = rv };
        Db.Venta.Add(v);
        await Db.SaveChangesAsync();
        var cv = new ComprobanteVenta { VentaId = v.VentaId, ClienteId = Cliente1Id, SucursalId = Sucursal1Id, CondicionPagoId = 1, TipoComprobanteCodigo = "FACTURA", Serie = serie, Numero = numero, FechaEmision = fecha, MonedaCodigo = "PEN", TipoCambio = 1m, Subtotal = sub, Impuesto = igv, ImporteTotal = tot, Estado = EstadoComprobanteVenta.Emitido, Habilitado = true, FechaCreacion = ahora, RowVersion = rv };
        Db.ComprobanteVenta.Add(cv);
        await Db.SaveChangesAsync();
        var cxc = new CuentaPorCobrar { Codigo = $"CXC-{n:D6}", ClienteId = Cliente1Id, ComprobanteVentaId = cv.ComprobanteVentaId, SucursalId = Sucursal1Id, MonedaCodigo = "PEN", TipoCambio = 1m, FechaRegistro = fecha, FechaVencimiento = fecha.AddDays(30), ImporteOriginal = tot, ImporteMonedaBase = tot, SaldoPendiente = tot, Estado = EstadoCuentaPorCobrar.Pendiente, Habilitado = true, FechaCreacion = ahora, RowVersion = rv };
        Db.CuentaPorCobrar.Add(cxc);
        await Db.SaveChangesAsync();
        return (cv.ComprobanteVentaId, cxc.CuentaPorCobrarId);
    }

    private static CuentaContable Cta(int id, string codigo, string nombre, string nat, string tipo) => new()
    {
        CuentaContableId = id, Codigo = codigo, Nombre = nombre, NaturalezaCodigo = nat,
        TipoCuenta = tipo, Nivel = (byte)codigo.Length, PermiteMovimiento = true, Estado = "ACTIVA",
        Habilitado = true, FechaCreacion = DateTime.UtcNow, RowVersion = [1, 0, 0, 0, 0, 0, 0, 1]
    };

    public async ValueTask DisposeAsync()
    {
        await Db.DisposeAsync();
        await SqliteConnection.DisposeAsync();
    }
}

file sealed class Fase5DStubScope : ISucursalScopeService
{
    public Task<AlcanceTerritorialUsuario> ObtenerAlcanceActualAsync(CancellationToken ct = default)
        => Task.FromResult(new AlcanceTerritorialUsuario(932, true, true, true, true, 1, [], new HashSet<int> { 1 }, new HashSet<int> { 1 }));
    public Task<IReadOnlyList<SucursalAutorizadaItem>> ObtenerSucursalesPermitidasAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<SucursalAutorizadaItem>>([]);
    public Task<bool> PuedeConsultarSucursalAsync(int s, CancellationToken ct = default) => Task.FromResult(true);
    public Task<bool> PuedeOperarSucursalAsync(int s, CancellationToken ct = default) => Task.FromResult(true);
    public Task ValidarConsultaSucursalAsync(int s, CancellationToken ct = default) => Task.CompletedTask;
    public Task ValidarOperacionSucursalAsync(int s, CancellationToken ct = default) => Task.CompletedTask;
    public Task ValidarConsultaAlmacenAsync(int a, int? s = null, CancellationToken ct = default) => Task.CompletedTask;
    public Task ValidarOperacionAlmacenAsync(int a, int? s = null, CancellationToken ct = default) => Task.CompletedTask;
    public IQueryable<Sucursal> AplicarFiltroConsultaSucursales(IQueryable<Sucursal> q, AlcanceTerritorialUsuario a) => q;
    public IQueryable<Almacen> AplicarFiltroConsultaAlmacenes(IQueryable<Almacen> q, AlcanceTerritorialUsuario a) => q;
}

file sealed class SqliteFase5DDbContext(DbContextOptions<ApplicationDbContext> options) : ApplicationDbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var prop in entityType.ClrType.GetProperties().Where(p => p.PropertyType == typeof(DateTimeOffset) || p.PropertyType == typeof(DateTimeOffset?)))
                modelBuilder.Entity(entityType.Name).Property(prop.Name).HasConversion(new DateTimeOffsetToBinaryConverter());

            foreach (var prop in entityType.ClrType.GetProperties().Where(p => p.PropertyType == typeof(decimal) || p.PropertyType == typeof(decimal?)))
                modelBuilder.Entity(entityType.Name).Property(prop.Name).HasConversion<double>();
        }
    }
}

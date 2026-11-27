using System.Reflection;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using ERP_ONEMASS_BACKEND.Controllers.Contabilidad;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Migrations;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorCobrar;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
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

public sealed class Fase5ELibrosElectronicosPleSireTests
{
    private const int UsuarioContador = 941;
    private const int UsuarioContadorGeneral = 942;
    private const string RucEmpresa = "20512345678";

    [Fact]
    public async Task LibrosPleYSire_Generacion_Descarga_Sha256_Versionado_Y_ConciliacionCompleta()
    {
        await using var fx = await Fase5EFixture.CrearSqliteAsync();
        await fx.CrearConfiguracionesBaseAsync(RucEmpresa);

        // Venta 1: F001-000010 (100 + 18 = 118) + Venta 2 Anulada (F001-000011 -> estado '2' en PLE 14.1)
        await fx.CrearVentaCompletaAsync("F001", "000010", 100.00m, 18.00m, 118.00m, new DateOnly(2026, 11, 5), anulada: false);
        await fx.CrearVentaCompletaAsync("F001", "000011", 50.00m, 9.00m, 59.00m, new DateOnly(2026, 11, 6), anulada: true);

        // Compra 1: E001-000020 (200 + 36 = 236)
        await fx.CrearCompraCompletaAsync("E001", "000020", 200.00m, 36.00m, 236.00m, new DateOnly(2026, 11, 8));

        // 1. Conciliación Ventas/Compras/IGV/Diario-Mayor vs Balance
        var conc = await fx.Service.ConciliarPeriodoAsync(2026, 11, CancellationToken.None);
        Assert.True(conc.Conciliado);
        Assert.Equal(118.00m, conc.TotalVentasRegistro);
        Assert.Equal(118.00m, conc.TotalVentasCxc);
        Assert.Equal(118.00m, conc.TotalVentasContabilidad);
        Assert.Equal(236.00m, conc.TotalComprasRegistro);
        Assert.Equal(236.00m, conc.TotalComprasCxp);
        Assert.Equal(236.00m, conc.TotalComprasContabilidad);
        Assert.True(conc.DiarioMayorCuadraConBalance);
        Assert.Equal(conc.DiarioDebe, conc.BalanceDebe);
        Assert.Equal(conc.DiarioHaber, conc.BalanceHaber);

        // 2. Generar los 4 libros PLE y los 2 SIRE
        var ple141 = await fx.Service.GenerarAsync(new GenerarLibroElectronicoDto { CodigoLibro = "140100", Anio = 2026, Mes = 11 }, UsuarioContador, CancellationToken.None);
        var ple081 = await fx.Service.GenerarAsync(new GenerarLibroElectronicoDto { CodigoLibro = "080100", Anio = 2026, Mes = 11 }, UsuarioContador, CancellationToken.None);
        var ple051 = await fx.Service.GenerarAsync(new GenerarLibroElectronicoDto { CodigoLibro = "050100", Anio = 2026, Mes = 11 }, UsuarioContador, CancellationToken.None);
        var ple061 = await fx.Service.GenerarAsync(new GenerarLibroElectronicoDto { CodigoLibro = "060100", Anio = 2026, Mes = 11 }, UsuarioContador, CancellationToken.None);
        var sire144 = await fx.Service.GenerarAsync(new GenerarLibroElectronicoDto { CodigoLibro = "140400", Anio = 2026, Mes = 11 }, UsuarioContador, CancellationToken.None);
        var sire084 = await fx.Service.GenerarAsync(new GenerarLibroElectronicoDto { CodigoLibro = "080400", Anio = 2026, Mes = 11 }, UsuarioContador, CancellationToken.None);

        Assert.Equal($"LE{RucEmpresa}20261100140100001111.TXT", ple141.NombreArchivoOficial);
        Assert.Equal($"LE{RucEmpresa}20261100080100001111.TXT", ple081.NombreArchivoOficial);
        Assert.Equal($"LE{RucEmpresa}20261100050100001111.TXT", ple051.NombreArchivoOficial);
        Assert.Equal($"LE{RucEmpresa}20261100060100001111.TXT", ple061.NombreArchivoOficial);
        Assert.Equal($"LE{RucEmpresa}2026110014040002111200.TXT", sire144.NombreArchivoOficial);
        Assert.Equal($"LE{RucEmpresa}2026110008040002111200.TXT", sire084.NombreArchivoOficial);

        Assert.Equal(LibrosElectronicosConstantes.EstadoGeneradoRevision, ple141.Estado);
        Assert.Equal(LibrosElectronicosConstantes.EstadoPropuestaSire, sire144.Estado);
        Assert.Equal(2, ple141.NumeroRegistros); // Válida + Anulada estado 2
        Assert.Equal(100.00m, ple141.TotalBaseODebe);
        Assert.Equal(18.00m, ple141.TotalIgvOHaber);
        Assert.Equal(118.00m, ple141.TotalImporte);
        Assert.Equal(0, ple141.CantidadErroresBloqueantes);
        Assert.Equal(1, ple141.CantidadAdvertencias); // Venta anulada estado 2

        // Descarga UTF-8 sin BOM y verificación de hash SHA-256 + estructura pipe
        var (bytes141, nombre141, hash141) = await fx.Service.DescargarArchivoAsync(ple141.GeneracionLibroElectronicoId, CancellationToken.None);
        Assert.Equal(ple141.NombreArchivoOficial, nombre141);
        Assert.Equal(ple141.HashSha256, hash141);
        Assert.Equal(Convert.ToHexString(SHA256.HashData(bytes141)).ToLowerInvariant(), hash141);
        Assert.False(bytes141.Length >= 3 && bytes141[0] == 0xEF && bytes141[1] == 0xBB && bytes141[2] == 0xBF);
        var contenido141 = Encoding.UTF8.GetString(bytes141);
        var lineas141 = contenido141.Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(2, lineas141.Length);
        Assert.Contains("20261100|", lineas141[0]);
        Assert.Contains("|05/11/2026|", lineas141[0]);
        Assert.EndsWith("|1|", lineas141[0]);
        Assert.EndsWith("|2|", lineas141[1]);

        var (bytes051, _, _) = await fx.Service.DescargarArchivoAsync(ple051.GeneracionLibroElectronicoId, CancellationToken.None);
        var contenido051 = Encoding.UTF8.GetString(bytes051);
        Assert.Contains("|M000", contenido051);
        Assert.Equal(ple051.TotalBaseODebe, ple051.TotalIgvOHaber);

        // 3. Flujo de estados + rechazo de ACEPTADO_POR_SUNAT sin evidencia
        var val = await fx.Service.CambiarEstadoAsync(ple141.GeneracionLibroElectronicoId,
            new CambiarEstadoLibroElectronicoDto { RowVersion = ple141.RowVersion, NuevoEstado = LibrosElectronicosConstantes.EstadoValidadoInternamente },
            UsuarioContadorGeneral, CancellationToken.None);
        var listo = await fx.Service.CambiarEstadoAsync(val.GeneracionLibroElectronicoId,
            new CambiarEstadoLibroElectronicoDto { RowVersion = val.RowVersion, NuevoEstado = LibrosElectronicosConstantes.EstadoListoPresentacion },
            UsuarioContadorGeneral, CancellationToken.None);
        Assert.Equal(LibrosElectronicosConstantes.EstadoListoPresentacion, listo.Estado);

        var exSunat = await Assert.ThrowsAsync<AsientoContableException>(() =>
            fx.Service.CambiarEstadoAsync(listo.GeneracionLibroElectronicoId,
                new CambiarEstadoLibroElectronicoDto { RowVersion = listo.RowVersion, NuevoEstado = LibrosElectronicosConstantes.EstadoAceptadoSunatNoSoportado },
                UsuarioContadorGeneral, CancellationToken.None));
        Assert.Equal(TipoErrorAsientoContable.NoProcesable, exSunat.Tipo);

        // 4. Regeneración conserva historial V01 y genera V02
        var ple141V2 = await fx.Service.GenerarAsync(new GenerarLibroElectronicoDto { CodigoLibro = "140100", Anio = 2026, Mes = 11 }, UsuarioContador, CancellationToken.None);
        Assert.Equal(2, ple141V2.NumeroVersion);
        var hist = await fx.Service.ListarHistorialAsync("140100", 2026, 11, CancellationToken.None);
        Assert.Equal(2, hist.Count);
        Assert.Contains(hist, h => h.NumeroVersion == 1);
        Assert.Contains(hist, h => h.NumeroVersion == 2);
    }

    [Fact]
    public async Task Prevalidacion_DetectaErroresBloqueantesYDescuadres_ImpideListoParaPresentacion()
    {
        await using var fx = await Fase5EFixture.CrearSqliteAsync();
        await fx.CrearConfiguracionesBaseAsync(RucEmpresa);

        // Venta Factura con cliente que tiene DNI en vez de RUC 11 dígitos -> CAT_06_RUC_INVALIDO (ERROR_BLOQUEANTE)
        await fx.CrearVentaConClienteInvalidoAsync("F001", "000099", 100.00m, 18.00m, 118.00m, new DateOnly(2026, 11, 10));

        // Compra de proveedor con RUC inválido -> CAT_06_RUC_INVALIDO (ERROR_BLOQUEANTE) y sin asiento -> COMPRA_NO_CONTABILIZADA (ADVERTENCIA)
        await fx.CrearCompraConProveedorInvalidoAsync("E001", "000050", 100.00m, 18.00m, 118.00m, new DateOnly(2026, 11, 12));

        var prevVta = await fx.Service.PrevalidarAsync("140100", 2026, 11, CancellationToken.None);
        Assert.False(prevVta.PuedeDeclararListo);
        Assert.Contains(prevVta.Errores, e => e.CodigoRegla == "CAT_06_RUC_INVALIDO");

        var prevCmp = await fx.Service.PrevalidarAsync("080100", 2026, 11, CancellationToken.None);
        Assert.False(prevCmp.PuedeDeclararListo);
        Assert.Contains(prevCmp.Errores, e => e.CodigoRegla == "CAT_06_RUC_INVALIDO");
        Assert.Contains(prevCmp.ListadoAdvertencias, a => a.CodigoRegla == "COMPRA_NO_CONTABILIZADA");

        // Se puede generar en BORRADOR/REVISION con observaciones registradas, pero NO pasar a LISTO_PARA_PRESENTACION
        var genErr = await fx.Service.GenerarAsync(new GenerarLibroElectronicoDto { CodigoLibro = "140100", Anio = 2026, Mes = 11 }, UsuarioContador, CancellationToken.None);
        Assert.True(genErr.CantidadErroresBloqueantes > 0);
        var obs = await fx.Service.ObtenerErroresYObservacionesAsync(genErr.GeneracionLibroElectronicoId, CancellationToken.None);
        Assert.NotEmpty(obs);

        var exBloqueo = await Assert.ThrowsAsync<AsientoContableException>(() =>
            fx.Service.CambiarEstadoAsync(genErr.GeneracionLibroElectronicoId,
                new CambiarEstadoLibroElectronicoDto { RowVersion = genErr.RowVersion, NuevoEstado = LibrosElectronicosConstantes.EstadoListoPresentacion },
                UsuarioContadorGeneral, CancellationToken.None));
        Assert.Equal(TipoErrorAsientoContable.NoProcesable, exBloqueo.Tipo);
    }

    [Fact]
    public async Task SeguridadRbac_Y_MigracionNoDestructivaFase5E()
    {
        var ctrl = typeof(LibrosElectronicosPleSireController);
        Assert.Equal(StatusCodes.Status200OK, await AuthorizeActionAsync(ctrl, nameof(LibrosElectronicosPleSireController.ListarConfiguraciones), UsuarioConRol("AUDITOR")));
        Assert.Equal(StatusCodes.Status200OK, await AuthorizeActionAsync(ctrl, nameof(LibrosElectronicosPleSireController.Prevalidar), UsuarioConRol("GERENCIA")));
        Assert.Equal(StatusCodes.Status200OK, await AuthorizeActionAsync(ctrl, nameof(LibrosElectronicosPleSireController.Generar), UsuarioConRol("CONTADOR")));
        Assert.Equal(StatusCodes.Status403Forbidden, await AuthorizeActionAsync(ctrl, nameof(LibrosElectronicosPleSireController.Generar), UsuarioConRol("AUDITOR")));
        Assert.Equal(StatusCodes.Status403Forbidden, await AuthorizeActionAsync(ctrl, nameof(LibrosElectronicosPleSireController.CambiarEstado), UsuarioConRol("CONTADOR")));
        Assert.Equal(StatusCodes.Status200OK, await AuthorizeActionAsync(ctrl, nameof(LibrosElectronicosPleSireController.CambiarEstado), UsuarioConRol(RolesErp.ContadorGeneral)));
        Assert.Equal(StatusCodes.Status403Forbidden, await AuthorizeActionAsync(ctrl, nameof(LibrosElectronicosPleSireController.CrearConfiguracion), UsuarioConRol(RolesErp.Administrador)));

        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/contabilidad/libros-electronicos/prevalidacion"), "GET", UsuarioConRol(RolesErp.Administrador), entornoPruebas: true));
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/contabilidad/libros-electronicos/generaciones"), "POST", UsuarioConRol("CONTADOR"), entornoPruebas: false));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/contabilidad/libros-electronicos/generaciones"), "POST", UsuarioConRol("AUDITOR"), entornoPruebas: false));

        var mig = new Fase5ELibrosElectronicosPleSire();
        var builder = new MigrationBuilder("Microsoft.EntityFrameworkCore.SqlServer");
        typeof(Fase5ELibrosElectronicosPleSire).GetMethod("Up", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(mig, [builder]);
        Assert.DoesNotContain(builder.Operations, op => op is DropTableOperation or DropColumnOperation or SqlOperation);
    }

    private static ClaimsPrincipal UsuarioConRol(string rol, int id = 994) => new(new ClaimsIdentity(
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
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, Fase5ETestAuthHandler>();
        using var provider = services.BuildServiceProvider();
        var middleware = new AuthorizationMiddleware(_ => Task.CompletedTask, provider.GetRequiredService<IAuthorizationPolicyProvider>());
        var context = new DefaultHttpContext { RequestServices = provider, User = user };
        context.SetEndpoint(endpoint);
        await middleware.Invoke(context);
        return context.Response.StatusCode;
    }

    private sealed class Fase5ETestAuthHandler : IAuthorizationMiddlewareResultHandler
    {
        public Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy, PolicyAuthorizationResult result)
        {
            context.Response.StatusCode = result.Succeeded ? StatusCodes.Status200OK
                : result.Challenged ? StatusCodes.Status401Unauthorized : StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }
    }
}

file sealed class Fase5EFixture : IAsyncDisposable
{
    public ApplicationDbContext Db { get; }
    public SqliteConnection SqliteConnection { get; }
    public LibrosElectronicosPleSireService Service { get; }

    private int _seq = 1;
    private readonly int _id1212 = 1;
    private readonly int _id40111 = 2;
    private readonly int _id4212 = 3;
    private readonly int _id6011 = 4;
    private readonly int _id7011 = 5;

    private Fase5EFixture(ApplicationDbContext db, SqliteConnection conn)
    {
        Db = db;
        SqliteConnection = conn;
        var scope = new Fase5EStubScope();
        var daLibros = new DALibrosContables(db, scope);
        Service = new LibrosElectronicosPleSireService(db, scope, daLibros, NullLogger<LibrosElectronicosPleSireService>.Instance);
    }

    public static async Task<Fase5EFixture> CrearSqliteAsync()
    {
        var conn = new SqliteConnection("Data Source=:memory:");
        await conn.OpenAsync();
        var db = new SqliteFase5EDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(conn).Options);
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

        var fx = new Fase5EFixture(db, conn);
        await fx.SembrarAsync();
        return fx;
    }

    private async Task SembrarAsync()
    {
        var ahora = DateTime.UtcNow;
        byte[] rv = [1, 0, 0, 0, 0, 0, 0, 1];

        Db.Usuario.AddRange(
            new Usuario { UsuarioId = 941, Nombre = "Contador", Apellidos = "Ple", Correo = "c5e@tiendasmass.pe", PasswordHash = "H", EstadoCodigo = "ACTIVO", Habilitado = true, FechaCreacion = ahora },
            new Usuario { UsuarioId = 942, Nombre = "ContadorGeneral", Apellidos = "Ple", Correo = "cg5e@tiendasmass.pe", PasswordHash = "H", EstadoCodigo = "ACTIVO", Habilitado = true, FechaCreacion = ahora });

        Db.Moneda.Add(new Moneda { MonedaCodigo = "PEN", Nombre = "Sol", Simbolo = "S/", EsMonedaBase = true, Habilitada = true });
        Db.Sucursal.Add(new Sucursal { Id = 1, Codigo = "SUC-01", Nombre = "Sucursal 1", TipoSucursal = "TIENDA", Activo = true, Habilitado = true, FechaCreacion = ahora, RowVersion = rv });
        Db.Almacen.Add(new Almacen { Id = 1, Codigo = "ALM-01", Nombre = "Almacén 1", TipoAlmacen = "TIENDA", SucursalId = 1, Activo = true, Habilitado = true, FechaCreacion = ahora, RowVersion = rv });
        Db.CondicionPago.Add(new CondicionPago { CondicionPagoId = 1, Codigo = "CRED30", Nombre = "Crédito", EsContado = false, DiasCredito = 30, Habilitado = true });
        Db.TipoComprobante.Add(new TipoComprobante { TipoComprobanteCodigo = "FACTURA", Nombre = "Factura", CodigoSunat = "01", IncrementaDeuda = true, Habilitado = true });
        Db.Cliente.AddRange(
            new Cliente { ClienteId = 1, TipoDocumento = "RUC", NumeroDocumento = "20111222333", RazonSocial = "Cliente RUC Válido SAC", MonedaCodigo = "PEN", Habilitado = true, FechaCreacion = ahora, RowVersion = rv },
            new Cliente { ClienteId = 2, TipoDocumento = "DNI", NumeroDocumento = "44556677", RazonSocial = "Cliente DNI Inválido", MonedaCodigo = "PEN", Habilitado = true, FechaCreacion = ahora, RowVersion = rv });
        Db.Proveedor.AddRange(
            new Proveedor { ProveedorId = 1, Ruc = "20444555663", RazonSocial = "Proveedor RUC Válido SAC", MonedaCodigo = "PEN", Habilitado = true, FechaCreacion = ahora, RowVersion = rv },
            new Proveedor { ProveedorId = 2, Ruc = "204445", RazonSocial = "Proveedor RUC Inválido", MonedaCodigo = "PEN", Habilitado = true, FechaCreacion = ahora, RowVersion = rv });
        Db.PeriodoContable.Add(new PeriodoContable { PeriodoContableId = 1, Anio = 2026, Mes = 11, Estado = EstadoPeriodoContable.Abierto, Habilitado = true, FechaCreacion = ahora, RowVersion = rv });

        Db.CuentaContable.AddRange(
            Cta(_id1212, "1212", "Emitidas en cartera", "DEUDORA", "ACTIVO"),
            Cta(_id40111, "40111", "IGV", "DEUDORA", "PASIVO"),
            Cta(_id4212, "4212", "Emitidas por pagar", "ACREEDORA", "PASIVO"),
            Cta(_id6011, "6011", "Compras", "DEUDORA", "GASTO"),
            Cta(_id7011, "7011", "Ventas", "ACREEDORA", "INGRESO"));

        await Db.SaveChangesAsync();
    }

    public async Task CrearConfiguracionesBaseAsync(string ruc)
    {
        foreach (var (sis, cod) in new[]
        {
            ("PLE", "140100"), ("PLE", "080100"), ("PLE", "050100"), ("PLE", "060100"),
            ("SIRE", "140400"), ("SIRE", "080400")
        })
        {
            await Service.CrearConfiguracionAsync(new GuardarConfiguracionLibroElectronicoDto
            {
                RucEmpresa = ruc,
                RazonSocialEmpresa = "TIENDAS MASS PRUEBA SAC",
                Sistema = sis,
                CodigoLibro = cod,
                Activo = true
            }, 942, CancellationToken.None);
        }
    }

    public async Task CrearVentaCompletaAsync(string serie, string numero, decimal sub, decimal igv, decimal tot, DateOnly fecha, bool anulada)
    {
        var n = ++_seq;
        var ahora = DateTime.UtcNow;
        byte[] rv = [1, 0, 0, 0, 0, 0, 0, 1];
        AsientoContable? asiento = null;
        if (!anulada)
        {
            asiento = new AsientoContable { NumeroAsiento = $"VTA-{fecha.Year}-{n:D8}", FechaContable = fecha, TipoOperacionCodigo = DAParametrizacionContable.VentaMercaderia, TipoDocumentoOrigen = "VENTA", DocumentoOrigenId = n, SucursalId = 1, MonedaCodigo = "PEN", TipoCambio = 1m, Glosa = $"V {serie}-{numero}", TotalDebe = tot, TotalHaber = tot, Estado = EstadoAsientoContable.Contabilizado, FechaCreacion = ahora, CreadoPorUsuarioId = 941, Habilitado = true, RowVersion = rv };
            Db.AsientoContable.Add(asiento);
            await Db.SaveChangesAsync();
            Db.AsientoContableDetalle.AddRange(
                new AsientoContableDetalle { AsientoContableId = asiento.AsientoContableId, CuentaContableId = _id1212, Concepto = "TOTAL", Debe = tot, Haber = 0m },
                new AsientoContableDetalle { AsientoContableId = asiento.AsientoContableId, CuentaContableId = _id40111, Concepto = "IMPUESTO", Debe = 0m, Haber = igv },
                new AsientoContableDetalle { AsientoContableId = asiento.AsientoContableId, CuentaContableId = _id7011, Concepto = "BASE", Debe = 0m, Haber = sub });
        }
        var v = new Venta { Codigo = $"VTA-{n:D6}", ClienteId = 1, SucursalId = 1, AlmacenId = 1, CondicionPagoId = 1, MonedaCodigo = "PEN", TipoCambio = 1m, FechaVenta = fecha, Subtotal = sub, Impuesto = igv, ImporteTotal = tot, Estado = anulada ? EstadoVenta.Anulada : EstadoVenta.Confirmada, Habilitado = true, FechaCreacion = ahora, RowVersion = rv };
        Db.Venta.Add(v);
        await Db.SaveChangesAsync();
        var cv = new ComprobanteVenta { VentaId = v.VentaId, ClienteId = 1, SucursalId = 1, CondicionPagoId = 1, TipoComprobanteCodigo = "FACTURA", Serie = serie, Numero = numero, FechaEmision = fecha, MonedaCodigo = "PEN", TipoCambio = 1m, Subtotal = sub, Impuesto = igv, ImporteTotal = tot, Estado = anulada ? EstadoComprobanteVenta.Anulado : EstadoComprobanteVenta.Emitido, AsientoReconocimientoId = asiento?.AsientoContableId, Habilitado = true, FechaCreacion = ahora, RowVersion = rv };
        Db.ComprobanteVenta.Add(cv);
        await Db.SaveChangesAsync();
        Db.CuentaPorCobrar.Add(new CuentaPorCobrar { Codigo = $"CXC-{n:D6}", ClienteId = 1, ComprobanteVentaId = cv.ComprobanteVentaId, SucursalId = 1, MonedaCodigo = "PEN", TipoCambio = 1m, FechaRegistro = fecha, FechaVencimiento = fecha.AddDays(30), ImporteOriginal = tot, ImporteMonedaBase = tot, SaldoPendiente = tot, Estado = anulada ? EstadoCuentaPorCobrar.Anulada : EstadoCuentaPorCobrar.Pendiente, AsientoReconocimientoId = asiento?.AsientoContableId, Habilitado = true, FechaCreacion = ahora, RowVersion = rv });
        await Db.SaveChangesAsync();
    }

    public async Task CrearVentaConClienteInvalidoAsync(string serie, string numero, decimal sub, decimal igv, decimal tot, DateOnly fecha)
    {
        var n = ++_seq;
        var ahora = DateTime.UtcNow;
        byte[] rv = [1, 0, 0, 0, 0, 0, 0, 1];
        var v = new Venta { Codigo = $"VTA-{n:D6}", ClienteId = 2, SucursalId = 1, AlmacenId = 1, CondicionPagoId = 1, MonedaCodigo = "PEN", TipoCambio = 1m, FechaVenta = fecha, Subtotal = sub, Impuesto = igv, ImporteTotal = tot, Estado = EstadoVenta.Confirmada, Habilitado = true, FechaCreacion = ahora, RowVersion = rv };
        Db.Venta.Add(v);
        await Db.SaveChangesAsync();
        Db.ComprobanteVenta.Add(new ComprobanteVenta { VentaId = v.VentaId, ClienteId = 2, SucursalId = 1, CondicionPagoId = 1, TipoComprobanteCodigo = "FACTURA", Serie = serie, Numero = numero, FechaEmision = fecha, MonedaCodigo = "PEN", TipoCambio = 1m, Subtotal = sub, Impuesto = igv, ImporteTotal = tot, Estado = EstadoComprobanteVenta.Emitido, Habilitado = true, FechaCreacion = ahora, RowVersion = rv });
        await Db.SaveChangesAsync();
    }

    public async Task CrearCompraCompletaAsync(string serie, string numero, decimal sub, decimal igv, decimal tot, DateOnly fecha)
    {
        var n = ++_seq;
        var ahora = DateTime.UtcNow;
        byte[] rv = [1, 0, 0, 0, 0, 0, 0, 1];
        var asiento = new AsientoContable { NumeroAsiento = $"COM-{fecha.Year}-{n:D8}", FechaContable = fecha, TipoOperacionCodigo = DAParametrizacionContable.ReconocimientoFacturaProveedor, TipoDocumentoOrigen = "COMPROBANTE_PROVEEDOR", DocumentoOrigenId = n, SucursalId = 1, MonedaCodigo = "PEN", TipoCambio = 1m, Glosa = $"C {serie}-{numero}", TotalDebe = tot, TotalHaber = tot, Estado = EstadoAsientoContable.Contabilizado, FechaCreacion = ahora, CreadoPorUsuarioId = 941, Habilitado = true, RowVersion = rv };
        Db.AsientoContable.Add(asiento);
        await Db.SaveChangesAsync();
        Db.AsientoContableDetalle.AddRange(
            new AsientoContableDetalle { AsientoContableId = asiento.AsientoContableId, CuentaContableId = _id6011, Concepto = "BASE", Debe = sub, Haber = 0m },
            new AsientoContableDetalle { AsientoContableId = asiento.AsientoContableId, CuentaContableId = _id40111, Concepto = "IMPUESTO", Debe = igv, Haber = 0m },
            new AsientoContableDetalle { AsientoContableId = asiento.AsientoContableId, CuentaContableId = _id4212, Concepto = "TOTAL", Debe = 0m, Haber = tot });
        var cp = new ComprobanteProveedor { ProveedorId = 1, TipoComprobanteCodigo = "FACTURA", Serie = serie, Numero = numero, FechaEmision = fecha, FechaRecepcionDocumento = ahora, MonedaCodigo = "PEN", Subtotal = sub, Impuesto = igv, ImporteTotal = tot, Habilitado = true, FechaCreacion = ahora, RowVersion = rv };
        Db.ComprobanteProveedor.Add(cp);
        await Db.SaveChangesAsync();
        Db.CuentaPorPagar.Add(new CuentaPorPagar { Codigo = $"CXP-{n:D6}", ProveedorId = 1, ComprobanteProveedorId = cp.ComprobanteProveedorId, FechaRegistro = fecha, FechaVencimiento = fecha.AddDays(30), MonedaCodigo = "PEN", TipoCambio = 1m, ImporteOriginal = tot, ImporteMonedaBase = tot, SaldoPendiente = tot, Estado = EstadoCuentaPorPagar.Pendiente, AsientoReconocimientoId = asiento.AsientoContableId, Habilitado = true, FechaCreacion = ahora, RowVersion = rv });
        await Db.SaveChangesAsync();
    }

    public async Task CrearCompraConProveedorInvalidoAsync(string serie, string numero, decimal sub, decimal igv, decimal tot, DateOnly fecha)
    {
        var ahora = DateTime.UtcNow;
        byte[] rv = [1, 0, 0, 0, 0, 0, 0, 1];
        Db.ComprobanteProveedor.Add(new ComprobanteProveedor { ProveedorId = 2, TipoComprobanteCodigo = "FACTURA", Serie = serie, Numero = numero, FechaEmision = fecha, FechaRecepcionDocumento = ahora, MonedaCodigo = "PEN", Subtotal = sub, Impuesto = igv, ImporteTotal = tot, Habilitado = true, FechaCreacion = ahora, RowVersion = rv });
        await Db.SaveChangesAsync();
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

file sealed class Fase5EStubScope : ISucursalScopeService
{
    public Task<AlcanceTerritorialUsuario> ObtenerAlcanceActualAsync(CancellationToken ct = default)
        => Task.FromResult(new AlcanceTerritorialUsuario(942, true, true, true, true, 1, [], new HashSet<int> { 1 }, new HashSet<int> { 1 }));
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

file sealed class SqliteFase5EDbContext(DbContextOptions<ApplicationDbContext> options) : ApplicationDbContext(options)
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

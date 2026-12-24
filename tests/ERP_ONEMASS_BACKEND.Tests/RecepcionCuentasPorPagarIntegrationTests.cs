using System.Reflection;
using System.Security.Claims;
using System.Text.RegularExpressions;
using ERP_ONEMASS_BACKEND.Controllers.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Recepciones;
using ERP_ONEMASS_BACKEND.Models.DTOs.Recepciones;
using ERP_ONEMASS_BACKEND.Models.Entidades;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ERP_ONEMASS_BACKEND.Tests;

public sealed class RecepcionCuentasPorPagarIntegrationTests
{
    private const int UsuarioId = 42;

    [Fact]
    public async Task RegistrarDesdeRecepcionCreaValidacionPendiente()
    {
        await using var fixture = await Fixture.CrearAsync();

        var comprobante = await fixture.RegistrarAsync();

        var validacion = await fixture.Db.ValidacionDocumentaria.SingleAsync();
        Assert.Equal(comprobante.ComprobanteProveedorId, validacion.ComprobanteProveedorId);
        Assert.Equal("PENDIENTE", validacion.ResultadoCodigo);
        Assert.True(validacion.ExpedienteCompleto);
        Assert.True(validacion.ProveedorValido);
        Assert.True(validacion.ComprobanteValido);
        Assert.False(validacion.ComprobanteDuplicado);
        Assert.False(validacion.DocumentosCoincidentes);
        Assert.Equal("Comprobante registrado desde Recepción. Pendiente de validación documentaria.", validacion.ObservacionGeneral);
    }

    [Fact]
    public async Task ValidacionPendienteQuedaVinculadaAlComprobanteCorrecto()
    {
        await using var fixture = await Fixture.CrearAsync();

        var comprobante = await fixture.RegistrarAsync();
        var validacion = await fixture.Db.ValidacionDocumentaria.SingleAsync();

        Assert.Equal(comprobante.ComprobanteProveedorId, validacion.ComprobanteProveedorId);
        Assert.True(validacion.Habilitado);
    }

    [Fact]
    public async Task ValidacionPendienteRegistraCreadorYFechasDeAuditoria()
    {
        await using var fixture = await Fixture.CrearAsync();

        await fixture.RegistrarAsync();
        var validacion = await fixture.Db.ValidacionDocumentaria.SingleAsync();

        Assert.Equal(UsuarioId, validacion.CreadoPorUsuarioId);
        Assert.NotEqual(default, validacion.FechaCreacion);
        Assert.NotEqual(default, validacion.FechaValidacion);
    }

    [Fact]
    public async Task CorreccionReutilizaLaValidacionPendienteYRestableceIndicadores()
    {
        await using var fixture = await Fixture.CrearAsync(conComprobantePendiente: true);
        var validacion = await fixture.Db.ValidacionDocumentaria.SingleAsync();
        var idOriginal = validacion.ValidacionDocumentariaId;
        validacion.DocumentosCoincidentes = true;
        validacion.ProveedorValido = false;
        validacion.ObservacionGeneral = "Estado anterior";
        validacion.FechaValidacion = DateTimeOffset.UtcNow.AddDays(-2);
        await fixture.Db.SaveChangesAsync();

        await fixture.RegistrarAsync(serieNumero: "F001-00000002", usuarioId: 99);

        var reutilizada = await fixture.Db.ValidacionDocumentaria.SingleAsync();
        Assert.Equal(idOriginal, reutilizada.ValidacionDocumentariaId);
        Assert.Equal("PENDIENTE", reutilizada.ResultadoCodigo);
        Assert.True(reutilizada.ExpedienteCompleto);
        Assert.True(reutilizada.ProveedorValido);
        Assert.True(reutilizada.ComprobanteValido);
        Assert.False(reutilizada.ComprobanteDuplicado);
        Assert.False(reutilizada.DocumentosCoincidentes);
        Assert.Equal(99, reutilizada.ModificadoPorUsuarioId);
        Assert.NotEqual("Estado anterior", reutilizada.ObservacionGeneral);
    }

    [Fact]
    public async Task RepetirCorreccionNoCreaValidacionesPendientesDuplicadas()
    {
        await using var fixture = await Fixture.CrearAsync(conComprobantePendiente: true);

        await fixture.RegistrarAsync(serieNumero: "F001-00000002");
        await fixture.RegistrarAsync(serieNumero: "F001-00000003");

        Assert.Equal(1, await fixture.Db.ValidacionDocumentaria
            .CountAsync(v => v.ResultadoCodigo == "PENDIENTE"));
    }

    [Fact]
    public async Task ComprobanteConformeNoPuedeSobrescribirse()
    {
        await using var fixture = await Fixture.CrearAsync(
            conComprobantePendiente: true,
            resultadoValidacion: "CONFORME");
        var comprobante = await fixture.Db.ComprobanteProveedor.SingleAsync();
        var serieOriginal = comprobante.Serie;

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            fixture.RegistrarAsync(serieNumero: "F001-00000002"));

        Assert.Contains("conforme", error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(serieOriginal, comprobante.Serie);
        Assert.Equal("CONFORME", (await fixture.Db.ValidacionDocumentaria.SingleAsync()).ResultadoCodigo);
        Assert.Single(await fixture.Db.ComprobanteProveedorDetalle.ToListAsync());
    }

    [Fact]
    public async Task ValidarTransformaPendienteEnConformeConIndicadoresEsperados()
    {
        await using var fixture = await Fixture.CrearAsync();
        var comprobante = await fixture.RegistrarAsync();
        var lineaFactura = await fixture.Db.ComprobanteProveedorDetalle.SingleAsync();
        Assert.Equal(6L, lineaFactura.OrdenCompraDetalleId);
        Assert.Equal(6L, lineaFactura.RecepcionDetalleId);

        var resultado = await fixture.Controller.Validar(comprobante.ComprobanteProveedorId, CancellationToken.None);

        Assert.IsType<OkObjectResult>(resultado);
        var validacion = await fixture.Db.ValidacionDocumentaria.SingleAsync();
        Assert.Equal("CONFORME", validacion.ResultadoCodigo);
        Assert.True(validacion.ExpedienteCompleto);
        Assert.True(validacion.ProveedorValido);
        Assert.True(validacion.ComprobanteValido);
        Assert.False(validacion.ComprobanteDuplicado);
        Assert.True(validacion.DocumentosCoincidentes);
        Assert.Equal(UsuarioId, validacion.ModificadoPorUsuarioId);
    }

    [Fact]
    public async Task ValidacionConformePermiteGenerarCuentaPorPagar()
    {
        await using var fixture = await Fixture.CrearAsync();
        var comprobante = await fixture.RegistrarAsync();
        Assert.IsType<OkObjectResult>(await fixture.Controller.Validar(
            comprobante.ComprobanteProveedorId, CancellationToken.None));

        var resultado = await fixture.Controller.GenerarCuentaPorPagar(
            comprobante.ComprobanteProveedorId, CancellationToken.None);

        Assert.IsType<OkObjectResult>(resultado);
        Assert.Equal("CONFORME", (await fixture.Db.ValidacionDocumentaria.SingleAsync()).ResultadoCodigo);
        Assert.Single(await fixture.Db.CuentaPorPagar.ToListAsync());
    }

    [Fact]
    public async Task GenerarCuentaContadoCreaUnaCuotaYMovimientoInicialConAuditoria()
    {
        await using var fixture = await Fixture.CrearAsync();
        var comprobante = await fixture.RegistrarAsync();
        await fixture.Controller.Validar(comprobante.ComprobanteProveedorId, CancellationToken.None);

        var resultado = await fixture.Controller.GenerarCuentaPorPagar(
            comprobante.ComprobanteProveedorId, CancellationToken.None);

        Assert.IsType<OkObjectResult>(resultado);
        var cuenta = await fixture.Db.CuentaPorPagar.SingleAsync();
        var cuota = await fixture.Db.CuotaCuentaPorPagar.SingleAsync();
        var movimiento = await fixture.Db.MovimientoCuentaPorPagar.SingleAsync();
        Assert.Equal(comprobante.ComprobanteProveedorId, cuenta.ComprobanteProveedorId);
        Assert.Equal(UsuarioId, cuenta.CreadoPorUsuarioId);
        Assert.NotEqual(default, cuenta.FechaCreacion);
        Assert.Equal(cuenta.CuentaPorPagarId, cuota.CuentaPorPagarId);
        Assert.Equal(1, cuota.NumeroCuota);
        Assert.Equal(59m, cuota.ImporteCuota);
        Assert.Equal(UsuarioId, cuota.CreadoPorUsuarioId);
        Assert.NotEqual(default, cuota.FechaCreacion);
        Assert.Equal(cuenta.CuentaPorPagarId, movimiento.CuentaPorPagarId);
        Assert.Equal(TipoMovimientoCuentaPorPagar.RegistroInicial, movimiento.TipoMovimiento);
        Assert.Equal(UsuarioId, movimiento.CreadoPorUsuarioId);
        Assert.NotEqual(default, movimiento.FechaCreacion);
    }

    [Fact]
    public async Task GenerarCuentaContadoConFechaEmisionPasadaCumpleRestriccionFechaVencimientoMayorOIgualARegistro()
    {
        await using var fixture = await Fixture.CrearAsync(conComprobantePendiente: true, resultadoValidacion: "CONFORME");
        var comprobante = await fixture.Db.ComprobanteProveedor.SingleAsync();
        comprobante.FechaEmision = HoraPeru.Hoy().AddDays(-2);
        var validacion = await fixture.Db.ValidacionDocumentaria.SingleAsync();
        validacion.DocumentosCoincidentes = true;
        await fixture.Db.SaveChangesAsync();

        var resultado = await fixture.Controller.GenerarCuentaPorPagar(
            comprobante.ComprobanteProveedorId, CancellationToken.None);

        Assert.IsType<OkObjectResult>(resultado);
        var cuenta = await fixture.Db.CuentaPorPagar.SingleAsync();
        var cuota = await fixture.Db.CuotaCuentaPorPagar.SingleAsync();
        Assert.Equal(HoraPeru.Hoy(), cuenta.FechaRegistro);
        Assert.True(cuenta.FechaVencimiento >= cuenta.FechaRegistro);
        Assert.True(cuota.FechaVencimiento >= cuenta.FechaRegistro);
    }

    [Fact]
    public async Task GenerarCuentaContadoConFechaEmisionPasadaCumpleCheckConstraintEnSqlite()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options;
        await using var db = new SqliteTestDbContext(options);
        var bloques = db.Database.GenerateCreateScript()
            .Replace("\r\n", "\n")
            .Split(";\n\n", StringSplitOptions.RemoveEmptyEntries);
        foreach (var bloque in bloques)
        {
            if (bloque.TrimStart().StartsWith("CREATE TABLE ", StringComparison.OrdinalIgnoreCase))
            {
                var ddl = Regex.Replace(
                    bloque,
                    @",\s*CONSTRAINT ""CK_[^""]+"" CHECK \([^\n]*(?:CONVERT|ISNULL|DATEDIFF|GETDATE|LEN\(|YEAR\(|MONTH\(|TRY_CONVERT)[^\n]*",
                    string.Empty,
                    RegexOptions.IgnoreCase)
                    .Replace("nvarchar(max)", "TEXT", StringComparison.OrdinalIgnoreCase)
                    .Replace("varbinary(max)", "BLOB", StringComparison.OrdinalIgnoreCase)
                    .Replace("\"RowVersion\" BLOB NOT NULL", "\"RowVersion\" BLOB NOT NULL DEFAULT (X'0102030405060708')", StringComparison.OrdinalIgnoreCase);
                await using var cmd = connection.CreateCommand();
                cmd.CommandText = ddl + ";";
                await cmd.ExecuteNonQueryAsync();
            }
        }

        // Verificar que la restricción CK_CuentaPorPagar_Fechas está activa en SQLite
        await Assert.ThrowsAsync<SqliteException>(async () =>
        {
            await using var checkCmd = connection.CreateCommand();
            checkCmd.CommandText =
                "INSERT INTO CuentaPorPagar (Codigo, ProveedorId, ComprobanteProveedorId, FechaRegistro, FechaVencimiento, MonedaCodigo, TipoCambio, ImporteOriginal, ImporteMonedaBase, SaldoPendiente, Estado, Bloqueada, FechaCreacion, Habilitado, RowVersion) " +
                "VALUES ('TEST-CHK', 4, 999, '2026-11-21', '2026-11-19', 'PEN', 1, 9.09, 9.09, 9.09, 1, 0, '2026-11-21', 1, X'0102030405060708');";
            await checkCmd.ExecuteNonQueryAsync();
        });

        var fechaPasada = HoraPeru.Hoy().AddDays(-2);
        var ahora = DateTime.UtcNow;

        db.Moneda.Add(new Moneda { MonedaCodigo = "PEN", Nombre = "Sol", Simbolo = "S/", EsMonedaBase = true, Habilitada = true });
        db.TipoComprobante.Add(new TipoComprobante { TipoComprobanteCodigo = "FACTURA", Nombre = "Factura", CodigoSunat = "01", IncrementaDeuda = true, Habilitado = true });
        db.CondicionPago.Add(new CondicionPago { CondicionPagoId = 1, Codigo = "CONT", Nombre = "Contado", DiasCredito = 0, EsContado = true, PermiteCuotas = false, CantidadCuotas = null, FechaCreacion = ahora, Habilitado = true, RowVersion = [1, 2, 3, 4, 5, 6, 7, 8] });
        db.Proveedor.Add(new Proveedor { ProveedorId = 4, Ruc = "20900000011", RazonSocial = "DISTRIBUIDORA ALIMENTOS DEMO S.A.C.", MonedaCodigo = "PEN", FechaCreacion = ahora, Habilitado = true, RowVersion = [1, 2, 3, 4, 5, 6, 7, 8] });
        db.Sucursal.Add(new Sucursal { Id = 2, Codigo = "CEDI-CENTRAL", Nombre = "CEDI Central", TipoSucursal = "CEDI", Activo = true, FechaCreacion = ahora, Habilitado = true, RowVersion = [1, 2, 3, 4, 5, 6, 7, 8] });
        db.OrdenCompra.Add(new OrdenCompra { Id = 7, Numero = "OC-2026-0002", TipoCompra = "MATERIAL", ProveedorId = 4, SucursalId = 2, CondicionPagoId = 1, MonedaCodigo = "PEN", TipoCambio = 1m, FechaEmision = fechaPasada, Subtotal = 7.70m, ImpuestoTotal = 1.39m, ImporteTotal = 9.09m, Estado = "RECIBIDA", FechaCreacion = ahora, Habilitado = true, RowVersion = [1, 2, 3, 4, 5, 6, 7, 8] });
        db.Recepcion.Add(new Recepcion { Id = 7, Numero = "REC-2026-000002", OrdenCompraId = 7, ProveedorId = 4, SucursalId = 2, FechaLlegada = ahora, FechaCierre = ahora, Placa = "ABC-123", Transportista = "Transp", RucTransportista = "20100000001", ConductorNombre = "Juan", ConductorDocumento = "12345678", SerieGuia = "T001", NumeroGuia = "000123", FechaEmisionGuia = fechaPasada, EstadoGuia = EstadoGuia.Valida, Estado = EstadoRecepcion.Conforme, FechaCreacion = ahora, Habilitado = true, RowVersion = [1, 2, 3, 4, 5, 6, 7, 8] });
        db.ComprobanteProveedor.Add(new ComprobanteProveedor { ComprobanteProveedorId = 2, ProveedorId = 4, TipoComprobanteCodigo = "FACTURA", Serie = "E001", Numero = "000123", FechaEmision = fechaPasada, FechaRecepcionDocumento = ahora, MonedaCodigo = "PEN", Subtotal = 7.70m, Impuesto = 1.39m, ImporteTotal = 9.09m, OrdenCompraId = 7, RecepcionId = 7, FechaCreacion = ahora, Habilitado = true, RowVersion = [1, 2, 3, 4, 5, 6, 7, 8] });
        db.ValidacionDocumentaria.Add(new ValidacionDocumentaria { ValidacionDocumentariaId = 3, ComprobanteProveedorId = 2, FechaValidacion = DateTimeOffset.UtcNow, ExpedienteCompleto = true, ProveedorValido = true, ComprobanteValido = true, ComprobanteDuplicado = false, DocumentosCoincidentes = true, ResultadoCodigo = "CONFORME", FechaCreacion = ahora, Habilitado = true, RowVersion = [1, 2, 3, 4, 5, 6, 7, 8] });
        await db.SaveChangesAsync();

        var scope = new ScopeStub();
        var controller = new ComprobanteProveedorBackController(new DAComprobanteProveedor(db, scope), db, scope)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(
                        [new Claim(ClaimTypes.NameIdentifier, "20"), new Claim(ClaimTypes.Role, "ANALISTA_CXP")], "test"))
                }
            }
        };

        var resultado = await controller.GenerarCuentaPorPagar(2, CancellationToken.None);

        Assert.IsType<OkObjectResult>(resultado);
        var cuenta = await db.CuentaPorPagar.SingleAsync(x => x.ComprobanteProveedorId == 2);
        Assert.Equal(9.09m, cuenta.ImporteOriginal);
        Assert.Equal(9.09m, cuenta.SaldoPendiente);
        Assert.True(cuenta.FechaVencimiento >= cuenta.FechaRegistro);
        var cuota = await db.CuotaCuentaPorPagar.SingleAsync(x => x.CuentaPorPagarId == cuenta.CuentaPorPagarId);
        Assert.Equal(9.09m, cuota.ImporteCuota);
        Assert.True(cuota.FechaVencimiento >= cuenta.FechaRegistro);
    }

    [Fact]
    public async Task SegundaGeneracionNoCreaOtraCuentaPorPagar()
    {
        await using var fixture = await Fixture.CrearAsync();
        var comprobante = await fixture.RegistrarAsync();
        await fixture.Controller.Validar(comprobante.ComprobanteProveedorId, CancellationToken.None);
        await fixture.Controller.GenerarCuentaPorPagar(comprobante.ComprobanteProveedorId, CancellationToken.None);

        var segunda = await fixture.Controller.GenerarCuentaPorPagar(
            comprobante.ComprobanteProveedorId, CancellationToken.None);

        Assert.IsType<ConflictObjectResult>(segunda);
        Assert.Equal(StatusCodes.Status409Conflict, ((ConflictObjectResult)segunda).StatusCode);
        Assert.Single(await fixture.Db.CuentaPorPagar.ToListAsync());
        Assert.Single(await fixture.Db.CuotaCuentaPorPagar.ToListAsync());
        Assert.Single(await fixture.Db.MovimientoCuentaPorPagar.ToListAsync());
    }

    [Fact]
    public async Task UsuarioSinRolRecibe403EnValidacionYGeneracion()
    {
        var sinRol = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, UsuarioId.ToString())], "test"));
        var analista = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, UsuarioId.ToString()),
                new Claim(ClaimTypes.Role, "ANALISTA_CXP")
            ], "test"));

        var validar = await AutorizarAccionAsync(nameof(ComprobanteProveedorBackController.Validar), sinRol);
        var generar = await AutorizarAccionAsync(nameof(ComprobanteProveedorBackController.GenerarCuentaPorPagar), sinRol);

        Assert.Equal(StatusCodes.Status403Forbidden, validar);
        Assert.Equal(StatusCodes.Status403Forbidden, generar);
        Assert.False(AccesoModulosApi.Permitido("/api/comprobantes-proveedor", "POST", sinRol));
        Assert.True(AccesoModulosApi.Permitido("/api/comprobantes-proveedor", "POST", analista));
        Assert.Equal(StatusCodes.Status200OK, await AutorizarAccionAsync(
            nameof(ComprobanteProveedorBackController.Validar), analista));
        Assert.Equal(StatusCodes.Status200OK, await AutorizarAccionAsync(
            nameof(ComprobanteProveedorBackController.GenerarCuentaPorPagar), analista));
    }

    [Fact]
    public async Task AccesoGeneralPruebasPuedeAutorizarYCompletarFlujo()
    {
        await using var fixture = await Fixture.CrearAsync();
        fixture.Autenticar(RolesErp.AccesoGeneralPruebas);

        Assert.Equal(StatusCodes.Status200OK, await AutorizarAccionAsync(
            nameof(ComprobanteProveedorBackController.Validar), fixture.Controller.User));
        Assert.Equal(StatusCodes.Status200OK, await AutorizarAccionAsync(
            nameof(ComprobanteProveedorBackController.GenerarCuentaPorPagar), fixture.Controller.User));

        var comprobante = await fixture.RegistrarAsync(usuarioId: UsuarioId);
        Assert.IsType<OkObjectResult>(await fixture.Controller.Validar(
            comprobante.ComprobanteProveedorId, CancellationToken.None));
        Assert.IsType<OkObjectResult>(await fixture.Controller.GenerarCuentaPorPagar(
            comprobante.ComprobanteProveedorId, CancellationToken.None));
        Assert.Single(await fixture.Db.CuentaPorPagar.ToListAsync());
    }

    private static async Task<int> AutorizarAccionAsync(string nombreAccion, ClaimsPrincipal usuario)
    {
        var metodo = typeof(ComprobanteProveedorBackController).GetMethod(nombreAccion)!;
        var authorize = metodo.GetCustomAttribute<AuthorizeAttribute>()!;
        var endpoint = new Endpoint(
            _ => Task.CompletedTask,
            new EndpointMetadataCollection(authorize),
            nombreAccion);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAuthorization();
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, TestAuthorizationResultHandler>();
        using var provider = services.BuildServiceProvider();
        var middleware = new AuthorizationMiddleware(
            _ => Task.CompletedTask,
            provider.GetRequiredService<IAuthorizationPolicyProvider>());
        var context = new DefaultHttpContext
        {
            RequestServices = provider,
            User = usuario
        };
        context.SetEndpoint(endpoint);

        await middleware.Invoke(context);
        return context.Response.StatusCode;
    }

    private sealed class TestAuthorizationResultHandler : IAuthorizationMiddlewareResultHandler
    {
        public Task HandleAsync(
            RequestDelegate next,
            HttpContext context,
            AuthorizationPolicy policy,
            PolicyAuthorizationResult authorizeResult)
        {
            context.Response.StatusCode = authorizeResult.Succeeded
                ? StatusCodes.Status200OK
                : authorizeResult.Challenged
                    ? StatusCodes.Status401Unauthorized
                    : StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }
    }

    private sealed class Fixture : IAsyncDisposable
    {
        private readonly ScopeStub _scope = new();

        private Fixture(ApplicationDbContext db)
        {
            Db = db;
            var daRecepcion = new DARecepcion(db, _scope);
            var daComprobanteRecepcion = new DAComprobanteRecepcion(db, daRecepcion);
            Controller = new ComprobanteProveedorBackController(new DAComprobanteProveedor(db, _scope), db, _scope);
            Autenticar("ANALISTA_CXP");
            ComprobanteRecepcion = daComprobanteRecepcion;
        }

        public ApplicationDbContext Db { get; }
        public DAComprobanteRecepcion ComprobanteRecepcion { get; }
        public ComprobanteProveedorBackController Controller { get; }

        public static async Task<Fixture> CrearAsync(
            bool conComprobantePendiente = false,
            string resultadoValidacion = "PENDIENTE")
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase($"RecepcionCxp-{Guid.NewGuid():N}")
                .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                .Options;
            var fixture = new Fixture(new ApplicationDbContext(options));
            await fixture.SemillarAsync(conComprobantePendiente, resultadoValidacion);
            return fixture;
        }

        public void Autenticar(string rol)
        {
            var identity = new ClaimsIdentity(
                [
                    new Claim(ClaimTypes.NameIdentifier, UsuarioId.ToString()),
                    new Claim(ClaimTypes.Role, rol)
                ],
                "test");
            Controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
            };
        }

        public Task<ComprobanteRegistradoDto> RegistrarAsync(
            string serieNumero = "F001-00000001",
            int? usuarioId = UsuarioId)
        {
            return ComprobanteRecepcion.RegistrarComprobanteAsync(6, new RegistrarComprobanteDto
            {
                SerieNumero = serieNumero,
                RucProveedor = "20123456789",
                FechaEmision = HoraPeru.Hoy().ToString("yyyy-MM-dd"),
                TipoComprobanteCodigo = "01",
                Importe = 59m,
                Subtotal = 50m,
                Items = [new RegistrarComprobanteDto.ItemFacturadoDto
                {
                    Sku = "SKU-33",
                    Cantidad = 10m,
                    PrecioUnitario = 5m
                }]
            }, usuarioId);
        }

        private async Task SemillarAsync(bool conComprobantePendiente, string resultadoValidacion)
        {
            var proveedor = new Proveedor
            {
                ProveedorId = 2,
                Ruc = "20123456789",
                RazonSocial = "Proveedor de prueba",
                MonedaCodigo = "PEN"
            };
            var moneda = new Moneda
            {
                MonedaCodigo = "PEN",
                Nombre = "Sol",
                Simbolo = "S/",
                EsMonedaBase = true
            };
            var condicionPago = new CondicionPago
            {
                CondicionPagoId = 1,
                Codigo = "CONTADO",
                Nombre = "Contado",
                DiasCredito = 0,
                EsContado = true,
                PermiteCuotas = false,
                CantidadCuotas = 1
            };
            var unidad = new UnidadMedida
            {
                Id = 1,
                CodigoSunat = "NIU",
                Abreviatura = "UND",
                Nombre = "Unidad",
                Activo = true
            };
            var producto = new Producto
            {
                Id = 33,
                SKU = "SKU-33",
                Nombre = "Producto de prueba",
                TipoCatalogo = "MATERIAL",
                UnidadMedidaId = unidad.Id,
                UnidadMedida = unidad
            };
            var tipoComprobante = new TipoComprobante
            {
                TipoComprobanteCodigo = "01",
                Nombre = "Factura",
                CodigoSunat = "01",
                IncrementaDeuda = true
            };
            var orden = new OrdenCompra
            {
                Id = 6,
                Numero = "OC-2026-0001",
                ProveedorId = proveedor.ProveedorId,
                Proveedor = proveedor,
                CondicionPagoId = condicionPago.CondicionPagoId,
                CondicionPago = condicionPago,
                MonedaCodigo = "PEN",
                Moneda = moneda,
                FechaEmision = DateOnly.FromDateTime(DateTime.UtcNow.Date.AddDays(-1)),
                Estado = "EMITIDA"
            };
            var lineaOrden = new OrdenCompraDetalle
            {
                Id = 6,
                OrdenCompraId = orden.Id,
                OrdenCompra = orden,
                ProductoId = producto.Id,
                Producto = producto,
                NumeroLinea = 1,
                CantidadOrdenada = 10m,
                CantidadRecibida = 10m,
                PrecioUnitario = 5m,
                PorcentajeImpuesto = 18m,
                Subtotal = 50m,
                ImporteImpuesto = 9m,
                ImporteTotal = 59m,
                Estado = "RECIBIDA"
            };
            var sucursal = new Sucursal
            {
                Id = 2,
                Codigo = "CEDI-CENTRAL",
                Nombre = "CEDI Central",
                TipoSucursal = "CEDI",
                Direccion = "Av. Prueba 100",
                Ubigeo = "150101",
                Activo = true
            };
            var recepcion = new Recepcion
            {
                Id = 6,
                Numero = "REC-2026-000001",
                SucursalId = sucursal.Id,
                Sucursal = sucursal,
                OrdenCompraId = orden.Id,
                OrdenCompra = orden,
                ProveedorId = proveedor.ProveedorId,
                Proveedor = proveedor,
                Estado = EstadoRecepcion.EnProceso,
                EstadoGuia = EstadoGuia.Valida,
                SerieGuia = "T001",
                NumeroGuia = "00000001"
            };
            var detalleRecepcion = new RecepcionDetalle
            {
                Id = 6,
                RecepcionId = recepcion.Id,
                Recepcion = recepcion,
                NumeroLinea = 1,
                OrdenCompraDetalleId = lineaOrden.Id,
                OrdenCompraDetalle = lineaOrden,
                ProductoId = producto.Id,
                Producto = producto,
                CantidadOC = 10m,
                CantidadGuia = 10m,
                CantidadContada = 10m,
                CantidadAceptada = 10m,
                CantidadRechazada = 0m,
                PrecioUnitarioOC = 5m,
                EstadoConteo = EstadoConteo.Conforme
            };
            recepcion.Detalles.Add(detalleRecepcion);

            Db.AddRange(proveedor, moneda, condicionPago, unidad, producto, tipoComprobante, sucursal, orden, lineaOrden, recepcion);
            if (conComprobantePendiente)
            {
                var comprobante = CrearComprobante(proveedor, orden, recepcion, lineaOrden, detalleRecepcion);
                var control = new ControlComprobante
                {
                    Id = 1,
                    RecepcionId = recepcion.Id,
                    Recepcion = recepcion,
                    ComprobanteProveedor = comprobante,
                    Secuencia = 1,
                    ImporteFacturado = 59m,
                    Resultado = ResultadoComprobante.Pendiente
                };
                recepcion.ControlesComprobante.Add(control);
                Db.ControlComprobante.Add(control);
                Db.ComprobanteProveedor.Add(comprobante);
                Db.ValidacionDocumentaria.Add(new ValidacionDocumentaria
                {
                    ComprobanteProveedor = comprobante,
                    ComprobanteProveedorId = comprobante.ComprobanteProveedorId,
                    FechaValidacion = DateTimeOffset.UtcNow.AddDays(-1),
                    ExpedienteCompleto = true,
                    ProveedorValido = true,
                    ComprobanteValido = true,
                    ComprobanteDuplicado = false,
                    DocumentosCoincidentes = false,
                    ResultadoCodigo = resultadoValidacion,
                    ObservacionGeneral = "Pendiente de validación",
                    CreadoPorUsuarioId = UsuarioId,
                    Habilitado = true
                });
            }

            await Db.SaveChangesAsync();
        }

        private static ComprobanteProveedor CrearComprobante(
            Proveedor proveedor,
            OrdenCompra orden,
            Recepcion recepcion,
            OrdenCompraDetalle lineaOrden,
            RecepcionDetalle detalleRecepcion)
        {
            var comprobante = new ComprobanteProveedor
            {
                ComprobanteProveedorId = 1,
                ProveedorId = proveedor.ProveedorId,
                Proveedor = proveedor,
                TipoComprobanteCodigo = "01",
                Serie = "F001",
                Numero = "00000001",
                FechaEmision = HoraPeru.Hoy(),
                FechaRecepcionDocumento = DateTime.UtcNow,
                MonedaCodigo = "PEN",
                Subtotal = 50m,
                Impuesto = 9m,
                ImporteTotal = 59m,
                OrdenCompraId = orden.Id,
                OrdenCompra = orden,
                RecepcionId = recepcion.Id,
                Recepcion = recepcion,
                CreadoPorUsuarioId = UsuarioId
            };
            comprobante.Detalles.Add(new ComprobanteProveedorDetalle
            {
                ComprobanteProveedor = comprobante,
                NumeroLinea = 1,
                ProductoId = detalleRecepcion.ProductoId,
                Producto = detalleRecepcion.Producto,
                OrdenCompraDetalleId = lineaOrden.Id,
                OrdenCompraDetalle = lineaOrden,
                RecepcionDetalleId = detalleRecepcion.Id,
                RecepcionDetalle = detalleRecepcion,
                CodigoProductoProveedor = detalleRecepcion.Producto.SKU,
                Descripcion = detalleRecepcion.Producto.Nombre,
                Cantidad = 10m,
                PrecioUnitario = 5m,
                Subtotal = 50m,
                PorcentajeImpuesto = 18m,
                ImporteImpuesto = 9m,
                ImporteTotal = 59m
            });
            return comprobante;
        }

        public ValueTask DisposeAsync() => Db.DisposeAsync();
    }

    private sealed class ScopeStub : ISucursalScopeService
    {
        public Task<AlcanceTerritorialUsuario> ObtenerAlcanceActualAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new AlcanceTerritorialUsuario(UsuarioId, true, true, true, true, null, [], new HashSet<int>(), new HashSet<int>()));

        public Task<IReadOnlyList<SucursalAutorizadaItem>> ObtenerSucursalesPermitidasAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SucursalAutorizadaItem>>([]);

        public Task<bool> PuedeConsultarSucursalAsync(int sucursalId, CancellationToken cancellationToken = default) => Task.FromResult(true);
        public Task<bool> PuedeOperarSucursalAsync(int sucursalId, CancellationToken cancellationToken = default) => Task.FromResult(true);
        public Task ValidarConsultaSucursalAsync(int sucursalId, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task ValidarOperacionSucursalAsync(int sucursalId, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task ValidarConsultaAlmacenAsync(int almacenId, int? sucursalIdEsperada = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task ValidarOperacionAlmacenAsync(int almacenId, int? sucursalIdEsperada = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public IQueryable<Sucursal> AplicarFiltroConsultaSucursales(IQueryable<Sucursal> query, AlcanceTerritorialUsuario alcance) => query;
        public IQueryable<Almacen> AplicarFiltroConsultaAlmacenes(IQueryable<Almacen> query, AlcanceTerritorialUsuario alcance) => query;
    }

    private sealed class SqliteTestDbContext : ApplicationDbContext
    {
        public SqliteTestDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            {
                var props = entityType.ClrType.GetProperties()
                    .Where(p => p.PropertyType == typeof(DateTimeOffset) || p.PropertyType == typeof(DateTimeOffset?));
                foreach (var prop in props)
                {
                    modelBuilder.Entity(entityType.Name).Property(prop.Name).HasConversion(new DateTimeOffsetToBinaryConverter());
                }
            }
        }
    }
}

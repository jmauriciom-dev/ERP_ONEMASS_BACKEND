using System.Reflection;
using System.Security.Claims;
using ERP_ONEMASS_BACKEND.Controllers.Maestros;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Pagos;
using ERP_ONEMASS_BACKEND.Models.DTOs.Maestros;
using ERP_ONEMASS_BACKEND.Models.DTOs.Pagos;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Pagos;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Xunit;

namespace ERP_ONEMASS_BACKEND.Tests;

public sealed class CuentaBancariaMaintenanceTests
{
    private const int UsuarioId = 42;

    [Fact]
    public async Task CrearCuentaPENValidaAuditaYEnmascaraNumeroYCCI()
    {
        await using var f = await Fixture.CrearAsync();

        var result = await f.Controller.Crear(f.Dto(), CancellationToken.None);

        var created = Assert.IsType<CreatedAtActionResult>(result);
        var response = Assert.IsType<CuentaBancariaDto>(created.Value);
        var account = await f.Db.CuentaBancaria.SingleAsync();
        Assert.Equal(nameof(CuentaBancariaApiController.ObtenerPorId), created.ActionName);
        Assert.Equal(7, account.EntidadBancariaId);
        Assert.Equal("PEN", account.MonedaCodigo);
        Assert.Equal("1234567890123456", account.NumeroCuenta);
        Assert.Equal("12345678901234567890", account.CodigoCuentaInterbancario);
        Assert.Equal(UsuarioId, account.CreadoPorUsuarioId);
        Assert.True(account.Habilitado);
        Assert.Equal("***3456", response.NumeroCuentaEnmascarado);
        Assert.Equal("***7890", response.CciEnmascarado);
        Assert.DoesNotContain("NumeroCuenta", typeof(CuentaBancariaDto).GetProperties().Select(p => p.Name));
    }

    [Fact]
    public async Task BancoInexistenteDevuelve404()
    {
        await using var f = await Fixture.CrearAsync();
        var result = await f.Controller.Crear(f.Dto(entidadBancariaId: 99), CancellationToken.None);
        Assert.IsType<NotFoundObjectResult>(result);
        Assert.Empty(await f.Db.CuentaBancaria.ToListAsync());
    }

    [Fact]
    public async Task MonedaInexistenteDevuelve404()
    {
        await using var f = await Fixture.CrearAsync();
        var result = await f.Controller.Crear(f.Dto(monedaCodigo: "USD"), CancellationToken.None);
        Assert.IsType<NotFoundObjectResult>(result);
    }

    [Fact]
    public async Task BancoOMonedaInactivosDevuelven422()
    {
        await using var f = await Fixture.CrearAsync(bancoHabilitado: false);
        Assert.IsType<UnprocessableEntityObjectResult>(await f.Controller.Crear(f.Dto(), CancellationToken.None));

        await using var f2 = await Fixture.CrearAsync(monedaHabilitada: false);
        Assert.IsType<UnprocessableEntityObjectResult>(await f2.Controller.Crear(f2.Dto(), CancellationToken.None));
    }

    [Fact]
    public async Task RechazaCuentaDuplicada()
    {
        await using var f = await Fixture.CrearAsync(cuentaExistente: true);
        var result = await f.Controller.Crear(f.Dto(cci: null), CancellationToken.None);
        Assert.IsType<ConflictObjectResult>(result);
        Assert.Single(await f.Db.CuentaBancaria.ToListAsync());
    }

    [Fact]
    public async Task RechazaCciDuplicado()
    {
        await using var f = await Fixture.CrearAsync(cuentaExistente: true);
        var result = await f.Controller.Crear(f.Dto(numero: "TEST-ACCOUNT-2"), CancellationToken.None);
        Assert.IsType<ConflictObjectResult>(result);
        Assert.Single(await f.Db.CuentaBancaria.ToListAsync());
    }

    [Fact]
    public async Task RechazaSaldoNegativoNoExpuestoYLimiteNegativo()
    {
        await using var f = await Fixture.CrearAsync();
        Assert.DoesNotContain("SaldoDisponible", typeof(CuentaBancariaCrearDto).GetProperties().Select(p => p.Name));
        var result = await f.Controller.Crear(f.Dto(limite: -0.01m), CancellationToken.None);
        Assert.IsType<BadRequestObjectResult>(result);
        Assert.Empty(await f.Db.CuentaBancaria.ToListAsync());
    }

    [Fact]
    public async Task RegistraAuditoriaDesdeClaimYNoRecibeUsuarioDesdeCliente()
    {
        await using var f = await Fixture.CrearAsync();
        Assert.DoesNotContain("UsuarioId", typeof(CuentaBancariaCrearDto).GetProperties().Select(p => p.Name));
        f.Autenticar(UsuarioId);
        await f.Controller.Crear(f.Dto(), CancellationToken.None);
        var account = await f.Db.CuentaBancaria.SingleAsync();
        Assert.Equal(UsuarioId, account.CreadoPorUsuarioId);
        Assert.NotEqual(default, account.FechaCreacion);
        Assert.Null(account.ModificadoPorUsuarioId);
    }

    [Fact]
    public async Task ObtenerPorIdDevuelveCuentaEnmascarada()
    {
        await using var f = await Fixture.CrearAsync(cuentaExistente: true);
        var result = Assert.IsType<OkObjectResult>(await f.Controller.ObtenerPorId(1, CancellationToken.None));
        var response = Assert.IsType<CuentaBancariaDto>(result.Value);
        Assert.Equal("***3456", response.NumeroCuentaEnmascarado);
        Assert.Equal("***7890", response.CciEnmascarado);
    }

    [Fact]
    public async Task ListarIncluyeDeshabilitadasSinExponerNumeros()
    {
        await using var f = await Fixture.CrearAsync(cuentaExistente: true);
        var account = await f.Db.CuentaBancaria.SingleAsync();
        account.Habilitado = false;
        await f.Db.SaveChangesAsync();

        var result = Assert.IsType<OkObjectResult>(await f.Controller.Listar(CancellationToken.None));
        var response = Assert.IsType<List<CuentaBancariaDto>>(result.Value);
        Assert.Single(response);
        Assert.False(response[0].Habilitado);
        Assert.Equal("***3456", response[0].NumeroCuentaEnmascarado);
    }

    [Fact]
    public async Task EditarSoloActualizaMaestrosYAuditaSinSaldoOperativo()
    {
        await using var f = await Fixture.CrearAsync(cuentaExistente: true);
        var original = await f.Db.CuentaBancaria.SingleAsync();
        var result = await f.Controller.Actualizar(1, new CuentaBancariaEditarDto
        {
            EntidadBancariaId = 7,
            MonedaCodigo = "PEN",
            NumeroCuenta = "UPDATED-1234",
            CodigoCuentaInterbancario = null,
            Titular = "Titular Académico Editado",
            TipoCuentaCodigo = "AHORROS",
            LimiteOperacion = 200,
            PermitePagos = false,
            RowVersion = Convert.ToBase64String(original.RowVersion)
        }, CancellationToken.None);
        var response = Assert.IsType<CuentaBancariaDto>(Assert.IsType<OkObjectResult>(result).Value);
        var updated = await f.Db.CuentaBancaria.SingleAsync();
        Assert.Equal("UPDATED-1234", updated.NumeroCuenta);
        Assert.Equal("AHORROS", updated.TipoCuentaCodigo);
        Assert.Equal(200m, updated.LimiteOperacion);
        Assert.False(updated.PermitePagos);
        Assert.Equal(UsuarioId, updated.ModificadoPorUsuarioId);
        Assert.NotNull(updated.FechaModificacion);
        Assert.DoesNotContain("SaldoDisponible", typeof(CuentaBancariaEditarDto).GetProperties().Select(p => p.Name));
        Assert.Equal("***1234", response.NumeroCuentaEnmascarado);
    }

    [Fact]
    public async Task CambiarEstadoExigeRowVersionYRegistraAuditoria()
    {
        await using var f = await Fixture.CrearAsync(cuentaExistente: true);
        var account = await f.Db.CuentaBancaria.SingleAsync();
        var result = Assert.IsType<OkObjectResult>(await f.Controller.CambiarEstado(1,
            new CuentaBancariaEstadoDto { Habilitado = false, RowVersion = Convert.ToBase64String(account.RowVersion) },
            CancellationToken.None));
        var response = Assert.IsType<CuentaBancariaDto>(result.Value);
        Assert.False(response.Habilitado);
        Assert.Equal(UsuarioId, (await f.Db.CuentaBancaria.SingleAsync()).ModificadoPorUsuarioId);
    }

    [Fact]
    public async Task RowVersionObligatoriaYObsoletaDevuelven409()
    {
        await using var f = await Fixture.CrearAsync(cuentaExistente: true);
        var account = await f.Db.CuentaBancaria.SingleAsync();
        var missing = await f.Controller.CambiarEstado(1, new CuentaBancariaEstadoDto { Habilitado = false }, CancellationToken.None);
        var stale = await f.Controller.CambiarEstado(1, new CuentaBancariaEstadoDto
        {
            Habilitado = false,
            RowVersion = Convert.ToBase64String([9, 9, 9, 9, 9, 9, 9, 9])
        }, CancellationToken.None);
        Assert.IsType<BadRequestObjectResult>(missing);
        Assert.IsType<ConflictObjectResult>(stale);
        Assert.True(account.Habilitado);
    }

    [Fact]
    public async Task RolesFinancierosYAccesoGeneralAutorizadosSinAccesoAnonimo()
    {
        var anonimo = new ClaimsPrincipal(new ClaimsIdentity());
        var sinRol = Usuario("OPERADOR_RECEPCION");
        var ejecutor = Usuario("EJECUTOR_TESORERIA");
        var gestor = Usuario("GESTOR_MAESTROS");
        var pruebas = Usuario(RolesErp.AccesoGeneralPruebas);
        Assert.Equal(StatusCodes.Status401Unauthorized, await AutorizarAsync(nameof(CuentaBancariaApiController.Crear), anonimo));
        Assert.Equal(StatusCodes.Status403Forbidden, await AutorizarAsync(nameof(CuentaBancariaApiController.Crear), sinRol));
        Assert.Equal(StatusCodes.Status403Forbidden, await AutorizarAsync(nameof(CuentaBancariaApiController.Crear), ejecutor));
        Assert.Equal(StatusCodes.Status200OK, await AutorizarAsync(nameof(CuentaBancariaApiController.Crear), gestor));
        Assert.Equal(StatusCodes.Status200OK, await AutorizarAsync(nameof(CuentaBancariaApiController.Crear), pruebas));
        Assert.False(AccesoModulosApi.Permitido("/api/cuentas-bancarias", "POST", sinRol));
        Assert.True(AccesoModulosApi.Permitido("/api/cuentas-bancarias", "POST", gestor));
        Assert.True(AccesoModulosApi.Permitido("/api/cuentas-bancarias", "POST", pruebas, entornoPruebas: true));
    }

    [Fact]
    public async Task CuentaPENConLimiteSuficientePuedeGenerarOrdenDePago()
    {
        await using var f = await Fixture.CrearAsync(cuentaExistente: true);
        var db = f.Db;
        db.ProgramacionPago.Add(new ProgramacionPago
        {
            ProgramacionPagoId = 1,
            Codigo = "PRG-TEST-1",
            MonedaCodigo = "PEN",
            ImporteTotal = 59m,
            Estado = EstadoProgramacionPago.Autorizada,
            RowVersion = Array.Empty<byte>()
        });
        await db.SaveChangesAsync();
        var da = new DAOrdenPago(db, NullLogger<DAOrdenPago>.Instance);

        var generated = await da.GenerarAsync(1, 1, new GenerarOrdenPagoDto { CuentaBancariaOrigenId = 1, RowVersion = string.Empty });

        Assert.Equal("CREADO", generated.TipoResultado);
        Assert.Equal(59m, generated.Importe);
        Assert.Equal("PEN", generated.MonedaCodigo);
        Assert.Equal(EstadoOrdenPago.Generada.ToString(), generated.Estado);
    }

    [Fact]
    public async Task OrdenPagoRechazaLimiteInsuficienteOBancoInactivo()
    {
        await using var f = await Fixture.CrearAsync(cuentaExistente: true, limiteExistente: 58m);
        f.Db.ProgramacionPago.Add(new ProgramacionPago
        {
            ProgramacionPagoId = 1, Codigo = "PRG-TEST-1", MonedaCodigo = "PEN",
            ImporteTotal = 59m, Estado = EstadoProgramacionPago.Autorizada, RowVersion = Array.Empty<byte>()
        });
        await f.Db.SaveChangesAsync();
        var da = new DAOrdenPago(f.Db, NullLogger<DAOrdenPago>.Instance);
        await Assert.ThrowsAsync<OrdenPagoException>(() => da.GenerarAsync(1, 1, new GenerarOrdenPagoDto { CuentaBancariaOrigenId = 1, RowVersion = string.Empty }));
        Assert.Empty(await f.Db.OrdenPago.ToListAsync());

        var bank = await f.Db.EntidadBancaria.SingleAsync();
        bank.Habilitado = false;
        await f.Db.SaveChangesAsync();
        var account = await f.Db.CuentaBancaria.SingleAsync();
        account.LimiteOperacion = 59m;
        await f.Db.SaveChangesAsync();
        await Assert.ThrowsAsync<OrdenPagoException>(() => da.GenerarAsync(1, 1, new GenerarOrdenPagoDto { CuentaBancariaOrigenId = 1, RowVersion = string.Empty }));
        Assert.Empty(await f.Db.OrdenPago.ToListAsync());
    }

    [Fact]
    public async Task ValidacionesFormatoYTipoCuentaSonEstrictas()
    {
        await using var f = await Fixture.CrearAsync();
        Assert.IsType<BadRequestObjectResult>(await f.Controller.Crear(f.Dto(numero: "??"), CancellationToken.None));
        Assert.IsType<BadRequestObjectResult>(await f.Controller.Crear(f.Dto(cci: "123"), CancellationToken.None));
        Assert.IsType<BadRequestObjectResult>(await f.Controller.Crear(f.Dto(tipo: "CORRIENTE_AHORROS"), CancellationToken.None));
    }

    [Fact]
    public void LimiteOperacion59EsValidoEnCreacionYEdicion()
    {
        Assert.True(ValidarLimite(new CuentaBancariaCrearDto(), 59.00m));
        Assert.True(ValidarLimite(new CuentaBancariaEditarDto(), 59.00m));
    }

    [Fact]
    public void LimiteOperacionCeroEsValidoEnCreacionYEdicion()
    {
        Assert.True(ValidarLimite(new CuentaBancariaCrearDto(), 0.00m));
        Assert.True(ValidarLimite(new CuentaBancariaEditarDto(), 0.00m));
    }

    [Fact]
    public void LimiteOperacionNegativoEsInvalidoEnCreacionYEdicion()
    {
        Assert.False(ValidarLimite(new CuentaBancariaCrearDto(), -0.01m));
        Assert.False(ValidarLimite(new CuentaBancariaEditarDto(), -0.01m));
    }

    [Fact]
    public void LimiteOperacionMaximoSeValidaSinArgumentException()
    {
        var maximo = decimal.Parse("9999999999999999.99", CultureInfo.InvariantCulture);
        Assert.True(ValidarLimite(new CuentaBancariaCrearDto(), maximo));
        Assert.True(ValidarLimite(new CuentaBancariaEditarDto(), maximo));
    }

    [Fact]
    public void LimiteOperacionSuperiorAlMaximoEsInvalido()
    {
        var superior = decimal.Parse("10000000000000000.00", CultureInfo.InvariantCulture);
        Assert.False(ValidarLimite(new CuentaBancariaCrearDto(), superior));
        Assert.False(ValidarLimite(new CuentaBancariaEditarDto(), superior));
    }

    private static bool ValidarLimite(object dto, decimal value)
    {
        var context = new ValidationContext(dto) { MemberName = nameof(CuentaBancariaCrearDto.LimiteOperacion) };
        return Validator.TryValidateProperty(value, context, []);
    }

    private static ClaimsPrincipal Usuario(string rol) => new(new ClaimsIdentity(
        [new Claim(ClaimTypes.NameIdentifier, UsuarioId.ToString()), new Claim(ClaimTypes.Role, rol)], "test"));

    private static async Task<int> AutorizarAsync(string actionName, ClaimsPrincipal user)
    {
        var method = typeof(CuentaBancariaApiController).GetMethod(actionName)!;
        var authorize = method.GetCustomAttribute<AuthorizeAttribute>()!;
        var endpoint = new Endpoint(_ => Task.CompletedTask, new EndpointMetadataCollection(authorize), actionName);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAuthorization();
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, TestAuthorizationResultHandler>();
        using var provider = services.BuildServiceProvider();
        var middleware = new AuthorizationMiddleware(_ => Task.CompletedTask,
            provider.GetRequiredService<IAuthorizationPolicyProvider>());
        var context = new DefaultHttpContext { RequestServices = provider, User = user };
        context.SetEndpoint(endpoint);
        await middleware.Invoke(context);
        return context.Response.StatusCode;
    }

    private sealed class TestAuthorizationResultHandler : IAuthorizationMiddlewareResultHandler
    {
        public Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy, PolicyAuthorizationResult result)
        {
            context.Response.StatusCode = result.Succeeded ? StatusCodes.Status200OK
                : result.Challenged ? StatusCodes.Status401Unauthorized : StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }
    }

    private sealed class Fixture : IAsyncDisposable
    {
        private Fixture(ApplicationDbContext db)
        {
            Db = db;
            Controller = new CuentaBancariaApiController(new DACuentaBancaria(db), NullLogger<CuentaBancariaApiController>.Instance);
            Autenticar(UsuarioId);
        }

        public ApplicationDbContext Db { get; }
        public CuentaBancariaApiController Controller { get; }

        public static async Task<Fixture> CrearAsync(bool bancoHabilitado = true, bool monedaHabilitada = true,
            bool cuentaExistente = false, decimal limiteExistente = 100m)
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase($"CuentaBancaria-{Guid.NewGuid():N}")
                .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                .Options;
            var fixture = new Fixture(new ApplicationDbContext(options));
            var bank = new EntidadBancaria { EntidadBancariaId = 7, Codigo = "TEST", Nombre = "Banco Académico", Habilitado = bancoHabilitado };
            var currency = new Moneda { MonedaCodigo = "PEN", Nombre = "Sol Peruano", Simbolo = "S/", EsMonedaBase = true, Habilitada = monedaHabilitada };
            fixture.Db.AddRange(bank, currency);
            if (cuentaExistente)
            {
                fixture.Db.CuentaBancaria.Add(new CuentaBancaria
                {
                    CuentaBancariaId = 1,
                    EntidadBancariaId = bank.EntidadBancariaId,
                    EntidadBancaria = bank,
                    MonedaCodigo = currency.MonedaCodigo,
                    Moneda = currency,
                    NumeroCuenta = "1234567890123456",
                    CodigoCuentaInterbancario = "12345678901234567890",
                    Titular = "Titular Académico",
                    TipoCuentaCodigo = "CORRIENTE",
                    LimiteOperacion = limiteExistente,
                    PermitePagos = true,
                    Habilitado = true,
                    RowVersion = [1, 2, 3, 4, 5, 6, 7, 8]
                });
            }
            await fixture.Db.SaveChangesAsync();
            return fixture;
        }

        public CuentaBancariaCrearDto Dto(int entidadBancariaId = 7, string monedaCodigo = "PEN",
            string numero = "1234567890123456", string? cci = "12345678901234567890", decimal limite = 100m,
            string tipo = "CORRIENTE") => new()
        {
            EntidadBancariaId = entidadBancariaId,
            MonedaCodigo = monedaCodigo,
            NumeroCuenta = numero,
            CodigoCuentaInterbancario = cci,
            Titular = "Titular Académico",
            TipoCuentaCodigo = tipo,
            LimiteOperacion = limite,
            PermitePagos = true
        };

        public void Autenticar(int usuarioId) => Controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                    [new Claim(ClaimTypes.NameIdentifier, usuarioId.ToString()), new Claim(ClaimTypes.Role, RolesErp.AccesoGeneralPruebas)], "test"))
            }
        };

        public ValueTask DisposeAsync() => Db.DisposeAsync();
    }
}

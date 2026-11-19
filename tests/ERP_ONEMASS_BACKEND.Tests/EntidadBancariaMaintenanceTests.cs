using System.Reflection;
using System.Security.Claims;
using ERP_ONEMASS_BACKEND.Controllers.Maestros;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros;
using ERP_ONEMASS_BACKEND.Models.DTOs.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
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
using Xunit;

namespace ERP_ONEMASS_BACKEND.Tests;

public sealed class EntidadBancariaMaintenanceTests
{
    private const int UsuarioId = 42;

    [Fact]
    public async Task CrearEntidadValidaYRegistraAuditoria()
    {
        await using var f = await Fixture.CrearAsync();
        var result = await f.Controller.Crear(f.Dto(), CancellationToken.None);
        var created = Assert.IsType<CreatedAtActionResult>(result);
        var dto = Assert.IsType<EntidadBancariaDto>(created.Value);
        var entity = await f.Db.EntidadBancaria.SingleAsync();
        Assert.Equal(nameof(EntidadBancariaApiController.ObtenerPorId), created.ActionName);
        Assert.Equal(UsuarioId, entity.CreadoPorUsuarioId);
        Assert.NotEqual(default, entity.FechaCreacion);
        Assert.True(entity.Habilitado);
        Assert.Equal(entity.EntidadBancariaId, dto.EntidadBancariaId);
        Assert.Null(dto.CodigoSbs);
    }

    [Fact]
    public async Task NormalizaCodigoNombreYCodigoSbs()
    {
        await using var f = await Fixture.CrearAsync();
        await f.Controller.Crear(f.Dto(codigo: "  banco-test ", nombre: "  Banco   Académico de Pruebas ", codigoSbs: " sbs-01 "), CancellationToken.None);
        var entity = await f.Db.EntidadBancaria.SingleAsync();
        Assert.Equal("BANCO-TEST", entity.Codigo);
        Assert.Equal("BANCO ACADÉMICO DE PRUEBAS", entity.Nombre);
        Assert.Equal("SBS-01", entity.CodigoSbs);
    }

    [Fact]
    public async Task RechazaCodigoDuplicadoNormalizado()
    {
        await using var f = await Fixture.CrearAsync(conEntidad: true);
        var result = await f.Controller.Crear(f.Dto(codigo: " test-bank ", nombre: "OTRO BANCO"), CancellationToken.None);
        Assert.IsType<ConflictObjectResult>(result);
        Assert.Single(await f.Db.EntidadBancaria.ToListAsync());
    }

    [Fact]
    public async Task RechazaNombreDuplicadoNormalizado()
    {
        await using var f = await Fixture.CrearAsync(conEntidad: true);
        var result = await f.Controller.Crear(f.Dto(codigo: "OTRO", nombre: "  entidad   académica "), CancellationToken.None);
        Assert.IsType<ConflictObjectResult>(result);
    }

    [Fact]
    public async Task RechazaCodigoSbsDuplicadoNormalizado()
    {
        await using var f = await Fixture.CrearAsync(conEntidad: true);
        var result = await f.Controller.Crear(f.Dto(codigo: "OTRO", nombre: "OTRO BANCO", codigoSbs: " sbs-01 "), CancellationToken.None);
        Assert.IsType<ConflictObjectResult>(result);
    }

    [Fact]
    public async Task ObtenerPorIdDevuelve404OCuenta()
    {
        await using var f = await Fixture.CrearAsync(conEntidad: true);
        Assert.IsType<NotFoundObjectResult>(await f.Controller.ObtenerPorId(9, CancellationToken.None));
        var ok = Assert.IsType<OkObjectResult>(await f.Controller.ObtenerPorId(1, CancellationToken.None));
        Assert.Equal(1, Assert.IsType<EntidadBancariaDto>(ok.Value).EntidadBancariaId);
    }

    [Fact]
    public async Task ListarIncluyeEntidadesHabilitadasYDeshabilitadas()
    {
        await using var f = await Fixture.CrearAsync(conEntidad: true);
        var second = new EntidadBancaria
        {
            EntidadBancariaId = 2, Codigo = "INACTIVA", Nombre = "ENTIDAD INACTIVA",
            Habilitado = false, RowVersion = [1, 2, 3, 4, 5, 6, 7, 9]
        };
        f.Db.EntidadBancaria.Add(second);
        await f.Db.SaveChangesAsync();
        var ok = Assert.IsType<OkObjectResult>(await f.Controller.Listar(CancellationToken.None));
        Assert.Equal(2, Assert.IsType<List<EntidadBancariaDto>>(ok.Value).Count);
    }

    [Fact]
    public async Task EditarNormalizaYRegistraModificacion()
    {
        await using var f = await Fixture.CrearAsync(conEntidad: true);
        var original = await f.Db.EntidadBancaria.SingleAsync();
        var result = await f.Controller.Actualizar(1, f.EditarDto(original.RowVersion, codigo: "nuevo", nombre: "  Nuevo   Nombre "), CancellationToken.None);
        var dto = Assert.IsType<EntidadBancariaDto>(Assert.IsType<OkObjectResult>(result).Value);
        var updated = await f.Db.EntidadBancaria.SingleAsync();
        Assert.Equal("NUEVO", updated.Codigo);
        Assert.Equal("NUEVO NOMBRE", updated.Nombre);
        Assert.Equal(UsuarioId, updated.ModificadoPorUsuarioId);
        Assert.NotNull(updated.FechaModificacion);
        Assert.Equal(updated.Codigo, dto.Codigo);
    }

    [Fact]
    public async Task CambiarEstadoHabilitaYDeshabilita()
    {
        await using var f = await Fixture.CrearAsync(conEntidad: true);
        var entity = await f.Db.EntidadBancaria.SingleAsync();
        var result = await f.Controller.CambiarEstado(1, new EntidadBancariaEstadoDto
        {
            Habilitado = false, RowVersion = Convert.ToBase64String(entity.RowVersion)
        }, CancellationToken.None);
        var dto = Assert.IsType<EntidadBancariaDto>(Assert.IsType<OkObjectResult>(result).Value);
        Assert.False(dto.Habilitado);
        Assert.Equal(UsuarioId, (await f.Db.EntidadBancaria.SingleAsync()).ModificadoPorUsuarioId);
    }

    [Fact]
    public async Task BloqueaDesactivacionConCuentaActivaQuePermitePagos()
    {
        await using var f = await Fixture.CrearAsync(conCuentaActiva: true);
        var entity = await f.Db.EntidadBancaria.SingleAsync();
        var result = await f.Controller.CambiarEstado(1, new EntidadBancariaEstadoDto
        {
            Habilitado = false, RowVersion = Convert.ToBase64String(entity.RowVersion)
        }, CancellationToken.None);
        Assert.IsType<ConflictObjectResult>(result);
        Assert.True((await f.Db.EntidadBancaria.SingleAsync()).Habilitado);
    }

    [Fact]
    public async Task PermiteDesactivarSiNoHayCuentaActivaConPagos()
    {
        await using var f = await Fixture.CrearAsync(conCuentaActiva: true);
        var account = await f.Db.CuentaBancaria.SingleAsync();
        account.PermitePagos = false;
        await f.Db.SaveChangesAsync();
        var entity = await f.Db.EntidadBancaria.SingleAsync();
        var result = await f.Controller.CambiarEstado(1, new EntidadBancariaEstadoDto
        {
            Habilitado = false, RowVersion = Convert.ToBase64String(entity.RowVersion)
        }, CancellationToken.None);
        Assert.False(Assert.IsType<EntidadBancariaDto>(Assert.IsType<OkObjectResult>(result).Value).Habilitado);
    }

    [Fact]
    public async Task UsuarioIdSoloSeObtieneDelClaimYNoDelDto()
    {
        await using var f = await Fixture.CrearAsync();
        Assert.DoesNotContain("UsuarioId", typeof(EntidadBancariaCrearDto).GetProperties().Select(p => p.Name));
        f.Autenticar(77);
        await f.Controller.Crear(f.Dto(), CancellationToken.None);
        Assert.Equal(77, (await f.Db.EntidadBancaria.SingleAsync()).CreadoPorUsuarioId);
    }

    [Fact]
    public async Task RowVersionObligatoriaYObsoletaDevuelvenErroresEsperados()
    {
        await using var f = await Fixture.CrearAsync(conEntidad: true);
        var missing = await f.Controller.CambiarEstado(1, new EntidadBancariaEstadoDto { Habilitado = false }, CancellationToken.None);
        var stale = await f.Controller.CambiarEstado(1, new EntidadBancariaEstadoDto
        {
            Habilitado = false, RowVersion = Convert.ToBase64String([9, 9, 9, 9, 9, 9, 9, 9])
        }, CancellationToken.None);
        Assert.IsType<BadRequestObjectResult>(missing);
        Assert.IsType<ConflictObjectResult>(stale);
        Assert.True((await f.Db.EntidadBancaria.SingleAsync()).Habilitado);
    }

    [Fact]
    public async Task UsuarioSinRolRecibe403YNoHayAccesoAnonimo()
    {
        var anonimo = new ClaimsPrincipal(new ClaimsIdentity());
        var noPermitido = Usuario("EJECUTOR_TESORERIA");
        var gestor = Usuario("GESTOR_MAESTROS");
        Assert.Equal(StatusCodes.Status401Unauthorized, await AutorizarAsync(nameof(EntidadBancariaApiController.Crear), anonimo));
        Assert.Equal(StatusCodes.Status403Forbidden, await AutorizarAsync(nameof(EntidadBancariaApiController.Crear), noPermitido));
        Assert.Equal(StatusCodes.Status200OK, await AutorizarAsync(nameof(EntidadBancariaApiController.Crear), gestor));
        Assert.False(AccesoModulosApi.Permitido("/api/entidades-bancarias", "POST", noPermitido));
        Assert.True(AccesoModulosApi.Permitido("/api/entidades-bancarias", "POST", gestor));
    }

    [Fact]
    public async Task AccesoGeneralPruebasPuedeCrear()
    {
        await using var f = await Fixture.CrearAsync();
        var pruebas = Usuario(RolesErp.AccesoGeneralPruebas);
        Assert.Equal(StatusCodes.Status200OK, await AutorizarAsync(nameof(EntidadBancariaApiController.Crear), pruebas));
        Assert.True(AccesoModulosApi.Permitido("/api/entidades-bancarias", "POST", pruebas, entornoPruebas: true));
        Assert.IsType<CreatedAtActionResult>(await f.Controller.Crear(f.Dto(), CancellationToken.None));
    }

    [Fact]
    public async Task EntidadHabilitadaPuedeRespaldarCuentaBancariaPEN()
    {
        await using var f = await Fixture.CrearAsync();
        await f.Controller.Crear(f.Dto(), CancellationToken.None);
        var moneda = new Moneda { MonedaCodigo = "PEN", Nombre = "Sol", Simbolo = "S/", Habilitada = true };
        f.Db.Moneda.Add(moneda);
        await f.Db.SaveChangesAsync();
        var bank = await f.Db.EntidadBancaria.SingleAsync();
        var accountDa = new DACuentaBancaria(f.Db);
        var account = await accountDa.CrearAsync(new CuentaBancariaCrearDto
        {
            EntidadBancariaId = bank.EntidadBancariaId,
            MonedaCodigo = "PEN",
            NumeroCuenta = "ACADEMICA-0001",
            Titular = "Cuenta de Prueba",
            TipoCuentaCodigo = "CORRIENTE",
            LimiteOperacion = 59m,
            PermitePagos = true
        }, UsuarioId);
        Assert.Equal(bank.EntidadBancariaId, account.EntidadBancariaId);
        Assert.Equal("PEN", account.MonedaCodigo);
        Assert.True(account.Habilitado);
    }

    [Fact]
    public async Task EntidadNoPuedeEliminarseFisicamenteDesdeContrato()
    {
        Assert.DoesNotContain(typeof(EntidadBancariaApiController).GetMethods(BindingFlags.Instance | BindingFlags.Public),
            method => method.GetCustomAttribute<HttpDeleteAttribute>() is not null);
    }

    [Fact]
    public async Task CamposDeAuditoriaEstadoYRowVersionNoSonAceptadosEnCreacion()
    {
        await using var f = await Fixture.CrearAsync();
        var props = typeof(EntidadBancariaCrearDto).GetProperties().Select(p => p.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain("Habilitado", props);
        Assert.DoesNotContain("Activo", props);
        Assert.DoesNotContain("RowVersion", props);
        Assert.DoesNotContain("CreadoPorUsuarioId", props);
        Assert.DoesNotContain("FechaCreacion", props);
        Assert.IsType<CreatedAtActionResult>(await f.Controller.Crear(f.Dto(), CancellationToken.None));
    }

    [Fact]
    public async Task ValidaCodigoNombreYLongitudes()
    {
        await using var f = await Fixture.CrearAsync();
        Assert.IsType<BadRequestObjectResult>(await f.Controller.Crear(f.Dto(codigo: "MAL CODIGO"), CancellationToken.None));
        Assert.IsType<BadRequestObjectResult>(await f.Controller.Crear(f.Dto(nombre: "   "), CancellationToken.None));
        Assert.IsType<BadRequestObjectResult>(await f.Controller.Crear(f.Dto(codigoSbs: new string('S', 21)), CancellationToken.None));
    }

    private static ClaimsPrincipal Usuario(string rol) => new(new ClaimsIdentity(
        [new Claim(ClaimTypes.NameIdentifier, UsuarioId.ToString()), new Claim(ClaimTypes.Role, rol)], "test"));

    private static async Task<int> AutorizarAsync(string actionName, ClaimsPrincipal user)
    {
        var authorize = typeof(EntidadBancariaApiController).GetMethod(actionName)!.GetCustomAttribute<AuthorizeAttribute>()!;
        var endpoint = new Endpoint(_ => Task.CompletedTask, new EndpointMetadataCollection(authorize), actionName);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAuthorization();
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, TestAuthorizationResultHandler>();
        using var provider = services.BuildServiceProvider();
        var middleware = new AuthorizationMiddleware(_ => Task.CompletedTask, provider.GetRequiredService<IAuthorizationPolicyProvider>());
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
            Controller = new EntidadBancariaApiController(new DAEntidadBancaria(db), NullLogger<EntidadBancariaApiController>.Instance);
            Autenticar(UsuarioId);
        }

        public ApplicationDbContext Db { get; }
        public EntidadBancariaApiController Controller { get; }

        public static async Task<Fixture> CrearAsync(bool conEntidad = false, bool conCuentaActiva = false)
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase($"EntidadBancaria-{Guid.NewGuid():N}")
                .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                .Options;
            var fixture = new Fixture(new ApplicationDbContext(options));
            if (conEntidad || conCuentaActiva)
            {
                var bank = new EntidadBancaria
                {
                    EntidadBancariaId = 1,
                    Codigo = "TEST-BANK",
                    Nombre = "ENTIDAD ACADÉMICA",
                    CodigoSbs = "SBS-01",
                    Habilitado = true,
                    CreadoPorUsuarioId = UsuarioId,
                    RowVersion = [1, 2, 3, 4, 5, 6, 7, 8]
                };
                fixture.Db.EntidadBancaria.Add(bank);
                if (conCuentaActiva)
                {
                    var currency = new Moneda { MonedaCodigo = "PEN", Nombre = "Sol", Simbolo = "S/" };
                    fixture.Db.Moneda.Add(currency);
                    fixture.Db.CuentaBancaria.Add(new CuentaBancaria
                    {
                        CuentaBancariaId = 1,
                        EntidadBancariaId = bank.EntidadBancariaId,
                        EntidadBancaria = bank,
                        MonedaCodigo = currency.MonedaCodigo,
                        Moneda = currency,
                        NumeroCuenta = "TEST-ACCOUNT-1",
                        Titular = "Académica",
                        TipoCuentaCodigo = "CORRIENTE",
                        LimiteOperacion = 59m,
                        PermitePagos = true,
                        Habilitado = true
                    });
                }
            }
            await fixture.Db.SaveChangesAsync();
            return fixture;
        }

        public EntidadBancariaCrearDto Dto(string codigo = "BANCO-TEST", string nombre = "Banco Académico de Pruebas", string? codigoSbs = null) => new()
        {
            Codigo = codigo,
            Nombre = nombre,
            CodigoSbs = codigoSbs
        };

        public EntidadBancariaEditarDto EditarDto(byte[] rowVersion, string codigo = "BANCO-TEST", string nombre = "Banco Académico de Pruebas") => new()
        {
            Codigo = codigo,
            Nombre = nombre,
            CodigoSbs = null,
            RowVersion = Convert.ToBase64String(rowVersion)
        };

        public void Autenticar(int id) => Controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                    [new Claim(ClaimTypes.NameIdentifier, id.ToString()), new Claim(ClaimTypes.Role, RolesErp.AccesoGeneralPruebas)], "test"))
            }
        };

        public ValueTask DisposeAsync() => Db.DisposeAsync();
    }
}

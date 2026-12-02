using System.Reflection;
using System.Security.Claims;
using System.Text.Encodings.Web;
using ERP_ONEMASS_BACKEND.Controllers;
using ERP_ONEMASS_BACKEND.Controllers.Seguridad;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Models.DTOs.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace ERP_ONEMASS_BACKEND.Tests;

public sealed class LoginProduccionRegresionTests
{
    private const string PwdValida = "ClaveSegura#2026";

    [Fact]
    public async Task LoginAnonimo_NoInvocaSucursalScopeService_Y_UsuarioValidoRecibeToken()
    {
        await using var fx = await RegresionFixture.CrearAsync();
        var scopeQueLanza = new ThrowingSucursalScopeService();
        var ctrl = fx.CrearSeguridadController(scopeOverride: scopeQueLanza);

        var res = await ctrl.Login(new LoginDto("admin@tiendasmass.pe", PwdValida));
        var ok = Assert.IsType<OkObjectResult>(res);
        var sesion = Assert.IsType<SesionDto>(ok.Value);

        Assert.False(string.IsNullOrWhiteSpace(sesion.Token));
        Assert.Equal(64, sesion.Token.Length);
        Assert.Equal("admin@tiendasmass.pe", sesion.Usuario.Correo);
        Assert.Equal(0, scopeQueLanza.Invocaciones);
    }

    [Fact]
    public async Task LoginContrasenaIncorrecta_Devuelve401ConMensajeJson()
    {
        await using var fx = await RegresionFixture.CrearAsync();
        var ctrl = fx.CrearSeguridadController();

        var res = await ctrl.Login(new LoginDto("admin@tiendasmass.pe", "ClaveIncorrecta#999"));
        var unauth = Assert.IsType<UnauthorizedObjectResult>(res);
        Assert.Equal(StatusCodes.Status401Unauthorized, unauth.StatusCode);
        Assert.Contains("Correo o contraseña incorrectos.", unauth.Value?.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task AccesoGeneralPruebas_EnProduccionSeExcluyeAlGenerarClaims_SinRomperLogin_Y_SeRechazaEnEndpointsProtegidos()
    {
        await using var fx = await RegresionFixture.CrearAsync();

        // Login anónimo funciona normalmente incluso para una cuenta con ACCESO_GENERAL_PRUEBAS
        var sesion = await fx.Servicio.LoginAsync(new LoginDto("usugeneral@tiendasmass.pe", PwdValida));
        Assert.NotNull(sesion);
        Assert.Equal(64, sesion!.Token.Length);

        // En Production, SesionAuthenticationHandler omite el rol ACCESO_GENERAL_PRUEBAS al construir los claims
        var authProd = await AutenticarTokenAsync(fx.Db, sesion.Token, Environments.Production);
        Assert.True(authProd.Succeeded);
        Assert.NotNull(authProd.Principal);
        Assert.False(authProd.Principal!.IsInRole(RolesErp.AccesoGeneralPruebas));

        // Defensa en profundidad: AccesoModulosApi y [Authorize(Roles=...)] rechazan en Production
        Assert.False(AccesoModulosApi.Permitido(
            "/api/comprobantes-proveedor",
            "GET",
            authProd.Principal,
            entornoPruebas: false));

        var statusProtegido = await AutorizarAccionAsync(
            typeof(SeguridadController),
            nameof(SeguridadController.Usuarios),
            authProd.Principal);
        Assert.Equal(StatusCodes.Status403Forbidden, statusProtegido);

        // En Development, el mismo token sí incluye el rol ACCESO_GENERAL_PRUEBAS
        var authDev = await AutenticarTokenAsync(fx.Db, sesion.Token, Environments.Development);
        Assert.True(authDev.Succeeded);
        Assert.True(authDev.Principal!.IsInRole(RolesErp.AccesoGeneralPruebas));
    }

    [Fact]
    public async Task UsuarioSinSucursales_PuedeAutenticarse_PeroEsDenegadoEnRecursosTerritoriales()
    {
        await using var fx = await RegresionFixture.CrearAsync();

        var sesion = await fx.Servicio.LoginAsync(new LoginDto("sin.sucursal@tiendasmass.pe", PwdValida));
        Assert.NotNull(sesion);

        var auth = await AutenticarTokenAsync(fx.Db, sesion!.Token, Environments.Production);
        Assert.True(auth.Succeeded);
        Assert.True(auth.Principal!.IsInRole("CONTROL_INVENTARIO"));

        var accessor = new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext { User = auth.Principal }
        };
        var scopeReal = new SucursalScopeService(accessor, fx.Db);

        var ex = await Assert.ThrowsAsync<AlcanceSucursalException>(() =>
            scopeReal.ValidarConsultaSucursalAsync(1));
        Assert.Equal(TipoErrorAlcanceSucursal.AccesoDenegado, ex.Tipo);
    }

    [Fact]
    public async Task SaludYHomeError_ExponenVersionSegura_Y_ErrorEsAnonimo()
    {
        await using var fx = await RegresionFixture.CrearAsync();
        var saludCtrl = new SaludController(fx.Db);

        var ok = Assert.IsType<OkObjectResult>(await saludCtrl.Get());
        var payload = System.Text.Json.JsonSerializer.Serialize(ok.Value);
        Assert.Contains("\"estado\":\"ok\"", payload, StringComparison.Ordinal);
        Assert.Contains("\"version\":\"", payload, StringComparison.Ordinal);
        Assert.DoesNotContain("ConnectionStrings", payload, StringComparison.OrdinalIgnoreCase);

        var metodoError = typeof(HomeController).GetMethod(nameof(HomeController.Error))!;
        Assert.NotNull(metodoError.GetCustomAttribute<AllowAnonymousAttribute>());
    }

    private static async Task<AuthenticateResult> AutenticarTokenAsync(
        ApplicationDbContext db,
        string token,
        string environmentName)
    {
        var env = new FakeHostEnvironment { EnvironmentName = environmentName };
        var options = new StaticOptionsMonitor<AuthenticationSchemeOptions>(new AuthenticationSchemeOptions());
        var handler = new SesionAuthenticationHandler(options, NullLoggerFactory.Instance, UrlEncoder.Default, db, env);
        var ctx = new DefaultHttpContext();
        ctx.Request.Headers.Authorization = $"Bearer {token}";
        await handler.InitializeAsync(new AuthenticationScheme(SesionAuthenticationHandler.Esquema, null, typeof(SesionAuthenticationHandler)), ctx);
        return await handler.AuthenticateAsync();
    }

    private static async Task<int> AutorizarAccionAsync(Type controllerType, string action, ClaimsPrincipal user)
    {
        var method = controllerType.GetMethod(action, BindingFlags.Instance | BindingFlags.Public)
            ?? throw new InvalidOperationException($"No se encontró {controllerType.Name}.{action}.");
        var authorize = method.GetCustomAttribute<AuthorizeAttribute>()
            ?? controllerType.GetCustomAttribute<AuthorizeAttribute>()
            ?? throw new InvalidOperationException($"Sin [Authorize] en {controllerType.Name}.{action}.");
        var endpoint = new Endpoint(_ => Task.CompletedTask, new EndpointMetadataCollection(authorize), action);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAuthorization();
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, TestAuthResultHandler>();
        using var provider = services.BuildServiceProvider();
        var middleware = new AuthorizationMiddleware(_ => Task.CompletedTask,
            provider.GetRequiredService<IAuthorizationPolicyProvider>());
        var context = new DefaultHttpContext { RequestServices = provider, User = user };
        context.SetEndpoint(endpoint);
        await middleware.Invoke(context);
        return context.Response.StatusCode;
    }

    private sealed class TestAuthResultHandler : IAuthorizationMiddlewareResultHandler
    {
        public Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy, PolicyAuthorizationResult result)
        {
            context.Response.StatusCode = result.Succeeded ? StatusCodes.Status200OK
                : result.Challenged ? StatusCodes.Status401Unauthorized : StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }
    }

    private sealed class StaticOptionsMonitor<T>(T value) : IOptionsMonitor<T> where T : class
    {
        public T CurrentValue => value;
        public T Get(string? name) => value;
        public IDisposable OnChange(Action<T, string?> listener) => EmptyDisposable.Instance;
        private sealed class EmptyDisposable : IDisposable
        {
            public static readonly EmptyDisposable Instance = new();
            public void Dispose() { }
        }
    }

    private sealed class FakeHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Production;
        public string ApplicationName { get; set; } = "ERP_ONEMASS_BACKEND";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class ThrowingSucursalScopeService : ISucursalScopeService
    {
        public int Invocaciones { get; private set; }

        public Task<AlcanceTerritorialUsuario> ObtenerAlcanceActualAsync(CancellationToken cancellationToken = default)
        {
            Invocaciones++;
            throw new InvalidOperationException("SucursalScopeService no debe ejecutarse durante login anónimo.");
        }

        public Task<IReadOnlyList<SucursalAutorizadaItem>> ObtenerSucursalesPermitidasAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> PuedeConsultarSucursalAsync(int sucursalId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> PuedeOperarSucursalAsync(int sucursalId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task ValidarConsultaSucursalAsync(int sucursalId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task ValidarOperacionSucursalAsync(int sucursalId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task ValidarConsultaAlmacenAsync(int almacenId, int? sucursalIdEsperada = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task ValidarOperacionAlmacenAsync(int almacenId, int? sucursalIdEsperada = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public IQueryable<Sucursal> AplicarFiltroConsultaSucursales(IQueryable<Sucursal> query, AlcanceTerritorialUsuario alcance) => throw new NotImplementedException();
        public IQueryable<Almacen> AplicarFiltroConsultaAlmacenes(IQueryable<Almacen> query, AlcanceTerritorialUsuario alcance) => throw new NotImplementedException();
    }

    private sealed class RegresionFixture : IAsyncDisposable
    {
        public ApplicationDbContext Db { get; }
        public SeguridadService Servicio { get; }

        private RegresionFixture(ApplicationDbContext db, SeguridadService servicio)
        {
            Db = db;
            Servicio = servicio;
        }

        public SeguridadController CrearSeguridadController(ISucursalScopeService? scopeOverride = null)
        {
            var httpContext = new DefaultHttpContext();
            var scope = scopeOverride ?? new SucursalScopeService(new HttpContextAccessor { HttpContext = httpContext }, Db);
            return new SeguridadController(
                Servicio,
                scope,
                Db,
                new ConfigurationBuilder().Build(),
                NullLogger<SeguridadController>.Instance)
            {
                ControllerContext = new ControllerContext { HttpContext = httpContext }
            };
        }

        public static async Task<RegresionFixture> CrearAsync()
        {
            var opts = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase($"LoginReg_{Guid.NewGuid():N}")
                .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                .Options;

            var db = new ApplicationDbContext(opts);
            var hasher = new PasswordHasher<Usuario>();
            var servicio = new SeguridadService(db, hasher);
            var ahora = DateTime.UtcNow;
            byte[] rv = [1, 0, 0, 0, 0, 0, 0, 1];

            db.Sucursal.Add(new Sucursal
            {
                Id = 1,
                Codigo = "SUC-01",
                Nombre = "Sucursal 1",
                TipoSucursal = "TIENDA",
                Direccion = "Av. Principal 100",
                Ubigeo = "150101",
                Activo = true,
                Habilitado = true,
                FechaCreacion = ahora,
                RowVersion = rv.ToArray()
            });

            db.Rol.AddRange(RolesErp.Todos.Select(r => new Rol
            {
                RolId = r.Id,
                Codigo = r.Codigo,
                Nombre = r.Nombre,
                Activo = true
            }));

            var admin = new Usuario
            {
                UsuarioId = 2,
                UsuarioName = "admin@tiendasmass.pe",
                Correo = "admin@tiendasmass.pe",
                Nombre = "Admin",
                Apellidos = "ERP",
                TipoDocumento = "DNI",
                NumeroDocumento = "70000002",
                EstadoCodigo = "ACTIVO",
                Habilitado = true,
                FechaCreacion = ahora,
                RowVersion = rv.ToArray()
            };
            admin.PasswordHash = hasher.HashPassword(admin, PwdValida);

            var pruebas = new Usuario
            {
                UsuarioId = 3,
                UsuarioName = "usugeneral@tiendasmass.pe",
                Correo = "usugeneral@tiendasmass.pe",
                Nombre = "Usuario",
                Apellidos = "General",
                TipoDocumento = "DNI",
                NumeroDocumento = "70000003",
                EstadoCodigo = "ACTIVO",
                Habilitado = true,
                FechaCreacion = ahora,
                RowVersion = rv.ToArray()
            };
            pruebas.PasswordHash = hasher.HashPassword(pruebas, PwdValida);

            var sinSucursal = new Usuario
            {
                UsuarioId = 30,
                UsuarioName = "sin.sucursal@tiendasmass.pe",
                Correo = "sin.sucursal@tiendasmass.pe",
                Nombre = "Sin",
                Apellidos = "Sucursal",
                TipoDocumento = "DNI",
                NumeroDocumento = "70000030",
                EstadoCodigo = "ACTIVO",
                Habilitado = true,
                FechaCreacion = ahora,
                RowVersion = rv.ToArray()
            };
            sinSucursal.PasswordHash = hasher.HashPassword(sinSucursal, PwdValida);

            db.Usuario.AddRange(admin, pruebas, sinSucursal);
            db.UsuarioRol.AddRange(
                new UsuarioRol { UsuarioId = 2, RolId = 22 },
                new UsuarioRol { UsuarioId = 3, RolId = 25 },
                new UsuarioRol { UsuarioId = 30, RolId = 8 });

            await db.SaveChangesAsync();
            return new RegresionFixture(db, servicio);
        }

        public ValueTask DisposeAsync() => Db.DisposeAsync();
    }
}

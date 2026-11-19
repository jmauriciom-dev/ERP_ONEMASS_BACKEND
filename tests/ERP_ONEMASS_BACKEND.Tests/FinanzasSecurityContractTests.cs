using System.Reflection;
using System.Security.Claims;
using ERP_ONEMASS_BACKEND.Controllers.Contabilidad;
using ERP_ONEMASS_BACKEND.Controllers.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Controllers.Maestros;
using ERP_ONEMASS_BACKEND.Controllers.Pagos;
using ERP_ONEMASS_BACKEND.Migrations;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.DTOs.Pagos;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ERP_ONEMASS_BACKEND.Tests;

public sealed class FinanzasSecurityContractTests
{
    public static IEnumerable<object[]> RechazosPorRol =>
    [
        [typeof(ProgramacionPagoBackController), nameof(ProgramacionPagoBackController.Crear), "ANALISTA_CXP"],
        [typeof(ProgramacionPagoBackController), nameof(ProgramacionPagoBackController.DecidirAutorizacion), "PROGRAMADOR_PAGOS"],
        [typeof(ProgramacionPagoBackController), nameof(ProgramacionPagoBackController.GenerarOrdenPago), "AUTORIZADOR_PAGOS"],
        [typeof(ProgramacionPagoBackController), nameof(ProgramacionPagoBackController.GenerarOrdenPago), "CONTADOR"],
        [typeof(OrdenPagoBackController), nameof(OrdenPagoBackController.Ejecutar), "AUTORIZADOR_PAGOS"],
        [typeof(PagoProveedorBackController), nameof(PagoProveedorBackController.GenerarAsientoContable), "EJECUTOR_TESORERIA"],
        [typeof(PagoProveedorBackController), nameof(PagoProveedorBackController.GenerarAsientoContable), "ANALISTA_CXP"],
        [typeof(CuentaBancariaApiController), nameof(CuentaBancariaApiController.Crear), "AUDITOR"],
        [typeof(CuentaBancariaApiController), nameof(CuentaBancariaApiController.Crear), "GERENCIA"],
        [typeof(ProgramacionPagoBackController), nameof(ProgramacionPagoBackController.DecidirAutorizacion), "GESTOR_MAESTROS"],
        [typeof(ProgramacionPagoBackController), nameof(ProgramacionPagoBackController.GenerarOrdenPago), "ADMIN_ERP"]
    ];

    [Theory]
    [MemberData(nameof(RechazosPorRol))]
    public async Task RolesSinFacultadFinancieraReciben403(Type controllerType, string action, string role)
    {
        var response = await AuthorizeActionAsync(controllerType, action, AuthenticatedUser(role));

        Assert.Equal(StatusCodes.Status403Forbidden, response);
    }

    [Fact]
    public async Task SolicitudAnonimaRecibe401YAnalistaNoPuedeProgramar()
    {
        var anonymous = new ClaimsPrincipal(new ClaimsIdentity());
        var analyst = AuthenticatedUser("ANALISTA_CXP");

        Assert.Equal(StatusCodes.Status401Unauthorized,
            await AuthorizeActionAsync(typeof(ProgramacionPagoBackController), nameof(ProgramacionPagoBackController.Crear), anonymous));
        Assert.Equal(StatusCodes.Status403Forbidden,
            await AuthorizeActionAsync(typeof(ProgramacionPagoBackController), nameof(ProgramacionPagoBackController.Crear), analyst));
    }

    [Fact]
    public async Task RolCorrectoYClaimsMultiplesSeEvalúanPorLaFacultadRequerida()
    {
        var assignedApprover = AuthenticatedUser("AUTORIZADOR_PAGOS");
        var counterAndExecutor = AuthenticatedUser("CONTADOR", "EJECUTOR_TESORERIA");

        Assert.Equal(StatusCodes.Status200OK,
            await AuthorizeActionAsync(typeof(ProgramacionPagoBackController), nameof(ProgramacionPagoBackController.DecidirAutorizacion), assignedApprover));
        Assert.Equal(StatusCodes.Status200OK,
            await AuthorizeActionAsync(typeof(ProgramacionPagoBackController), nameof(ProgramacionPagoBackController.GenerarOrdenPago), counterAndExecutor));
        Assert.False(AccesoModulosApi.Permitido("/api/programaciones-pago/1/generar-orden-pago", "POST", AuthenticatedUser("CONTADOR")));
        Assert.False(AccesoModulosApi.Permitido("/api/pagos-proveedor/1/generar-asiento-contable", "POST", AuthenticatedUser("EJECUTOR_TESORERIA")));
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void AccesoGeneralPruebasSoloTieneBypassEnAmbientesDePrueba(bool entornoPruebas, bool esperado)
    {
        var usuario = AuthenticatedUser(RolesErp.AccesoGeneralPruebas);

        Assert.Equal(esperado,
            AccesoModulosApi.Permitido("/api/programaciones-pago", "POST", usuario, entornoPruebas));
    }

    [Fact]
    public void TodasLasAccionesFinancierasDeclaranAutorizacion()
    {
        var controllers = new[]
        {
            typeof(ComprobanteProveedorBackController),
            typeof(CuentaPorPagarBackController),
            typeof(ProgramacionPagoBackController),
            typeof(OrdenPagoBackController),
            typeof(PagoProveedorBackController),
            typeof(AsientoContableBackController),
            typeof(CuentaBancariaApiController),
            typeof(EntidadBancariaApiController),
            typeof(CuentaContableBackController),
            typeof(PeriodoContableController),
            typeof(ParametrizacionContableController)
        };

        var unsecuredActions = controllers
            .SelectMany(controller => controller.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
                .Where(method => method.GetCustomAttributes<HttpMethodAttribute>(inherit: true).Any())
                .Where(method => method.GetCustomAttribute<AuthorizeAttribute>(inherit: true) is null &&
                    controller.GetCustomAttribute<AuthorizeAttribute>(inherit: true) is null)
                .Select(method => $"{controller.Name}.{method.Name}"))
            .ToArray();

        Assert.Empty(unsecuredActions);
    }

    [Fact]
    public void RequestsFinancierosNoExponenActorNiCamposDeAuditoria()
    {
        var requestTypes = new[]
        {
            typeof(CrearProgramacionPagoDto),
            typeof(DecidirAutorizacionPagoDto),
            typeof(GenerarOrdenPagoDto),
            typeof(EjecutarOrdenPagoDto),
            typeof(AplicarPagoProveedorDto),
            typeof(GenerarAsientoPagoProveedorDto),
            typeof(ContabilizarAsientoDto)
        };
        var camposProhibidos = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "UsuarioId", "UsuarioEjecutorId", "CreadoPorUsuarioId", "ModificadoPorUsuarioId", "SucursalId"
        };

        foreach (var requestType in requestTypes)
        {
            var propiedades = requestType.GetProperties(BindingFlags.Instance | BindingFlags.Public)
                .Select(property => property.Name);
            Assert.Empty(propiedades.Intersect(camposProhibidos, StringComparer.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public void MigracionDeReferenciaSoloCreaYEliminaIndiceUnicoFiltrado()
    {
        var migration = new EnforceUniqueOrderPaymentReference();
        var create = Assert.IsType<CreateIndexOperation>(Assert.Single(migration.UpOperations));
        Assert.Equal("IX_OrdenPago_ReferenciaEnvio", create.Name);
        Assert.Equal("OrdenPago", create.Table);
        Assert.Equal(new[] { "ReferenciaEnvio" }, create.Columns);
        Assert.True(create.IsUnique);
        Assert.Equal("[ReferenciaEnvio] IS NOT NULL", create.Filter);

        var drop = Assert.IsType<DropIndexOperation>(Assert.Single(migration.DownOperations));
        Assert.Equal(create.Name, drop.Name);
        Assert.Equal(create.Table, drop.Table);
    }

    private static ClaimsPrincipal AuthenticatedUser(params string[] roles)
    {
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, "7001") };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "in-memory-test"));
    }

    private static async Task<int> AuthorizeActionAsync(Type controllerType, string action, ClaimsPrincipal user)
    {
        var method = controllerType.GetMethod(action, BindingFlags.Instance | BindingFlags.Public)
            ?? throw new InvalidOperationException($"No se encontró la acción {controllerType.Name}.{action}.");
        var authorize = method.GetCustomAttribute<AuthorizeAttribute>()
            ?? controllerType.GetCustomAttribute<AuthorizeAttribute>()
            ?? throw new InvalidOperationException($"La acción {controllerType.Name}.{action} no declara AuthorizeAttribute.");
        var endpoint = new Endpoint(_ => Task.CompletedTask, new EndpointMetadataCollection(authorize), action);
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
}

using System.Security.Claims;
using ERP_ONEMASS_BACKEND.Controllers;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Compras;
using ERP_ONEMASS_BACKEND.Models.DTOs.Compras;
using ERP_ONEMASS_BACKEND.Models.Entidades.Compras;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ERP_ONEMASS_BACKEND.Tests;

public sealed class SolicitudPedidoTerritorialTests
{
    private const int UsuarioId = 42;
    private const int CediId = 10;
    private const int CarquinId = 11;

    [Fact]
    public async Task PuedeOperarEnCediPermiteCrearYConservaSucursalEnRespuesta()
    {
        using var fixture = await CrearFixtureAsync(
            ["SOLICITANTE_AREA"],
            [new Asignacion(CediId, true, true), new Asignacion(CarquinId, true, false)]);

        var resultado = await CrearController(fixture).Crear(CrearDto(CediId), CancellationToken.None);

        var creado = Assert.IsType<CreatedAtActionResult>(resultado);
        var solicitud = Assert.IsType<SolicitudPedidoDto>(creado.Value);
        Assert.Equal(CediId, solicitud.SucursalId);
        Assert.Equal("CEDI-CENTRAL", solicitud.SucursalCodigo);
        Assert.Equal(1, await fixture.Db.SolicitudPedido.CountAsync());
        Assert.Equal(1, await fixture.Db.SolicitudPedidoDetalle.CountAsync());
    }

    [Fact]
    public async Task SoloPuedeConsultarEnCarquinDevuelve403SinDatosParcialesNiNumeroConsumido()
    {
        using var fixture = await CrearFixtureAsync(
            ["SOLICITANTE_AREA"],
            [new Asignacion(CediId, true, true), new Asignacion(CarquinId, true, false)]);
        var controller = CrearController(fixture);

        var denegada = await controller.Crear(CrearDto(CarquinId), CancellationToken.None);

        Assert.Equal(StatusCodes.Status403Forbidden, Assert.IsType<ObjectResult>(denegada).StatusCode);
        Assert.Empty(await fixture.Db.SolicitudPedido.ToListAsync());
        Assert.Empty(await fixture.Db.SolicitudPedidoDetalle.ToListAsync());

        var permitida = await controller.Crear(CrearDto(CediId), CancellationToken.None);
        var solicitud = Assert.IsType<SolicitudPedidoDto>(Assert.IsType<CreatedAtActionResult>(permitida).Value);
        Assert.Equal($"SP-{solicitud.FechaSolicitud.Year}-0001", solicitud.Numero);
    }

    [Fact]
    public async Task SinAsignacionDevuelve403YNoInsertaCabeceraNiDetalles()
    {
        using var fixture = await CrearFixtureAsync(["SOLICITANTE_AREA"]);

        var resultado = await CrearController(fixture).Crear(CrearDto(CediId), CancellationToken.None);

        Assert.Equal(StatusCodes.Status403Forbidden, Assert.IsType<ObjectResult>(resultado).StatusCode);
        Assert.Empty(await fixture.Db.SolicitudPedido.ToListAsync());
        Assert.Empty(await fixture.Db.SolicitudPedidoDetalle.ToListAsync());
    }

    [Theory]
    [InlineData(CediId)]
    [InlineData(CarquinId)]
    public async Task AccesoGeneralPruebasPuedeCrearEnCualquierSucursalActiva(int sucursalId)
    {
        using var fixture = await CrearFixtureAsync([RolesErp.AccesoGeneralPruebas]);

        var resultado = await CrearController(fixture).Crear(CrearDto(sucursalId), CancellationToken.None);

        Assert.IsType<CreatedAtActionResult>(resultado);
        Assert.Equal(1, await fixture.Db.SolicitudPedido.CountAsync());
    }

    [Fact]
    public async Task SucursalIdCeroDevuelve400()
    {
        using var fixture = await CrearFixtureAsync(["SOLICITANTE_AREA"]);

        var resultado = await CrearController(fixture).Crear(CrearDto(0), CancellationToken.None);

        Assert.Equal(StatusCodes.Status400BadRequest, Assert.IsType<BadRequestObjectResult>(resultado).StatusCode);
        Assert.Empty(await fixture.Db.SolicitudPedido.ToListAsync());
        Assert.Empty(await fixture.Db.SolicitudPedidoDetalle.ToListAsync());
    }

    [Fact]
    public async Task SucursalInactivaDevuelve422()
    {
        using var fixture = await CrearFixtureAsync(
            ["SOLICITANTE_AREA"],
            [new Asignacion(CediId, true, true)],
            sucursalesInactivas: [CediId]);

        var resultado = await CrearController(fixture).Crear(CrearDto(CediId), CancellationToken.None);

        Assert.Equal(StatusCodes.Status422UnprocessableEntity, Assert.IsType<ObjectResult>(resultado).StatusCode);
        Assert.Empty(await fixture.Db.SolicitudPedido.ToListAsync());
    }

    [Fact]
    public async Task SolicitudesDeSucursalSinPermisoConsultaNoAparecenEnListado()
    {
        using var fixture = await CrearFixtureAsync(
            ["SOLICITANTE_AREA"],
            [new Asignacion(CediId, false, false)]);
        await SembrarSolicitudAsync(fixture.Db, CediId);

        var resultado = await new DASolicitudPedido(fixture.Db, fixture.Scope).ListarAsync(null);

        Assert.Empty(resultado);
    }

    [Fact]
    public async Task SolicitantePuedeConsultarPedidoDeOtroUsuarioEnCediPeroNoCorregirlo()
    {
        using var fixture = await CrearFixtureAsync(
            ["SOLICITANTE_AREA"],
            [new Asignacion(CediId, true, true)]);
        var id = await SembrarSolicitudAsync(fixture.Db, CediId, creadorId: 99);
        var controller = CrearController(fixture);

        var lista = Assert.IsType<OkObjectResult>(await controller.Listar(null, CancellationToken.None));
        var pedido = Assert.Single(Assert.IsType<List<SolicitudPedidoListaDto>>(lista.Value));
        Assert.Equal(99, pedido.CreadoPorUsuarioId);
        Assert.Equal(id, pedido.Id);
        Assert.IsType<OkObjectResult>(await controller.Obtener(id, CancellationToken.None));
        Assert.IsType<ForbidResult>(await controller.Corregir(id, CrearDto(CediId), CancellationToken.None));
    }

    [Fact]
    public async Task ObtenerPorIdDevuelve404SiNoExisteY403SiExisteFueraDelAlcance()
    {
        using var fixture = await CrearFixtureAsync(["SOLICITANTE_AREA"]);
        var id = await SembrarSolicitudAsync(fixture.Db, CediId);
        var controller = CrearController(fixture);

        var noExiste = await controller.Obtener(id + 100, CancellationToken.None);
        var fueraDelAlcance = await controller.Obtener(id, CancellationToken.None);

        Assert.IsType<NotFoundObjectResult>(noExiste);
        Assert.Equal(StatusCodes.Status403Forbidden, Assert.IsType<ObjectResult>(fueraDelAlcance).StatusCode);
    }

    [Fact]
    public async Task SolicitudHistoricaSinSucursalNoApareceParaUsuarioTerritorial()
    {
        using var fixture = await CrearFixtureAsync(
            ["SOLICITANTE_AREA"],
            [new Asignacion(CediId, true, true)]);
        await SembrarSolicitudAsync(fixture.Db, null);

        var resultado = await new DASolicitudPedido(fixture.Db, fixture.Scope).ListarAsync(null);

        Assert.Empty(resultado);
    }

    [Fact]
    public async Task UsuarioGlobalPuedeConsultarSolicitudHistoricaSinSucursal()
    {
        using var fixture = await CrearFixtureAsync([RolesErp.AccesoGeneralPruebas]);
        var id = await SembrarSolicitudAsync(fixture.Db, null);
        var da = new DASolicitudPedido(fixture.Db, fixture.Scope);

        var lista = await da.ListarAsync(null);
        var detalle = await da.ObtenerAsync(id);

        Assert.Single(lista);
        Assert.NotNull(detalle);
        Assert.Null(detalle.SucursalId);
    }

    [Fact]
    public void RolFuncionalDeComprasSigueSiendoObligatorio()
    {
        var sinRol = CrearPrincipal([]);
        var admin = CrearPrincipal([RolesErp.Administrador]);
        var solicitante = CrearPrincipal(["SOLICITANTE_AREA"]);

        Assert.False(AccesoModulosApi.Permitido("/api/solicitudes-pedido", "POST", sinRol));
        Assert.False(AccesoModulosApi.Permitido("/api/solicitudes-pedido", "POST", admin));
        Assert.True(AccesoModulosApi.Permitido("/api/solicitudes-pedido", "POST", solicitante));
        Assert.False(AccesoModulosApi.Permitido("/api/solicitudes-area/seguimiento/SP-2026-0001", "GET", sinRol));
        Assert.False(AccesoModulosApi.Permitido("/api/solicitudes-area/seguimiento/SP-2026-0001", "GET", admin));
        Assert.True(AccesoModulosApi.Permitido("/api/solicitudes-area/seguimiento/SP-2026-0001", "GET", solicitante));
    }

    private static SolicitudPedidoBackController CrearController(Fixture fixture)
    {
        var controller = new SolicitudPedidoBackController(
            new DASolicitudPedido(fixture.Db, fixture.Scope),
            NullLogger<SolicitudPedidoBackController>.Instance);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = CrearPrincipal(["SOLICITANTE_AREA"])
            }
        };
        return controller;
    }

    private static SolicitudPedidoGuardarDto CrearDto(int sucursalId) => new()
    {
        SucursalId = sucursalId,
        AreaSolicitante = "Área de pruebas",
        Tipo = "SERVICIO",
        Detalles = [new SolicitudPedidoDetalleGuardarDto { Descripcion = "Servicio de prueba", Cantidad = 1m }]
    };

    private static ClaimsPrincipal CrearPrincipal(IEnumerable<string> roles)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, UsuarioId.ToString()),
            new(ClaimTypes.Name, "Usuario de pruebas")
        };
        claims.AddRange(roles.Select(rol => new Claim(ClaimTypes.Role, rol)));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));
    }

    private static async Task<long> SembrarSolicitudAsync(ApplicationDbContext db, int? sucursalId, int? creadorId = null)
    {
        var solicitud = new SolicitudPedido
        {
            Numero = $"SP-2024-{(await db.SolicitudPedido.CountAsync() + 1):D4}",
            AreaSolicitante = "Histórica",
            Tipo = "SERVICIO",
            FechaSolicitud = new DateOnly(2024, 1, 1),
            Estado = "PENDIENTE_AUTORIZACION",
            SucursalId = sucursalId,
            CreadoPorUsuarioId = creadorId,
            Habilitado = true
        };
        db.SolicitudPedido.Add(solicitud);
        await db.SaveChangesAsync();
        return solicitud.Id;
    }

    private static async Task<Fixture> CrearFixtureAsync(
        IEnumerable<string> roles,
        IEnumerable<Asignacion>? asignaciones = null,
        IEnumerable<int>? sucursalesInactivas = null)
    {
        var opciones = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"SolicitudPedido-{Guid.NewGuid():N}")
            .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        var db = new ApplicationDbContext(opciones);
        var usuario = new Usuario
        {
            UsuarioId = UsuarioId,
            UsuarioName = "usuario-pruebas",
            PasswordHash = "hash",
            Nombre = "Usuario",
            Apellidos = "Pruebas",
            Correo = "usuario@example.test",
            TipoDocumento = "DNI",
            NumeroDocumento = "00000000",
            EstadoCodigo = "ACTIVO",
            Habilitado = true
        };
        var inactivas = (sucursalesInactivas ?? []).ToHashSet();
        var sucursales = new[]
        {
            CrearSucursal(CediId, "CEDI-CENTRAL", inactivas.Contains(CediId)),
            CrearSucursal(CarquinId, "TDA-CARQUIN-01", inactivas.Contains(CarquinId))
        };

        db.Usuario.Add(usuario);
        db.Sucursal.AddRange(sucursales);
        db.CatalogoServicio.Add(new CatalogoServicio { Codigo = "SERV-1", Nombre = "Servicio de prueba" });
        await db.SaveChangesAsync();

        foreach (var asignacion in asignaciones ?? [])
        {
            var sucursal = sucursales.Single(x => x.Id == asignacion.SucursalId);
            db.UsuarioSucursal.Add(new UsuarioSucursal
            {
                UsuarioId = UsuarioId,
                Usuario = usuario,
                SucursalId = sucursal.Id,
                Sucursal = sucursal,
                PuedeConsultar = asignacion.PuedeConsultar,
                PuedeOperar = asignacion.PuedeOperar,
                FechaInicio = DateTime.UtcNow.AddDays(-1),
                FechaFin = asignacion.FechaFin,
                Habilitado = asignacion.Habilitado
            });
        }
        await db.SaveChangesAsync();

        var httpContext = new DefaultHttpContext { User = CrearPrincipal(roles) };
        var accessor = new FixedHttpContextAccessor { HttpContext = httpContext };
        var scope = new SucursalScopeService(accessor, db);
        return new Fixture(db, scope);
    }

    private static Sucursal CrearSucursal(int id, string codigo, bool inactiva) => new()
    {
        Id = id,
        Codigo = codigo,
        Nombre = codigo,
        TipoSucursal = codigo.StartsWith("CEDI", StringComparison.Ordinal) ? "CEDI" : "TIENDA",
        Direccion = "Dirección de pruebas",
        Ubigeo = "150101",
        Activo = !inactiva,
        Habilitado = true
    };

    private sealed record Asignacion(
        int SucursalId,
        bool PuedeConsultar,
        bool PuedeOperar,
        bool Habilitado = true,
        DateTime? FechaFin = null);

    private sealed class FixedHttpContextAccessor : IHttpContextAccessor
    {
        public HttpContext? HttpContext { get; set; }
    }

    private sealed class Fixture(ApplicationDbContext db, SucursalScopeService scope) : IDisposable
    {
        public ApplicationDbContext Db { get; } = db;
        public SucursalScopeService Scope { get; } = scope;
        public void Dispose() => Db.Dispose();
    }
}

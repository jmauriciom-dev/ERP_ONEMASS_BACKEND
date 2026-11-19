using System.Security.Claims;
using ERP_ONEMASS_BACKEND.Controllers.Maestros;
using ERP_ONEMASS_BACKEND.Controllers.Seguridad;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros;
using ERP_ONEMASS_BACKEND.Models.DTOs.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ERP_ONEMASS_BACKEND.Tests;

public sealed class AdminErpUsuarioSucursalTests
{
    private static ApplicationDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        return new ApplicationDbContext(options);
    }

    private static ClaimsPrincipal CreatePrincipal(int userId, string role)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new(ClaimTypes.Role, role)
        };
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "test-auth"));
    }

    [Fact]
    public async Task Prueba1_AdminErp_Obtiene200_EnGetCatalogosSucursales()
    {
        // 1. AccesoModulosApi autoriza GET /api/catalogos/sucursales para ADMIN_ERP
        var adminPrincipal = CreatePrincipal(1, RolesErp.Administrador);
        var permitido = AccesoModulosApi.Permitido(new PathString("/api/catalogos/sucursales"), "GET", adminPrincipal);
        Assert.True(permitido);

        // 2. Controlador retorna 200 OK con la lista de sucursales activas
        await using var db = CreateDbContext();
        var cedi = new Sucursal
        {
            Id = 1,
            Codigo = "CEDI-CENTRAL",
            Nombre = "Centro de Distribución Central",
            TipoSucursal = "CEDI",
            Activo = true,
            Habilitado = true
        };
        db.Sucursal.Add(cedi);
        await db.SaveChangesAsync();

        var daCatalogos = new DACatalogosCompartidos(db);
        var controller = new CatalogosCompartidosBackController(daCatalogos);

        var result = await controller.ListarSucursales();
        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);

        var lista = Assert.IsAssignableFrom<IEnumerable<object>>(okResult.Value);
        Assert.NotEmpty(lista);
    }

    [Fact]
    public async Task Prueba2_AdminErp_ConsultaAsignaciones_DelUsuarioId20()
    {
        await using var db = CreateDbContext();
        var sucursal = new Sucursal { Id = 10, Codigo = "CEDI-CENTRAL", Nombre = "CEDI", TipoSucursal = "CEDI", Activo = true, Habilitado = true };
        var usuario20 = new Usuario
        {
            UsuarioId = 20,
            Nombre = "Operador",
            Apellidos = "Mass",
            Correo = "operador20@tiendasmass.pe",
            PasswordHash = "hash",
            EstadoCodigo = "ACTIVO",
            Habilitado = true,
            RowVersion = [1, 2, 3, 4, 5, 6, 7, 8]
        };
        var asignacion = new UsuarioSucursal
        {
            UsuarioId = 20,
            SucursalId = 10,
            EsPrincipal = true,
            PuedeConsultar = true,
            PuedeOperar = false,
            FechaInicio = DateTime.UtcNow.AddDays(-10),
            Habilitado = true,
            FechaCreacion = DateTime.UtcNow.AddDays(-10),
            CreadoPorUsuarioId = 1
        };
        db.AddRange(sucursal, usuario20, asignacion);
        await db.SaveChangesAsync();

        var hasher = new PasswordHasher<Usuario>();
        var seguridadService = new SeguridadService(db, hasher);
        var accessor = new HttpContextAccessor { HttpContext = new DefaultHttpContext { User = CreatePrincipal(1, RolesErp.Administrador) } };
        var scope = new SucursalScopeService(accessor, db);
        var config = new ConfigurationBuilder().Build();
        var controller = new SeguridadController(seguridadService, scope, db, config, NullLogger<SeguridadController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = accessor.HttpContext }
        };

        var result = await controller.ObtenerSucursalesUsuario(20);
        var okResult = Assert.IsType<OkObjectResult>(result);
        var dto = Assert.IsType<UsuarioSucursalesAdminDto>(okResult.Value);
        Assert.Equal(20, dto.UsuarioId);
        Assert.Single(dto.Asignaciones);
        Assert.Equal(10, dto.Asignaciones[0].SucursalId);
        Assert.False(dto.Asignaciones[0].PuedeOperar);
    }

    [Fact]
    public async Task Prueba3_AdminErp_CambiaPuedeOperarDeFalseATrue()
    {
        await using var db = CreateDbContext();
        var sucursal = new Sucursal { Id = 10, Codigo = "CEDI-CENTRAL", Nombre = "CEDI", TipoSucursal = "CEDI", Activo = true, Habilitado = true };
        var usuario20 = new Usuario
        {
            UsuarioId = 20,
            Nombre = "Operador",
            Apellidos = "Mass",
            Correo = "operador20@tiendasmass.pe",
            PasswordHash = "hash",
            EstadoCodigo = "ACTIVO",
            Habilitado = true,
            RowVersion = [1, 2, 3, 4, 5, 6, 7, 8]
        };
        var asignacion = new UsuarioSucursal
        {
            UsuarioId = 20,
            SucursalId = 10,
            EsPrincipal = true,
            PuedeConsultar = true,
            PuedeOperar = false,
            FechaInicio = DateTime.UtcNow.AddDays(-10),
            Habilitado = true,
            FechaCreacion = DateTime.UtcNow.AddDays(-10),
            CreadoPorUsuarioId = 1
        };
        db.AddRange(sucursal, usuario20, asignacion);
        await db.SaveChangesAsync();

        var hasher = new PasswordHasher<Usuario>();
        var seguridadService = new SeguridadService(db, hasher);
        var adminPrincipal = CreatePrincipal(1, RolesErp.Administrador);
        var accessor = new HttpContextAccessor { HttpContext = new DefaultHttpContext { User = adminPrincipal } };
        var scope = new SucursalScopeService(accessor, db);
        var config = new ConfigurationBuilder().Build();
        var controller = new SeguridadController(seguridadService, scope, db, config, NullLogger<SeguridadController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = accessor.HttpContext }
        };

        var updateDto = new ActualizarUsuarioSucursalesDto
        {
            RowVersionUsuario = Convert.ToBase64String(usuario20.RowVersion),
            Asignaciones =
            [
                new ActualizarUsuarioSucursalItemDto
                {
                    SucursalId = 10,
                    EsPrincipal = true,
                    PuedeConsultar = true,
                    PuedeOperar = true, // Cambio de false a true
                    FechaInicio = DateTime.UtcNow.AddDays(-10),
                    Habilitado = true
                }
            ]
        };

        var result = await controller.ActualizarSucursalesUsuario(20, updateDto);
        var okResult = Assert.IsType<OkObjectResult>(result);
        var adminDto = Assert.IsType<UsuarioSucursalesAdminDto>(okResult.Value);
        Assert.True(adminDto.Asignaciones[0].PuedeOperar);

        // Verificación de persistencia en base de datos y auditoría
        var persistido = await db.UsuarioSucursal.SingleAsync(x => x.UsuarioId == 20 && x.SucursalId == 10);
        Assert.True(persistido.PuedeOperar);
        Assert.Equal(1, persistido.ModificadoPorUsuarioId);
        Assert.NotNull(persistido.FechaModificacion);

        var usuarioActualizado = await db.Usuario.SingleAsync(x => x.UsuarioId == 20);
        Assert.Equal(1, usuarioActualizado.ModificadoPorUsuarioId);
        Assert.NotNull(usuarioActualizado.FechaModificacion);
    }

    [Fact]
    public void Prueba4_Auditor_Recibe403_AlAdministrarAsignaciones()
    {
        // Verificación declarativa de la política de autorización en el controlador
        var metodoObtener = typeof(SeguridadController).GetMethod(nameof(SeguridadController.ObtenerSucursalesUsuario));
        var authObtener = metodoObtener?.GetCustomAttributes(typeof(AuthorizeAttribute), false).Cast<AuthorizeAttribute>().FirstOrDefault();
        Assert.NotNull(authObtener);
        Assert.Contains(RolesErp.Administrador, authObtener.Roles);
        Assert.DoesNotContain(RolesErp.Auditor, authObtener.Roles);

        var metodoActualizar = typeof(SeguridadController).GetMethod(nameof(SeguridadController.ActualizarSucursalesUsuario));
        var authActualizar = metodoActualizar?.GetCustomAttributes(typeof(AuthorizeAttribute), false).Cast<AuthorizeAttribute>().FirstOrDefault();
        Assert.NotNull(authActualizar);
        Assert.Contains(RolesErp.Administrador, authActualizar.Roles);
        Assert.DoesNotContain(RolesErp.Auditor, authActualizar.Roles);
    }

    [Fact]
    public async Task Prueba5_AnalistaCxP_Recibe403_AlAdministrarseASiMismo()
    {
        // 1. Declarativo: ANALISTA_CXP no tiene el rol de administración de asignaciones
        var metodoActualizar = typeof(SeguridadController).GetMethod(nameof(SeguridadController.ActualizarSucursalesUsuario));
        var authActualizar = metodoActualizar?.GetCustomAttributes(typeof(AuthorizeAttribute), false).Cast<AuthorizeAttribute>().FirstOrDefault();
        Assert.NotNull(authActualizar);
        Assert.DoesNotContain("ANALISTA_CXP", authActualizar.Roles);

        // 2. Comportamiento en tiempo de ejecución: Regla anti-autoasignación
        await using var db = CreateDbContext();
        var usuario1 = new Usuario
        {
            UsuarioId = 1,
            Nombre = "Admin",
            Apellidos = "Mass",
            Correo = "admin@tiendasmass.pe",
            PasswordHash = "hash",
            EstadoCodigo = "ACTIVO",
            Habilitado = true,
            RowVersion = [1, 2, 3, 4, 5, 6, 7, 8]
        };
        db.Usuario.Add(usuario1);
        await db.SaveChangesAsync();

        var hasher = new PasswordHasher<Usuario>();
        var seguridadService = new SeguridadService(db, hasher);
        var actorAdmin1 = CreatePrincipal(1, RolesErp.Administrador);
        var accessor = new HttpContextAccessor { HttpContext = new DefaultHttpContext { User = actorAdmin1 } };
        var scope = new SucursalScopeService(accessor, db);
        var config = new ConfigurationBuilder().Build();
        var controller = new SeguridadController(seguridadService, scope, db, config, NullLogger<SeguridadController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = accessor.HttpContext }
        };

        var updateDto = new ActualizarUsuarioSucursalesDto
        {
            RowVersionUsuario = Convert.ToBase64String(usuario1.RowVersion),
            Asignaciones = []
        };

        // El usuario 1 intenta modificar al usuario 1 (él mismo) -> Regla anti-autoasignación
        var result = await controller.ActualizarSucursalesUsuario(1, updateDto);
        var statusResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status403Forbidden, statusResult.StatusCode);
    }

    [Fact]
    public void Prueba6_AdminErp_ContinuaRecibiendo403_EnEndpointsFinancieros()
    {
        var adminPrincipal = CreatePrincipal(1, RolesErp.Administrador);

        // Validar comprobantes
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/comprobantes-proveedor/1/validar-sunat"), "POST", adminPrincipal));

        // Generar CxP
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/comprobantes-proveedor/1/generar-cxp"), "POST", adminPrincipal));

        // Programar pagos
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/programaciones-pago"), "POST", adminPrincipal));

        // Autorizar pagos
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/programaciones-pago/1/autorizaciones/1/decidir"), "POST", adminPrincipal));

        // Ejecutar órdenes
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/ordenes-pago/1/ejecutar"), "POST", adminPrincipal));

        // Aplicar pagos
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/pagos-proveedor/1/aplicar"), "POST", adminPrincipal));

        // Contabilizar
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/asientos-contables/1/contabilizar"), "POST", adminPrincipal));
    }

    [Fact]
    public async Task Prueba8_Auditoria_UsaElUsuarioJwt()
    {
        await using var db = CreateDbContext();
        var sucursal = new Sucursal { Id = 10, Codigo = "CEDI-CENTRAL", Nombre = "CEDI", TipoSucursal = "CEDI", Activo = true, Habilitado = true };
        var usuario20 = new Usuario
        {
            UsuarioId = 20,
            Nombre = "Operador",
            Apellidos = "Mass",
            Correo = "operador20@tiendasmass.pe",
            PasswordHash = "hash",
            EstadoCodigo = "ACTIVO",
            Habilitado = true,
            RowVersion = [1, 2, 3, 4, 5, 6, 7, 8]
        };
        db.AddRange(sucursal, usuario20);
        await db.SaveChangesAsync();

        const int jwtActorId = 777;
        var hasher = new PasswordHasher<Usuario>();
        var seguridadService = new SeguridadService(db, hasher);
        var actorPrincipal = CreatePrincipal(jwtActorId, RolesErp.Administrador);
        var accessor = new HttpContextAccessor { HttpContext = new DefaultHttpContext { User = actorPrincipal } };
        var scope = new SucursalScopeService(accessor, db);
        var config = new ConfigurationBuilder().Build();
        var controller = new SeguridadController(seguridadService, scope, db, config, NullLogger<SeguridadController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = accessor.HttpContext }
        };

        var inicio = DateTime.UtcNow.AddDays(-1);
        var updateDto = new ActualizarUsuarioSucursalesDto
        {
            RowVersionUsuario = Convert.ToBase64String(usuario20.RowVersion),
            Asignaciones =
            [
                new ActualizarUsuarioSucursalItemDto
                {
                    SucursalId = 10,
                    EsPrincipal = true,
                    PuedeConsultar = true,
                    PuedeOperar = true,
                    FechaInicio = inicio,
                    Habilitado = true
                }
            ]
        };

        var result = await controller.ActualizarSucursalesUsuario(20, updateDto);
        Assert.IsType<OkObjectResult>(result);

        var asignacion = await db.UsuarioSucursal.SingleAsync(x => x.UsuarioId == 20 && x.SucursalId == 10);
        Assert.Equal(jwtActorId, asignacion.CreadoPorUsuarioId);
        Assert.NotEqual(default, asignacion.FechaCreacion);

        var usuarioDb = await db.Usuario.SingleAsync(x => x.UsuarioId == 20);
        Assert.Equal(jwtActorId, usuarioDb.ModificadoPorUsuarioId);
        Assert.NotNull(usuarioDb.FechaModificacion);
    }
}

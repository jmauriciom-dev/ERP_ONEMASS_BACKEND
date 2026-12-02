using System.Reflection;
using System.Text.Json;
using ERP_ONEMASS_BACKEND.Controllers.Seguridad;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Models.DTOs.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ERP_ONEMASS_BACKEND.Tests;

public sealed class SeguridadRecuperacionPasswordTests
{
    private const string PwdInicial = "ClaveInicialSegura#2026";
    private const string PwdNueva = "Frase Con Espacios Valida #2026";

    private sealed class SeguridadFixture : IAsyncDisposable
    {
        public ApplicationDbContext Db { get; }
        public IPasswordHasher<Usuario> Hasher { get; }
        public AuditoriaSeguridadService Auditoria { get; }
        public SeguridadService Servicio { get; }
        public string TempAuditFile { get; }

        public int AdminId => 2;
        public int AdminSecundarioId => 1;
        public int UsuarioOperativoId => 20;
        public int UsuarioInactivoId => 99;

        private SeguridadFixture(
            ApplicationDbContext db,
            IPasswordHasher<Usuario> hasher,
            AuditoriaSeguridadService auditoria,
            SeguridadService servicio,
            string tempAuditFile)
        {
            Db = db;
            Hasher = hasher;
            Auditoria = auditoria;
            Servicio = servicio;
            TempAuditFile = tempAuditFile;
        }

        public static async Task<SeguridadFixture> CrearAsync()
        {
            var tempFile = Path.Combine(Path.GetTempPath(), $"audit_seg_{Guid.NewGuid():N}.jsonl");
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Seguridad:RutaBitacoraAuditoria"] = tempFile
                })
                .Build();

            var opts = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase($"SegRec_{Guid.NewGuid():N}")
                .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                .Options;

            var db = new ApplicationDbContext(opts);
            var hasher = new PasswordHasher<Usuario>();
            var auditoria = new AuditoriaSeguridadService(NullLogger<AuditoriaSeguridadService>.Instance, config);
            var servicio = new SeguridadService(db, hasher, auditoria);

            var ahora = DateTime.UtcNow;
            byte[] rv = [1, 0, 0, 0, 0, 0, 0, 1];

            db.Rol.AddRange(RolesErp.Todos.Select(r => new Rol
            {
                RolId = r.Id,
                Codigo = r.Codigo,
                Nombre = r.Nombre,
                Activo = true
            }));

            var admin1 = new Usuario
            {
                UsuarioId = 1,
                UsuarioName = "admin1@tiendasmass.pe",
                Correo = "admin1@tiendasmass.pe",
                Nombre = "Admin",
                Apellidos = "Uno",
                TipoDocumento = "DNI",
                NumeroDocumento = "70000001",
                EstadoCodigo = "ACTIVO",
                Habilitado = true,
                FechaCreacion = ahora,
                RowVersion = rv.ToArray()
            };
            admin1.PasswordHash = hasher.HashPassword(admin1, PwdInicial);

            var admin2 = new Usuario
            {
                UsuarioId = 2,
                UsuarioName = "admin@tiendasmass.pe",
                Correo = "admin@tiendasmass.pe",
                Nombre = "Admin",
                Apellidos = "Principal",
                TipoDocumento = "DNI",
                NumeroDocumento = "70000002",
                EstadoCodigo = "ACTIVO",
                Habilitado = true,
                FechaCreacion = ahora,
                RowVersion = rv.ToArray()
            };
            admin2.PasswordHash = hasher.HashPassword(admin2, PwdInicial);

            var operativo = new Usuario
            {
                UsuarioId = 20,
                UsuarioName = "cajero@tiendasmass.pe",
                Correo = "cajero@tiendasmass.pe",
                Nombre = "Cajero",
                Apellidos = "Operativo",
                TipoDocumento = "DNI",
                NumeroDocumento = "70000020",
                EstadoCodigo = "ACTIVO",
                Habilitado = true,
                FechaCreacion = ahora,
                RowVersion = rv.ToArray()
            };
            operativo.PasswordHash = hasher.HashPassword(operativo, PwdInicial);

            var inactivo = new Usuario
            {
                UsuarioId = 99,
                UsuarioName = "inactivo@tiendasmass.pe",
                Correo = "inactivo@tiendasmass.pe",
                Nombre = "Usuario",
                Apellidos = "Inactivo",
                TipoDocumento = "DNI",
                NumeroDocumento = "70000099",
                EstadoCodigo = "INACTIVO",
                Habilitado = false,
                FechaCreacion = ahora,
                RowVersion = rv.ToArray()
            };
            inactivo.PasswordHash = hasher.HashPassword(inactivo, PwdInicial);

            db.Usuario.AddRange(admin1, admin2, operativo, inactivo);
            db.UsuarioRol.AddRange(
                new UsuarioRol { UsuarioId = 1, RolId = 22 },
                new UsuarioRol { UsuarioId = 2, RolId = 22 },
                new UsuarioRol { UsuarioId = 20, RolId = 29 },
                new UsuarioRol { UsuarioId = 99, RolId = 29 });

            await db.SaveChangesAsync();
            return new SeguridadFixture(db, hasher, auditoria, servicio, tempFile);
        }

        public async ValueTask DisposeAsync()
        {
            await Db.DisposeAsync();
            if (File.Exists(TempAuditFile))
            {
                try { File.Delete(TempAuditFile); } catch { }
            }
        }
    }

    [Fact]
    public async Task RecuperacionLocal_UsuarioInexistente_DevuelveNoEncontrado()
    {
        await using var fx = await SeguridadFixture.CrearAsync();

        var ex = await Assert.ThrowsAsync<SeguridadTerritorialException>(() =>
            fx.Servicio.RestablecerPasswordRecuperacionLocalAsync(
                "noexiste@tiendasmass.pe",
                PwdNueva,
                PwdNueva,
                "Recuperación de prueba",
                "Development",
                autorizacionExplicitaProduccion: false));

        Assert.Equal(TipoErrorSeguridadTerritorial.NoEncontrado, ex.Tipo);
    }

    [Fact]
    public async Task RecuperacionLocal_UsuarioDeshabilitado_DevuelveConflicto()
    {
        await using var fx = await SeguridadFixture.CrearAsync();

        var ex = await Assert.ThrowsAsync<SeguridadTerritorialException>(() =>
            fx.Servicio.RestablecerPasswordRecuperacionLocalAsync(
                "inactivo@tiendasmass.pe",
                PwdNueva,
                PwdNueva,
                "Intento sobre cuenta deshabilitada",
                "Development",
                autorizacionExplicitaProduccion: false));

        Assert.Equal(TipoErrorSeguridadTerritorial.Conflicto, ex.Tipo);
    }

    [Fact]
    public async Task RecuperacionLocal_ContrasenaYConfirmacionDiferentes_DevuelveDatosInvalidos()
    {
        await using var fx = await SeguridadFixture.CrearAsync();

        var ex = await Assert.ThrowsAsync<SeguridadTerritorialException>(() =>
            fx.Servicio.RestablecerPasswordRecuperacionLocalAsync(
                "admin@tiendasmass.pe",
                PwdNueva,
                PwdNueva + "!",
                "Confirmación distinta",
                "Development",
                autorizacionExplicitaProduccion: false));

        Assert.Equal(TipoErrorSeguridadTerritorial.DatosInvalidos, ex.Tipo);
    }

    [Theory]
    [InlineData("corta123")]
    [InlineData("11caracter.")]
    [InlineData("            ")]
    [InlineData("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA")]
    public async Task RecuperacionLocal_PoliticaLongitudYEspacios_RechazaInvalidas(string candidata)
    {
        await using var fx = await SeguridadFixture.CrearAsync();

        var ex = await Assert.ThrowsAsync<SeguridadTerritorialException>(() =>
            fx.Servicio.RestablecerPasswordRecuperacionLocalAsync(
                "admin@tiendasmass.pe",
                candidata,
                candidata,
                "Validación política",
                "Development",
                autorizacionExplicitaProduccion: false));

        Assert.Equal(TipoErrorSeguridadTerritorial.DatosInvalidos, ex.Tipo);
    }

    [Fact]
    public async Task RecuperacionLocal_ContrasenaIgualALaActual_Rechazada()
    {
        await using var fx = await SeguridadFixture.CrearAsync();

        var ex = await Assert.ThrowsAsync<SeguridadTerritorialException>(() =>
            fx.Servicio.RestablecerPasswordRecuperacionLocalAsync(
                "admin@tiendasmass.pe",
                PwdInicial,
                PwdInicial,
                "Intento reutilizar contraseña actual",
                "Development",
                autorizacionExplicitaProduccion: false));

        Assert.Equal(TipoErrorSeguridadTerritorial.DatosInvalidos, ex.Tipo);
    }

    [Fact]
    public async Task RecuperacionLocal_Exito_HashOficial_LoginNuevo_RechazaAnterior_RevocaSesiones_Y_AuditaSinSecretos()
    {
        await using var fx = await SeguridadFixture.CrearAsync();

        var sesionPrevia = await fx.Servicio.LoginAsync(new LoginDto("admin@tiendasmass.pe", PwdInicial));
        Assert.NotNull(sesionPrevia);
        var hashTokenPrevio = SeguridadService.HashToken(sesionPrevia!.Token);

        var motivo = "Recuperación administrativa para continuar validación Fase 3";
        var res = await fx.Servicio.RestablecerPasswordRecuperacionLocalAsync(
            "admin@tiendasmass.pe",
            PwdNueva,
            PwdNueva,
            motivo,
            "Development",
            autorizacionExplicitaProduccion: false,
            actorTecnico: "operador@dev-host");

        Assert.Equal(fx.AdminId, res.UsuarioId);
        Assert.Equal("admin@tiendasmass.pe", res.Correo);
        Assert.Equal(1, res.SesionesRevocadas);

        // Hash oficial PBKDF2 de IPasswordHasher<Usuario>
        var usuarioDb = await fx.Db.Usuario.AsNoTracking().FirstAsync(u => u.UsuarioId == fx.AdminId);
        Assert.Equal(PasswordVerificationResult.Success, fx.Hasher.VerifyHashedPassword(usuarioDb, usuarioDb.PasswordHash, PwdNueva));

        // Contraseña anterior rechazada
        Assert.Null(await fx.Servicio.LoginAsync(new LoginDto("admin@tiendasmass.pe", PwdInicial)));

        // Login con nueva contraseña exitoso
        var sesionNueva = await fx.Servicio.LoginAsync(new LoginDto("admin@tiendasmass.pe", PwdNueva));
        Assert.NotNull(sesionNueva);

        // Sesión previa revocada en BD
        var filaPrevia = await fx.Db.SesionUsuario.AsNoTracking().FirstAsync(s => s.TokenHash == hashTokenPrevio);
        Assert.NotNull(filaPrevia.RevocadaUtc);

        // Auditoría completa y sin secretos (ni contraseña nueva/anterior ni hash)
        var eventos = fx.Auditoria.ObtenerEventosRecientes();
        var ev = Assert.Single(eventos, e => e.Resultado == "EXITOSO" && e.UsuarioIdAfectado == fx.AdminId);
        Assert.Equal("RECUPERACION_LOCAL_CLI", ev.TipoOperacion);
        Assert.Equal("admin@tiendasmass.pe", ev.CorreoAfectado);
        Assert.Equal(motivo, ev.Motivo);
        Assert.Equal("Development", ev.Ambiente);
        Assert.Equal("operador@dev-host", ev.ActorTecnico);
        Assert.Equal(1, ev.SesionesRevocadas);

        var jsonDto = JsonSerializer.Serialize(res);
        var jsonAudit = await File.ReadAllTextAsync(fx.TempAuditFile);
        Assert.DoesNotContain(PwdNueva, jsonDto, StringComparison.Ordinal);
        Assert.DoesNotContain(PwdInicial, jsonDto, StringComparison.Ordinal);
        Assert.DoesNotContain(usuarioDb.PasswordHash, jsonDto, StringComparison.Ordinal);
        Assert.DoesNotContain(PwdNueva, jsonAudit, StringComparison.Ordinal);
        Assert.DoesNotContain(PwdInicial, jsonAudit, StringComparison.Ordinal);
        Assert.DoesNotContain(usuarioDb.PasswordHash, jsonAudit, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RecuperacionLocal_ProductionSinAutorizacion_Rechazada_Y_ConAutorizacionPermitida()
    {
        await using var fx = await SeguridadFixture.CrearAsync();

        var ex = await Assert.ThrowsAsync<SeguridadTerritorialException>(() =>
            fx.Servicio.RestablecerPasswordRecuperacionLocalAsync(
                "admin@tiendasmass.pe",
                PwdNueva,
                PwdNueva,
                "Intento en producción sin permiso",
                "Production",
                autorizacionExplicitaProduccion: false));

        Assert.Equal(TipoErrorSeguridadTerritorial.Prohibido, ex.Tipo);
        Assert.Contains(fx.Auditoria.ObtenerEventosRecientes(), e => e.Resultado == "RECHAZADO_AMBIENTE");

        var ok = await fx.Servicio.RestablecerPasswordRecuperacionLocalAsync(
            "admin@tiendasmass.pe",
            PwdNueva,
            PwdNueva,
            "Autorización explícita temporal",
            "Production",
            autorizacionExplicitaProduccion: true);

        Assert.Equal(fx.AdminId, ok.UsuarioId);
    }

    [Theory]
    [InlineData("CONTADOR")]
    [InlineData("CONTADOR_GENERAL")]
    [InlineData("EJECUTOR_TESORERIA")]
    [InlineData("AUDITOR")]
    [InlineData("GERENCIA")]
    [InlineData("ACCESO_GENERAL_PRUEBAS")]
    public async Task EndpointAdmin_RolNoAutorizado_RechazadoConProhibido(string rolNoAutorizado)
    {
        await using var fx = await SeguridadFixture.CrearAsync();
        var objetivo = await fx.Db.Usuario.AsNoTracking().FirstAsync(u => u.UsuarioId == fx.UsuarioOperativoId);

        var ex = await Assert.ThrowsAsync<SeguridadTerritorialException>(() =>
            fx.Servicio.RestablecerPasswordPorAdminAsync(
                fx.UsuarioOperativoId,
                new RestablecerPasswordAdminDto
                {
                    NuevaContrasena = PwdNueva,
                    ConfirmarContrasena = PwdNueva,
                    Motivo = "Intento sin rol ADMIN_ERP",
                    RowVersionUsuario = Convert.ToBase64String(objetivo.RowVersion)
                },
                fx.AdminSecundarioId,
                [rolNoAutorizado],
                "Development"));

        Assert.Equal(TipoErrorSeguridadTerritorial.Prohibido, ex.Tipo);

        var metodo = typeof(SeguridadController).GetMethod(nameof(SeguridadController.RestablecerPasswordAdmin))!;
        var auth = metodo.GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(auth);
        Assert.Equal(RolesErp.Administrador, auth!.Roles);
    }

    [Fact]
    public async Task EndpointAdmin_Autorestablecimiento_RechazadoConProhibido()
    {
        await using var fx = await SeguridadFixture.CrearAsync();
        var admin = await fx.Db.Usuario.AsNoTracking().FirstAsync(u => u.UsuarioId == fx.AdminId);

        var ex = await Assert.ThrowsAsync<SeguridadTerritorialException>(() =>
            fx.Servicio.RestablecerPasswordPorAdminAsync(
                fx.AdminId,
                new RestablecerPasswordAdminDto
                {
                    NuevaContrasena = PwdNueva,
                    ConfirmarContrasena = PwdNueva,
                    Motivo = "Auto restablecimiento prohibido",
                    RowVersionUsuario = Convert.ToBase64String(admin.RowVersion)
                },
                fx.AdminId,
                [RolesErp.Administrador],
                "Development"));

        Assert.Equal(TipoErrorSeguridadTerritorial.Prohibido, ex.Tipo);
        Assert.Contains(fx.Auditoria.ObtenerEventosRecientes(), e => e.Resultado == "RECHAZADO_AUTORESTABLECIMIENTO");
    }

    [Fact]
    public async Task EndpointAdmin_RowVersionObsoleto_DevuelveConflicto_Y_ExitoRevocaSesiones()
    {
        await using var fx = await SeguridadFixture.CrearAsync();
        var sesionOp = await fx.Servicio.LoginAsync(new LoginDto("cajero@tiendasmass.pe", PwdInicial));
        Assert.NotNull(sesionOp);

        var objetivo = await fx.Db.Usuario.AsNoTracking().FirstAsync(u => u.UsuarioId == fx.UsuarioOperativoId);
        var rvActual = Convert.ToBase64String(objetivo.RowVersion);
        var rvObsoleto = Convert.ToBase64String([9, 9, 9, 9, 9, 9, 9, 9]);

        var exRv = await Assert.ThrowsAsync<SeguridadTerritorialException>(() =>
            fx.Servicio.RestablecerPasswordPorAdminAsync(
                fx.UsuarioOperativoId,
                new RestablecerPasswordAdminDto
                {
                    NuevaContrasena = PwdNueva,
                    ConfirmarContrasena = PwdNueva,
                    Motivo = "Prueba concurrencia",
                    RowVersionUsuario = rvObsoleto
                },
                fx.AdminId,
                [RolesErp.Administrador],
                "Development"));

        Assert.Equal(TipoErrorSeguridadTerritorial.Conflicto, exRv.Tipo);

        var res = await fx.Servicio.RestablecerPasswordPorAdminAsync(
            fx.UsuarioOperativoId,
            new RestablecerPasswordAdminDto
            {
                NuevaContrasena = PwdNueva,
                ConfirmarContrasena = PwdNueva,
                Motivo = "Restablecimiento por administrador",
                RowVersionUsuario = rvActual
            },
            fx.AdminId,
            [RolesErp.Administrador],
            "Development",
            "admin@tiendasmass.pe");

        Assert.Equal(fx.UsuarioOperativoId, res.UsuarioId);
        Assert.Equal(1, res.SesionesRevocadas);
        Assert.NotEqual(rvActual, res.RowVersionUsuario);
        Assert.Null(await fx.Servicio.LoginAsync(new LoginDto("cajero@tiendasmass.pe", PwdInicial)));
        Assert.NotNull(await fx.Servicio.LoginAsync(new LoginDto("cajero@tiendasmass.pe", PwdNueva)));
    }
}

using System.Net;
using System.Reflection;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using ERP_ONEMASS_BACKEND.Controllers.Seguridad;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Migrations;
using ERP_ONEMASS_BACKEND.Models.DTOs.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace ERP_ONEMASS_BACKEND.Tests;

public sealed class RestablecerContrasenaAdminTests
{
    private const string PwdInicial = "ClaveInicial#2026";
    private const string PwdTemporal = "TemporalReset#2026";
    private const string PwdUsuarioFinal = "UsuarioFinal!2027";

    [Fact]
    public async Task AdminErp_RestableceContrasenaOtroUsuario_GlobalSinSucursales_ActualizaCamposYHash()
    {
        await using var fx = await AdminResetFixture.CrearAsync();
        var sesionExistente = await fx.Servicio.LoginAsync(new LoginDto("cajero@tiendasmass.pe", PwdInicial));
        Assert.NotNull(sesionExistente);

        var objetivoAntes = await fx.Db.Usuario.AsNoTracking().SingleAsync(u => u.UsuarioId == fx.OperadorId);
        var ctrl = fx.CrearController(fx.AdminId, "admin@tiendasmass.pe", [RolesErp.Administrador], "10.20.30.40");

        var antesUtc = DateTime.UtcNow.AddSeconds(-1);
        var actionResult = await ctrl.RestablecerContrasenaAdmin(
            fx.OperadorId,
            new RestablecerContrasenaAdminRequestDto
            {
                NuevaContrasena = PwdTemporal,
                ConfirmarContrasena = PwdTemporal,
                DebeCambiarContrasena = true,
                CerrarSesiones = true,
                RowVersionUsuario = Convert.ToBase64String(objetivoAntes.RowVersion)
            });

        var ok = Assert.IsType<OkObjectResult>(actionResult);
        var dto = Assert.IsType<RestablecerContrasenaAdminResponseDto>(ok.Value);

        Assert.Equal(fx.OperadorId, dto.UsuarioId);
        Assert.Equal("cajero@tiendasmass.pe", dto.Correo);
        Assert.True(dto.DebeCambiarPassword);
        Assert.True(dto.RequiereCambioContrasena);
        Assert.True(dto.CerrarSesionesSolicitado);
        Assert.Equal(1, dto.SesionesRevocadas);
        Assert.Equal(fx.AdminId, dto.ModificadoPorUsuarioId);
        Assert.True(dto.PasswordActualizadaEnUtc >= antesUtc);
        Assert.True(dto.FechaModificacionUtc >= antesUtc);
        Assert.NotEqual(Convert.ToBase64String(objetivoAntes.RowVersion), dto.RowVersionUsuario);

        var objetivoDespues = await fx.Db.Usuario.AsNoTracking().SingleAsync(u => u.UsuarioId == fx.OperadorId);
        Assert.NotEqual(objetivoAntes.PasswordHash, objetivoDespues.PasswordHash);
        Assert.NotEqual(PwdTemporal, objetivoDespues.PasswordHash);
        Assert.DoesNotContain(PwdTemporal, objetivoDespues.PasswordHash, StringComparison.Ordinal);
        Assert.Equal(PasswordVerificationResult.Success, fx.Hasher.VerifyHashedPassword(objetivoDespues, objetivoDespues.PasswordHash, PwdTemporal));
        Assert.True(objetivoDespues.DebeCambiarPassword);
        Assert.NotNull(objetivoDespues.PasswordActualizadaEn);
        Assert.NotNull(objetivoDespues.FechaModificacion);
        Assert.Equal(fx.AdminId, objetivoDespues.ModificadoPorUsuarioId);

        // Respuesta HTTP serializada no expone secretos
        var json = JsonSerializer.Serialize(dto);
        Assert.DoesNotContain(PwdTemporal, json, StringComparison.Ordinal);
        Assert.DoesNotContain(objetivoDespues.PasswordHash, json, StringComparison.Ordinal);
        Assert.DoesNotContain("PasswordHash", json, StringComparison.OrdinalIgnoreCase);

        // Ninguna sucursal asignada fue necesaria (operación corporativa/global)
        Assert.Equal(0, await fx.Db.UsuarioSucursal.CountAsync());
    }

    [Theory]
    [InlineData("CONTADOR")]
    [InlineData("CONTADOR_GENERAL")]
    [InlineData("ANALISTA_CXP")]
    [InlineData("AUDITOR")]
    [InlineData("GERENCIA")]
    [InlineData("ACCESO_GENERAL_PRUEBAS")]
    public async Task UsuarioSinAdminErp_Recibe403_EnMiddlewareYServicio(string rolNoAdmin)
    {
        await using var fx = await AdminResetFixture.CrearAsync();

        var principal = CrearPrincipal(fx.OperadorId, "cajero@tiendasmass.pe", [rolNoAdmin]);
        var status = await AutorizarAccionAsync(
            typeof(SeguridadController),
            nameof(SeguridadController.RestablecerContrasenaAdmin),
            principal);

        Assert.Equal(StatusCodes.Status403Forbidden, status);

        var ctrl = fx.CrearController(999, "otro@tiendasmass.pe", [rolNoAdmin], "10.0.0.5");
        var res = await ctrl.RestablecerContrasenaAdmin(
            fx.OperadorId,
            new RestablecerContrasenaAdminRequestDto
            {
                NuevaContrasena = PwdTemporal,
                ConfirmarContrasena = PwdTemporal
            });

        var obj = Assert.IsType<ObjectResult>(res);
        Assert.Equal(StatusCodes.Status403Forbidden, obj.StatusCode);
    }

    [Fact]
    public async Task SolicitudSinAutenticacion_Recibe401_EnMiddlewareYHandler()
    {
        await using var fx = await AdminResetFixture.CrearAsync();

        var anonimo = new ClaimsPrincipal(new ClaimsIdentity());
        var statusAdmin = await AutorizarAccionAsync(
            typeof(SeguridadController),
            nameof(SeguridadController.RestablecerContrasenaAdmin),
            anonimo);
        var statusCambio = await AutorizarAccionAsync(
            typeof(SeguridadController),
            nameof(SeguridadController.CambiarContrasenaObligatorio),
            anonimo);

        Assert.Equal(StatusCodes.Status401Unauthorized, statusAdmin);
        Assert.Equal(StatusCodes.Status401Unauthorized, statusCambio);

        var authSinHeader = await AutenticarConHandlerAsync(fx.Db, headerAuthorization: null);
        Assert.False(authSinHeader.Succeeded);

        var authInvalido = await AutenticarConHandlerAsync(fx.Db, headerAuthorization: "Bearer token-invalido");
        Assert.False(authInvalido.Succeeded);
    }

    [Fact]
    public async Task Administrador_NoPuedeRestablecerSuPropiaContrasena_Retorna403YAudita()
    {
        await using var fx = await AdminResetFixture.CrearAsync();
        var ctrl = fx.CrearController(fx.AdminId, "admin@tiendasmass.pe", [RolesErp.Administrador], "192.168.1.50");

        var res = await ctrl.RestablecerContrasenaAdmin(
            fx.AdminId,
            new RestablecerContrasenaAdminRequestDto
            {
                NuevaContrasena = PwdTemporal,
                ConfirmarContrasena = PwdTemporal
            });

        var obj = Assert.IsType<ObjectResult>(res);
        Assert.Equal(StatusCodes.Status403Forbidden, obj.StatusCode);

        var evento = Assert.Single(fx.Auditoria.ObtenerEventosRecientes(), e => e.TipoOperacion == "USER_PASSWORD_RESET");
        Assert.Equal("RECHAZADO_AUTORESTABLECIMIENTO", evento.Resultado);
        Assert.Equal(fx.AdminId, evento.ActorUsuarioId);
        Assert.Equal(fx.AdminId, evento.UsuarioIdAfectado);
    }

    [Fact]
    public async Task UsuarioInexistente_Devuelve404()
    {
        await using var fx = await AdminResetFixture.CrearAsync();
        var ctrl = fx.CrearController(fx.AdminId, "admin@tiendasmass.pe", [RolesErp.Administrador], "127.0.0.1");

        var res = await ctrl.RestablecerContrasenaAdmin(
            999999,
            new RestablecerContrasenaAdminRequestDto
            {
                NuevaContrasena = PwdTemporal,
                ConfirmarContrasena = PwdTemporal
            });

        Assert.IsType<NotFoundObjectResult>(res);
    }

    [Theory]
    [InlineData(98)] // Habilitado = false
    [InlineData(99)] // EstadoCodigo = INACTIVO
    public async Task UsuarioDeshabilitadoOInactivo_EsRechazado(int usuarioObjetivoId)
    {
        await using var fx = await AdminResetFixture.CrearAsync();
        var ctrl = fx.CrearController(fx.AdminId, "admin@tiendasmass.pe", [RolesErp.Administrador], "127.0.0.1");

        var res = await ctrl.RestablecerContrasenaAdmin(
            usuarioObjetivoId,
            new RestablecerContrasenaAdminRequestDto
            {
                NuevaContrasena = PwdTemporal,
                ConfirmarContrasena = PwdTemporal
            });

        Assert.IsType<ConflictObjectResult>(res);
    }

    [Fact]
    public async Task ContrasenasDiferentes_SonRechazadasCon400()
    {
        await using var fx = await AdminResetFixture.CrearAsync();
        var ctrl = fx.CrearController(fx.AdminId, "admin@tiendasmass.pe", [RolesErp.Administrador], "127.0.0.1");

        var res = await ctrl.RestablecerContrasenaAdmin(
            fx.OperadorId,
            new RestablecerContrasenaAdminRequestDto
            {
                NuevaContrasena = PwdTemporal,
                ConfirmarContrasena = PwdTemporal + "X"
            });

        Assert.IsType<BadRequestObjectResult>(res);
    }

    [Theory]
    [InlineData("")]
    [InlineData("            ")]
    [InlineData("Cort@123")]                   // menos de 12 caracteres
    [InlineData("sinmayuscula#2026")]          // sin mayúscula
    [InlineData("SINMINUSCULA#2026")]          // sin minúscula
    [InlineData("SinDigitoSegura#")]           // sin número
    [InlineData("SinCaracterEspecial2026")]    // sin carácter especial
    [InlineData(" EspacioInicio#2026")]        // espacio al inicio
    [InlineData("EspacioFinal#2026 ")]         // espacio al final
    [InlineData("ClaveCon_cajero_#2026")]      // contiene parte local antes de @ / usuarioName
    [InlineData("Mi cajero@tiendasmass.pe!1")] // contiene correo completo
    [InlineData(PwdInicial)]                   // igual a contraseña actual
    public async Task ContrasenaFueraDePoliticaOIdentidad_EsRechazadaCon400(string candidata)
    {
        await using var fx = await AdminResetFixture.CrearAsync();
        var ctrl = fx.CrearController(fx.AdminId, "admin@tiendasmass.pe", [RolesErp.Administrador], "127.0.0.1");

        var res = await ctrl.RestablecerContrasenaAdmin(
            fx.OperadorId,
            new RestablecerContrasenaAdminRequestDto
            {
                NuevaContrasena = candidata,
                ConfirmarContrasena = candidata
            });

        Assert.IsType<BadRequestObjectResult>(res);
    }

    [Fact]
    public async Task LoginReal_VerificaNuevoHash_RechazaAnterior_Y_RetornaBanderaCambioObligatorio()
    {
        await using var fx = await AdminResetFixture.CrearAsync();
        var ctrl = fx.CrearController(fx.AdminId, "admin@tiendasmass.pe", [RolesErp.Administrador], "10.0.0.8");

        var resReset = Assert.IsType<OkObjectResult>(await ctrl.RestablecerContrasenaAdmin(
            fx.OperadorId,
            new RestablecerContrasenaAdminRequestDto
            {
                NuevaContrasena = PwdTemporal,
                ConfirmarContrasena = PwdTemporal,
                DebeCambiarContrasena = true,
                CerrarSesiones = true
            }));
        Assert.IsType<RestablecerContrasenaAdminResponseDto>(resReset.Value);

        // Contraseña anterior falla
        Assert.Null(await fx.Servicio.LoginAsync(new LoginDto("cajero@tiendasmass.pe", PwdInicial)));

        // Login con nueva contraseña funciona e indica requiereCambioContrasena = true
        var sesion = await fx.Servicio.LoginAsync(new LoginDto("cajero@tiendasmass.pe", PwdTemporal));
        Assert.NotNull(sesion);
        Assert.True(sesion!.RequiereCambioContrasena);
        Assert.True(sesion.Usuario.RequiereCambioContrasena);
        Assert.NotNull(sesion.Usuario.PasswordActualizadaEnUtc);
    }

    [Fact]
    public async Task CerrarSesionesTrue_RevocaSesionesEnBdYRechazaToken_CerrarSesionesFalse_MantieneSesiones()
    {
        await using var fx = await AdminResetFixture.CrearAsync();
        var sesion1 = await fx.Servicio.LoginAsync(new LoginDto("cajero@tiendasmass.pe", PwdInicial));
        Assert.NotNull(sesion1);

        var authAntes = await AutenticarConHandlerAsync(fx.Db, $"Bearer {sesion1!.Token}");
        Assert.True(authAntes.Succeeded);

        var ctrl = fx.CrearController(fx.AdminId, "admin@tiendasmass.pe", [RolesErp.Administrador], "10.0.0.11");

        // Caso cerrarSesiones = false: mantiene sesiones existentes y no exige cambio
        var resNoCerrar = Assert.IsType<OkObjectResult>(await ctrl.RestablecerContrasenaAdmin(
            fx.OperadorId,
            new RestablecerContrasenaAdminRequestDto
            {
                NuevaContrasena = PwdTemporal,
                ConfirmarContrasena = PwdTemporal,
                DebeCambiarContrasena = false,
                CerrarSesiones = false
            }));
        var dtoNoCerrar = Assert.IsType<RestablecerContrasenaAdminResponseDto>(resNoCerrar.Value);
        Assert.Equal(0, dtoNoCerrar.SesionesRevocadas);
        Assert.False(dtoNoCerrar.DebeCambiarPassword);

        var authDespuesFalse = await AutenticarConHandlerAsync(fx.Db, $"Bearer {sesion1.Token}");
        Assert.True(authDespuesFalse.Succeeded);

        // Caso cerrarSesiones = true: revoca todas las sesiones previas de forma inmediata
        var resCerrar = Assert.IsType<OkObjectResult>(await ctrl.RestablecerContrasenaAdmin(
            fx.OperadorId,
            new RestablecerContrasenaAdminRequestDto
            {
                NuevaContrasena = PwdUsuarioFinal,
                ConfirmarContrasena = PwdUsuarioFinal,
                DebeCambiarContrasena = true,
                CerrarSesiones = true
            }));
        var dtoCerrar = Assert.IsType<RestablecerContrasenaAdminResponseDto>(resCerrar.Value);
        Assert.Equal(1, dtoCerrar.SesionesRevocadas);
        Assert.True(dtoCerrar.DebeCambiarPassword);

        var authDespuesTrue = await AutenticarConHandlerAsync(fx.Db, $"Bearer {sesion1.Token}");
        Assert.False(authDespuesTrue.Succeeded);
    }

    [Fact]
    public async Task CambioObligatorio_RestringeRutasNormales_PermiteMeLogoutYCambio_YLuegoLiberaAcceso()
    {
        await using var fx = await AdminResetFixture.CrearAsync();
        var ctrlAdmin = fx.CrearController(fx.AdminId, "admin@tiendasmass.pe", [RolesErp.Administrador], "10.0.0.15");

        Assert.IsType<OkObjectResult>(await ctrlAdmin.RestablecerContrasenaAdmin(
            fx.OperadorId,
            new RestablecerContrasenaAdminRequestDto
            {
                NuevaContrasena = PwdTemporal,
                ConfirmarContrasena = PwdTemporal,
                DebeCambiarContrasena = true,
                CerrarSesiones = true
            }));

        // Sesiones activas en dos dispositivos
        var sesionActual = await fx.Servicio.LoginAsync(new LoginDto("cajero@tiendasmass.pe", PwdTemporal));
        var otraSesion = await fx.Servicio.LoginAsync(new LoginDto("cajero@tiendasmass.pe", PwdTemporal));
        Assert.NotNull(sesionActual);
        Assert.NotNull(otraSesion);

        var authRestringida = await AutenticarConHandlerAsync(fx.Db, $"Bearer {sesionActual!.Token}");
        Assert.True(authRestringida.Succeeded);
        var principalRestringida = authRestringida.Principal!;
        Assert.True(principalRestringida.HasClaim(SesionAuthenticationHandler.ClaimDebeCambiarPassword, "true"));

        // Mientras DebeCambiarPassword == true, se bloquean rutas operativas y de administración
        Assert.True(PoliticaAccesoCambioPasswordObligatorio.DebeBloquearSolicitud("/api/proveedores", "GET", principalRestringida));
        Assert.True(PoliticaAccesoCambioPasswordObligatorio.DebeBloquearSolicitud("/api/contabilidad/asientos", "GET", principalRestringida));
        Assert.True(PoliticaAccesoCambioPasswordObligatorio.DebeBloquearSolicitud("/api/seguridad/usuarios", "GET", principalRestringida));

        // Pero sí se permiten me, logout, salud y cambiar-contrasena-obligatorio
        Assert.False(PoliticaAccesoCambioPasswordObligatorio.DebeBloquearSolicitud("/api/seguridad/me", "GET", principalRestringida));
        Assert.False(PoliticaAccesoCambioPasswordObligatorio.DebeBloquearSolicitud("/api/seguridad/logout", "POST", principalRestringida));
        Assert.False(PoliticaAccesoCambioPasswordObligatorio.DebeBloquearSolicitud("/api/seguridad/cambiar-contrasena-obligatorio", "POST", principalRestringida));
        Assert.False(PoliticaAccesoCambioPasswordObligatorio.DebeBloquearSolicitud("/api/salud", "GET", principalRestringida));

        // No puede reutilizar la contraseña temporal en el cambio obligatorio
        var ctrlUsuario = fx.CrearController(
            fx.OperadorId,
            "cajero@tiendasmass.pe",
            ["CAJERO_TESORERIA"],
            "172.16.0.99",
            bearerToken: sesionActual.Token);

        Assert.IsType<BadRequestObjectResult>(await ctrlUsuario.CambiarContrasenaObligatorio(new CambiarContrasenaObligatorioDto
        {
            NuevaContrasena = PwdTemporal,
            ConfirmarContrasena = PwdTemporal
        }));

        // Completa el cambio obligatorio con una contraseña válida
        var cambioRes = Assert.IsType<OkObjectResult>(await ctrlUsuario.CambiarContrasenaObligatorio(new CambiarContrasenaObligatorioDto
        {
            NuevaContrasena = PwdUsuarioFinal,
            ConfirmarContrasena = PwdUsuarioFinal
        }));
        var cambioDto = Assert.IsType<CambiarContrasenaObligatorioResultadoDto>(cambioRes.Value);
        Assert.False(cambioDto.DebeCambiarPassword);
        Assert.False(cambioDto.RequiereCambioContrasena);
        Assert.Equal(1, cambioDto.OtrasSesionesRevocadas);

        var usuarioDb = await fx.Db.Usuario.AsNoTracking().SingleAsync(u => u.UsuarioId == fx.OperadorId);
        Assert.False(usuarioDb.DebeCambiarPassword);
        Assert.NotNull(usuarioDb.PasswordActualizadaEn);
        Assert.NotNull(usuarioDb.FechaModificacion);
        Assert.Equal(fx.OperadorId, usuarioDb.ModificadoPorUsuarioId);
        Assert.Equal(PasswordVerificationResult.Success, fx.Hasher.VerifyHashedPassword(usuarioDb, usuarioDb.PasswordHash, PwdUsuarioFinal));

        // La sesión actual sigue válida y ya NO tiene restricción; la otra sesión fue revocada
        var authActualPost = await AutenticarConHandlerAsync(fx.Db, $"Bearer {sesionActual.Token}");
        Assert.True(authActualPost.Succeeded);
        Assert.False(authActualPost.Principal!.HasClaim(SesionAuthenticationHandler.ClaimDebeCambiarPassword, "true"));
        Assert.False(PoliticaAccesoCambioPasswordObligatorio.DebeBloquearSolicitud("/api/proveedores", "GET", authActualPost.Principal));

        var authOtraPost = await AutenticarConHandlerAsync(fx.Db, $"Bearer {otraSesion!.Token}");
        Assert.False(authOtraPost.Succeeded);

        // Si intenta llamar de nuevo a cambiar-contrasena-obligatorio cuando ya no aplica -> 400
        Assert.IsType<BadRequestObjectResult>(await ctrlUsuario.CambiarContrasenaObligatorio(new CambiarContrasenaObligatorioDto
        {
            NuevaContrasena = "OtraClaveSegura#2028",
            ConfirmarContrasena = "OtraClaveSegura#2028"
        }));
    }

    [Fact]
    public async Task Auditoria_RegistraMetadatosSinSecretosEnMemoriaYArchivo()
    {
        await using var fx = await AdminResetFixture.CrearAsync();
        var ctrlAdmin = fx.CrearController(fx.AdminId, "admin@tiendasmass.pe", [RolesErp.Administrador], "200.10.20.30");

        var resReset = Assert.IsType<OkObjectResult>(await ctrlAdmin.RestablecerContrasenaAdmin(
            fx.OperadorId,
            new RestablecerContrasenaAdminRequestDto
            {
                NuevaContrasena = PwdTemporal,
                ConfirmarContrasena = PwdTemporal,
                DebeCambiarContrasena = true,
                CerrarSesiones = true
            }));
        Assert.IsType<RestablecerContrasenaAdminResponseDto>(resReset.Value);

        var sesion = await fx.Servicio.LoginAsync(new LoginDto("cajero@tiendasmass.pe", PwdTemporal));
        Assert.NotNull(sesion);

        var ctrlUsuario = fx.CrearController(fx.OperadorId, "cajero@tiendasmass.pe", ["CAJERO_TESORERIA"], "200.10.20.31", sesion!.Token);
        Assert.IsType<OkObjectResult>(await ctrlUsuario.CambiarContrasenaObligatorio(new CambiarContrasenaObligatorioDto
        {
            NuevaContrasena = PwdUsuarioFinal,
            ConfirmarContrasena = PwdUsuarioFinal
        }));

        var eventos = fx.Auditoria.ObtenerEventosRecientes();
        var evReset = Assert.Single(eventos, e => e.TipoOperacion == "USER_PASSWORD_RESET" && e.Resultado == "EXITOSO");
        Assert.Equal(fx.AdminId, evReset.ActorUsuarioId);
        Assert.Equal(fx.OperadorId, evReset.UsuarioIdAfectado);
        Assert.Equal("200.10.20.30", evReset.DireccionIp);
        Assert.True(evReset.CerrarSesiones);
        Assert.True(evReset.DebeCambiarContrasena);

        var evCambio = Assert.Single(eventos, e => e.TipoOperacion == "USER_MANDATORY_PASSWORD_CHANGE" && e.Resultado == "EXITOSO");
        Assert.Equal(fx.OperadorId, evCambio.ActorUsuarioId);
        Assert.Equal(fx.OperadorId, evCambio.UsuarioIdAfectado);
        Assert.Equal("200.10.20.31", evCambio.DireccionIp);
        Assert.False(evCambio.DebeCambiarContrasena);

        var usuarioDb = await fx.Db.Usuario.AsNoTracking().SingleAsync(u => u.UsuarioId == fx.OperadorId);
        var contenidoBitacora = await File.ReadAllTextAsync(fx.TempAuditFile);

        Assert.DoesNotContain(PwdTemporal, contenidoBitacora, StringComparison.Ordinal);
        Assert.DoesNotContain(PwdUsuarioFinal, contenidoBitacora, StringComparison.Ordinal);
        Assert.DoesNotContain(PwdInicial, contenidoBitacora, StringComparison.Ordinal);
        Assert.DoesNotContain(usuarioDb.PasswordHash, contenidoBitacora, StringComparison.Ordinal);
        Assert.DoesNotContain(sesion.Token, contenidoBitacora, StringComparison.Ordinal);
    }

    [Fact]
    public async Task UsuariosExistentes_ContinuanIniciandoSesionSinRestricciones()
    {
        await using var fx = await AdminResetFixture.CrearAsync();

        var sesion = await fx.Servicio.LoginAsync(new LoginDto("cajero@tiendasmass.pe", PwdInicial));
        Assert.NotNull(sesion);
        Assert.False(sesion!.RequiereCambioContrasena);
        Assert.False(sesion.Usuario.RequiereCambioContrasena);

        var auth = await AutenticarConHandlerAsync(fx.Db, $"Bearer {sesion.Token}");
        Assert.True(auth.Succeeded);
        Assert.False(auth.Principal!.HasClaim(SesionAuthenticationHandler.ClaimDebeCambiarPassword, "true"));
        Assert.False(PoliticaAccesoCambioPasswordObligatorio.DebeBloquearSolicitud("/api/proveedores", "GET", auth.Principal));
    }

    [Fact]
    public async Task RowVersionObsoletoYConcurrenciaRelacionalSqlite_Devuelven409()
    {
        await using var sqlite = await SqliteSeguridadFixture.CrearAsync();

        var usuarioInicial = await sqlite.Db.Usuario.AsNoTracking().SingleAsync(u => u.UsuarioId == 20);
        var rvObsoleto = Convert.ToBase64String([9, 9, 9, 9, 9, 9, 9, 9]);

        var ctrl = sqlite.CrearController(2, "admin@tiendasmass.pe", [RolesErp.Administrador]);

        // 1. RowVersion obsoleto enviado explícitamente
        var conflictRes = await ctrl.RestablecerContrasenaAdmin(
            20,
            new RestablecerContrasenaAdminRequestDto
            {
                NuevaContrasena = PwdTemporal,
                ConfirmarContrasena = PwdTemporal,
                RowVersionUsuario = rvObsoleto
            });
        Assert.IsType<ConflictObjectResult>(conflictRes);

        // 2. Actualización concurrente real en SQLite con RowVersion en estado válido inicial
        var rvRealInicial = Convert.ToBase64String(usuarioInicial.RowVersion);
        await using (var cmd = sqlite.Conn.CreateCommand())
        {
            cmd.CommandText = "UPDATE \"Usuario\" SET \"RowVersion\" = X'0100000000000002' WHERE \"UsuarioId\" = 20;";
            await cmd.ExecuteNonQueryAsync();
        }

        var conflictConcurrente = await ctrl.RestablecerContrasenaAdmin(
            20,
            new RestablecerContrasenaAdminRequestDto
            {
                NuevaContrasena = PwdTemporal,
                ConfirmarContrasena = PwdTemporal,
                RowVersionUsuario = rvRealInicial
            });
        Assert.IsType<ConflictObjectResult>(conflictConcurrente);
    }

    [Fact]
    public async Task CrearUsuario_AplicaPoliticaCentralizada_Y_EstableceCamposIniciales()
    {
        await using var fx = await AdminResetFixture.CrearAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            fx.Servicio.CrearUsuarioAsync(new CrearUsuarioDto
            {
                Correo = "nuevo.usuario@tiendasmass.pe",
                Contrasena = "debil",
                Nombre = "Nuevo",
                Apellidos = "Usuario",
                TipoDocumento = "DNI",
                NumeroDocumento = "71234567",
                Roles = ["CAJERO_TESORERIA"]
            }, fx.AdminId));

        var creado = await fx.Servicio.CrearUsuarioAsync(new CrearUsuarioDto
        {
            Correo = "nuevo.usuario@tiendasmass.pe",
            Contrasena = "ClaveFuerte#2026",
            Nombre = "Nuevo",
            Apellidos = "Usuario",
            TipoDocumento = "DNI",
            NumeroDocumento = "71234567",
            Roles = ["CAJERO_TESORERIA"]
        }, fx.AdminId);

        Assert.False(creado.RequiereCambioContrasena);
        Assert.NotNull(creado.PasswordActualizadaEnUtc);
        Assert.NotNull(await fx.Servicio.LoginAsync(new LoginDto("nuevo.usuario@tiendasmass.pe", "ClaveFuerte#2026")));
    }

    [Fact]
    public void Migracion_SoloAgregaDebeCambiarPasswordYPasswordActualizadaEn()
    {
        var mig = new RestablecerContrasenaAdminYCambioObligatorio();
        Assert.Equal(2, mig.UpOperations.Count);
        var col1 = Assert.IsType<AddColumnOperation>(mig.UpOperations[0]);
        var col2 = Assert.IsType<AddColumnOperation>(mig.UpOperations[1]);

        Assert.Equal("Usuario", col1.Table);
        Assert.Equal("DebeCambiarPassword", col1.Name);
        Assert.Equal(false, col1.DefaultValue);
        Assert.False(col1.IsNullable);

        Assert.Equal("Usuario", col2.Table);
        Assert.Equal("PasswordActualizadaEn", col2.Name);
        Assert.True(col2.IsNullable);

        Assert.Equal(2, mig.DownOperations.Count);
        Assert.All(mig.DownOperations, op => Assert.IsType<DropColumnOperation>(op));
    }

    private static ClaimsPrincipal CrearPrincipal(int usuarioId, string correo, string[] roles)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, usuarioId.ToString()),
            new(ClaimTypes.Email, correo)
        };
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, SesionAuthenticationHandler.Esquema));
    }

    private static async Task<int> AutorizarAccionAsync(Type controllerType, string action, ClaimsPrincipal user)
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
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, TestAuthResultHandler>();
        using var provider = services.BuildServiceProvider();
        var middleware = new AuthorizationMiddleware(_ => Task.CompletedTask,
            provider.GetRequiredService<IAuthorizationPolicyProvider>());
        var context = new DefaultHttpContext { RequestServices = provider, User = user };
        context.SetEndpoint(endpoint);
        await middleware.Invoke(context);
        return context.Response.StatusCode;
    }

    private static async Task<AuthenticateResult> AutenticarConHandlerAsync(ApplicationDbContext db, string? headerAuthorization)
    {
        var optionsMonitor = new StaticOptionsMonitor<AuthenticationSchemeOptions>(new AuthenticationSchemeOptions());
        var handler = new SesionAuthenticationHandler(optionsMonitor, NullLoggerFactory.Instance, UrlEncoder.Default, db);
        var ctx = new DefaultHttpContext();
        if (!string.IsNullOrEmpty(headerAuthorization))
        {
            ctx.Request.Headers.Authorization = headerAuthorization;
        }
        await handler.InitializeAsync(new AuthenticationScheme(SesionAuthenticationHandler.Esquema, null, typeof(SesionAuthenticationHandler)), ctx);
        return await handler.AuthenticateAsync();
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

    private sealed class AdminHostEnv : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "ERP_ONEMASS_BACKEND";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } =
            new Microsoft.Extensions.FileProviders.NullFileProvider();
    }

    private sealed class AdminResetFixture : IAsyncDisposable
    {
        public ApplicationDbContext Db { get; }
        public IPasswordHasher<Usuario> Hasher { get; }
        public AuditoriaSeguridadService Auditoria { get; }
        public SeguridadService Servicio { get; }
        public IConfiguration Config { get; }
        public string TempAuditFile { get; }

        public int AdminId => 2;
        public int OperadorId => 20;

        private AdminResetFixture(
            ApplicationDbContext db,
            IPasswordHasher<Usuario> hasher,
            AuditoriaSeguridadService auditoria,
            SeguridadService servicio,
            IConfiguration config,
            string tempAuditFile)
        {
            Db = db;
            Hasher = hasher;
            Auditoria = auditoria;
            Servicio = servicio;
            Config = config;
            TempAuditFile = tempAuditFile;
        }

        public SeguridadController CrearController(int actorId, string correo, string[] roles, string ip, string? bearerToken = null)
        {
            var services = new ServiceCollection();
            services.AddSingleton<IHostEnvironment>(new AdminHostEnv());
            var sp = services.BuildServiceProvider();

            var httpContext = new DefaultHttpContext
            {
                RequestServices = sp,
                User = CrearPrincipal(actorId, correo, roles)
            };
            httpContext.Connection.RemoteIpAddress = IPAddress.Parse(ip);
            if (!string.IsNullOrEmpty(bearerToken))
            {
                httpContext.Request.Headers.Authorization = $"Bearer {bearerToken}";
            }

            var accessor = new HttpContextAccessor { HttpContext = httpContext };
            var scope = new SucursalScopeService(accessor, Db);

            return new SeguridadController(Servicio, scope, Db, Config, NullLogger<SeguridadController>.Instance)
            {
                ControllerContext = new ControllerContext { HttpContext = httpContext }
            };
        }

        public static async Task<AdminResetFixture> CrearAsync()
        {
            var tempFile = Path.Combine(Path.GetTempPath(), $"audit_admin_{Guid.NewGuid():N}.jsonl");
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Seguridad:RutaBitacoraAuditoria"] = tempFile
                })
                .Build();

            var opts = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase($"AdminReset_{Guid.NewGuid():N}")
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
            admin.PasswordHash = hasher.HashPassword(admin, PwdInicial);

            var operador = new Usuario
            {
                UsuarioId = 20,
                UsuarioName = "cajero@tiendasmass.pe",
                Correo = "cajero@tiendasmass.pe",
                Nombre = "Cajero",
                Apellidos = "Uno",
                TipoDocumento = "DNI",
                NumeroDocumento = "70000020",
                EstadoCodigo = "ACTIVO",
                Habilitado = true,
                FechaCreacion = ahora,
                RowVersion = rv.ToArray()
            };
            operador.PasswordHash = hasher.HashPassword(operador, PwdInicial);

            var deshabilitado = new Usuario
            {
                UsuarioId = 98,
                UsuarioName = "deshab@tiendasmass.pe",
                Correo = "deshab@tiendasmass.pe",
                Nombre = "Usuario",
                Apellidos = "Deshabilitado",
                TipoDocumento = "DNI",
                NumeroDocumento = "70000098",
                EstadoCodigo = "ACTIVO",
                Habilitado = false,
                FechaCreacion = ahora,
                RowVersion = rv.ToArray()
            };
            deshabilitado.PasswordHash = hasher.HashPassword(deshabilitado, PwdInicial);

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
                Habilitado = true,
                FechaCreacion = ahora,
                RowVersion = rv.ToArray()
            };
            inactivo.PasswordHash = hasher.HashPassword(inactivo, PwdInicial);

            db.Usuario.AddRange(admin, operador, deshabilitado, inactivo);
            db.UsuarioRol.AddRange(
                new UsuarioRol { UsuarioId = 2, RolId = 22 },
                new UsuarioRol { UsuarioId = 20, RolId = 29 },
                new UsuarioRol { UsuarioId = 98, RolId = 29 },
                new UsuarioRol { UsuarioId = 99, RolId = 29 });

            await db.SaveChangesAsync();
            return new AdminResetFixture(db, hasher, auditoria, servicio, config, tempFile);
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

    private sealed class SqliteSeguridadFixture : IAsyncDisposable
    {
        public SqliteConnection Conn { get; }
        public ApplicationDbContext Db { get; }
        public SeguridadService Servicio { get; }

        private SqliteSeguridadFixture(SqliteConnection conn, ApplicationDbContext db, SeguridadService servicio)
        {
            Conn = conn;
            Db = db;
            Servicio = servicio;
        }

        public SeguridadController CrearController(int actorId, string correo, string[] roles)
        {
            var services = new ServiceCollection();
            services.AddSingleton<IHostEnvironment>(new AdminHostEnv());
            var httpContext = new DefaultHttpContext
            {
                RequestServices = services.BuildServiceProvider(),
                User = CrearPrincipal(actorId, correo, roles)
            };
            httpContext.Connection.RemoteIpAddress = IPAddress.Loopback;
            var accessor = new HttpContextAccessor { HttpContext = httpContext };
            return new SeguridadController(
                Servicio,
                new SucursalScopeService(accessor, Db),
                Db,
                new ConfigurationBuilder().Build(),
                NullLogger<SeguridadController>.Instance)
            {
                ControllerContext = new ControllerContext { HttpContext = httpContext }
            };
        }

        public static async Task<SqliteSeguridadFixture> CrearAsync()
        {
            var conn = new SqliteConnection("Data Source=:memory:");
            await conn.OpenAsync();
            await using (var fk = conn.CreateCommand())
            {
                fk.CommandText = "PRAGMA foreign_keys = OFF;";
                await fk.ExecuteNonQueryAsync();
            }

            var db = new SqliteTestDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(conn).Options);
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

            var hasher = new PasswordHasher<Usuario>();
            var ahora = DateTime.UtcNow;
            byte[] rv = [1, 0, 0, 0, 0, 0, 0, 1];
            db.Rol.AddRange(RolesErp.Todos.Select(r => new Rol { RolId = r.Id, Codigo = r.Codigo, Nombre = r.Nombre, Activo = true }));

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
            admin.PasswordHash = hasher.HashPassword(admin, PwdInicial);

            var op = new Usuario
            {
                UsuarioId = 20,
                UsuarioName = "cajero@tiendasmass.pe",
                Correo = "cajero@tiendasmass.pe",
                Nombre = "Cajero",
                Apellidos = "Uno",
                TipoDocumento = "DNI",
                NumeroDocumento = "70000020",
                EstadoCodigo = "ACTIVO",
                Habilitado = true,
                FechaCreacion = ahora,
                RowVersion = rv.ToArray()
            };
            op.PasswordHash = hasher.HashPassword(op, PwdInicial);

            db.Usuario.AddRange(admin, op);
            db.UsuarioRol.AddRange(
                new UsuarioRol { UsuarioId = 2, RolId = 22 },
                new UsuarioRol { UsuarioId = 20, RolId = 29 });
            await db.SaveChangesAsync();

            var servicio = new SeguridadService(db, hasher, new AuditoriaSeguridadService(NullLogger<AuditoriaSeguridadService>.Instance));
            return new SqliteSeguridadFixture(conn, db, servicio);
        }

        public async ValueTask DisposeAsync()
        {
            await Db.DisposeAsync();
            await Conn.DisposeAsync();
        }
    }

    private sealed class SqliteTestDbContext(DbContextOptions<ApplicationDbContext> options) : ApplicationDbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            {
                foreach (var prop in entityType.GetProperties())
                {
                    if (prop.ClrType == typeof(byte[]) && prop.IsConcurrencyToken)
                    {
                        prop.ValueGenerated = Microsoft.EntityFrameworkCore.Metadata.ValueGenerated.Never;
                    }
                    if (prop.GetColumnType() is { } ct && ct.Contains("decimal", StringComparison.OrdinalIgnoreCase))
                    {
                        prop.SetColumnType(null);
                    }
                }
            }
        }
    }
}

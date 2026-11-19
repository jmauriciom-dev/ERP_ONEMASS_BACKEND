using System.Security.Claims;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Xunit;

namespace ERP_ONEMASS_BACKEND.Tests;

public sealed class DistribucionPermisosTests
{
    public static TheoryData<string, string, string> Acciones => new()
    {
        { "POST", "/api/pedidos-reposicion", "OPERADOR_TIENDA" },
        { "POST", "/api/pedidos-reposicion/7/validar-stock", "COORDINADOR_DISTRIBUCION" },
        { "POST", "/api/pedidos-reposicion/7/hoja-picking", "COORDINADOR_DISTRIBUCION" },
        { "PUT", "/api/pedidos-reposicion/7/hoja-picking/recoleccion", "OPERARIO_CEDI" },
        { "POST", "/api/pedidos-reposicion/7/hoja-picking/confirmar", "OPERARIO_CEDI" },
        { "POST", "/api/pedidos-reposicion/7/empaque", "OPERARIO_CEDI" },
        { "POST", "/api/pedidos-reposicion/7/empaque/verificar", "COORDINADOR_DISTRIBUCION" },
        { "POST", "/api/pedidos-reposicion/7/guia-remision", "COORDINADOR_DISTRIBUCION" },
        { "POST", "/api/pedidos-reposicion/7/transporte/asignar", "COORDINADOR_DISTRIBUCION" },
        { "POST", "/api/pedidos-reposicion/7/transporte/despachar", "OPERARIO_CEDI" },
        { "POST", "/api/pedidos-reposicion/7/transporte/llegada", "CONDUCTOR" },
        { "POST", "/api/pedidos-reposicion/7/recepcion", "OPERADOR_TIENDA" }
    };

    public static TheoryData<string, string, string> TransporteYCadenaFrio => new()
    {
        { "POST", "/api/transporte/vehiculos", "COORDINADOR_DISTRIBUCION" },
        { "PUT", "/api/transporte/vehiculos/4", "COORDINADOR_DISTRIBUCION" },
        { "DELETE", "/api/transporte/rutas/4", "COORDINADOR_DISTRIBUCION" },
        { "POST", "/api/transporte/conductores", "COORDINADOR_DISTRIBUCION" },
        { "POST", "/api/transporte/programaciones/4/incidencias", "CONDUCTOR" },
        { "POST", "/api/transporte/programaciones/4/evidencias", "CONDUCTOR" },
        { "POST", "/api/transporte/incidencias/4/resolver", "COORDINADOR_DISTRIBUCION" },
        { "PUT", "/api/transporte/programaciones/4/flete", "COORDINADOR_DISTRIBUCION" },
        { "POST", "/api/cadena-frio/camaras", "COORDINADOR_DISTRIBUCION" },
        { "PUT", "/api/cadena-frio/camaras/4", "COORDINADOR_DISTRIBUCION" },
        { "POST", "/api/cadena-frio/camaras/4/lecturas", "CONDUCTOR" },
        { "POST", "/api/cadena-frio/alertas/4/atender", "COORDINADOR_DISTRIBUCION" }
    };

    private static readonly string[] Roles =
        ["OPERADOR_TIENDA", "COORDINADOR_DISTRIBUCION", "OPERARIO_CEDI", "CONDUCTOR"];

    [Theory]
    [MemberData(nameof(Acciones))]
    public void CadaAccionSoloPermiteSuRol(string metodo, string ruta, string rolEsperado)
    {
        foreach (var rol in Roles)
        {
            var principal = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.Role, rol)], "Test"));
            Assert.Equal(rol == rolEsperado, AccesoModulosApi.Permitido(ruta, metodo, principal));
            Assert.True(AccesoModulosApi.Permitido(ruta, "GET", principal));
        }
    }

    [Theory]
    [MemberData(nameof(TransporteYCadenaFrio))]
    public void TransporteYCadenaFrioSoloPermitenSuRol(string metodo, string ruta, string rolEsperado)
    {
        foreach (var rol in Roles)
        {
            var principal = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.Role, rol)], "Test"));
            Assert.Equal(rol == rolEsperado, AccesoModulosApi.Permitido(ruta, metodo, principal));
            Assert.True(AccesoModulosApi.Permitido(ruta, "GET", principal));
        }
    }

    [Fact]
    public void EscrituraDesconocidaNoSeAutoriza()
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.Role, "COORDINADOR_DISTRIBUCION")], "Test"));
        Assert.False(AccesoModulosApi.Permitido("/api/pedidos-reposicion/7/accion-nueva", "POST", principal));
        Assert.False(AccesoModulosApi.Permitido("/api/pedidos-reposicion/7", "DELETE", principal));
        Assert.False(AccesoModulosApi.Permitido("/api/transporte/programaciones/7/accion-nueva", "POST", principal));
        Assert.False(AccesoModulosApi.Permitido("/api/cadena-frio/accion-nueva", "POST", principal));
    }
}

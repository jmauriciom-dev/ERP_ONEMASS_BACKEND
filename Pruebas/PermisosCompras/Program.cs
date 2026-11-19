using System.Security.Claims;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.AspNetCore.Http;

var casos = new (string Rol, string Metodo, string Ruta, bool Esperado)[]
{
    ("SOLICITANTE_AREA", "POST", "/api/solicitudes-pedido", true),
    ("SOLICITANTE_AREA", "POST", "/api/solicitudes-area", true),
    ("SOLICITANTE_AREA", "PUT", "/api/solicitudes-pedido/1", true),
    ("SOLICITANTE_AREA", "POST", "/api/solicitudes-pedido/1/aprobar", false),
    ("SOLICITANTE_AREA", "POST", "/api/solicitudes-cotizacion", false),
    ("SOLICITANTE_AREA", "POST", "/api/ordenes-compra/1/emitir", false),
    ("SOLICITANTE_AREA", "GET", "/api/ordenes-compra", false),
    ("JEFATURA_AREA", "POST", "/api/solicitudes-pedido/1/aprobar", true),
    ("JEFATURA_AREA", "POST", "/api/solicitudes-pedido/1/rechazar", true),
    ("JEFATURA_AREA", "POST", "/api/solicitudes-pedido", false),
    ("JEFATURA_AREA", "POST", "/api/solicitudes-area", false),
    ("JEFATURA_AREA", "GET", "/api/solicitudes-area/seguimiento/SP-2026-0001", true),
    ("JEFATURA_AREA", "POST", "/api/ordenes-compra/1/conformidad-servicio", true),
    ("JEFATURA_AREA", "POST", "/api/ordenes-compra/1/emitir", false),
    ("ANALISTA_COMPRAS", "POST", "/api/solicitudes-cotizacion", true),
    ("ANALISTA_COMPRAS", "PUT", "/api/solicitudes-cotizacion/1/cotizaciones/3", true),
    ("ANALISTA_COMPRAS", "POST", "/api/solicitudes-cotizacion/1/seleccionar", true),
    ("ANALISTA_COMPRAS", "POST", "/api/solicitudes-cotizacion/1/aprobar-comite", false),
    ("ANALISTA_COMPRAS", "POST", "/api/solicitudes-cotizacion/1/generar-orden-compra", true),
    ("ANALISTA_COMPRAS", "POST", "/api/ordenes-compra/1/emitir", true),
    ("ANALISTA_COMPRAS", "POST", "/api/ordenes-compra/1/enviar", true),
    ("ANALISTA_COMPRAS", "POST", "/api/ordenes-compra/1/anular", true),
    ("ANALISTA_COMPRAS", "POST", "/api/ordenes-compra/1/conformidad-servicio", false),
    ("COMITE_COMPRAS", "POST", "/api/solicitudes-cotizacion/1/aprobar-comite", true),
    ("COMITE_COMPRAS", "POST", "/api/solicitudes-cotizacion/1/rechazar-comite", true),
    ("COMITE_COMPRAS", "POST", "/api/solicitudes-cotizacion/1/seleccionar", false),
    ("COMITE_COMPRAS", "POST", "/api/ordenes-compra/1/emitir", false),
    ("COMITE_COMPRAS", "POST", "/api/ordenes-compra/1/anular", true),
    ("GESTOR_MAESTROS", "POST", "/api/solicitudes-pedido", false),
    ("ADMIN_ERP", "POST", "/api/solicitudes-pedido/1/aprobar", false),
    ("ACCESO_GENERAL_PRUEBAS", "POST", "/api/solicitudes-pedido/1/aprobar", true),
};

foreach (var caso in casos)
{
    var identidad = new ClaimsIdentity([new Claim(ClaimTypes.Role, caso.Rol)], "prueba");
    var actual = AccesoModulosApi.Permitido(new PathString(caso.Ruta), caso.Metodo, new ClaimsPrincipal(identidad));
    if (actual != caso.Esperado)
        throw new Exception($"{caso.Rol} {caso.Metodo} {caso.Ruta}: esperado {caso.Esperado}, recibido {actual}");
}

Console.WriteLine($"{casos.Length} comprobaciones de permisos de Compras correctas.");

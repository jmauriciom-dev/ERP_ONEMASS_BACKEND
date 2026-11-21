using System.Security.Claims;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;

namespace ERP_ONEMASS_BACKEND.Servicios.Seguridad;

public static class AccesoModulosApi
{
    private static readonly string[] Compras = ["SOLICITANTE_AREA", "JEFATURA_AREA", "ANALISTA_COMPRAS", "COMITE_COMPRAS"];
    private static readonly string[] Distribucion = ["OPERADOR_TIENDA", "COORDINADOR_DISTRIBUCION", "OPERARIO_CEDI", "CONDUCTOR"];
    private static readonly string[] Inventario = ["OPERADOR_RECEPCION", "INSPECTOR_CALIDAD", "CONTROL_INVENTARIO", "CONTROL_PATRIMONIAL", .. Distribucion];
    private static readonly string[] Finanzas = ["ANALISTA_CXP", "ANALISTA_CXC", "PROGRAMADOR_PAGOS", "AUTORIZADOR_PAGOS", "EJECUTOR_TESORERIA", "CONTADOR"];
    private static readonly string[] Supervision = [RolesErp.Auditor, RolesErp.Gerencia];
    private static readonly string[] MaestrosLectura = [.. Compras, "GESTOR_MAESTROS", .. Inventario, "ANALISTA_PLANEAMIENTO", .. Finanzas, "VENDEDOR_CAJERO", "ATENCION_CLIENTE"];

    private sealed record Regla(string Ruta, string[] Lectura, string[] Escritura);
    private static readonly Regla[] Reglas =
    [
        new("/api/solicitudes-pedido", Compras, Compras),
        new("/api/solicitudes-area", Compras, Compras),
        new("/api/solicitudes-cotizacion", Compras, Compras),
        new("/api/ordenes-compra", [.. Compras, "OPERADOR_RECEPCION", "CONTROL_INVENTARIO", "CONTROL_PATRIMONIAL", "ANALISTA_CXP"], Compras),
        new("/api/catalogo-servicios", [.. Compras, "GESTOR_MAESTROS"], ["GESTOR_MAESTROS"]),
        new("/api/proveedores", [.. Compras, "GESTOR_MAESTROS", "ANALISTA_CXP", "OPERADOR_RECEPCION"], ["GESTOR_MAESTROS"]),
        new("/api/catalogos", [.. MaestrosLectura, RolesErp.Administrador], []),
        new("/api/productos", MaestrosLectura, ["GESTOR_MAESTROS"]),
        new("/api/almacenes", [.. MaestrosLectura, .. Supervision], ["GESTOR_MAESTROS", "CONTROL_INVENTARIO"]),
        new("/api/inventario", [.. Inventario, .. Supervision, "JEFATURA_AREA", "CONTADOR"], ["CONTROL_INVENTARIO", "OPERADOR_RECEPCION", "JEFATURA_AREA"]),
        new("/api/activosfijos", ["CONTROL_PATRIMONIAL", "CONTROL_INVENTARIO", "CONTADOR", "ANALISTA_CXP"], ["CONTROL_PATRIMONIAL", "CONTADOR"]),
        new("/api/recepciones", ["OPERADOR_RECEPCION", "INSPECTOR_CALIDAD", "CONTROL_INVENTARIO", "CONTROL_PATRIMONIAL", "ANALISTA_CXP", .. Supervision], ["OPERADOR_RECEPCION", "INSPECTOR_CALIDAD", "ANALISTA_CXP"]),
        new("/api/planeamiento", ["ANALISTA_PLANEAMIENTO"], ["ANALISTA_PLANEAMIENTO"]),
        new("/api/integraciones/proveedores/facturas", ["ANALISTA_CXP"], ["ANALISTA_CXP"]),
        new("/api/comprobantes-proveedor", [.. Finanzas, .. Supervision], ["ANALISTA_CXP"]),
        new("/api/cuentas-por-pagar", [.. Finanzas, .. Supervision], ["ANALISTA_CXP"]),
        new("/api/programaciones-pago", Finanzas, ["PROGRAMADOR_PAGOS", "AUTORIZADOR_PAGOS", "EJECUTOR_TESORERIA"]),
        new("/api/ordenes-pago", [.. Finanzas, .. Supervision], ["EJECUTOR_TESORERIA"]),
        new("/api/pagos-proveedor", ["EJECUTOR_TESORERIA", "CONTADOR", .. Supervision], ["EJECUTOR_TESORERIA"]),
        new("/api/clientes", [.. Finanzas, "VENDEDOR_CAJERO", "GESTOR_MAESTROS", .. Supervision], ["ANALISTA_CXC", "VENDEDOR_CAJERO", "GESTOR_MAESTROS"]),
        new("/api/ventas", ["ANALISTA_CXC", "VENDEDOR_CAJERO", "EJECUTOR_TESORERIA", "CONTADOR", .. Supervision], ["VENDEDOR_CAJERO", "ANALISTA_CXC"]),
        new("/api/comprobantes-venta", ["ANALISTA_CXC", "VENDEDOR_CAJERO", "EJECUTOR_TESORERIA", "CONTADOR", .. Supervision], ["ANALISTA_CXC"]),
        new("/api/cuentas-por-cobrar", ["ANALISTA_CXC", "EJECUTOR_TESORERIA", "CONTADOR", .. Supervision], ["ANALISTA_CXC"]),
        new("/api/cobranzas", ["ANALISTA_CXC", "EJECUTOR_TESORERIA", "CONTADOR", .. Supervision], ["ANALISTA_CXC"]),
        new("/api/asientos-contables", ["CONTADOR", "EJECUTOR_TESORERIA", "ANALISTA_CXC", .. Supervision], ["CONTADOR"]),
        new("/api/contabilidad", ["CONTADOR", "ANALISTA_CXP", "ANALISTA_CXC", "EJECUTOR_TESORERIA", .. Supervision], ["CONTADOR"]),
        new("/api/monedas", MaestrosLectura, ["GESTOR_MAESTROS", "CONTADOR"]),
        new("/api/tipos-cambio", MaestrosLectura, ["GESTOR_MAESTROS", "CONTADOR"]),
        new("/api/tipos-comprobante", MaestrosLectura, ["GESTOR_MAESTROS", "CONTADOR"]),
        new("/api/condiciones-pago", MaestrosLectura, ["GESTOR_MAESTROS", "CONTADOR"]),
        new("/api/centros-costo", MaestrosLectura, ["GESTOR_MAESTROS", "CONTADOR"]),
        new("/api/sucursales", ["GESTOR_MAESTROS", "ANALISTA_COMPRAS", "OPERADOR_RECEPCION", "CONTROL_INVENTARIO", "COORDINADOR_DISTRIBUCION", "ANALISTA_PLANEAMIENTO", RolesErp.Auditor, RolesErp.Gerencia, RolesErp.Administrador], ["GESTOR_MAESTROS"]),
        new("/api/entidades-bancarias", [.. Finanzas, .. Supervision, "GESTOR_MAESTROS"], ["GESTOR_MAESTROS"]),
        new("/api/cuentas-bancarias", [.. Finanzas, .. Supervision, "GESTOR_MAESTROS"], ["GESTOR_MAESTROS"]),
        new("/api/cuentas-contables", [.. Finanzas, .. Supervision, "GESTOR_MAESTROS"], ["CONTADOR", "GESTOR_MAESTROS"]),
        new("/api/periodos-contables", [.. Finanzas, .. Supervision], ["CONTADOR"]),
        new("/api/parametrizaciones-contables", [.. Finanzas, .. Supervision, "GESTOR_MAESTROS"], ["CONTADOR", "GESTOR_MAESTROS"]),
        new("/api/motivos-bloqueo", Finanzas, ["GESTOR_MAESTROS", "ANALISTA_CXP"]),
        new("/api/motivos-rechazo-pago", Finanzas, ["GESTOR_MAESTROS", "AUTORIZADOR_PAGOS"])
    ];

    public static bool Permitido(PathString ruta, string metodo, ClaimsPrincipal usuario, bool entornoPruebas = false)
    {
        if (usuario.IsInRole(RolesErp.AccesoGeneralPruebas) && entornoPruebas) return true;
        if (ruta.StartsWithSegments("/api/solicitudes-area", StringComparison.OrdinalIgnoreCase))
            return (metodo is "GET" or "HEAD" && TieneRol(usuario, Compras)) ||
                (metodo is "POST" or "PUT" &&
                 usuario.IsInRole("SOLICITANTE_AREA"));
        // Compras: el permiso de entrar al módulo no autoriza todas sus decisiones.
        // La API aplica estas reglas aunque se invoque sin la interfaz del ERP.
        if (ruta.StartsWithSegments("/api/solicitudes-pedido", StringComparison.OrdinalIgnoreCase))
        {
            if (metodo is "GET" or "HEAD") return TieneRol(usuario, Compras);
            if (metodo == "PUT") return usuario.IsInRole("SOLICITANTE_AREA");
            if (metodo == "POST" && (TerminaEn(ruta, "/aprobar") || TerminaEn(ruta, "/rechazar")))
                return usuario.IsInRole("JEFATURA_AREA");
            return metodo == "POST" && usuario.IsInRole("SOLICITANTE_AREA");
        }
        if (ruta.StartsWithSegments("/api/solicitudes-cotizacion", StringComparison.OrdinalIgnoreCase))
        {
            if (metodo is "GET" or "HEAD") return TieneRol(usuario, ["ANALISTA_COMPRAS", "COMITE_COMPRAS"]);
            if (metodo == "POST" && (TerminaEn(ruta, "/aprobar-comite") || TerminaEn(ruta, "/rechazar-comite")))
                return usuario.IsInRole("COMITE_COMPRAS");
            return metodo is "POST" or "PUT" && usuario.IsInRole("ANALISTA_COMPRAS");
        }
        if (ruta.StartsWithSegments("/api/ordenes-compra", StringComparison.OrdinalIgnoreCase))
        {
            if (metodo is "GET" or "HEAD")
                return TieneRol(usuario, ["JEFATURA_AREA", "ANALISTA_COMPRAS", "COMITE_COMPRAS", "OPERADOR_RECEPCION", "CONTROL_INVENTARIO", "CONTROL_PATRIMONIAL", "ANALISTA_CXP"]);
            if (metodo == "POST" && TerminaEn(ruta, "/conformidad-servicio"))
                return usuario.IsInRole("JEFATURA_AREA");
            if (metodo == "POST" && TerminaEn(ruta, "/anular"))
                return TieneRol(usuario, ["ANALISTA_COMPRAS", "COMITE_COMPRAS"]);
            return metodo is "POST" or "PUT" && usuario.IsInRole("ANALISTA_COMPRAS");
        }
        if (ruta.StartsWithSegments("/api/pedidos-reposicion", StringComparison.OrdinalIgnoreCase))
        {
            if (metodo is "GET" or "HEAD") return TieneRol(usuario, Distribucion);
            if (metodo == "PUT" && TerminaEn(ruta, "/hoja-picking/recoleccion"))
                return usuario.IsInRole("OPERARIO_CEDI");
            if (metodo != "POST") return false;
            if (string.Equals(ruta.Value?.TrimEnd('/'), "/api/pedidos-reposicion", StringComparison.OrdinalIgnoreCase)
                || TerminaEn(ruta, "/recepcion")) return usuario.IsInRole("OPERADOR_TIENDA");
            if (TerminaEn(ruta, "/validar-stock") || TerminaEn(ruta, "/hoja-picking")
                || TerminaEn(ruta, "/empaque/verificar") || TerminaEn(ruta, "/guia-remision")
                || TerminaEn(ruta, "/transporte/asignar")) return usuario.IsInRole("COORDINADOR_DISTRIBUCION");
            if (TerminaEn(ruta, "/hoja-picking/confirmar") || TerminaEn(ruta, "/empaque")
                || TerminaEn(ruta, "/transporte/despachar")) return usuario.IsInRole("OPERARIO_CEDI");
            if (TerminaEn(ruta, "/transporte/llegada")) return usuario.IsInRole("CONDUCTOR");
            return false;
        }
        if (ruta.StartsWithSegments("/api/transporte", StringComparison.OrdinalIgnoreCase))
        {
            if (metodo is "GET" or "HEAD") return TieneRol(usuario, Distribucion);
            if (metodo == "POST" && (TerminaEn(ruta, "/incidencias") || TerminaEn(ruta, "/evidencias")))
                return usuario.IsInRole("CONDUCTOR");
            if (metodo == "POST" && TerminaEn(ruta, "/resolver"))
                return usuario.IsInRole("COORDINADOR_DISTRIBUCION");
            if (ruta.StartsWithSegments("/api/transporte/vehiculos", StringComparison.OrdinalIgnoreCase)
                || ruta.StartsWithSegments("/api/transporte/conductores", StringComparison.OrdinalIgnoreCase)
                || ruta.StartsWithSegments("/api/transporte/rutas", StringComparison.OrdinalIgnoreCase))
                return metodo is "POST" or "PUT" or "DELETE" && usuario.IsInRole("COORDINADOR_DISTRIBUCION");
            if (metodo == "PUT" && TerminaEn(ruta, "/flete"))
                return usuario.IsInRole("COORDINADOR_DISTRIBUCION");
            return false;
        }
        if (ruta.StartsWithSegments("/api/cadena-frio", StringComparison.OrdinalIgnoreCase))
        {
            if (metodo is "GET" or "HEAD") return TieneRol(usuario, [.. Distribucion, "CONTROL_INVENTARIO"]);
            if (metodo == "POST" && TerminaEn(ruta, "/lecturas"))
                return usuario.IsInRole("CONDUCTOR");
            if (metodo == "POST" && TerminaEn(ruta, "/atender"))
                return usuario.IsInRole("COORDINADOR_DISTRIBUCION");
            if (ruta.StartsWithSegments("/api/cadena-frio/camaras", StringComparison.OrdinalIgnoreCase))
                return metodo is "POST" or "PUT" or "DELETE" && usuario.IsInRole("COORDINADOR_DISTRIBUCION");
            return false;
        }
        if (ruta.StartsWithSegments("/api/cobranzas", StringComparison.OrdinalIgnoreCase))
        {
            if (metodo is "GET" or "HEAD")
                return TieneRol(usuario, ["ANALISTA_CXC", "EJECUTOR_TESORERIA", "CONTADOR", .. Supervision]);
            if (metodo == "POST" && (TerminaEn(ruta, "/confirmar") || TerminaEn(ruta, "/aplicar")))
                return usuario.IsInRole("EJECUTOR_TESORERIA");
            return metodo == "POST" && usuario.IsInRole("ANALISTA_CXC");
        }
        if (ruta.StartsWithSegments("/api/comprobantes-venta", StringComparison.OrdinalIgnoreCase))
        {
            if (metodo is "GET" or "HEAD")
                return TieneRol(usuario, ["ANALISTA_CXC", "VENDEDOR_CAJERO", "EJECUTOR_TESORERIA", "CONTADOR", .. Supervision]);
            if (metodo == "POST" && TerminaEn(ruta, "/generar-cuenta-por-cobrar"))
                return usuario.IsInRole("ANALISTA_CXC");
            return false;
        }
        if (ruta.StartsWithSegments("/api/pagos-proveedor", StringComparison.OrdinalIgnoreCase) &&
            metodo is not ("GET" or "HEAD") &&
            (ruta.Value?.EndsWith("/generar-asiento-contable", StringComparison.OrdinalIgnoreCase) ?? false))
        {
            return usuario.IsInRole("CONTADOR");
        }
        if (ruta.StartsWithSegments("/api/asientos-contables", StringComparison.OrdinalIgnoreCase) &&
            metodo is not ("GET" or "HEAD") &&
            (ruta.Value?.EndsWith("/contabilizar", StringComparison.OrdinalIgnoreCase) ?? false))
        {
            return usuario.IsInRole("CONTADOR");
        }
        if (metodo is "GET" or "HEAD" &&
            (string.Equals(ruta.Value?.TrimEnd('/'), "/api/recepciones/dashboard-kpis", StringComparison.OrdinalIgnoreCase)
             || string.Equals(ruta.Value?.TrimEnd('/'), "/api/inventario/dashboard-kpis", StringComparison.OrdinalIgnoreCase)))
            return TieneRol(usuario, Inventario);

        var regla = Reglas.FirstOrDefault(r => ruta.StartsWithSegments(r.Ruta, StringComparison.OrdinalIgnoreCase));
        if (regla is null) return false;
        var roles = metodo is "GET" or "HEAD" ? regla.Lectura : regla.Escritura;
        return roles.Any(usuario.IsInRole);
    }

    private static bool TieneRol(ClaimsPrincipal usuario, string[] roles) => roles.Any(usuario.IsInRole);
    private static bool TerminaEn(PathString ruta, string sufijo) =>
        ruta.Value?.EndsWith(sufijo, StringComparison.OrdinalIgnoreCase) == true;
}

using System.Security.Claims;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;

namespace ERP_ONEMASS_BACKEND.Servicios.Seguridad;

public static class AccesoModulosApi
{
    private static readonly string[] Compras = ["SOLICITANTE_AREA", "JEFATURA_AREA", "ANALISTA_COMPRAS", "COMITE_COMPRAS"];
    private static readonly string[] Distribucion = ["OPERADOR_TIENDA", "COORDINADOR_DISTRIBUCION", "OPERARIO_CEDI", "CONDUCTOR"];
    private static readonly string[] Inventario = ["OPERADOR_RECEPCION", "INSPECTOR_CALIDAD", "CONTROL_INVENTARIO", "CONTROL_PATRIMONIAL", .. Distribucion];
    private static readonly string[] Finanzas =
    [
        "ANALISTA_CXP", "ANALISTA_CXC", "ANALISTA_INGRESOS", "ANALISTA_EGRESOS",
        "CAJERO_TESORERIA", "RESPONSABLE_FONDO_FIJO", "APROBADOR_EGRESOS",
        "PROGRAMADOR_PAGOS", "AUTORIZADOR_PAGOS", "EJECUTOR_TESORERIA",
        "CONTADOR", "CONTADOR_GENERAL"
    ];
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
        new("/api/proveedores", [.. Compras, "GESTOR_MAESTROS", "ANALISTA_CXP", "OPERADOR_RECEPCION", "EJECUTOR_TESORERIA", "CONTADOR", "CONTADOR_GENERAL", .. Supervision], ["GESTOR_MAESTROS"]),
        new("/api/catalogos", [.. MaestrosLectura, RolesErp.Administrador], []),
        new("/api/productos", MaestrosLectura, ["GESTOR_MAESTROS"]),
        new("/api/almacenes", [.. MaestrosLectura, .. Supervision], ["GESTOR_MAESTROS", "CONTROL_INVENTARIO"]),
        new("/api/inventario", [.. Inventario, .. Supervision, "JEFATURA_AREA", "CONTADOR"], ["CONTROL_INVENTARIO", "OPERADOR_RECEPCION", "JEFATURA_AREA"]),
        new("/api/activosfijos", ["CONTROL_PATRIMONIAL", "CONTROL_INVENTARIO", "CONTADOR", "ANALISTA_CXP"], ["CONTROL_PATRIMONIAL", "CONTADOR"]),
        new("/api/recepciones", ["OPERADOR_RECEPCION", "INSPECTOR_CALIDAD", "CONTROL_INVENTARIO", "CONTROL_PATRIMONIAL", "ANALISTA_CXP", "CONTADOR", "CONTADOR_GENERAL", .. Supervision], ["OPERADOR_RECEPCION", "INSPECTOR_CALIDAD", "ANALISTA_CXP"]),
        new("/api/planeamiento", ["ANALISTA_PLANEAMIENTO"], ["ANALISTA_PLANEAMIENTO"]),
        new("/api/integraciones/proveedores/facturas", ["ANALISTA_CXP", "OPERADOR_RECEPCION", "CONTADOR", "CONTADOR_GENERAL", .. Supervision], ["ANALISTA_CXP", "OPERADOR_RECEPCION"]),
        new("/api/comprobantes-proveedor", ["ANALISTA_CXP", "PROGRAMADOR_PAGOS", "AUTORIZADOR_PAGOS", "EJECUTOR_TESORERIA", "CONTADOR", "CONTADOR_GENERAL", .. Supervision], ["ANALISTA_CXP"]),
        new("/api/cuentas-por-pagar", ["ANALISTA_CXP", "PROGRAMADOR_PAGOS", "AUTORIZADOR_PAGOS", "EJECUTOR_TESORERIA", "CONTADOR", "CONTADOR_GENERAL", .. Supervision], ["ANALISTA_CXP"]),
        new("/api/programaciones-pago", Finanzas, ["PROGRAMADOR_PAGOS", "AUTORIZADOR_PAGOS", "EJECUTOR_TESORERIA"]),
        new("/api/ordenes-pago", [.. Finanzas, .. Supervision], ["EJECUTOR_TESORERIA"]),
        new("/api/pagos-proveedor", ["EJECUTOR_TESORERIA", "CONTADOR", .. Supervision], ["EJECUTOR_TESORERIA"]),
        new("/api/clientes", ["ANALISTA_CXC", "VENDEDOR_CAJERO", "GESTOR_MAESTROS", "EJECUTOR_TESORERIA", "CONTADOR", "CONTADOR_GENERAL", .. Supervision], ["ANALISTA_CXC", "VENDEDOR_CAJERO", "GESTOR_MAESTROS"]),
        new("/api/ventas", ["ANALISTA_CXC", "VENDEDOR_CAJERO", "EJECUTOR_TESORERIA", "CONTADOR", .. Supervision], ["VENDEDOR_CAJERO", "ANALISTA_CXC"]),
        new("/api/comprobantes-venta", ["ANALISTA_CXC", "VENDEDOR_CAJERO", "EJECUTOR_TESORERIA", "CONTADOR", "CONTADOR_GENERAL", .. Supervision], ["ANALISTA_CXC"]),
        new("/api/cuentas-por-cobrar", ["ANALISTA_CXC", "EJECUTOR_TESORERIA", "CONTADOR", "CONTADOR_GENERAL", .. Supervision], ["ANALISTA_CXC"]),
        new("/api/cobranzas", ["ANALISTA_CXC", "EJECUTOR_TESORERIA", "CONTADOR", .. Supervision], ["ANALISTA_CXC"]),
        new("/api/asientos-contables", ["CONTADOR", "CONTADOR_GENERAL", .. Supervision], ["CONTADOR", "CONTADOR_GENERAL"]),
        new("/api/contabilidad", [.. Finanzas, .. Supervision], ["CONTADOR", "CONTADOR_GENERAL"]),
        new("/api/monedas", MaestrosLectura, ["GESTOR_MAESTROS", "CONTADOR", "CONTADOR_GENERAL"]),
        new("/api/tipos-cambio", MaestrosLectura, ["GESTOR_MAESTROS", "CONTADOR", "CONTADOR_GENERAL"]),
        new("/api/tipos-comprobante", MaestrosLectura, ["GESTOR_MAESTROS", "CONTADOR", "CONTADOR_GENERAL"]),
        new("/api/condiciones-pago", MaestrosLectura, ["GESTOR_MAESTROS", "CONTADOR", "CONTADOR_GENERAL"]),
        new("/api/centros-costo", MaestrosLectura, ["GESTOR_MAESTROS", "CONTADOR", "CONTADOR_GENERAL"]),
        new("/api/sucursales", ["GESTOR_MAESTROS", "ANALISTA_COMPRAS", "OPERADOR_RECEPCION", "CONTROL_INVENTARIO", "COORDINADOR_DISTRIBUCION", "ANALISTA_PLANEAMIENTO", RolesErp.Auditor, RolesErp.Gerencia, RolesErp.Administrador], ["GESTOR_MAESTROS"]),
        new("/api/entidades-bancarias", ["ANALISTA_CXP", "PROGRAMADOR_PAGOS", "AUTORIZADOR_PAGOS", "EJECUTOR_TESORERIA", "CONTADOR", "CONTADOR_GENERAL", "GESTOR_MAESTROS", .. Supervision], ["GESTOR_MAESTROS"]),
        new("/api/cuentas-bancarias", [.. Finanzas, .. Supervision, "GESTOR_MAESTROS"], ["GESTOR_MAESTROS", "CONTADOR", "CONTADOR_GENERAL"]),
        new("/api/cuentas-contables", [.. Finanzas, .. Supervision, "GESTOR_MAESTROS"], ["CONTADOR", "CONTADOR_GENERAL", "GESTOR_MAESTROS"]),
        new("/api/periodos-contables", ["CONTADOR", "CONTADOR_GENERAL", .. Supervision], ["CONTADOR", "CONTADOR_GENERAL"]),
        new("/api/parametrizaciones-contables", [.. Finanzas, .. Supervision, "GESTOR_MAESTROS"], ["CONTADOR", "CONTADOR_GENERAL", "GESTOR_MAESTROS"]),
        new("/api/categorias-ingreso", [.. Finanzas, "GESTOR_MAESTROS", .. Supervision], ["CONTADOR", "CONTADOR_GENERAL", "GESTOR_MAESTROS"]),
        new("/api/categorias-egreso", [.. Finanzas, "GESTOR_MAESTROS", .. Supervision], ["CONTADOR", "CONTADOR_GENERAL", "GESTOR_MAESTROS"]),
        new("/api/ingresos-tesoreria", [.. Finanzas, .. Supervision], ["ANALISTA_INGRESOS", "EJECUTOR_TESORERIA"]),
        new("/api/solicitudes-egreso", [.. Finanzas, "JEFATURA_AREA", .. Supervision], ["ANALISTA_EGRESOS", "SOLICITANTE_AREA", "APROBADOR_EGRESOS", "AUTORIZADOR_PAGOS", "JEFATURA_AREA"]),
        new("/api/egresos-tesoreria", [.. Finanzas, .. Supervision], ["EJECUTOR_TESORERIA"]),
        new("/api/cajas", [.. Finanzas, .. Supervision], ["CONTADOR", "CONTADOR_GENERAL", "GESTOR_MAESTROS", "CAJERO_TESORERIA"]),
        new("/api/fondos-fijos", [.. Finanzas, .. Supervision], ["CONTADOR", "CONTADOR_GENERAL", "GESTOR_MAESTROS", "APROBADOR_EGRESOS", "EJECUTOR_TESORERIA", "CAJERO_TESORERIA"]),
        new("/api/rendiciones-fondo", [.. Finanzas, "JEFATURA_AREA", .. Supervision], ["RESPONSABLE_FONDO_FIJO", "APROBADOR_EGRESOS", "JEFATURA_AREA", "EJECUTOR_TESORERIA", "CAJERO_TESORERIA"]),
        new("/api/movimientos-bancarios", [.. Finanzas, .. Supervision], ["CAJERO_TESORERIA", "EJECUTOR_TESORERIA"]),
        new("/api/transferencias-bancarias", [.. Finanzas, .. Supervision], ["PROGRAMADOR_PAGOS", "EJECUTOR_TESORERIA", "AUTORIZADOR_PAGOS", "APROBADOR_EGRESOS"]),
        new("/api/comisiones-bancarias", [.. Finanzas, .. Supervision], ["EJECUTOR_TESORERIA"]),
        new("/api/conciliaciones-bancarias", ["CONTADOR", "CONTADOR_GENERAL", "EJECUTOR_TESORERIA", .. Supervision], ["CONTADOR", "CONTADOR_GENERAL", "EJECUTOR_TESORERIA"]),
        new("/api/motivos-bloqueo", Finanzas, ["GESTOR_MAESTROS", "ANALISTA_CXP"]),
        new("/api/motivos-rechazo-pago", Finanzas, ["GESTOR_MAESTROS", "AUTORIZADOR_PAGOS"])
    ];

    public static bool Permitido(PathString ruta, string metodo, ClaimsPrincipal usuario, bool entornoPruebas = false)
    {
        if (ruta.StartsWithSegments("/api/integraciones/proveedores/facturas/simulador", StringComparison.OrdinalIgnoreCase))
            return entornoPruebas && usuario.IsInRole(RolesErp.AccesoGeneralPruebas);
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
                return TieneRol(usuario, ["ANALISTA_CXC", "VENDEDOR_CAJERO", "EJECUTOR_TESORERIA", "CONTADOR", "CONTADOR_GENERAL", .. Supervision]);
            if (metodo == "POST" && TerminaEn(ruta, "/generar-cuenta-por-cobrar"))
                return usuario.IsInRole("ANALISTA_CXC");
            return false;
        }
        if (ruta.StartsWithSegments("/api/proveedores", StringComparison.OrdinalIgnoreCase) &&
            (TerminaEn(ruta, "/precios") || (ruta.Value?.Contains("/precios/", StringComparison.OrdinalIgnoreCase) ?? false)))
        {
            return metodo is "GET" or "HEAD"
                ? TieneRol(usuario, [.. Compras, "GESTOR_MAESTROS"])
                : usuario.IsInRole("GESTOR_MAESTROS");
        }
        if (ruta.StartsWithSegments("/api/pagos-proveedor", StringComparison.OrdinalIgnoreCase) &&
            metodo is not ("GET" or "HEAD") &&
            (ruta.Value?.EndsWith("/generar-asiento-contable", StringComparison.OrdinalIgnoreCase) ?? false))
        {
            return TieneRol(usuario, ["CONTADOR", "CONTADOR_GENERAL"]);
        }
        if (ruta.StartsWithSegments("/api/contabilidad/estado-situacion-financiera", StringComparison.OrdinalIgnoreCase)
            || ruta.StartsWithSegments("/api/contabilidad/estado-resultados", StringComparison.OrdinalIgnoreCase)
            || ruta.StartsWithSegments("/api/contabilidad/flujo-efectivo", StringComparison.OrdinalIgnoreCase))
        {
            return metodo is "GET" or "HEAD"
                && TieneRol(usuario, ["CONTADOR", "CONTADOR_GENERAL", .. Supervision]);
        }
        if (ruta.StartsWithSegments("/api/contabilidad/activos-fijos", StringComparison.OrdinalIgnoreCase))
        {
            if (metodo is "GET" or "HEAD")
                return TieneRol(usuario, ["CONTADOR", "CONTADOR_GENERAL", .. Supervision]);
            if (ruta.StartsWithSegments("/api/contabilidad/activos-fijos/parametrizaciones", StringComparison.OrdinalIgnoreCase))
                return metodo is "POST" or "PUT" && usuario.IsInRole("CONTADOR_GENERAL");
            if (metodo == "POST" && TerminaEn(ruta, "/depreciacion/simular"))
                return TieneRol(usuario, ["CONTADOR", "CONTADOR_GENERAL", .. Supervision]);
            return metodo == "POST" && TieneRol(usuario, ["CONTADOR", "CONTADOR_GENERAL"]);
        }
        if (ruta.StartsWithSegments("/api/contabilidad/notas-credito-debito", StringComparison.OrdinalIgnoreCase))
        {
            if (metodo is "GET" or "HEAD")
                return TieneRol(usuario, ["CONTADOR", "CONTADOR_GENERAL", "ANALISTA_CXC", "ANALISTA_CXP", .. Supervision]);
            if (metodo == "POST" && (TerminaEn(ruta, "/contabilizar") || TerminaEn(ruta, "/revertir")))
                return TieneRol(usuario, ["CONTADOR", "CONTADOR_GENERAL"]);
            return metodo is "POST" or "PUT" && TieneRol(usuario, ["CONTADOR", "CONTADOR_GENERAL", "ANALISTA_CXC", "ANALISTA_CXP"]);
        }
        if (ruta.StartsWithSegments("/api/contabilidad/igv", StringComparison.OrdinalIgnoreCase))
        {
            if (metodo is "GET" or "HEAD")
                return TieneRol(usuario, ["CONTADOR", "CONTADOR_GENERAL", .. Supervision]);
            if (ruta.StartsWithSegments("/api/contabilidad/igv/parametrizaciones", StringComparison.OrdinalIgnoreCase))
                return metodo is "POST" or "PUT" && usuario.IsInRole("CONTADOR_GENERAL");
            if (metodo == "POST" && TerminaEn(ruta, "/simular"))
                return TieneRol(usuario, ["CONTADOR", "CONTADOR_GENERAL", .. Supervision]);
            if (metodo == "POST" && TerminaEn(ruta, "/cerrar"))
                return usuario.IsInRole("CONTADOR_GENERAL");
            if (metodo == "POST" && TerminaEn(ruta, "/reabrir"))
                return TieneRol(usuario, ["CONTADOR_GENERAL", RolesErp.Gerencia]);
            return metodo == "POST" && TieneRol(usuario, ["CONTADOR", "CONTADOR_GENERAL"]);
        }
        if (ruta.StartsWithSegments("/api/contabilidad/detracciones", StringComparison.OrdinalIgnoreCase))
        {
            if (metodo is "GET" or "HEAD")
                return TieneRol(usuario, ["CONTADOR", "CONTADOR_GENERAL", "EJECUTOR_TESORERIA", .. Supervision]);
            if (ruta.StartsWithSegments("/api/contabilidad/detracciones/parametrizaciones", StringComparison.OrdinalIgnoreCase))
                return metodo is "POST" or "PUT" && usuario.IsInRole("CONTADOR_GENERAL");
            if (metodo == "POST" && TerminaEn(ruta, "/simular"))
                return TieneRol(usuario, ["CONTADOR", "CONTADOR_GENERAL", "EJECUTOR_TESORERIA", .. Supervision]);
            if (metodo == "POST" && (TerminaEn(ruta, "/deposito") || TerminaEn(ruta, "/aplicar")))
                return TieneRol(usuario, ["CONTADOR", "CONTADOR_GENERAL", "EJECUTOR_TESORERIA"]);
            return metodo == "POST" && TieneRol(usuario, ["CONTADOR", "CONTADOR_GENERAL"]);
        }
        if (ruta.StartsWithSegments("/api/contabilidad/libros-electronicos", StringComparison.OrdinalIgnoreCase))
        {
            if (metodo is "GET" or "HEAD")
                return TieneRol(usuario, ["CONTADOR", "CONTADOR_GENERAL", .. Supervision]);
            if (ruta.StartsWithSegments("/api/contabilidad/libros-electronicos/configuraciones", StringComparison.OrdinalIgnoreCase))
                return metodo is "POST" or "PUT" && usuario.IsInRole("CONTADOR_GENERAL");
            if (metodo == "PATCH")
                return usuario.IsInRole("CONTADOR_GENERAL");
            return metodo == "POST" && TieneRol(usuario, ["CONTADOR", "CONTADOR_GENERAL"]);
        }
        if (ruta.StartsWithSegments("/api/asientos-contables", StringComparison.OrdinalIgnoreCase))
        {
            if (metodo is "GET" or "HEAD")
                return TieneRol(usuario, ["CONTADOR", "CONTADOR_GENERAL", .. Supervision]);
            return metodo is "POST" or "PUT" && TieneRol(usuario, ["CONTADOR", "CONTADOR_GENERAL"]);
        }
        if (ruta.StartsWithSegments("/api/periodos-contables", StringComparison.OrdinalIgnoreCase))
        {
            if (metodo is "GET" or "HEAD")
                return TieneRol(usuario, ["CONTADOR", "CONTADOR_GENERAL", .. Supervision]);
            if (metodo == "POST" && (TerminaEn(ruta, "/cerrar") || TerminaEn(ruta, "/asiento-cierre")))
                return usuario.IsInRole("CONTADOR_GENERAL");
            if (metodo == "POST" && TerminaEn(ruta, "/reabrir"))
                return TieneRol(usuario, ["CONTADOR_GENERAL", RolesErp.Gerencia]);
            if (metodo == "PATCH")
                return usuario.IsInRole("CONTADOR_GENERAL");
            return metodo == "POST" && TieneRol(usuario, ["CONTADOR", "CONTADOR_GENERAL"]);
        }
        if (ruta.StartsWithSegments("/api/ingresos-tesoreria", StringComparison.OrdinalIgnoreCase))
        {
            if (metodo is "GET" or "HEAD") return TieneRol(usuario, [.. Finanzas, .. Supervision]);
            if (metodo == "POST" && TerminaEn(ruta, "/confirmar"))
                return TieneRol(usuario, ["ANALISTA_INGRESOS", "EJECUTOR_TESORERIA"]);
            return metodo == "POST" && usuario.IsInRole("ANALISTA_INGRESOS");
        }
        if (ruta.StartsWithSegments("/api/solicitudes-egreso", StringComparison.OrdinalIgnoreCase))
        {
            if (metodo is "GET" or "HEAD") return TieneRol(usuario, [.. Finanzas, "JEFATURA_AREA", .. Supervision]);
            if (metodo == "POST" && TerminaEn(ruta, "/decidir"))
                return TieneRol(usuario, ["APROBADOR_EGRESOS", "AUTORIZADOR_PAGOS", "JEFATURA_AREA"]);
            if (metodo == "POST" && TerminaEn(ruta, "/enviar-aprobacion"))
                return TieneRol(usuario, ["ANALISTA_EGRESOS", "SOLICITANTE_AREA"]);
            return metodo == "POST" && TieneRol(usuario, ["ANALISTA_EGRESOS", "SOLICITANTE_AREA"]);
        }
        if (ruta.StartsWithSegments("/api/egresos-tesoreria", StringComparison.OrdinalIgnoreCase))
        {
            if (metodo is "GET" or "HEAD") return TieneRol(usuario, [.. Finanzas, .. Supervision]);
            return metodo == "POST" && usuario.IsInRole("EJECUTOR_TESORERIA");
        }
        if (ruta.StartsWithSegments("/api/cajas", StringComparison.OrdinalIgnoreCase))
        {
            if (metodo is "GET" or "HEAD") return TieneRol(usuario, [.. Finanzas, .. Supervision]);
            if (metodo == "POST" && (TerminaEn(ruta, "/abrir") || TerminaEn(ruta, "/movimientos") || TerminaEn(ruta, "/arqueos") || TerminaEn(ruta, "/cerrar")))
                return usuario.IsInRole("CAJERO_TESORERIA");
            return metodo == "POST" && string.Equals(ruta.Value?.TrimEnd('/'), "/api/cajas", StringComparison.OrdinalIgnoreCase)
                && TieneRol(usuario, ["CONTADOR", "CONTADOR_GENERAL", "GESTOR_MAESTROS"]);
        }
        if (ruta.StartsWithSegments("/api/fondos-fijos", StringComparison.OrdinalIgnoreCase))
        {
            if (metodo is "GET" or "HEAD") return TieneRol(usuario, [.. Finanzas, .. Supervision]);
            if (metodo == "POST" && TerminaEn(ruta, "/entregar"))
                return TieneRol(usuario, ["EJECUTOR_TESORERIA", "CAJERO_TESORERIA"]);
            return metodo == "POST" && string.Equals(ruta.Value?.TrimEnd('/'), "/api/fondos-fijos", StringComparison.OrdinalIgnoreCase)
                && TieneRol(usuario, ["CONTADOR", "CONTADOR_GENERAL", "GESTOR_MAESTROS", "APROBADOR_EGRESOS"]);
        }
        if (ruta.StartsWithSegments("/api/rendiciones-fondo", StringComparison.OrdinalIgnoreCase))
        {
            if (metodo is "GET" or "HEAD") return TieneRol(usuario, [.. Finanzas, "JEFATURA_AREA", .. Supervision]);
            if (metodo == "POST" && TerminaEn(ruta, "/decidir"))
                return TieneRol(usuario, ["APROBADOR_EGRESOS", "JEFATURA_AREA"]);
            if (metodo == "POST" && TerminaEn(ruta, "/reponer"))
                return TieneRol(usuario, ["EJECUTOR_TESORERIA", "CAJERO_TESORERIA"]);
            return metodo == "POST" && string.Equals(ruta.Value?.TrimEnd('/'), "/api/rendiciones-fondo", StringComparison.OrdinalIgnoreCase)
                && usuario.IsInRole("RESPONSABLE_FONDO_FIJO");
        }
        if (ruta.StartsWithSegments("/api/movimientos-bancarios", StringComparison.OrdinalIgnoreCase))
        {
            if (metodo is "GET" or "HEAD") return TieneRol(usuario, [.. Finanzas, .. Supervision]);
            if (metodo == "POST" && (TerminaEn(ruta, "/deposito-caja-banco") || TerminaEn(ruta, "/retiro-banco-caja")))
                return TieneRol(usuario, ["CAJERO_TESORERIA", "EJECUTOR_TESORERIA"]);
            return false;
        }
        if (ruta.StartsWithSegments("/api/transferencias-bancarias", StringComparison.OrdinalIgnoreCase))
        {
            if (metodo is "GET" or "HEAD") return TieneRol(usuario, [.. Finanzas, .. Supervision]);
            if (metodo == "POST" && TerminaEn(ruta, "/autorizar"))
                return TieneRol(usuario, ["AUTORIZADOR_PAGOS", "APROBADOR_EGRESOS"]);
            if (metodo == "POST" && TerminaEn(ruta, "/ejecutar"))
                return usuario.IsInRole("EJECUTOR_TESORERIA");
            return metodo == "POST" && string.Equals(ruta.Value?.TrimEnd('/'), "/api/transferencias-bancarias", StringComparison.OrdinalIgnoreCase)
                && TieneRol(usuario, ["PROGRAMADOR_PAGOS", "EJECUTOR_TESORERIA"]);
        }
        if (ruta.StartsWithSegments("/api/comisiones-bancarias", StringComparison.OrdinalIgnoreCase))
        {
            if (metodo is "GET" or "HEAD") return TieneRol(usuario, [.. Finanzas, .. Supervision]);
            return metodo == "POST" && usuario.IsInRole("EJECUTOR_TESORERIA");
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

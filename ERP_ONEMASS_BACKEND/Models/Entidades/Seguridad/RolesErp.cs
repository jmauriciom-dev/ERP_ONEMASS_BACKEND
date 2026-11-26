namespace ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;

public static class RolesErp
{
    public const string Administrador = "ADMIN_ERP";
    public const string Auditor = "AUDITOR";
    public const string Gerencia = "GERENCIA";
    public const string AccesoGeneralPruebas = "ACCESO_GENERAL_PRUEBAS";
    public const string AnalistaCxc = "ANALISTA_CXC";
    public const string AnalistaIngresos = "ANALISTA_INGRESOS";
    public const string AnalistaEgresos = "ANALISTA_EGRESOS";
    public const string CajeroTesoreria = "CAJERO_TESORERIA";
    public const string ResponsableFondoFijo = "RESPONSABLE_FONDO_FIJO";
    public const string AprobadorEgresos = "APROBADOR_EGRESOS";
    public const string ContadorGeneral = "CONTADOR_GENERAL";

    // Los roles operativos se activarán por proceso en los siguientes bloques.
    public static readonly (int Id, string Codigo, string Nombre)[] Todos =
    [
        (1, "SOLICITANTE_AREA", "Solicitante de área"),
        (2, "JEFATURA_AREA", "Jefatura de área"),
        (3, "ANALISTA_COMPRAS", "Analista de Compras"),
        (4, "COMITE_COMPRAS", "Comité de Compras"),
        (5, "GESTOR_MAESTROS", "Gestor de datos maestros"),
        (6, "OPERADOR_RECEPCION", "Operador de recepción"),
        (7, "INSPECTOR_CALIDAD", "Inspector de calidad"),
        (8, "CONTROL_INVENTARIO", "Control de inventario"),
        (9, "CONTROL_PATRIMONIAL", "Control patrimonial"),
        (10, "OPERADOR_TIENDA", "Operador de tienda"),
        (11, "COORDINADOR_DISTRIBUCION", "Coordinador de distribución"),
        (12, "OPERARIO_CEDI", "Operario de CEDI"),
        (13, "CONDUCTOR", "Conductor / transporte"),
        (14, "ANALISTA_PLANEAMIENTO", "Analista de planeamiento"),
        (15, "ANALISTA_CXP", "Analista de Cuentas por Pagar"),
        (16, "PROGRAMADOR_PAGOS", "Programador de pagos"),
        (17, "AUTORIZADOR_PAGOS", "Autorizador de pagos"),
        (18, "EJECUTOR_TESORERIA", "Ejecutor de Tesorería"),
        (19, "CONTADOR", "Contador"),
        (20, "VENDEDOR_CAJERO", "Vendedor / cajero"),
        (21, "ATENCION_CLIENTE", "Atención al cliente"),
        (22, Administrador, "Administrador ERP"),
        (23, Auditor, "Auditor"),
        (24, Gerencia, "Gerencia"),
        (25, AccesoGeneralPruebas, "Acceso general de pruebas"),
        (26, AnalistaCxc, "Analista de Cuentas por Cobrar"),
        (27, AnalistaIngresos, "Analista de Ingresos"),
        (28, AnalistaEgresos, "Analista de Egresos"),
        (29, CajeroTesoreria, "Cajero de Tesorería"),
        (30, ResponsableFondoFijo, "Responsable de Fondo Fijo"),
        (31, AprobadorEgresos, "Aprobador de Egresos"),
        (32, ContadorGeneral, "Contador General")
    ];

    public static readonly string[] Operativos = Todos
        .Where(x => x.Codigo is not (Administrador or Auditor or Gerencia or AccesoGeneralPruebas))
        .Select(x => x.Codigo)
        .ToArray();
}

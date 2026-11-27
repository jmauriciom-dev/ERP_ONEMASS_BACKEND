namespace ERP_ONEMASS_BACKEND.Models.Enums;

public static class LibrosElectronicosConstantes
{
    public const string SistemaPle = "PLE";
    public const string SistemaSire = "SIRE";

    public const string LibroDiarioPle = "050100";      // Formato 5.1
    public const string LibroMayorPle = "060100";       // Formato 6.1
    public const string RegistroComprasPle = "080100";  // Formato 8.1
    public const string RegistroVentasPle = "140100";   // Formato 14.1
    public const string RegistroComprasSire = "080400"; // RCE SIRE Reemplazo/Propuesta
    public const string RegistroVentasSire = "140400";  // RVIE SIRE Reemplazo/Propuesta

    public const string EstadoGeneradoRevision = "GENERADO_PARA_REVISION";
    public const string EstadoValidadoInternamente = "VALIDADO_INTERNAMENTE";
    public const string EstadoListoPresentacion = "LISTO_PARA_PRESENTACION";
    public const string EstadoPropuestaSire = "PROPUESTA_SIRE";
    public const string EstadoAceptadoSunatNoSoportado = "ACEPTADO_POR_SUNAT";

    public const string SeveridadErrorBloqueante = "ERROR_BLOQUEANTE";
    public const string SeveridadAdvertencia = "ADVERTENCIA";

    public static readonly HashSet<string> LibrosSoportados =
    [
        LibroDiarioPle,
        LibroMayorPle,
        RegistroComprasPle,
        RegistroVentasPle,
        RegistroComprasSire,
        RegistroVentasSire
    ];
}

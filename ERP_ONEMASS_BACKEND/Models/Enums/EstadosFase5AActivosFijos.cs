namespace ERP_ONEMASS_BACKEND.Models.Enums;

public enum MetodoDepreciacionActivo : short
{
    LineaRecta = 1,
    UnidadesProducidas = 2,
    SaldoDecreciente = 3
}

public enum PoliticaInicioDepreciacion : short
{
    MesCapitalizacion = 1,
    MesSiguiente = 2,
    ProrrataDiaria = 3
}

public static class ActivosFijosContabilidadConstantes
{
    public const string MetodoLineaRecta = "LINEA_RECTA";
    public const string MetodoUnidadesProducidas = "UNIDADES_PRODUCIDAS";
    public const string MetodoSaldoDecreciente = "SALDO_DECRECIENTE";

    public const string PoliticaMesCapitalizacion = "MES_CAPITALIZACION";
    public const string PoliticaMesSiguiente = "MES_SIGUIENTE";
    public const string PoliticaProrrataDiaria = "PRORRATA_DIARIA";

    public const string EstadoActivoPendienteCapitalizar = "PENDIENTE_CAPITALIZAR";
    public const string EstadoActivoActivo = "ACTIVO";
    public const string EstadoActivoDepreciadoTotal = "DEPRECIADO_TOTAL";
    public const string EstadoActivoDadoDeBaja = "DADO_DE_BAJA";

    public const string EstadoDepreciacionGenerada = "GENERADA";
    public const string EstadoDepreciacionContabilizada = "CONTABILIZADA";
    public const string EstadoDepreciacionRevertida = "REVERTIDA";
}

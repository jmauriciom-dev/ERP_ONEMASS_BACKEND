namespace ERP_ONEMASS_BACKEND.Models.Enums;

public enum EstadoConciliacionBancaria : byte
{
    Borrador = 1,
    EnProceso = 2,
    Cerrada = 3
}

public enum EstadoLineaExtractoBancario : byte
{
    Pendiente = 1,
    Conciliada = 2
}

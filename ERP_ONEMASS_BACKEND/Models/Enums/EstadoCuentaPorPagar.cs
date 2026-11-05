namespace ERP_ONEMASS_BACKEND.Models.Enums
{
    public enum EstadoCuentaPorPagar: short
    {
        Pendiente = 1,
        ProximaAVencer = 2,
        Vencida = 3,
        ParcialmentePagada = 4,
        Pagada = 5,
        Bloqueada = 6,
        Anulada = 7
    }
}

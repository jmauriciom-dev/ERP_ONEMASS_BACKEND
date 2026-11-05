namespace ERP_ONEMASS_BACKEND.Models.Enums
{
    public enum EstadoOrdenPago: short
    {
        Generada = 1,
        Autorizada = 2,
        Enviada = 3,
        PendienteConfirmacion = 4,
        Confirmada = 5,
        Rechazada = 6,
        Error = 7,
        Anulada = 8
    }
}

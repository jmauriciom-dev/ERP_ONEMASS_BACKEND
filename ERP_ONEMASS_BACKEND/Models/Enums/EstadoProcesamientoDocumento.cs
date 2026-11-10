namespace ERP_ONEMASS_BACKEND.Models.Enums
{
    public enum EstadoProcesamientoDocumento
    {
        Recibido = 0,
        Procesando = 1,
        Procesado = 2,
        XmlInvalido = 3,
        ProveedorNoIdentificado = 4,
        Duplicado = 5,
        PendienteAsociacion = 6,
        ErrorProcesamiento = 7,
        Rechazado = 8
    }
}
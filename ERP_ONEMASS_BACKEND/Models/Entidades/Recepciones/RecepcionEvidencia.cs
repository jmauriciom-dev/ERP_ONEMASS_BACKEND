using ERP_ONEMASS_BACKEND.Models.Entidades;

public class RecepcionEvidencia
{
    public long Id { get; set; }         
    public long RecepcionId { get; set; }
    public Recepcion Recepcion { get; set; } = null!;

    // ...resto de propiedades
}
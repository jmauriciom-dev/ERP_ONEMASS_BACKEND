using ERP_ONEMASS_BACKEND.Models.Enumeraciones;

namespace ERP_ONEMASS_BACKEND.Models.Entidades;

public class RecepcionDetalle
{
    public int Id { get; set; }
    public int RecepcionId { get; set; }
    public Recepcion Recepcion { get; set; } = null!;
    public int ProductoId { get; set; }
    public Producto Producto { get; set; } = null!;

    public int CantidadOC { get; set; }
    public int CantidadGuia { get; set; }
    public int? CantidadContada { get; set; }
    public EstadoConteo EstadoConteo { get; set; } = EstadoConteo.Pendiente;
    public int? CantidadFacturada { get; set; }
    public int? CantidadAceptada { get; set; }

    public InspeccionLote? Inspeccion { get; set; }
}
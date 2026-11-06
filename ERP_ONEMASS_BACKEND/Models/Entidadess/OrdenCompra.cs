using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Enumeraciones;

namespace ERP_ONEMASS_BACKEND.Models.Entidades;

public class OrdenCompra
{
    public int Id { get; set; }
    [MaxLength(30)] public string Numero { get; set; } = "";
    public int ProveedorId { get; set; }
    public Proveedor Proveedor { get; set; } = null!;
    public DateTime Fecha { get; set; }
    public EstadoOrdenCompra Estado { get; set; } = EstadoOrdenCompra.Emitida;
    public List<OrdenCompraDetalle> Detalles { get; set; } = new();
}
using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Enumeraciones;

namespace ERP_ONEMASS_BACKEND.Models.Entidades;

public class ActividadRecepcion
{
    
    [Key, MaxLength(12)]
    public string Codigo { get; set; } = string.Empty;

    [Required, MaxLength(60)]
    public string Nombre { get; set; } = string.Empty;

    [Required, MaxLength(10)]
    public string SubprocesoCodigo { get; set; } = string.Empty;

    [Required, MaxLength(60)]
    public string SubprocesoNombre { get; set; } = string.Empty;

    public ModalidadActividad Modalidad { get; set; }

    public int Orden { get; set; }
}
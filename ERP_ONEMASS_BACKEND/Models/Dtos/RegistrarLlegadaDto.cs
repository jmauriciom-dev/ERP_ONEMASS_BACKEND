using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Dtos;

public class RegistrarLlegadaDto
{
    [Required(ErrorMessage = "El número de OC es obligatorio.")]
    [MaxLength(30)]
    public string NumeroOC { get; set; } = "";

    [Required(ErrorMessage = "La placa es obligatoria.")]
    [RegularExpression(@"^[A-Za-z0-9]{3}-[A-Za-z0-9]{3}$", ErrorMessage = "La placa debe tener el formato ABC-123.")]
    public string Placa { get; set; } = "";

    [Required(ErrorMessage = "El transportista es obligatorio.")]
    [MaxLength(150)]
    public string Transportista { get; set; } = "";

    [Required(ErrorMessage = "La fecha y hora de llegada son obligatorias.")]
    public DateTime FechaLlegada { get; set; }
}
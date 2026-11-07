using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Dtos;

public class RegistrarDescargaDto
{
    [Required(ErrorMessage = "El muelle es obligatorio.")]
    public string Muelle { get; set; } = "";

    [Required(ErrorMessage = "La hora de inicio es obligatoria.")]
    public string HoraInicio { get; set; } = "";   // formato HH:mm

    [Required(ErrorMessage = "La hora de fin es obligatoria.")]
    public string HoraFin { get; set; } = "";      // formato HH:mm

    [Range(1, 100000, ErrorMessage = "La cantidad de bultos debe ser mayor que 0.")]
    public int Bultos { get; set; }
}
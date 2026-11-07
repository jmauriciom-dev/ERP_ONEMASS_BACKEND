using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Dtos;

public class VerificarGuiaDto
{
    [Required(ErrorMessage = "La serie de la guía es obligatoria.")]
    [MaxLength(4)]
    public string Serie { get; set; } = "";

    [Required(ErrorMessage = "El número de la guía es obligatorio.")]
    [MaxLength(8)]
    public string Numero { get; set; } = "";
}
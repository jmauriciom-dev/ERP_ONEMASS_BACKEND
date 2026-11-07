using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Dtos;

public class RegistrarDiscrepanciasDto
{
    [MaxLength(300, ErrorMessage = "La referencia de evidencia admite hasta 300 caracteres.")]
    public string? EvidenciaCierre { get; set; }

    [MaxLength(500, ErrorMessage = "Las observaciones admiten hasta 500 caracteres.")]
    public string? Observaciones { get; set; }
}
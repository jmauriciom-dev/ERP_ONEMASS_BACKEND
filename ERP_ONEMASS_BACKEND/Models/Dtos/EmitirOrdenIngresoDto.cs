using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Dtos;

public class EmitirOrdenIngresoDto
{
    [Required(ErrorMessage = "El almacén de destino es obligatorio.")]
    public string AlmacenDestino { get; set; } = "";

    [Required(ErrorMessage = "El Jefe de Almacén debe autorizar el ingreso con su nombre.")]
    [MaxLength(100, ErrorMessage = "El nombre admite hasta 100 caracteres.")]
    public string AutorizadoPor { get; set; } = "";
}
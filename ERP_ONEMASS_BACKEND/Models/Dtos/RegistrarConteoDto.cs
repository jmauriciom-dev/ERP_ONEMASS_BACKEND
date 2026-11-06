using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Dtos;

public class RegistrarConteoDto
{
    [Required(ErrorMessage = "Envíe al menos un SKU contado.")]
    [MinLength(1, ErrorMessage = "Envíe al menos un SKU contado.")]
    public List<ItemConteoDto> Items { get; set; } = new();

    public class ItemConteoDto
    {
        [Required(ErrorMessage = "El SKU es obligatorio.")]
        public string Sku { get; set; } = "";

        [Range(0, 1000000, ErrorMessage = "La cantidad contada no puede ser negativa.")]
        public int Cantidad { get; set; }
    }
}
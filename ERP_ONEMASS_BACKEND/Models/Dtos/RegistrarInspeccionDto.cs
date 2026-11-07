using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Dtos;

public class RegistrarInspeccionDto
{
    [Range(-40.0, 60.0, ErrorMessage = "La temperatura debe estar entre -40 y 60 °C.")]
    public decimal? Temperatura { get; set; }

    [MaxLength(300)]
    public string? EvidenciaFoto { get; set; }

    [Required(ErrorMessage = "Envíe al menos un SKU inspeccionado.")]
    [MinLength(1, ErrorMessage = "Envíe al menos un SKU inspeccionado.")]
    public List<ItemInspeccionDto> Items { get; set; } = new();

    public class ItemInspeccionDto
    {
        [Required(ErrorMessage = "El SKU es obligatorio.")]
        public string Sku { get; set; } = "";

        [Required(ErrorMessage = "El lote es obligatorio.")]
        [MaxLength(30)]
        public string Lote { get; set; } = "";

        [Required(ErrorMessage = "La fecha de vencimiento es obligatoria.")]
        public string FechaVencimiento { get; set; } = "";   // formato aaaa-mm-dd

        [Required(ErrorMessage = "Indique si el empaque está íntegro.")]
        public bool? EmpaqueIntegro { get; set; }

        [Required(ErrorMessage = "Indique si el producto está sin daños.")]
        public bool? SinDanos { get; set; }
    }
}
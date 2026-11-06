using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Dtos;

public class RegistrarComprobanteDto
{
    [Required(ErrorMessage = "La serie y número del comprobante son obligatorios.")]
    [RegularExpression(@"^[A-Za-z][A-Za-z0-9]{3}-\d{1,8}$", ErrorMessage = "La serie y número deben tener el formato E001-000456.")]
    public string SerieNumero { get; set; } = "";

    [Required(ErrorMessage = "El RUC del proveedor es obligatorio.")]
    [RegularExpression(@"^\d{11}$", ErrorMessage = "El RUC debe tener 11 dígitos.")]
    public string RucProveedor { get; set; } = "";

    [Required(ErrorMessage = "La fecha de emisión es obligatoria.")]
    public string FechaEmision { get; set; } = "";   // formato aaaa-mm-dd

    [Range(0.0, 1000000000.0, ErrorMessage = "El importe no puede ser negativo.")]
    public decimal? Importe { get; set; }

    [Required(ErrorMessage = "Envíe las cantidades facturadas por SKU.")]
    [MinLength(1, ErrorMessage = "Envíe las cantidades facturadas por SKU.")]
    public List<ItemFacturadoDto> Items { get; set; } = new();

    public class ItemFacturadoDto
    {
        [Required(ErrorMessage = "El SKU es obligatorio.")]
        public string Sku { get; set; } = "";

        [Required(ErrorMessage = "La cantidad facturada es obligatoria.")]
        [Range(0, 1000000, ErrorMessage = "La cantidad facturada no puede ser negativa.")]
        public int? Cantidad { get; set; }
    }
}
using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Recepciones;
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

     [MaxLength(10)]
    public string? TipoComprobanteCodigo { get; set; }
   
    [Required(ErrorMessage = "El importe total es obligatorio.")]
    [Range(0.01, 1000000000.0, ErrorMessage = "El importe debe ser mayor que 0.")]
    public decimal? Importe { get; set; }

    /// <summary>Base imponible. Si falta, se calcula con un IGV del 18 %.</summary>
    [Range(0.0, 1000000000.0, ErrorMessage = "El subtotal no puede ser negativo.")]
    public decimal? Subtotal { get; set; }

    [Required(ErrorMessage = "Envíe las cantidades facturadas por SKU.")]
    [MinLength(1, ErrorMessage = "Envíe las cantidades facturadas por SKU.")]
    public List<ItemFacturadoDto> Items { get; set; } = new();

    public class ItemFacturadoDto
    {
        [Required(ErrorMessage = "El SKU es obligatorio.")]
        public string Sku { get; set; } = "";

        [Required(ErrorMessage = "La cantidad facturada es obligatoria.")]
        [Range(0.0, 1000000.0, ErrorMessage = "La cantidad facturada no puede ser negativa.")]
        public decimal? Cantidad { get; set; }

        /// <summary>Si falta, se toma el precio de la OC.</summary>
        [Range(0.0, 1000000.0, ErrorMessage = "El precio no puede ser negativo.")]
        public decimal? PrecioUnitario { get; set; }
    }
}

public class ComprobanteRegistradoDto
{
    public long RecepcionId { get; set; }
    public long ComprobanteProveedorId { get; set; }
    public string SerieNumero { get; set; } = "";
    public string RucProveedor { get; set; } = "";
    public string FechaEmision { get; set; } = "";
    public decimal Importe { get; set; }
    public string Mensaje { get; set; } = "";
    public List<ItemDto> Items { get; set; } = new();

    public class ItemDto
    {
        public string Sku { get; set; } = "";
        public string Producto { get; set; } = "";
        public decimal CantidadFacturada { get; set; }
    }
}

/// <summary>PO.02.04.02 Cotejar comprobante y PO.02.04.03 Verificar facturación (manda la OC).</summary>
public class ComprobanteValidadoDto
{
    public long RecepcionId { get; set; }
    public int Secuencia { get; set; }
    public string Resultado { get; set; } = "";
    public string Mensaje { get; set; } = "";

    // Cotejo (PO.02.04.02)
    public bool RucCoincide { get; set; }
    public bool FechaValida { get; set; }
    public bool SerieNumeroUnico { get; set; }

    // Facturación contra la OC (PO.02.04.03)
    public decimal ImporteFacturado { get; set; }
    public decimal ImporteEsperado { get; set; }
    public decimal Diferencia { get; set; }
    public bool ExcedeOC { get; set; }
    public decimal TotalExceso { get; set; }
    public bool RefacturacionSolicitada { get; set; }

    public List<FilaDto> Filas { get; set; } = new();

    public class FilaDto
    {
        public string Sku { get; set; } = "";
        public string Producto { get; set; } = "";
        public decimal CantidadFacturada { get; set; }
        public decimal CantidadGuia { get; set; }
        public decimal CantidadContada { get; set; }
        public decimal CantidadOC { get; set; }
        public string Cotejo { get; set; } = "";
        public string ControlOC { get; set; } = "";
        public decimal Exceso { get; set; }
    }
}
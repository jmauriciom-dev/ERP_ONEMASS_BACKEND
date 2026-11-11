using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Recepciones;

// PO.02.02  Conteo y verificación física

public class RegistrarDescargaDto
{
    [Required(ErrorMessage = "El muelle es obligatorio.")]
    [MaxLength(20, ErrorMessage = "El muelle admite hasta 20 caracteres.")]
    public string Muelle { get; set; } = "";

    [Required(ErrorMessage = "La cantidad de bultos es obligatoria.")]
    [Range(1, 1000000, ErrorMessage = "Los bultos deben ser mayores que 0.")]
    public int? Bultos { get; set; }

    [Required(ErrorMessage = "La hora de inicio de la descarga es obligatoria.")]
    public DateTime? InicioDescarga { get; set; }

    [Required(ErrorMessage = "La hora de fin de la descarga es obligatoria.")]
    public DateTime? FinDescarga { get; set; }
}

public class DescargaRegistradaDto
{
    public long RecepcionId { get; set; }
    public string Muelle { get; set; } = "";
    public int Bultos { get; set; }
    public DateTime InicioDescarga { get; set; }
    public DateTime FinDescarga { get; set; }
    public int DuracionMinutos { get; set; }
    public string Mensaje { get; set; } = "";

    /// <summary>SKU que hay que contar (lo que trae la guía).</summary>
    public List<ItemDto> Items { get; set; } = new();

    public class ItemDto
    {
        public string Sku { get; set; } = "";
        public string Producto { get; set; } = "";
        public string Unidad { get; set; } = "";
        public bool PermiteDecimales { get; set; }
        public decimal CantidadGuia { get; set; }
    }
}

/// <summary>PO.02.02.02 Contar unidades. Se puede enviar por partes; se corrige reenviando el SKU.</summary>
public class RegistrarConteoDto
{
    [Required(ErrorMessage = "Envíe al menos un SKU contado.")]
    [MinLength(1, ErrorMessage = "Envíe al menos un SKU contado.")]
    public List<ItemConteoDto> Items { get; set; } = new();

    public class ItemConteoDto
    {
        [Required(ErrorMessage = "El SKU es obligatorio.")]
        public string Sku { get; set; } = "";

        [Required(ErrorMessage = "La cantidad contada es obligatoria.")]
        [Range(0.0, 1000000.0, ErrorMessage = "La cantidad contada no puede ser negativa.")]
        public decimal? CantidadContada { get; set; }

        [MaxLength(250)]
        public string? Observacion { get; set; }
    }
}

public class ConteoRegistradoDto
{
    public long RecepcionId { get; set; }
    public bool Completo { get; set; }
    public int Pendientes { get; set; }
    public string Mensaje { get; set; } = "";
    public List<ItemDto> Items { get; set; } = new();

    /// <summary>Se llena solo cuando ya están contados todos los SKU (PO.02.02.03).</summary>
    public ContrasteConteoDto? Contraste { get; set; }

    public class ItemDto
    {
        public string Sku { get; set; } = "";
        public string Producto { get; set; } = "";
        public decimal CantidadGuia { get; set; }
        public decimal? CantidadContada { get; set; }
    }
}
public class ContrasteConteoDto
{
    public long RecepcionId { get; set; }
    public bool HayDiferencias { get; set; }
    public decimal TotalFaltante { get; set; }
    public decimal TotalSobrante { get; set; }
    public string Mensaje { get; set; } = "";
    public List<FilaDto> Filas { get; set; } = new();

    public class FilaDto
    {
        public string Sku { get; set; } = "";
        public string Producto { get; set; } = "";
        public decimal CantidadGuia { get; set; }
        public decimal CantidadContada { get; set; }
        public decimal Diferencia { get; set; }
        public string Estado { get; set; } = "";
    }
}
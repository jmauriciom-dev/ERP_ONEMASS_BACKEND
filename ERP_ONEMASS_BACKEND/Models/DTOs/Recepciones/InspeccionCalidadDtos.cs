using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Recepciones;

// PO.02.03  Inspección de calidad y vencimiento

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
        [MaxLength(50)]
        public string Lote { get; set; } = "";

        [Required(ErrorMessage = "La fecha de vencimiento es obligatoria.")]
        public string FechaVencimiento { get; set; } = "";   // formato aaaa-mm-dd

        public string? FechaFabricacion { get; set; }

        /// <summary>Si el SKU llega en un solo lote y no se envía, se asume lo contado.</summary>
        [Range(0.0, 1000000.0, ErrorMessage = "La cantidad del lote no puede ser negativa.")]
        public decimal? CantidadLote { get; set; }

        [Range(0.0, 1000000.0, ErrorMessage = "La cantidad dañada no puede ser negativa.")]
        public decimal CantidadDanada { get; set; }

        [Required(ErrorMessage = "Indique si el empaque está íntegro.")]
        public bool? EmpaqueIntegro { get; set; }

        [Required(ErrorMessage = "Indique si el producto está sin daños.")]
        public bool? SinDanos { get; set; }

        [MaxLength(300)]
        public string? Observacion { get; set; }
    }
}

public class InspeccionRegistradaDto
{
    public long RecepcionId { get; set; }
    public bool Completa { get; set; }
    public string Mensaje { get; set; } = "";
    public List<ItemDto> Items { get; set; } = new();

    public class ItemDto
    {
        public int PrioridadFefo { get; set; }
        public string Sku { get; set; } = "";
        public string Producto { get; set; } = "";
        public string Lote { get; set; } = "";
        public decimal CantidadLote { get; set; }
        public string FechaVencimiento { get; set; } = "";
        public int DiasRestantes { get; set; }

        /// <summary>Nulo cuando no se registró la fecha de fabricación.</summary>
        public decimal? VidaUtilPct { get; set; }
    }
}

/// <summary>PO.02.03.03 Clasificar lote (Aprobado, Observado o Rechazado) con orden FEFO.</summary>
public class ClasificacionLotesDto
{
    public long RecepcionId { get; set; }
    public bool TodosAprobados { get; set; }
    public int LotesBloqueados { get; set; }
    public string Mensaje { get; set; } = "";
    public List<LoteDto> Lotes { get; set; } = new();

    public class LoteDto
    {
        public string Sku { get; set; } = "";
        public string Producto { get; set; } = "";
        public string Lote { get; set; } = "";
        public decimal CantidadLote { get; set; }
        public string FechaVencimiento { get; set; } = "";
        public int DiasRestantes { get; set; }
        public decimal? VidaUtilPct { get; set; }
        public string Resultado { get; set; } = "";
        public string Motivo { get; set; } = "";
        public string Fefo { get; set; } = "";
    }
}
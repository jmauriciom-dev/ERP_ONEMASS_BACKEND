using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Recepciones;

public class RegistrarLlegadaDto
{
    [Required(ErrorMessage = "El número de OC es obligatorio.")]
    [MaxLength(30)]
    public string NumeroOC { get; set; } = "";

    [Required(ErrorMessage = "La placa es obligatoria.")]
    [RegularExpression(
        @"^[A-Za-z0-9]{3}-[A-Za-z0-9]{3}$",
        ErrorMessage = "La placa debe tener el formato ABC-123.")]
    public string Placa { get; set; } = "";

    [Required(ErrorMessage = "El transportista es obligatorio.")]
    [MaxLength(150)]
    public string Transportista { get; set; } = "";

    [Required(ErrorMessage = "El RUC del transportista es obligatorio.")]
    [RegularExpression(
        @"^\d{11}$",
        ErrorMessage = "El RUC del transportista debe tener 11 dígitos.")]
    public string RucTransportista { get; set; } = "";

    [Required(ErrorMessage = "El nombre del conductor es obligatorio.")]
    [MaxLength(150)]
    public string ConductorNombre { get; set; } = "";

    [Required(ErrorMessage = "El documento del conductor es obligatorio.")]
    [MaxLength(15)]
    public string ConductorDocumento { get; set; } = "";

    [Required(ErrorMessage = "La fecha y hora de llegada son obligatorias.")]
    public DateTime FechaLlegada { get; set; }
}

/// <summary>Cabecera de la recepción con las líneas que faltan por recibir.</summary>
public class RecepcionDto
{
    public long Id { get; set; }
    public string Numero { get; set; } = "";
    public string NumeroOC { get; set; } = "";
    public int? SucursalId { get; set; }
    public string Proveedor { get; set; } = "";
    public string RucProveedor { get; set; } = "";
    public string Placa { get; set; } = "";
    public string Transportista { get; set; } = "";
    public string ConductorNombre { get; set; } = "";
    public DateTime FechaLlegada { get; set; }
    public string Guia { get; set; } = "";
    public string EstadoGuia { get; set; } = "";
    public string Estado { get; set; } = "";
    public string EstadoOC { get; set; } = "";
    public List<ItemDto> Items { get; set; } = new();

    public class ItemDto
    {
        public string Sku { get; set; } = "";
        public string Producto { get; set; } = "";
        public string Unidad { get; set; } = "";
        public bool PermiteDecimales { get; set; }
        public decimal CantidadOrdenada { get; set; }

        /// <summary>Saldo de la OC que todavía no se ha recibido.</summary>
        public decimal CantidadOC { get; set; }
    }
}

/// <summary>Orden de compra que se puede recibir (ENVIADA o RECIBIDA_PARCIAL).</summary>
public class OrdenPendienteDto
{
    public long OrdenCompraId { get; set; }
    public int? SucursalId { get; set; }
    public string Numero { get; set; } = "";
    public int ProveedorId { get; set; }
    public string Proveedor { get; set; } = "";
    public string RucProveedor { get; set; } = "";
    public string Estado { get; set; } = "";
    public DateOnly FechaEmision { get; set; }
    public DateOnly? FechaEntregaEsperada { get; set; }
    public int LineasPendientes { get; set; }
    public decimal SaldoPendiente { get; set; }
}

/// <summary>PO.02.01.02 Verificar guía de remisión.</summary>
public class VerificarGuiaDto
{
    [Required(ErrorMessage = "La serie de la guía es obligatoria.")]
    [MaxLength(4)]
    public string Serie { get; set; } = "";

    [Required(ErrorMessage = "El número de la guía es obligatorio.")]
    [MaxLength(8)]
    public string Numero { get; set; } = "";

    public string? FechaEmision { get; set; }
}

public class GuiaVerificadaDto
{
    public long RecepcionId { get; set; }
    public string Guia { get; set; } = "";
    public string EstadoGuia { get; set; } = "";
    public string Mensaje { get; set; } = "";
    public bool DocumentosConformes { get; set; }
    public List<FilaCotejoDto> Cotejo { get; set; } = new();

    public class FilaCotejoDto
    {
        public string Sku { get; set; } = "";
        public string Producto { get; set; } = "";
        public decimal CantidadOC { get; set; }
        public decimal CantidadGuia { get; set; }
        public decimal Diferencia { get; set; }
        public string Estado { get; set; } = "";
    }
}

public class RecepcionBandejaDto
{
    public long Id { get; set; }
    public string Numero { get; set; } = "";
    public string NumeroOC { get; set; } = "";
    public int? SucursalId { get; set; }
    public string Proveedor { get; set; } = "";
    public DateTime FechaLlegada { get; set; }
    public string Guia { get; set; } = "";
    public string Estado { get; set; } = "";
}

public class PaginacionResult<T>
{
    public List<T> Items { get; set; } = new();
    public int TotalRegistros { get; set; }
    public int PaginaActual { get; set; }
    public int TotalPaginas { get; set; }
}
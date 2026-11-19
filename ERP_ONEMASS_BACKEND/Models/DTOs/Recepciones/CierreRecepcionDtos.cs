using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Recepciones;


public class RegistrarDiscrepanciasDto
{
    [MaxLength(300, ErrorMessage = "La referencia de evidencia admite hasta 300 caracteres.")]
    public string? EvidenciaCierre { get; set; }

    [MaxLength(500, ErrorMessage = "Las observaciones admiten hasta 500 caracteres.")]
    public string? Observaciones { get; set; }
}

public class DiscrepanciaDto
{
    public long Id { get; set; }
    public string Etapa { get; set; } = "";
    public string Sku { get; set; } = "";
    public string Producto { get; set; } = "";
    public string Tipo { get; set; } = "";
    public string Origen { get; set; } = "";
    public decimal Cantidad { get; set; }
    public string Detalle { get; set; } = "";
    public string Estado { get; set; } = "";
    public string Accion { get; set; } = "";
}

public class ItemIngresoDto
{
    public string Sku { get; set; } = "";
    public string Producto { get; set; } = "";
    public string Lote { get; set; } = "";
    public decimal CantidadOC { get; set; }
    public decimal? CantidadContada { get; set; }
    public decimal CantidadAceptada { get; set; }
    public string Estado { get; set; } = "";
    public string Motivo { get; set; } = "";
}

public class DiscrepanciasRegistradasDto
{
    public long RecepcionId { get; set; }
    public bool HayDiscrepancias { get; set; }
    public bool RequiereEvidencia { get; set; }
    public bool EvidenciaRegistrada { get; set; }
    public string Mensaje { get; set; } = "";
    public List<DiscrepanciaDto> Discrepancias { get; set; } = new();
    public List<ItemIngresoDto> ItemsIngreso { get; set; } = new();
}

public class EmitirOrdenIngresoDto
{
    [Range(1, int.MaxValue, ErrorMessage = "El almacén de destino es obligatorio.")]
    public int AlmacenId { get; set; }

    // Ya no se digita: el servidor lo toma de la sesión de quien emite la orden.
    [MaxLength(100, ErrorMessage = "El nombre admite hasta 100 caracteres.")]
    public string AutorizadoPor { get; set; } = "";
}
public class OrdenIngresoEmitidaDto
{
    public long RecepcionId { get; set; }
    public long OrdenIngresoId { get; set; }
    public string Numero { get; set; } = "";
    public string Fecha { get; set; } = "";
    public string Hora { get; set; } = "";
    public int AlmacenId { get; set; }
    public string AlmacenDestino { get; set; } = "";
    public string AutorizadoPor { get; set; } = "";
    public string EstadoRecepcion { get; set; } = "";
    public string EstadoOC { get; set; } = "";
    public decimal TotalAceptado { get; set; }
    public decimal TotalOrdenado { get; set; }
    public string Mensaje { get; set; } = "";
    public List<ItemIngresoDto> Items { get; set; } = new();
    public List<DiscrepanciaDto> Discrepancias { get; set; } = new();
    public List<NotificacionDto> Notificaciones { get; set; } = new();

    public class NotificacionDto
    {
        public string Destino { get; set; } = "";
        public string Mensaje { get; set; } = "";
    }
}
public class BitacoraItemDto
{
    public string Codigo { get; set; } = "";
    public string Actividad { get; set; } = "";
    public string Subproceso { get; set; } = "";
    public string Modalidad { get; set; } = "";
    public DateTime FechaRegistro { get; set; }
    public string? Usuario { get; set; }
    public string Resultado { get; set; } = "";
    public string? Detalle { get; set; }
    public int? DuracionSegundos { get; set; }
}
public class AlmacenOpcionDto
{
    public int Id { get; set; }
    public string Codigo { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string TipoAlmacen { get; set; } = "";
    public int? SucursalId { get; set; }
}
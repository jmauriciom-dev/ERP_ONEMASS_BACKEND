namespace ERP_ONEMASS_BACKEND.Models.Dtos;

public class OrdenIngresoEmitidaDto
{
    public int RecepcionId { get; set; }
    public string Numero { get; set; } = "";
    public string Fecha { get; set; } = "";
    public string Hora { get; set; } = "";
    public string AlmacenDestino { get; set; } = "";
    public string AutorizadoPor { get; set; } = "";
    public string EstadoRecepcion { get; set; } = "";
    public string EstadoOC { get; set; } = "";
    public int TotalAceptado { get; set; }
    public int TotalOrdenado { get; set; }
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
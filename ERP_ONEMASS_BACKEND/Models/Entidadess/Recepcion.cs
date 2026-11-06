using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Enumeraciones;

namespace ERP_ONEMASS_BACKEND.Models.Entidades;

public class Recepcion
{
    public int Id { get; set; }
    public int OrdenCompraId { get; set; }
    public OrdenCompra OrdenCompra { get; set; } = null!;

    // PO.02.01.01 Recibir transporte
    [MaxLength(10)] public string Placa { get; set; } = "";
    [MaxLength(150)] public string Transportista { get; set; } = "";
    public DateTime FechaLlegada { get; set; }

    // PO.02.01.02 Verificar guía
    [MaxLength(4)] public string SerieGuia { get; set; } = "";
    [MaxLength(8)] public string NumeroGuia { get; set; } = "";
    public EstadoGuia EstadoGuia { get; set; } = EstadoGuia.Pendiente;

    // PO.02.02.01 Descargar mercadería
    [MaxLength(20)] public string? Muelle { get; set; }
    public TimeOnly? HoraInicioDescarga { get; set; }
    public TimeOnly? HoraFinDescarga { get; set; }
    public int? Bultos { get; set; }

    // PO.02.03.01 Inspeccionar calidad (registro de trazabilidad)
    public decimal? Temperatura { get; set; }
    [MaxLength(300)] public string? EvidenciaFoto { get; set; }

    // PO.02.05 Cierre
    public EstadoRecepcion Estado { get; set; } = EstadoRecepcion.EnProceso;
    [MaxLength(500)] public string? Observaciones { get; set; }
    [MaxLength(300)] public string? EvidenciaCierre { get; set; }
    public DateTime CreadoEn { get; set; } = DateTime.Now;

    public List<RecepcionDetalle> Detalles { get; set; } = new();
    public Comprobante? Comprobante { get; set; }
    public List<Discrepancias> Discrepancias { get; set; } = new();
    public OrdenIngreso? OrdenIngreso { get; set; }
}
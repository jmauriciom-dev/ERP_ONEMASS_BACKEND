using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Enums;

namespace ERP_ONEMASS_BACKEND.Models.Entidades;

public class Recepcion : EntidadAuditable
{
    public long Id { get; set; }

    [Required, MaxLength(20)]
    public string Numero { get; set; } = string.Empty;

    // Origen
    public long OrdenCompraId { get; set; }
    public OrdenCompra OrdenCompra { get; set; } = null!;

    public int ProveedorId { get; set; }
    public Proveedor Proveedor { get; set; } = null!;

    public int? SucursalId { get; set; }
    public Sucursal? Sucursal { get; set; }

    public int? AlmacenId { get; set; }
    public Almacen? Almacen { get; set; }

    // PO.02.01.01 Recibir transporte
    public DateTime FechaLlegada { get; set; }

    [Required, MaxLength(15)]
    public string Placa { get; set; } = string.Empty;

    [Required, MaxLength(150)]
    public string Transportista { get; set; } = string.Empty;

    [Required, MaxLength(11)]
    public string RucTransportista { get; set; } = string.Empty;

    [Required, MaxLength(150)]
    public string ConductorNombre { get; set; } = string.Empty;

    [Required, MaxLength(15)]
    public string ConductorDocumento { get; set; } = string.Empty;

    // PO.02.01.02 Verificar guía
    [Required, MaxLength(4)]
    public string SerieGuia { get; set; } = string.Empty;

    [Required, MaxLength(20)]
    public string NumeroGuia { get; set; } = string.Empty;

    public DateOnly FechaEmisionGuia { get; set; }
    public EstadoGuia EstadoGuia { get; set; } = EstadoGuia.Pendiente;
    public DateTime? FechaVerificacionGuia { get; set; }

    // PO.02.02.01 Descargar mercadería
    [MaxLength(20)]
    public string? Muelle { get; set; }
    public DateTime? InicioDescarga { get; set; }
    public DateTime? FinDescarga { get; set; }
    public int? Bultos { get; set; }

    // PO.02.03.01 Condiciones de recepción
    [Column(TypeName = "decimal(5,2)")]
    public decimal? Temperatura { get; set; }

    // PO.02.05 Cierre
    public EstadoRecepcion Estado { get; set; } = EstadoRecepcion.EnProceso;

    [MaxLength(500)]
    public string? Observaciones { get; set; }
    public DateTime? FechaCierre { get; set; }
    public int? CerradaPorUsuarioId { get; set; }

    // Relaciones
    public List<RecepcionDetalle> Detalles { get; set; } = new();
    public List<RecepcionEvidencia> Evidencias { get; set; } = new();
    public List<Discrepancia> Discrepancias { get; set; } = new();
    public OrdenIngreso? OrdenIngreso { get; set; }
    public List<ControlComprobante> ControlesComprobante { get; set; } = new();
    public List<BitacoraRecepcion> Bitacora { get; set; } = new();
}
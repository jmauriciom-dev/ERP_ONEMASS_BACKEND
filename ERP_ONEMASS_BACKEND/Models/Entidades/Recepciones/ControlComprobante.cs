using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Enumeraciones;

namespace ERP_ONEMASS_BACKEND.Models.Entidades;

public class ControlComprobante : EntidadAuditable
{
    public long Id { get; set; }

    public long RecepcionId { get; set; }
    public Recepcion Recepcion { get; set; } = null!;

    public long ComprobanteProveedorId { get; set; }
    public ComprobanteProveedor ComprobanteProveedor { get; set; } = null!;

    /// <summary>1, 2, 3... Cada refacturación genera un control nuevo.</summary>
    public int Secuencia { get; set; } = 1;

    // PO.02.04.02 Cotejar comprobante
    public bool RucCoincide { get; set; }
    public bool FechaValida { get; set; }
    public bool SerieNumeroUnico { get; set; }
    public bool CantidadesCoincidenConGuia { get; set; }
    public bool CantidadesCoincidenConConteo { get; set; }

    // PO.02.04.03 Verificar facturación (manda la OC)
    [Column(TypeName = "decimal(18,2)")]
    public decimal ImporteFacturado { get; set; }

    /// <summary>Lo aceptado multiplicado por el precio de la OC.</summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal ImporteEsperado { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Diferencia { get; set; }

    public bool ExcedeOC { get; set; }

    public ResultadoComprobante Resultado { get; set; } = ResultadoComprobante.Pendiente;

    [MaxLength(500)]
    public string? Observacion { get; set; }

    public bool RefacturacionSolicitada { get; set; }
    public DateTime? FechaSolicitudRefacturacion { get; set; }

    // Trazabilidad
    public DateTime? FechaValidacion { get; set; }
    public int? ValidadoPorUsuarioId { get; set; }
    public Usuario? ValidadoPor { get; set; }
}
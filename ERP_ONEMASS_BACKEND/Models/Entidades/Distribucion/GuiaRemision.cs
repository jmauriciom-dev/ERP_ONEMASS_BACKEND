using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Distribucion
{
    /// <summary>
    /// Guía de remisión electrónica (remitente) del traslado CEDI -> tienda.
    /// La aceptación de SUNAT está simulada hasta que exista la conexión real.
    /// </summary>
    [Table("GuiaRemision")]
    [Index(nameof(Serie), nameof(Numero), IsUnique = true)]
    [Index(nameof(PedidoReposicionId), IsUnique = true)]
    public class GuiaRemision : EntidadAuditable
    {
        [Key]
        public long Id { get; set; }

        [Required, StringLength(4)]
        public string Serie { get; set; } = "T001";

        [Required, StringLength(8)]
        public string Numero { get; set; } = string.Empty;          // 00000001

        public long PedidoReposicionId { get; set; }

        public DateOnly FechaEmision { get; set; }

        public DateOnly FechaInicioTraslado { get; set; }

        [Required, StringLength(100)]
        public string MotivoTraslado { get; set; } = string.Empty;

        [Required, StringLength(20)]
        public string ModalidadTransporte { get; set; } = "PRIVADO";

        [Required, StringLength(250)]
        public string PuntoPartida { get; set; } = string.Empty;

        [Required, StringLength(250)]
        public string PuntoLlegada { get; set; } = string.Empty;

        public int CantidadBultos { get; set; }

        [Precision(18, 2)]
        public decimal PesoBrutoTotalKg { get; set; }

        [Required, StringLength(30)]
        public string EstadoSunat { get; set; } = "ACEPTADA_SIMULADA";

        // Se completan al asignar el camión (SUNAT exige el vehículo en transporte privado).
        public int? VehiculoId { get; set; }

        [StringLength(10)]
        public string? Placa { get; set; }

        public int? ConductorId { get; set; }

        [StringLength(200)]
        public string? ConductorNombre { get; set; }

        [StringLength(30)]
        public string? ConductorLicencia { get; set; }

        public PedidoReposicion PedidoReposicion { get; set; } = null!;

        public Vehiculo? Vehiculo { get; set; }

        public Conductor? Conductor { get; set; }

        public ICollection<GuiaRemisionDetalle> Detalles { get; set; } = [];
    }
}

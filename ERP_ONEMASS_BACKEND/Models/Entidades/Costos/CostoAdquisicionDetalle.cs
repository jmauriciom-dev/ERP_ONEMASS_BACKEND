using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Costos
{
    public class CostoAdquisicionDetalle: Base.EntidadAuditable
    {
        [Key]
        public long CostoAdquisicionDetalleId { get; set; }

        public long CostoAdquisicionId { get; set; }

        public long ProductoId { get; set; }

        [Precision(18, 4)]
        public decimal Cantidad { get; set; }

        [Precision(18, 6)]
        public decimal PrecioNetoUnitario { get; set; }

        [Precision(18, 2)]
        public decimal CostoAdicionalAsignado { get; set; }

        [Precision(18, 6)]
        public decimal CostoUnitario { get; set; }

        [Precision(18, 2)]
        public decimal CostoTotalProducto { get; set; }

        public CostoAdquisicion CostoAdquisicion { get; set; } = null!;
    }
}

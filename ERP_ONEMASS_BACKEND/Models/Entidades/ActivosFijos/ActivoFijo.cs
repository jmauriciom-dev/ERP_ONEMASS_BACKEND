using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.ActivosFijos
{
    public class ActivoFijo : EntidadAuditable
    {
        [Key]
        public int Id { get; set; }

        [Required, MaxLength(30)]
        public string CodigoPatrimonial { get; set; } = string.Empty;

        [Required, MaxLength(150)]
        public string Nombre { get; set; } = string.Empty;

        [MaxLength(300)]
        public string Descripcion { get; set; } = string.Empty;

        [MaxLength(80)]
        public string Marca { get; set; } = string.Empty;

        [MaxLength(80)]
        public string Modelo { get; set; } = string.Empty;

        [MaxLength(80)]
        public string NumeroSerie { get; set; } = string.Empty;

        public int ClaseActivoId { get; set; }
        public ClaseActivo? ClaseActivo { get; set; }

        public long? OrdenCompraId { get; set; }
        public long? RecepcionId { get; set; }

        [MaxLength(50)]
        public string DocumentoOrigen { get; set; } = string.Empty;

        public int AlmacenId { get; set; }
        public Almacen? Almacen { get; set; }
        public int? CentroCostoId { get; set; }
        public CentroCosto? CentroCosto { get; set; }

        [MaxLength(150)]
        public string CustodioResponsable { get; set; } = string.Empty;

        [MaxLength(120)]
        public string AreaUbicacion { get; set; } = string.Empty;

        public DateTime FechaAdquisicion { get; set; } = DateTime.Now;
        public DateTime? FechaCapitalizacion { get; set; }
        public DateTime? FechaBaja { get; set; }

        [Precision(18, 2)]
        public decimal ValorAdquisicion { get; set; }

        [Precision(18, 2)]
        public decimal ValorResidual { get; set; } = 0m;

        [Precision(18, 2)]
        public decimal DepreciacionAcumulada { get; set; } = 0m;

        [Precision(18, 2)]
        public decimal ValorNetoLibros { get; set; }

        [Required, MaxLength(30)]
        public string Estado { get; set; } = "PENDIENTE_CAPITALIZAR";

        [MaxLength(300)]
        public string? MotivoBaja { get; set; }
        public bool Activo { get; set; } = true;
    }
}
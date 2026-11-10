using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Planeamiento
{
    /// <summary>
    /// Calendario analítico (variables de calendario del modelo).
    /// El Id es la fecha en formato AAAAMMDD (ej. 20261107), no es autoincremental.
    /// </summary>
    public class DimFecha
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.None)]
        public int Id { get; set; }

        [Column(TypeName = "date")]
        public DateTime Fecha { get; set; }

        public short Anio { get; set; }
        public byte Trimestre { get; set; }
        public byte Mes { get; set; }

        [Required]
        [MaxLength(12)]
        public string NombreMes { get; set; } = string.Empty;

        public byte SemanaIso { get; set; }

        /// <summary>1 = lunes ... 7 = domingo</summary>
        public byte DiaSemana { get; set; }

        public bool EsFinDeSemana { get; set; }
        public bool EsFeriado { get; set; }

        [MaxLength(60)]
        public string? NombreFeriado { get; set; }

        /// <summary>Día 15 o último día del mes (días de pago, típico en retail).</summary>
        public bool EsQuincena { get; set; }
    }
}

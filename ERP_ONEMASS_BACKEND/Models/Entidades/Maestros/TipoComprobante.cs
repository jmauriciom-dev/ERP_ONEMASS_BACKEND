using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Maestros
{
    public class TipoComprobante
    {
        [Key]
        [StringLength(10)]
        public string TipoComprobanteCodigo { get; set; } = string.Empty;

        [Required, StringLength(100)]
        public string Nombre { get; set; } = string.Empty;

        [StringLength(10)]
        public string? CodigoSunat { get; set; }

        public bool IncrementaDeuda { get; set; }

        public bool DisminuyeDeuda { get; set; }

        public bool RequiereSerie { get; set; } = true;

        public bool Habilitado { get; set; } = true;
    }
}

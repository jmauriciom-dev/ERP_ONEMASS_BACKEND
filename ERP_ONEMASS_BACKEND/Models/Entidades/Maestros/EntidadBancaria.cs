using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Maestros
{
    public class EntidadBancaria: Base.EntidadAuditable
    {
        [Key]
        public int EntidadBancariaId { get; set; }

        [Required, StringLength(10)]
        public string Codigo { get; set; } = string.Empty;

        [Required, StringLength(150)]
        public string Nombre { get; set; } = string.Empty;

        [StringLength(11)]
        public string? Ruc { get; set; }

        [StringLength(20)]
        public string? CodigoSbs { get; set; }

        public ICollection<CuentaBancaria> CuentasBancarias { get; set; }
            = [];
    }
}

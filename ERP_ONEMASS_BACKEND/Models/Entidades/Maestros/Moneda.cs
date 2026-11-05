using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Maestros
{
    public class Moneda
    {
        [Key, StringLength(3)]
        public string MonedaCodigo { get; set; } = string.Empty;

        [Required, StringLength(50)]
        public string Nombre { get; set; } = string.Empty;

        [Required, StringLength(5)]
        public string Simbolo { get; set; } = string.Empty;

        public bool EsMonedaBase { get; set; }

        public bool Habilitada { get; set; } = true;
    }
}

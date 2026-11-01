using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Entidades
{
    [Index(nameof(Sku), IsUnique = true)]
    public class Producto
    {
        [Key]
        public int IdProducto { get; set; }

        [StringLength(30,ErrorMessage ="El SKU no puede ser mayor de 50")]
        [Required(ErrorMessage = "El SKU es obligatorio")]
        public string Sku { get; set; }

        [Required(ErrorMessage = "El CodigoBarra del producto es obligatorio")]
        [StringLength(50, ErrorMessage = "El CodigoBarra no puede ser mayor de 50")]
        public string CodigoBarras { get; set; }

        [Required(ErrorMessage = "El Nombre del producto es obligatorio")]
        [StringLength(100, ErrorMessage = "El Nombre no puede ser mayor de 100")]
        public string Nombre { get; set; }


        [Required(ErrorMessage = "El Precio del producto es obligatorio")]
        [Range(0, double.MaxValue, ErrorMessage = "El Precio debe ser un valor positivo")]
        public Decimal Precio { get; set; }


    }
}

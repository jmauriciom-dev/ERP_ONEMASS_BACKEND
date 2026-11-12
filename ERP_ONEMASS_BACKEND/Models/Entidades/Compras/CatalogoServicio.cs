using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Compras;

[Table("CatalogoServicio")]
[Index(nameof(Codigo), IsUnique = true)]
public class CatalogoServicio : EntidadAuditable
{
    [Key] public int Id { get; set; }
    [Required, StringLength(30)] public string Codigo { get; set; } = string.Empty;
    [Required, StringLength(200)] public string Nombre { get; set; } = string.Empty;
    public bool Activo { get; set; } = true;
}

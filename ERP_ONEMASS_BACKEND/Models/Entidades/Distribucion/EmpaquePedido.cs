using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Distribucion
{
    /// <summary>Empaque y verificación del pedido (actividades Empaquetar pedido y Verificar pedido).</summary>
    [Table("EmpaquePedido")]
    [Index(nameof(PedidoReposicionId), IsUnique = true)]
    public class EmpaquePedido : EntidadAuditable
    {
        [Key]
        public long Id { get; set; }

        public long PedidoReposicionId { get; set; }

        [Required, StringLength(50)]
        public string TipoEmbalaje { get; set; } = string.Empty;

        public int CantidadBultos { get; set; }

        [Precision(18, 2)]
        public decimal PesoTotalKg { get; set; }

        public DateTime FechaEmpaque { get; set; }

        public bool Verificado { get; set; }

        public DateTime? FechaVerificacion { get; set; }

        public PedidoReposicion PedidoReposicion { get; set; } = null!;
    }
}

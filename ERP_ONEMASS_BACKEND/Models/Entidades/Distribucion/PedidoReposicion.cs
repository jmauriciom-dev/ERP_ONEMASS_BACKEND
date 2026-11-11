using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Logistica.Transporte;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Distribucion
{
    /// <summary>
    /// Pedido de reposición de una tienda al CEDI (PO.01 - Etapa 5).
    /// Las tiendas y el CEDI son filas de la tabla Almacen.
    /// </summary>
    [Table("PedidoReposicion")]
    [Index(nameof(Numero), IsUnique = true)]
    public class PedidoReposicion : EntidadAuditable
    {
        [Key]
        public long Id { get; set; }

        [Required, StringLength(30)]
        public string Numero { get; set; } = string.Empty;          // PR-2026-0001

        public int AlmacenOrigenId { get; set; }                    // CEDI

        public int AlmacenDestinoId { get; set; }                   // Tienda

        [Required, StringLength(10)]
        public string Prioridad { get; set; } = "NORMAL";

        public DateOnly FechaPedido { get; set; }

        [StringLength(500)]
        public string? Observacion { get; set; }

        [Required, StringLength(30)]
        public string Estado { get; set; } = "REGISTRADO";

        // Programación creada en el módulo de transporte (PA.07) al asignar el camión.
        public int? ProgramacionTransporteId { get; set; }

        public Almacen AlmacenOrigen { get; set; } = null!;

        public Almacen AlmacenDestino { get; set; } = null!;

        public ProgramacionTransporte? ProgramacionTransporte { get; set; }

        public ICollection<PedidoReposicionDetalle> Detalles { get; set; } = [];
    }
}

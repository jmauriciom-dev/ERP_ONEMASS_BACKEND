using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Planeamiento
{
    /// <summary>
    /// PE.01.04.02 - Orden de reposición programada: de COMPRA (a un proveedor)
    /// o de TRANSFERENCIA (entre almacenes). Es la instrucción aprobada;
    /// no es lo mismo que PedidoReposicion (solicitud operativa).
    /// </summary>
    public class OrdenReposicion : EntidadAuditable
    {
        [Key]
        public int Id { get; set; }

        public int PlanReabastecimientoId { get; set; }
        public PlanReabastecimiento? PlanReabastecimiento { get; set; }

        public TipoOrdenReposicion Tipo { get; set; }

        /// <summary>Solo para Tipo = Compra.</summary>
        public int? ProveedorId { get; set; }
        public Proveedor? Proveedor { get; set; }

        /// <summary>Solo para Tipo = Transferencia.</summary>
        public int? AlmacenOrigenId { get; set; }
        public Almacen? AlmacenOrigen { get; set; }

        public int AlmacenDestinoId { get; set; }
        public Almacen? AlmacenDestino { get; set; }

        public DateTime FechaEmisionProgramada { get; set; }
        public DateTime FechaEntregaEstimada { get; set; }

        public EstadoOrdenReposicion Estado { get; set; } = EstadoOrdenReposicion.Programada;

        /// <summary>
        /// Id de la OrdenCompra que PO.01 genera al recibir esta orden.
        /// Es solo un número por ahora: cuando Dylan termine OrdenCompra se
        /// convierte en llave foránea (regla: reutilizar, no duplicar).
        /// </summary>
        public long? OrdenCompraId { get; set; }

        public ICollection<OrdenReposicionDetalle> Detalles { get; set; } = new List<OrdenReposicionDetalle>();
    }
}

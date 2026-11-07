using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Inventario
{
    public class StockUbicacion : EntidadAuditable
    {
        [Key]
        public int Id { get; set; }

        public int ProductoId { get; set; }
        public Producto? Producto { get; set; }

        public int AlmacenId { get; set; }
        public Almacen? Almacen { get; set; }

        public int UbicacionAnaquelId { get; set; }
        public UbicacionAnaquel? UbicacionAnaquel { get; set; }

        public int? LoteId { get; set; }
        public Lote? Lote { get; set; }

        public int CantidadFisica { get; set; }

        public int CantidadReservada { get; set; }

        public int CantidadCuarentena { get; set; }

        public int CantidadDisponible { get; set; }
    }
}

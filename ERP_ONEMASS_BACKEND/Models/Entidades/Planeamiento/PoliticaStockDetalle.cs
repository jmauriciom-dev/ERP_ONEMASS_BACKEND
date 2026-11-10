using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Planeamiento
{
    /// <summary>
    /// PE.01.03.02 - Stock de seguridad, mínimo y máximo por SKU y almacén,
    /// con las variables que se usaron para calcularlos.
    /// </summary>
    public class PoliticaStockDetalle : EntidadAuditable
    {
        [Key]
        public long Id { get; set; }

        public int PoliticaStockId { get; set; }
        public PoliticaStock? PoliticaStock { get; set; }

        public int ProductoId { get; set; }
        public Producto? Producto { get; set; }

        public int AlmacenId { get; set; }
        public Almacen? Almacen { get; set; }

        public ClaseAbc ClaseAbc { get; set; }

        // Variables del cálculo
        [Column(TypeName = "decimal(5,2)")] public decimal NivelServicioPct { get; set; }
        [Column(TypeName = "decimal(6,4)")] public decimal ValorZ { get; set; }
        [Column(TypeName = "decimal(18,4)")] public decimal DemandaMediaDiaria { get; set; }
        [Column(TypeName = "decimal(18,4)")] public decimal DesviacionDemandaDiaria { get; set; }
        [Column(TypeName = "decimal(6,2)")] public decimal LeadTimeDias { get; set; }
        [Column(TypeName = "decimal(6,2)")] public decimal DesviacionLeadTimeDias { get; set; }

        // Resultado (unidades enteras, igual que Producto.StockMinimo)
        public int StockSeguridad { get; set; }
        public int StockMinimo { get; set; }
        public int StockMaximo { get; set; }

        /// <summary>Se calcula en la base: demanda diaria x lead time + stock de seguridad.</summary>
        public int PuntoReorden { get; private set; }
    }
}

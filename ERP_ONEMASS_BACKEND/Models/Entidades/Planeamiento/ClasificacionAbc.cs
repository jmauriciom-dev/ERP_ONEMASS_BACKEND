using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Planeamiento
{
    /// <summary>
    /// PE.01.03.01 - Clase A/B/C y rotación de cada SKU en un ciclo.
    /// No se mezcla con Producto: Producto es el maestro; esto es un
    /// resultado analítico por ciclo.
    /// </summary>
    public class ClasificacionAbc : EntidadAuditable
    {
        [Key]
        public int Id { get; set; }

        public int CicloPlaneamientoId { get; set; }
        public CicloPlaneamiento? CicloPlaneamiento { get; set; }

        public int ProductoId { get; set; }
        public Producto? Producto { get; set; }

        // Parámetros usados (para poder reproducir el resultado)
        public CriterioClasificacionAbc Criterio { get; set; } = CriterioClasificacionAbc.ValorVentas;
        public byte MesesAnalisis { get; set; } = 12;

        [Column(TypeName = "decimal(5,2)")] public decimal UmbralA { get; set; } = 80m;
        [Column(TypeName = "decimal(5,2)")] public decimal UmbralB { get; set; } = 95m;

        // Resultado
        [Column(TypeName = "decimal(18,2)")] public decimal ValorBase { get; set; }
        [Column(TypeName = "decimal(7,4)")] public decimal ParticipacionPct { get; set; }
        [Column(TypeName = "decimal(7,4)")] public decimal ParticipacionAcumuladaPct { get; set; }

        public ClaseAbc Clase { get; set; }

        /// <summary>Veces que rota el inventario en el periodo.</summary>
        [Column(TypeName = "decimal(10,4)")] public decimal Rotacion { get; set; }

        [Column(TypeName = "decimal(10,2)")] public decimal DiasInventario { get; set; }

        public bool EsBajaRotacion { get; set; }

        /// <summary>"Clasificación ABC vigente": la que usan las políticas de stock.</summary>
        public bool Vigente { get; set; }
    }
}

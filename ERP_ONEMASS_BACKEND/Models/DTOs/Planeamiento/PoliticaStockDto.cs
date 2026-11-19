using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Planeamiento
{
    // PE.01.03.02 - Parámetros para elaborar una política de stock
    public class GenerarPoliticaStockDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "El ciclo es obligatorio.")]
        public int CicloPlaneamientoId { get; set; }

        // Nivel de servicio objetivo por clase ABC (%)
        [Range(50, 99.99, ErrorMessage = "El nivel de servicio de la clase A debe estar entre 50 y 99.99.")]
        public decimal NivelServicioA { get; set; } = 98m;

        [Range(50, 99.99, ErrorMessage = "El nivel de servicio de la clase B debe estar entre 50 y 99.99.")]
        public decimal NivelServicioB { get; set; } = 95m;

        [Range(50, 99.99, ErrorMessage = "El nivel de servicio de la clase C debe estar entre 50 y 99.99.")]
        public decimal NivelServicioC { get; set; } = 90m;

        // Días de historia de ventas para medir la variabilidad de la demanda
        [Range(7, 365, ErrorMessage = "Los días de histórico deben estar entre 7 y 365.")]
        public int DiasHistoricoDemanda { get; set; } = 90;

        // Días de demanda que se suman al mínimo para obtener el máximo
        [Range(1, 180, ErrorMessage = "Los días de cobertura deben estar entre 1 y 180.")]
        public int DiasCoberturaReposicion { get; set; } = 14;

        // Se usan cuando el SKU no tiene plazo de entrega en las listas de precios de proveedor
        [Range(0.5, 120, ErrorMessage = "El lead time por defecto debe estar entre 0.5 y 120 días.")]
        public decimal LeadTimeDefectoDias { get; set; } = 7m;

        [Range(0, 30, ErrorMessage = "La desviación del lead time debe estar entre 0 y 30 días.")]
        public decimal DesviacionLeadTimeDefectoDias { get; set; } = 1m;
    }

    // Aprobación o devolución de la política por la Jefatura
    public class DecisionPoliticaStockDto
    {
        [StringLength(500, ErrorMessage = "El comentario debe tener como máximo 500 caracteres.")]
        public string? Comentario { get; set; }
    }

    public record PoliticaStockDto
    (
        int Id,
        int CicloPlaneamientoId,
        string CicloCodigo,
        int ModeloDemandaId,
        string ModeloVersion,
        int Version,
        short EstadoId,
        string Estado,
        int ElaboradaPorUsuarioId,
        string ElaboradaPorNombre,
        int? AprobadaPorUsuarioId,
        string? AprobadaPorNombre,
        DateTime? FechaAprobacion,
        string? ComentarioAprobacion,
        DateTime? VigenteDesde,
        DateTime? VigenteHasta,
        int TotalDetalles,
        DateTime FechaCreacion
    );

    public record PoliticaStockDetalleDto
    (
        long Id,
        string ProductoSku,
        string Producto,
        string Almacen,
        short ClaseId,
        string Clase,
        decimal NivelServicioPct,
        decimal ValorZ,
        decimal DemandaMediaDiaria,
        decimal DesviacionDemandaDiaria,
        decimal LeadTimeDias,
        decimal DesviacionLeadTimeDias,
        int StockSeguridad,
        int StockMinimo,
        int StockMaximo,
        int PuntoReorden
    );
}
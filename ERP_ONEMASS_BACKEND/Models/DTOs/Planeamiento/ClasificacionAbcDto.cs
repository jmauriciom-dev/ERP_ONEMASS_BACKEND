using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Planeamiento
{
    // PE.01.03.01 - Parámetros para generar la clasificación ABC de un ciclo
    public class GenerarClasificacionAbcDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "El ciclo es obligatorio.")]
        public int CicloPlaneamientoId { get; set; }

        // 1 = Valor de ventas, 3 = Volumen (2 = Margen aún no disponible)
        public short CriterioId { get; set; } = 1;

        [Range(1, 36, ErrorMessage = "Los meses de análisis deben estar entre 1 y 36.")]
        public byte MesesAnalisis { get; set; } = 12;

        [Range(0.01, 100, ErrorMessage = "El umbral A debe estar entre 0.01 y 100.")]
        public decimal UmbralA { get; set; } = 80m;

        [Range(0.01, 100, ErrorMessage = "El umbral B debe estar entre 0.01 y 100.")]
        public decimal UmbralB { get; set; } = 95m;

        // Un SKU con más días de inventario que este valor se marca como baja rotación
        [Range(1, 3650, ErrorMessage = "Los días de baja rotación deben estar entre 1 y 3650.")]
        public int DiasBajaRotacion { get; set; } = 90;
    }

    public record ClasificacionAbcDto
    (
        int Id,
        int ProductoId,
        string ProductoSku,
        string Producto,
        string Categoria,
        decimal ValorBase,
        decimal ParticipacionPct,
        decimal ParticipacionAcumuladaPct,
        short ClaseId,
        string Clase,
        decimal Rotacion,
        decimal DiasInventario,
        bool EsBajaRotacion,
        bool Vigente
    );

    public record ClasificacionAbcResumenDto
    (
        int TotalSku,
        int ClaseA,
        int ClaseB,
        int ClaseC,
        int BajaRotacion,
        decimal ValorTotal,
        short CriterioId,
        string Criterio,
        int MesesAnalisis,
        decimal UmbralA,
        decimal UmbralB,
        DateTime? FechaGeneracion,
        bool Vigente
    );

    public record CriterioAbcOpcionDto
    (
        short Id,
        string Nombre
    );
}
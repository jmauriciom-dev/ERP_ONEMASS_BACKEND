using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Planeamiento
{
    // PE.01.04.01 - Parámetros para calcular las necesidades netas de un ciclo
    public class CalcularNecesidadesDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "El ciclo es obligatorio.")]
        public int CicloPlaneamientoId { get; set; }

        // Días de demanda que debe cubrir el cálculo
        [Range(1, 90, ErrorMessage = "El horizonte debe estar entre 1 y 90 días.")]
        public short HorizonteDias { get; set; } = 14;

        // Suma al tránsito las órdenes de compra emitidas que aún no se reciben
        public bool IncluirOrdenesCompra { get; set; } = true;
    }

    public record NecesidadReposicionDto
    (
        long Id,
        int ProductoId,
        string ProductoSku,
        string Producto,
        int AlmacenId,
        string Almacen,
        short ClaseId,
        string Clase,
        short HorizonteDias,
        decimal DemandaHorizonte,
        decimal StockDisponible,
        decimal StockEnTransito,
        int StockMinimo,
        decimal StockProyectado,
        decimal NecesidadNeta,
        bool RequiereReposicion
    );

    public record NecesidadReposicionResumenDto
    (
        int TotalFilas,
        int RequierenReposicion,
        decimal NecesidadNetaTotal,
        short HorizonteDias,
        int PoliticaStockId,
        int PoliticaVersion,
        DateTime? FechaCalculo
    );

    // Opciones del filtro por almacén
    public record AlmacenNecesidadDto
    (
        int Id,
        string Nombre
    );
}
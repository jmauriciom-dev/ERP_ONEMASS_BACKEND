namespace ERP_ONEMASS_BACKEND.Models.DTOs.Planeamiento
{
    // FeatureDemanda (solo lectura): una fila por día, almacén y SKU.
    public record FeatureDemandaDto
    (
        long Id,
        DateTime Fecha,
        string Almacen,
        string ProductoSku,
        string Producto,
        decimal UnidadesVendidas,
        decimal? Rezago1,
        decimal? Rezago7,
        decimal? Rezago14,
        decimal? Rezago28,
        decimal? MediaMovil7,
        decimal? MediaMovil28,
        byte DiaSemana,
        byte Mes,
        bool EsFeriado,
        bool EsFinDeSemana,
        bool EsQuincena,
        bool EnPromocion,
        decimal DescuentoPct,
        decimal PrecioUnitario,
        decimal StockInicial
    );

    // Indicadores de calidad de las variables de un dataset.
    public record FeatureDemandaResumenDto
    (
        int TotalFilas,
        int ProductosDistintos,
        int AlmacenesDistintos,
        DateTime? FechaDesde,
        DateTime? FechaHasta,
        int FilasSinRezago28,
        int FilasEnPromocion,
        int FilasFeriado
    );
}

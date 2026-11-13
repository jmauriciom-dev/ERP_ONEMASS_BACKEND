namespace ERP_ONEMASS_BACKEND.Models.DTOs.Planeamiento
{
    // Resultado paginado genérico.
    public record PaginaResultadoDto<T>
    (
        List<T> Items,
        int Total,
        int Pagina,
        int TamanoPagina
    );

    // FactVentaDiaria (solo lectura)
    public record FactVentaDiariaDto
    (
        long Id,
        DateTime Fecha,
        string Almacen,
        string ProductoSku,
        string Producto,
        decimal UnidadesVendidas,
        decimal VentaNeta,
        decimal DescuentoPromedioPct,
        bool TienePromocion
    );

    // FactStockDiario (solo lectura)
    public record FactStockDiarioDto
    (
        long Id,
        DateTime Fecha,
        string Almacen,
        string ProductoSku,
        string Producto,
        decimal StockCierre,
        decimal UnidadesEntrada,
        decimal UnidadesSalida,
        bool HuboQuiebre
    );

    // DimFecha (solo lectura)
    public record DimFechaDto
    (
        int Id,
        DateTime Fecha,
        short Anio,
        byte Trimestre,
        byte Mes,
        string NombreMes,
        byte SemanaIso,
        byte DiaSemana,
        bool EsFinDeSemana,
        bool EsFeriado,
        string? NombreFeriado,
        bool EsQuincena
    );

    // Opciones del alcance de SKU (categorías de producto)
    public record CategoriaAlcanceDto
    (
        int Id,
        string Codigo,
        string Nombre
    );
}

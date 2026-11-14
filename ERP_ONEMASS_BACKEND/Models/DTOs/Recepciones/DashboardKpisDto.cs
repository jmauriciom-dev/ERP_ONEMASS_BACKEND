namespace ERP_ONEMASS_BACKEND.Models.DTOs.Recepciones;

public class DashboardKpisDto
{
    public int ProductosRegistrados { get; set; }
    public decimal StockDisponibleTotal { get; set; }
    public int RecepcionesPendientes { get; set; }
    public int AlertasStockCritico { get; set; }
    public List<MovimientoSemanalDto> MovimientosSemanales { get; set; } = new();
}

public class MovimientoSemanalDto
{
    public string Dia { get; set; } = string.Empty; // Lun, Mar, Mié...
    public decimal Entradas { get; set; }
    public decimal Salidas { get; set; }
}
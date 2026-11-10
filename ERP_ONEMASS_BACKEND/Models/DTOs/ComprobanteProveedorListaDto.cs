namespace ERP_ONEMASS_BACKEND.Models.DTOs.CuentasPorPagar
{
    public record ComprobanteProveedorListaDto(
        long ComprobanteProveedorId,
        int ProveedorId,
        string ProveedorRuc,
        string ProveedorNombre,
        string TipoComprobanteCodigo,
        string TipoComprobanteNombre,
        string Serie,
        string Numero,
        DateOnly FechaEmision,
        DateTime FechaRecepcionDocumento,
        string MonedaCodigo,
        decimal Subtotal,
        decimal Impuesto,
        decimal ImporteTotal,
        long? OrdenCompraId,
        long? RecepcionId,
        bool Habilitado
    );
}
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
        bool Habilitado,
        string CanalOrigen = "XML",
        bool EsDocumentoSimulado = false,
        int? SucursalId = null,
        decimal TipoCambio = 1m
    );
}
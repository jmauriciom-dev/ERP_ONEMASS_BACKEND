namespace ERP_ONEMASS_BACKEND.Models.DTOs.CuentasPorPagar
{
    public record CuentaPorPagarListaDto(
        long CuentaPorPagarId,
        string Codigo,
        int ProveedorId,
        string ProveedorNombre,
        string ProveedorRuc,
        long ComprobanteProveedorId,
        string Comprobante,
        DateOnly FechaRegistro,
        DateOnly FechaVencimiento,
        string MonedaCodigo,
        decimal ImporteOriginal,
        decimal SaldoPendiente,
        int CantidadCuotas,
        string Estado,
        bool Bloqueada
    );

    public record CuentaPorPagarDetalleDto(
        long CuentaPorPagarId,
        string Codigo,
        DateOnly FechaRegistro,
        DateOnly FechaVencimiento,
        string MonedaCodigo,
        decimal TipoCambio,
        decimal ImporteOriginal,
        decimal ImporteMonedaBase,
        decimal SaldoPendiente,
        string Estado,
        bool Bloqueada,
        string? MotivoBloqueo,
        ProveedorCuentaPorPagarDto Proveedor,
        ComprobanteCuentaPorPagarDto Comprobante,
        CondicionPagoCuentaPorPagarDto? CondicionPago,
        IReadOnlyList<CuotaCuentaPorPagarDto> Cuotas,
        IReadOnlyList<MovimientoCuentaPorPagarDto> Movimientos
    );

    public record ProveedorCuentaPorPagarDto(
        int ProveedorId,
        string Ruc,
        string Nombre
    );

    public record ComprobanteCuentaPorPagarDto(
        long ComprobanteProveedorId,
        string TipoCodigo,
        string Serie,
        string Numero,
        DateOnly FechaEmision,
        decimal ImporteTotal,
        long? OrdenCompraId,
        long? RecepcionId
    );

    public record CondicionPagoCuentaPorPagarDto(
        string Codigo,
        string Nombre,
        short DiasCredito,
        short CantidadCuotas
    );

    public record CuotaCuentaPorPagarDto(
        long CuotaCuentaPorPagarId,
        short NumeroCuota,
        DateOnly FechaVencimiento,
        decimal ImporteCuota,
        decimal SaldoCuota
    );

    public record MovimientoCuentaPorPagarDto(
        long MovimientoCuentaPorPagarId,
        DateTimeOffset FechaMovimiento,
        string TipoMovimiento,
        string? DocumentoReferencia,
        string? Descripcion,
        decimal Importe,
        decimal SaldoAnterior,
        decimal SaldoPosterior
    );
}

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Compras
{
    public record OrdenCompraListaDto(
        long OrdenCompraId,
        string Numero,
        int ProveedorId,
        string ProveedorRazonSocial,
        string MonedaCodigo,
        DateOnly FechaEmision,
        DateOnly? FechaEntregaEsperada,
        decimal ImporteTotal,
        string Estado,
        int CantidadItems,
        string TipoCompra
    )
    {
        public int? SucursalId { get; init; }
    }

    public record OrdenCompraDetalleDto(
        long OrdenCompraDetalleId,
        int NumeroLinea,
        int? ProductoId,
        string ProductoSku,
        string ProductoNombre,
        decimal CantidadOrdenada,
        decimal CantidadRecibida,
        decimal PrecioUnitario,
        decimal PorcentajeDescuento,
        decimal PorcentajeImpuesto,
        decimal Subtotal,
        decimal ImporteImpuesto,
        decimal ImporteTotal,
        string Estado
    );

    public record OrdenCompraDto(
        long OrdenCompraId,
        string Numero,
        int ProveedorId,
        string ProveedorRazonSocial,
        string ProveedorRuc,
        string? ProveedorDireccion,
        int CondicionPagoId,
        string MonedaCodigo,
        decimal TipoCambio,
        DateOnly FechaEmision,
        DateOnly? FechaEntregaEsperada,
        int? CentroCostoId,
        string? Observacion,
        decimal Subtotal,
        decimal DescuentoTotal,
        decimal ImpuestoTotal,
        decimal ImporteTotal,
        string Estado,
        DateTime? FechaEnvioProveedor,
        DateTime? FechaCierre,
        string? MotivoAnulacion,
        List<OrdenCompraDetalleDto> Detalles
    )
    {
        public string TipoCompra { get; init; } = "MATERIAL";
        public long? SolicitudCotizacionId { get; init; }
        public DateTime? FechaConformidadServicio { get; init; }
        public string? ObservacionConformidadServicio { get; init; }
        public string? SolicitudCotizacionNumero { get; init; }
        public List<string> SolicitudesPedido { get; init; } = [];
        public int? SucursalId { get; init; }
    }
}
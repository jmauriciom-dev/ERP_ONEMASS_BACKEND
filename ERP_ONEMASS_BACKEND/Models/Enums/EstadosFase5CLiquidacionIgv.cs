namespace ERP_ONEMASS_BACKEND.Models.Enums;

public static class LiquidacionIgvConstantes
{
    public const string EstadoGenerada = "GENERADA";
    public const string EstadoCerrada = "CERRADA";
    public const string EstadoReabierta = "REABIERTA";
    public const string EstadoContabilizada = "CONTABILIZADA";
    public const string EstadoRevertida = "REVERTIDA";

    public const string OrigenVenta = "VENTA";
    public const string OrigenCompra = "COMPRA";
    public const string OrigenNotaCreditoVenta = "NOTA_CREDITO_VENTA";
    public const string OrigenNotaDebitoVenta = "NOTA_DEBITO_VENTA";
    public const string OrigenNotaCreditoCompra = "NOTA_CREDITO_COMPRA";
    public const string OrigenNotaDebitoCompra = "NOTA_DEBITO_COMPRA";

    public const string ObsComprobanteSinContabilizar = "COMPROBANTE_SIN_CONTABILIZAR";
    public const string ObsNotaSinContabilizar = "NOTA_SIN_CONTABILIZAR";
    public const string ObsTipoCambioFaltante = "TIPO_CAMBIO_FALTANTE";
    public const string ObsDiferenciaBaseIgv = "DIFERENCIA_BASE_IGV";
    public const string ObsNotaSinReferencia = "NOTA_SIN_REFERENCIA";
    public const string ObsPeriodoCerrado = "PERIODO_CERRADO";
    public const string ObsSinParametrizacion = "SIN_PARAMETRIZACION_IGV";
    public const string ObsDiferenciaContabilidad = "DIFERENCIA_CONTABILIDAD";
}

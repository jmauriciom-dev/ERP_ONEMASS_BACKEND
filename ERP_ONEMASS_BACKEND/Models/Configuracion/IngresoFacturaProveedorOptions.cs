namespace ERP_ONEMASS_BACKEND.Models.Configuracion;

public sealed class IngresoFacturaProveedorOptions
{
    public long TamanoMaximoXmlBytes { get; set; } = 5L * 1024L * 1024L;

    public long TamanoMaximoCdrBytes { get; set; } = 5L * 1024L * 1024L;

    public int MinutosExpiracionSimulacion { get; set; } = 30;
}

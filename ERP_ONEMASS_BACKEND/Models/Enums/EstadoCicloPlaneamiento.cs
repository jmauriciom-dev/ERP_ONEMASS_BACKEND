namespace ERP_ONEMASS_BACKEND.Models.Enums
{
    public enum EstadoCicloPlaneamiento : short
    {
        Iniciado = 1,
        PreparacionDatos = 2,
        Modelado = 3,
        PoliticasStock = 4,
        Reabastecimiento = 5,
        EnviadoAPO01 = 6,
        DevueltoParaAjuste = 7,
        Cerrado = 8
    }
}

namespace ERP_ONEMASS_BACKEND.Models.Enums
{
    public enum TipoMovimientoCuentaPorPagar: short
    {
        RegistroInicial = 1,
        PagoParcial = 2,
        PagoTotal = 3,
        NotaCredito = 4,
        NotaDebito = 5,
        AjustePositivo = 6,
        AjusteNegativo = 7,
        Anulacion = 8,
        ReversionNota = 9,
        Detraccion = 10,
        ReversionDetraccion = 11
    }
}

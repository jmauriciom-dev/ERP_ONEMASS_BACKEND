namespace ERP_ONEMASS_BACKEND.Servicios.Ventas;

public enum TipoErrorFase2
{
    DatosInvalidos,
    NoEncontrado,
    NoAutorizado,
    Conflicto,
    NoProcesable
}

public sealed class Fase2OperacionException : Exception
{
    public TipoErrorFase2 Tipo { get; }

    public Fase2OperacionException(TipoErrorFase2 tipo, string mensaje)
        : base(mensaje)
    {
        Tipo = tipo;
    }
}

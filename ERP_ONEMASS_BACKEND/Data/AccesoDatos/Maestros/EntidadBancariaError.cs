namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros;

public enum TipoErrorEntidadBancaria
{
    DatosInvalidos,
    NoEncontrado,
    Incompatible,
    Conflicto
}

public sealed class EntidadBancariaError : Exception
{
    public EntidadBancariaError(TipoErrorEntidadBancaria tipo, string message) : base(message)
    {
        Tipo = tipo;
    }

    public TipoErrorEntidadBancaria Tipo { get; }
}

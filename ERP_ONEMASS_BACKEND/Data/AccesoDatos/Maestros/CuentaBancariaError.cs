namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros;

public enum TipoErrorCuentaBancaria
{
    DatosInvalidos,
    NoEncontrado,
    Inactivo,
    Conflicto
}

public sealed class CuentaBancariaError : Exception
{
    public CuentaBancariaError(TipoErrorCuentaBancaria tipo, string message) : base(message)
    {
        Tipo = tipo;
    }

    public TipoErrorCuentaBancaria Tipo { get; }
}

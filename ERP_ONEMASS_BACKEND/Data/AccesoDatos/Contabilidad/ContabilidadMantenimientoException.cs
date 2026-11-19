namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;

public enum TipoErrorContabilidadMantenimiento
{
    DatosInvalidos,
    NoEncontrado,
    Conflicto,
    Incompatible,
    Inactivo
}

public sealed class ContabilidadMantenimientoException : Exception
{
    public ContabilidadMantenimientoException(TipoErrorContabilidadMantenimiento tipo, string mensaje)
        : base(mensaje) => Tipo = tipo;

    public TipoErrorContabilidadMantenimiento Tipo { get; }
}

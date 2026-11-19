namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;

internal static class RowVersionContabilidad
{
    public static byte[] Decodificar(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            throw new ContabilidadMantenimientoException(
                TipoErrorContabilidadMantenimiento.DatosInvalidos,
                "RowVersion es obligatoria y debe estar codificada en Base64.");
        }

        try
        {
            var bytes = Convert.FromBase64String(valor);
            if (bytes.Length != 8) throw new FormatException();
            return bytes;
        }
        catch (FormatException)
        {
            throw new ContabilidadMantenimientoException(
                TipoErrorContabilidadMantenimiento.DatosInvalidos,
                "RowVersion debe contener un valor Base64 válido de 8 bytes.");
        }
    }

    public static void Validar(byte[] actual, byte[] solicitada, string mensaje)
    {
        if (!actual.AsSpan().SequenceEqual(solicitada))
        {
            throw new ContabilidadMantenimientoException(
                TipoErrorContabilidadMantenimiento.Conflicto,
                mensaje);
        }
    }
}

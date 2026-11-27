namespace ERP_ONEMASS_BACKEND.Models.Enums;

public enum EstadoVenta : byte
{
    Registrada = 1,
    Confirmada = 2,
    Anulada = 3
}

public enum EstadoComprobanteVenta : byte
{
    Emitido = 1,
    Anulado = 2
}

public enum EstadoCuentaPorCobrar : byte
{
    Pendiente = 1,
    ParcialmenteCobrada = 2,
    Cobrada = 3,
    Bloqueada = 4,
    Anulada = 5
}

public enum EstadoCuotaCuentaPorCobrar : byte
{
    Pendiente = 1,
    ParcialmenteCobrada = 2,
    Cobrada = 3,
    Anulada = 4
}

public enum TipoMovimientoCuentaPorCobrar : byte
{
    RegistroInicial = 1,
    AplicacionCobranza = 2,
    ReversionCobranza = 3,
    Bloqueo = 4,
    Desbloqueo = 5,
    Anulacion = 6,
    NotaCredito = 7,
    NotaDebito = 8,
    ReversionNota = 9,
    Detraccion = 10,
    ReversionDetraccion = 11
}

public enum EstadoCobranzaCliente : byte
{
    Registrada = 1,
    Confirmada = 2,
    Aplicada = 3,
    Rechazada = 4,
    Revertida = 5
}

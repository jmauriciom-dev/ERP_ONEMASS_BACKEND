namespace ERP_ONEMASS_BACKEND.Models.Enums;

public enum EstadoIngresoTesoreria : byte
{
    Borrador = 1,
    Registrado = 2,
    Confirmado = 3,
    Contabilizado = 4,
    Anulado = 5
}

public enum EstadoSolicitudEgreso : byte
{
    Borrador = 1,
    EnAprobacion = 2,
    Aprobada = 3,
    Observada = 4,
    Rechazada = 5,
    Programada = 6,
    Ejecutada = 7,
    Rendida = 8,
    Anulada = 9
}

public enum DecisionAprobacionEgreso : byte
{
    Pendiente = 1,
    Aprobada = 2,
    Observada = 3,
    Rechazada = 4
}

public enum EstadoEgresoTesoreria : byte
{
    Registrado = 1,
    Ejecutado = 2,
    Contabilizado = 3,
    Anulado = 4
}

public enum EstadoCaja : byte
{
    Activa = 1,
    Inactiva = 2,
    Bloqueada = 3
}

public enum EstadoCajaSesion : byte
{
    Abierta = 1,
    EnCierre = 2,
    Cerrada = 3,
    Observada = 4
}

public enum TipoMovimientoCaja : byte
{
    Apertura = 1,
    Ingreso = 2,
    Egreso = 3,
    Transferencia = 4,
    Reposicion = 5,
    Rendicion = 6,
    AjusteAutorizado = 7,
    Cierre = 8
}

public enum EstadoArqueoCaja : byte
{
    Registrado = 1,
    Conforme = 2,
    Observado = 3,
    Aprobado = 4
}

public enum EstadoFondoFijo : byte
{
    Creado = 1,
    Aprobado = 2,
    Entregado = 3,
    Activo = 4,
    Cerrado = 5,
    Bloqueado = 6
}

public enum EstadoEntregaFondoFijo : byte
{
    Registrada = 1,
    Entregada = 2,
    Rendida = 3,
    Anulada = 4
}

public enum EstadoRendicionFondoFijo : byte
{
    Registrada = 1,
    Aprobada = 2,
    Observada = 3,
    Rechazada = 4,
    Contabilizada = 5,
    Repuesta = 6
}

public enum EstadoReposicionFondoFijo : byte
{
    Registrada = 1,
    Ejecutada = 2,
    Contabilizada = 3,
    Anulada = 4
}

public enum TipoMovimientoBancario : byte
{
    Deposito = 1,
    Retiro = 2,
    TransferenciaEntrada = 3,
    TransferenciaSalida = 4,
    Comision = 5,
    Interes = 6,
    Cargo = 7,
    Abono = 8,
    Pago = 9,
    Cobranza = 10
}

public enum EstadoMovimientoBancario : byte
{
    Registrado = 1,
    Confirmado = 2,
    Contabilizado = 3,
    Anulado = 4
}

public enum EstadoTransferenciaBancaria : byte
{
    Registrada = 1,
    Autorizada = 2,
    Ejecutada = 3,
    Rechazada = 4,
    Anulada = 5
}

public enum EstadoComisionBancaria : byte
{
    Registrada = 1,
    Confirmada = 2,
    Contabilizada = 3,
    Anulada = 4
}

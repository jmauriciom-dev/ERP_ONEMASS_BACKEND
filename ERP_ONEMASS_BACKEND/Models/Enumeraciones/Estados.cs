namespace ERP_ONEMASS_BACKEND.Models.Enumeraciones;

public enum EstadoGuia { Pendiente, Valida, NoValida }
public enum EstadoRecepcion { EnProceso, Conforme, Observada, Rechazada, Anulada }
public enum EstadoConteo { Pendiente, Conforme, Faltante, Sobrante }
public enum ResultadoLote { Pendiente, Aprobado, Observado, Rechazado }
public enum ResultadoComprobante { Pendiente, Conforme, Observado, Rechazado }
public enum TipoDiscrepancia { Faltante, Sobrante, Vencido, Danado, GuiaNoValida, ExcesoSobreOC, Otro }
public enum EstadoOrdenCompra { Emitida, RecibidaParcial, Recibida, SinIngreso }
public enum OrigenDiscrepancia { Sistema, Manual }
public enum EstadoDiscrepancia { Abierta, EnReclamo, Resuelta, Cerrada }
public enum AccionDiscrepancia { Pendiente, AceptarConAjuste, Devolver, NotaCredito, Refacturar, SinAccion }
public enum EstadoOrdenIngreso { Emitida, Atendida, Anulada }
public enum TipoEvidencia { Foto, Documento, Video, Otro }
public enum ModalidadActividad { Manual, Semiautomatica, Automatica }
public enum ResultadoActividad { Completada, ConObservaciones, Rechazada }
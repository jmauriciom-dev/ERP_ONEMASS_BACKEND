# Contrato API de finanzas

Contrato del backend en `https://{host}`. Todos los endpoints requieren un JWT; los identificadores de actor se derivan de `ClaimTypes.NameIdentifier`. `ACCESO_GENERAL_PRUEBAS` solo se habilita en Development/Testing.

## Roles y alcance

| Área/operación | Rol permitido | Alcance |
|---|---|---|
| Comprobantes: validar y generar CxP | `ANALISTA_CXP` | `ComprobanteProveedor -> Recepcion -> SucursalId`; la sucursal debe permitir operar. |
| Lectura de comprobantes, CxP y programación | `ANALISTA_CXP`, `PROGRAMADOR_PAGOS`, `AUTORIZADOR_PAGOS`, `EJECUTOR_TESORERIA`, `CONTADOR`, `AUDITOR`, `GERENCIA` | La consulta oculta registros fuera del alcance de lectura. |
| Crear programación y enviar a autorización | `PROGRAMADOR_PAGOS` | Todas las cuotas deben pertenecer a una única sucursal operable. Se rechazan programaciones multisucursal. |
| Decidir autorización asignada | `AUTORIZADOR_PAGOS` | El usuario JWT debe coincidir con `UsuarioAutorizadorId`; el creador no puede autorizar. |
| Generar/ejecutar orden y aplicar pago | `EJECUTOR_TESORERIA` | Sucursal de las cuentas asociadas; el autorizador asignado no puede ejecutar esa orden. |
| Generar y contabilizar asiento; mantener periodo y parametrización | `CONTADOR` | Se impide que el ejecutor del pago contabilice su asiento. |
| Mantener cuentas bancarias/entidades bancarias | `GESTOR_MAESTROS` | No incluye `ADMIN_ERP` por defecto. |
| Mantener cuentas contables | `CONTADOR`, `GESTOR_MAESTROS` | RowVersion obligatoria para edición y cambio de estado. |
| Lectura de maestros contables | `CONTADOR`, `GESTOR_MAESTROS`, `AUDITOR`, `GERENCIA` y roles financieros definidos por ruta | Solo lectura para `AUDITOR` y `GERENCIA`. |

`AUDITOR` y `GERENCIA` no tienen permisos de escritura. `ADMIN_ERP` no concede facultades financieras. Los endpoints no aceptan `SucursalId` para escoger el alcance.

## Comprobantes y cuentas por pagar

| Método y endpoint | Rol | Request / respuesta |
|---|---|---|
| `GET /api/comprobantes-proveedor` | Lectura financiera / auditoría / gerencia | `ComprobanteProveedorListaDto[]`. Filtrado territorial. |
| `GET /api/comprobantes-proveedor/{id}` | Lectura financiera / auditoría / gerencia | `ComprobanteProveedorListaDto`; devuelve 404 si no existe o está fuera de alcance. |
| `POST /api/comprobantes-proveedor/{id}/validar` | `ANALISTA_CXP` | Sin body. Respuesta de validación documental y de tres vías. |
| `GET /api/comprobantes-proveedor/{id}/validacion` | Lectura financiera / auditoría / gerencia | Resultado de validación; 404 fuera de alcance. |
| `POST /api/comprobantes-proveedor/{id}/generar-cuenta-por-pagar` | `ANALISTA_CXP` | Sin body. Genera CxP, cuota(s) y movimiento inicial de forma idempotente/atómica; una duplicidad devuelve 409. |
| `GET /api/comprobantes-proveedor/{id}/cuenta-por-pagar` | Lectura financiera / auditoría / gerencia | CxP asociada, si existe. |
| `GET /api/cuentas-por-pagar` | Lectura financiera / auditoría / gerencia | `CuentaPorPagarListaDto[]`, filtrado territorial. |
| `GET /api/cuentas-por-pagar/{id}` | Lectura financiera / auditoría / gerencia | `CuentaPorPagarDetalleDto`; 404 fuera de alcance. |

## Programación, autorización y orden de pago

| Método y endpoint | Rol | Request | Respuesta / reglas |
|---|---|---|---|
| `GET /api/programaciones-pago` | Lectura financiera / auditoría / gerencia | — | `ProgramacionPagoListaDto[]`; solo muestra programaciones completamente dentro del alcance. |
| `GET /api/programaciones-pago/{id}` | Lectura financiera / auditoría / gerencia | — | `ProgramacionPagoDetalleRespuestaDto`; 404 fuera de alcance. |
| `POST /api/programaciones-pago` | `PROGRAMADOR_PAGOS` | `CrearProgramacionPagoDto` | `201 ProgramacionPagoCreadaDto`. |
| `POST /api/programaciones-pago/{id}/enviar-autorizacion` | `PROGRAMADOR_PAGOS` | Sin body | `EnviarAutorizacionProgramacionPagoDto`; solo el creador puede enviarla. |
| `GET /api/programaciones-pago/{id}/autorizaciones` | Lectura financiera / auditoría / gerencia | — | `AutorizacionPagoDto[]`; oculta autorizaciones fuera del alcance. |
| `PATCH /api/programaciones-pago/{programacionId}/autorizaciones/{autorizacionId}/decision` | `AUTORIZADOR_PAGOS` asignado | `DecidirAutorizacionPagoDto` | `DecisionAutorizacionPagoRespuestaDto`; 403 si no es el usuario asignado o si es el creador. |
| `POST /api/programaciones-pago/{programacionId}/generar-orden-pago` | `EJECUTOR_TESORERIA` | `GenerarOrdenPagoDto` | `201` nueva orden o `200` `EXISTENTE` sin cambios. RowVersion de programación obligatoria. |
| `POST /api/ordenes-pago/{ordenPagoId}/ejecutar` | `EJECUTOR_TESORERIA` | `EjecutarOrdenPagoDto` | `EjecucionOrdenPagoRespuestaDto`; misma orden y referencia canónica devuelve `EXISTENTE`; referencia usada por otra orden devuelve 409. |
| `POST /api/pagos-proveedor/{pagoProveedorId}/aplicar` | `EJECUTOR_TESORERIA` | `AplicarPagoProveedorDto` | `AplicacionPagoRespuestaDto`; importe/destinos se derivan del servidor. Reintento no cambia importes ni estado. |

### DTO de programación

```json
{
  "fechaProgramacion": "2026-11-19",
  "fechaPropuestaPago": "2026-11-20",
  "monedaCodigo": "PEN",
  "detalles": [
	{
	  "cuotaCuentaPorPagarId": 10,
	  "importeProgramado": 150.00,
	  "prioridad": 1,
	  "descuentoProntoPago": 0
	}
  ]
}
```

### DTO de decisión

```json
{
  "decision": "Aprobada",
  "comentario": null,
  "rowVersion": "AQIDBAUGBwg="
}
```

Decisiones permitidas: `Aprobada`, `Observada`, `Rechazada`. Comentario obligatorio para observar o rechazar.

### Generar orden

```json
{
  "cuentaBancariaOrigenId": 1,
  "rowVersion": "AQIDBAUGBwg="
}
```

### Ejecutar orden

```json
{
  "resultado": "Confirmado",
  "referenciaBancaria": "BANCO-OP-20261119-0001",
  "codigoRespuesta": "00",
  "mensajeRespuesta": "Procesado",
  "importeConfirmado": 150.00,
  "rowVersion": "AQIDBAUGBwg="
}
```

Valores de `resultado`: `Confirmado`, `Rechazado` o `Error`. La referencia se normaliza con `Trim().ToUpperInvariant()`, no puede estar vacía y admite hasta 100 caracteres. Su unicidad es global.

### Aplicar pago

```json
{
  "rowVersionPagoProveedor": "AQIDBAUGBwg=",
  "rowVersionProgramacionPago": "CAcGBQQDAgE="
}
```

## Asientos contables

| Método y endpoint | Rol | Request / respuesta |
|---|---|---|
| `POST /api/pagos-proveedor/{id}/generar-asiento-contable` | `CONTADOR` | `GenerarAsientoPagoProveedorDto`: `{ "rowVersionPagoProveedor": "AQIDBAUGBwg=" }`. `201` nuevo o `200 EXISTENTE`. |
| `GET /api/pagos-proveedor/{id}/asiento-contable` | `CONTADOR`, `EJECUTOR_TESORERIA`, `AUDITOR`, `GERENCIA` | `AsientoContableConsultaDto`. |
| `GET /api/asientos-contables/{id}` | `CONTADOR`, `EJECUTOR_TESORERIA`, `AUDITOR`, `GERENCIA` | `AsientoContableConsultaDto`. |
| `POST /api/asientos-contables/{id}/contabilizar` | `CONTADOR` | `ContabilizarAsientoDto`: `{ "rowVersion": "AQIDBAUGBwg=" }`. `ContabilizarAsientoRespuestaDto`. |

## Maestros bancarios y contables

### Maestros bancarios

- `GET /api/entidades-bancarias`, `GET /api/entidades-bancarias/{id}` y los equivalentes `/api/cuentas-bancarias`: roles financieros habilitados, `GESTOR_MAESTROS`, auditoría y gerencia según la ruta.
- `POST`, `PUT /api/{entidades-bancarias|cuentas-bancarias}/{id}` y `PATCH /api/{...}/{id}/estado`: `GESTOR_MAESTROS`.
- Creación usa `EntidadBancariaCrearDto` o `CuentaBancariaCrearDto`. Edición usa `EntidadBancariaEditarDto` o `CuentaBancariaEditarDto` e incluye `rowVersion`. Cambio de estado usa `EntidadBancariaEstadoDto` o `CuentaBancariaEstadoDto`: `{ "habilitado": true, "rowVersion": "AQIDBAUGBwg=" }`.
- Respuestas bancarias enmascaran número de cuenta y CCI.

### Maestros contables

- `/api/cuentas-contables`: `GET`, `GET /{id}`, `POST`, `PUT /{id}`, `PATCH /{id}/estado`. Lectura: `CONTADOR`, `GESTOR_MAESTROS`, `AUDITOR`, `GERENCIA` y roles financieros habilitados. Escritura: `CONTADOR` o `GESTOR_MAESTROS`.
- `/api/periodos-contables`: `GET`, `GET /{id}`, `POST`, `PATCH /{id}/estado`. Escritura: `CONTADOR`.
- `/api/parametrizaciones-contables`: `GET`, `GET /{id}`, `POST`, `PUT /{id}`, `PATCH /{id}/estado`. Escritura: `CONTADOR` o `GESTOR_MAESTROS`.

DTOs de cuenta: `CuentaContableCrearDto` (`codigo`, `nombre`, `naturalezaCodigo`, `permiteMovimiento`); edición agrega `rowVersion`; estado usa `habilitado` y `rowVersion`. Naturalezas válidas: `DEUDORA` y `ACREEDORA`.

DTO de periodo: `{ "anio": 2026, "mes": 11, "estado": "Abierto" }`. El cambio de estado usa `{ "estado": "Cerrado", "rowVersion": "AQIDBAUGBwg=" }`; estados/transiciones admitidos por backend: `Abierto -> Cerrado` y `Cerrado -> Abierto`, con reglas de cierre contable.

DTO de parametrización:

```json
{
  "tipoOperacionCodigo": "PAGO_PROVEEDOR",
  "tipoMovimientoCodigo": null,
  "cuentaDebeId": 1,
  "cuentaHaberId": 2,
  "centroCostoId": null,
  "monedaCodigo": "PEN",
  "fechaInicio": "2026-01-01",
  "fechaFin": null
}
```

La edición usa los mismos campos más `rowVersion`; el cambio de estado usa `habilitado` y `rowVersion`. La vigencia no puede solaparse con otra parametrización habilitada para la misma operación/movimiento/moneda.

## RowVersion, errores e idempotencia

- `rowVersion` es Base64 opaco devuelto por el servidor; enviar siempre el valor más reciente en operaciones críticas y edición de maestros. Versión obsoleta devuelve 409.
- `400`: datos inválidos; `401`: falta autenticación; `403`: rol, asignación o separación de funciones; `404`: inexistente o fuera de alcance; `409`: duplicidad, estado, referencia o concurrencia; `422`: prerrequisito funcional; `500`: mensaje genérico.
- La repetición de operaciones idempotentes no permite modificar usuario, importe, referencia ni estado. Una misma orden con la misma referencia canónica devuelve el resultado existente; una referencia asociada a otra orden devuelve 409.
- Los actores, fechas de auditoría, sucursales y datos de control se establecen en el servidor desde JWT/relaciones, no desde el request.

## Campos prohibidos en requests

No enviar `UsuarioId`, `UsuarioEjecutorId`, `CreadoPorUsuarioId`, `ModificadoPorUsuarioId`, ni `SucursalId` para forzar alcance. No enviar SQL, tokens secretos, datos bancarios completos, ni valores de auditoría. El backend ignora o rechaza campos no pertenecientes al DTO.

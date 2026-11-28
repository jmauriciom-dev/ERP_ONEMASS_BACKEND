# Contrato API — Contabilidad y Finanzas (OneMASS ERP)

> **Estado:** FASES 1, 2, 3, 4 (4A–4E) y 5 (5A Activos Fijos/Depreciación, 5B Notas de Crédito y Débito, 5C Liquidación Mensual de IGV, 5D Detracciones SPOT, 5E Libros Electrónicos PLE y Soporte SIRE) implementadas y validadas en el Backend.
> **Autenticación:** `Authorization: Bearer <token>` (actor derivado exclusivamente de `ClaimTypes.NameIdentifier`).  
> **Prohibición:** Nunca enviar `usuarioId`, `creadoPorUsuarioId`, `modificadoPorUsuarioId`, `cerradoPorUsuarioId`, `reabiertoPorUsuarioId`, `cuentaContableId` en cobranzas, costos unitarios manuales ni `sucursalId` para evadir alcance territorial.
> **Concurrencia (`RowVersion`):** Todas las operaciones de edición, cierre, reapertura y contabilización exigen `rowVersion` en formato **Base64** (8 bytes en SQL Server). Un token obsoleto o alterado devuelve `409 Conflict`.

---

## 1. Plan de Cuentas Versionado (PCGE 2019 / PCGE 2026)

### 1.1 Cargar catálogo mínimo funcional versionado
- **Endpoint:** `POST /api/cuentas-contables/cargar-pcge`
- **Roles:** `CONTADOR`, `GESTOR_MAESTROS` (`ACCESO_GENERAL_PRUEBAS` solo en Dev/Testing)
- **Alcance sucursal:** Global maestro contable
- **Idempotencia:** Sí. Inserta solo cuentas faltantes y enriquece metadatos vacíos sin eliminar ni sobrescribir cuentas existentes.

**Request:**
```json
{
  "versionPlanContable": "PCGE_2026"
}
```

**Response (`200 OK`):**
```json
{
  "versionPlanContable": "PCGE_2026",
  "cuentasInsertadas": 76,
  "cuentasActualizadasMetadata": 2,
  "cuentasExistentesConservadas": 2,
  "mensaje": "Catálogo mínimo funcional PCGE_2026 aplicado sin destruir cuentas existentes."
}
```

### 1.2 Campos PCGE extendidos en `GET/POST/PUT /api/cuentas-contables`
- `versionPlanContable` (`"PCGE_2019"` | `"PCGE_2026"`)
- `vigenciaDesde`, `vigenciaHasta` (`yyyy-MM-dd` | `null`)
- `tipoCuenta` (`"ACTIVO"` | `"PASIVO"` | `"PATRIMONIO"` | `"INGRESO"` | `"GASTO"` | `"COSTO"` | `"SALDO_INTERMEDIARIO"` | `"ORDEN"`)
- `nivel` (`1..6`), `cuentaPadreId` (`int?`)
- `requiereTercero`, `requiereCentroCosto`, `requiereSucursal`, `requiereDocumento` (`bool`)
- `monedaPermitida` (`"PEN"` | `"USD"` | `null`), `estado` (`"ACTIVA"` | `"INACTIVA"` | `"OBSOLETA"`)
- `rowVersion` (Base64 obligatorio en `PUT` y `PATCH /estado`)

---

## 2. Parametrización Contable Multilínea

### 2.1 Crear / Actualizar parametrización multilínea
- **Endpoints:** `POST /api/parametrizaciones-contables`, `PUT /api/parametrizaciones-contables/{id}`
- **Roles escritura:** `CONTADOR`, `GESTOR_MAESTROS`
- **Roles lectura:** `ANALISTA_CXP`, `PROGRAMADOR_PAGOS`, `AUTORIZADOR_PAGOS`, `EJECUTOR_TESORERIA`, `CONTADOR`, `GESTOR_MAESTROS`, `AUDITOR`, `GERENCIA`
- **Operaciones soportadas en Fase 1:** `PAGO_PROVEEDOR`, `RECONOCIMIENTO_FACTURA_PROVEEDOR`
- **Concurrencia:** `rowVersion` Base64 en `PUT` y `PATCH /estado` (`409 Conflict` si cambió).
- **Validación de vigencias:** Rechaza solapamientos (`409 Conflict`) por `(tipoOperacionCodigo, tipoMovimientoCodigo, monedaCodigo, sucursalId, tipoDocumento)`.

**Request (`RECONOCIMIENTO_FACTURA_PROVEEDOR`):**
```json
{
  "tipoOperacionCodigo": "RECONOCIMIENTO_FACTURA_PROVEEDOR",
  "tipoMovimientoCodigo": "MATERIAL",
  "monedaCodigo": "PEN",
  "fechaInicio": "2026-01-01",
  "fechaFin": null,
  "sucursalId": null,
  "tipoDocumento": null,
  "detalles": [
    { "orden": 1, "tipoLinea": "DEBE", "concepto": "BASE", "cuentaContableId": 40, "requiereCentroCosto": false, "requiereTercero": false },
    { "orden": 2, "tipoLinea": "DEBE", "concepto": "IMPUESTO", "cuentaContableId": 24, "requiereCentroCosto": false, "requiereTercero": false },
    { "orden": 3, "tipoLinea": "HABER", "concepto": "TOTAL", "cuentaContableId": 1, "requiereCentroCosto": false, "requiereTercero": true }
  ]
}
```

**Errores:** `400` (operación/concepto/orden inválidos), `404` (cuenta/sucursal/centro de costo inexistente), `409` (vigencia superpuesta o `rowVersion` obsoleto), `422` (cuenta inactiva o no acepta movimientos).

---

## 3. Reconocimiento Contable de Compra

### 3.1 Generar asiento de reconocimiento de factura de proveedor
- **Endpoint:** `POST /api/asientos-contables/reconocimiento-compra/{comprobanteProveedorId}?rowVersionCuentaPorPagar=<base64-opcional>`
- **Roles:** `CONTADOR` (`ACCESO_GENERAL_PRUEBAS` solo en Dev/Testing)
- **Alcance sucursal:** Requiere `PuedeOperar = true` en la sucursal de la recepción/orden.
- **Idempotencia:** Garantizada por índice único filtrado `(TipoOperacionCodigo, TipoDocumentoOrigen, DocumentoOrigenId, Habilitado)`.
  - Primera ejecución: `201 Created`, `tipoResultado: "CREADO"`.
  - Reintento: `200 OK`, `tipoResultado: "EXISTENTE"`.

**Response (`201 Created` / `200 OK`):**
```json
{
  "asientoContableId": 15,
  "numeroAsiento": "COM-2026-00000015",
  "comprobanteProveedorId": 100,
  "cuentaPorPagarId": 100,
  "proveedorId": 4,
  "ordenCompraId": 9,
  "recepcionId": 9,
  "sucursalId": 2,
  "fechaContable": "2026-11-19",
  "tipoOperacionCodigo": "RECONOCIMIENTO_FACTURA_PROVEEDOR",
  "monedaCodigo": "PEN",
  "tipoCambio": 1.0,
  "glosa": "Reconocimiento de compra FACTURA E004-00000001 - Proveedor Demo S.A. - CxP CXP-2026-000100",
  "totalDebe": 53.69,
  "totalHaber": 53.69,
  "estado": "Propuesto",
  "tipoResultado": "CREADO",
  "mensaje": "Asiento contable generado correctamente.",
  "rowVersionAsiento": "AQAAAAAAAAE=",
  "detalles": [
    { "asientoContableDetalleId": 1, "cuentaContableId": 40, "codigoCuenta": "6011", "nombreCuenta": "Mercaderías manufacturadas", "centroCostoId": null, "debe": 45.50, "haber": 0.00, "referencia": "FACTURA E004-00000001" },
    { "asientoContableDetalleId": 2, "cuentaContableId": 24, "codigoCuenta": "40111", "nombreCuenta": "IGV - Cuenta propia", "centroCostoId": null, "debe": 8.19, "haber": 0.00, "referencia": "FACTURA E004-00000001" },
    { "asientoContableDetalleId": 3, "cuentaContableId": 1, "codigoCuenta": "4212", "nombreCuenta": "Emitidas", "centroCostoId": null, "debe": 0.00, "haber": 53.69, "referencia": "FACTURA E004-00000001" }
  ]
}
```

### 3.2 Contabilizar asiento (`Propuesto -> Contabilizado`)
- **Endpoint:** `POST /api/asientos-contables/{asientoContableId}/contabilizar`
- **Roles:** `CONTADOR`
- **Soporta:** `PAGO_PROVEEDOR` y `RECONOCIMIENTO_FACTURA_PROVEEDOR`.
- **Body:** `{ "rowVersion": "<base64>" }`
- **Estados de asiento:** `Borrador`, `Propuesto`, `Validado`, `Contabilizado`, `Observado`, `Anulado`, `Revertido`.

---

## 4. Libros Contables

Todos los endpoints bajo `/api/contabilidad` requieren:
- **Roles lectura:** `CONTADOR`, `ANALISTA_CXP`, `EJECUTOR_TESORERIA`, `AUDITOR`, `GERENCIA` (`ADMIN_ERP` bloqueado con `403`).
- **Alcance sucursal:** Validado contra `UsuarioSucursal` (`PuedeConsultar` / `AlcanceGlobalConsulta`). Solicitar una `sucursalId` no autorizada devuelve `403 Forbidden`.

### 4.1 Libro Diario (paginado)
- **Endpoint:** `GET /api/contabilidad/libro-diario`
- **Exportación CSV:** `GET /api/contabilidad/libro-diario/exportar`
- **Query params:** `ejercicio`, `periodo`, `fechaDesde`, `fechaHasta`, `tipoOperacion`, `numeroAsiento`, `documento`, `terceroId`, `sucursalId`, `centroCostoId`, `cuentaCodigo`, `monedaCodigo`, `estado` (por defecto `Contabilizado`; admite `Propuesto`, `TODOS`, etc.), `pagina` (default 1), `tamanoPagina` (default 50, máx 200).

**Response (`200 OK`):**
```json
{
  "pagina": 1,
  "tamanoPagina": 50,
  "totalRegistros": 5,
  "totalPaginas": 1,
  "totalDebePagina": 107.38,
  "totalHaberPagina": 107.38,
  "totalDebeConsulta": 107.38,
  "totalHaberConsulta": 107.38,
  "items": [
    {
      "asientoContableId": 15,
      "asientoContableDetalleId": 1,
      "numeroAsiento": "COM-2026-00000015",
      "fechaContable": "2026-11-19",
      "glosa": "Reconocimiento de compra FACTURA E004-00000001",
      "documento": "FACTURA E004-00000001",
      "codigoCuenta": "6011",
      "nombreCuenta": "Mercaderías manufacturadas",
      "debe": 45.50,
      "haber": 0.00,
      "monedaCodigo": "PEN",
      "tipoCambio": 1.0,
      "centroCostoId": null,
      "codigoCentroCosto": null,
      "sucursalId": 2,
      "codigoSucursal": "CEDI-02",
      "terceroTipo": "PROVEEDOR",
      "terceroId": 4,
      "tipoOperacionCodigo": "RECONOCIMIENTO_FACTURA_PROVEEDOR",
      "tipoDocumentoOrigen": "COMPROBANTE_PROVEEDOR",
      "documentoOrigenId": 100,
      "estado": "Contabilizado"
    }
  ]
}
```

### 4.2 Libro Mayor
- **Endpoint:** `GET /api/contabilidad/libro-mayor`
- **Fuente:** Derivado dinámicamente de `AsientoContableDetalle` en estado `Contabilizado` (sin tabla duplicada).
- **Query params:** `cuentaCodigo`, `cuentaDesde`, `cuentaHasta`, `ejercicio`, `periodo`, `fechaDesde`, `fechaHasta`, `sucursalId`, `centroCostoId`, `terceroId`, `monedaCodigo`.

**Response (`200 OK`):**
```json
{
  "fechaDesde": "2026-11-01",
  "fechaHasta": "2026-11-30",
  "monedaCodigo": "PEN",
  "resumen": {
    "totalCuentas": 1,
    "totalMovimientoDebe": 53.69,
    "totalMovimientoHaber": 53.69
  },
  "cuentas": [
    {
      "cuentaContableId": 1,
      "codigoCuenta": "4212",
      "nombreCuenta": "Emitidas",
      "naturaleza": "ACREEDORA",
      "saldoInicial": 118.00,
      "movimientoDebe": 53.69,
      "movimientoHaber": 53.69,
      "saldoFinal": 118.00,
      "movimientos": [
        {
          "asientoContableId": 15,
          "asientoContableDetalleId": 3,
          "numeroAsiento": "COM-2026-00000015",
          "fechaContable": "2026-11-19",
          "glosa": "Reconocimiento de compra FACTURA E004-00000002",
          "referencia": "FACTURA E004-00000002",
          "tipoOperacionCodigo": "RECONOCIMIENTO_FACTURA_PROVEEDOR",
          "sucursalId": 2,
          "centroCostoId": null,
          "terceroId": 4,
          "debe": 0.00,
          "haber": 53.69,
          "saldoAcumulado": 171.69
        }
      ]
    }
  ]
}
```

### 4.3 Balance de Comprobación
- **Endpoint:** `GET /api/contabilidad/balance-comprobacion`
- **Exportación CSV:** `GET /api/contabilidad/balance-comprobacion/exportar`
- **Query params:** `ejercicio`, `periodo`, `fechaDesde`, `fechaHasta`, `nivel`, `sucursalId`, `centroCostoId`, `monedaCodigo`, `soloConMovimiento` (default `true`).

**Response (`200 OK`):**
```json
{
  "fechaDesde": "2026-11-01",
  "fechaHasta": "2026-11-30",
  "monedaCodigo": "PEN",
  "totalSaldoInicialDebe": 118.00,
  "totalSaldoInicialHaber": 118.00,
  "totalMovimientoDebe": 107.38,
  "totalMovimientoHaber": 107.38,
  "totalSaldoFinalDebe": 171.69,
  "totalSaldoFinalHaber": 171.69,
  "cuadraMovimientos": true,
  "cuadraSaldos": true,
  "lineas": [
    {
      "cuentaContableId": 1,
      "codigo": "4212",
      "nombre": "Emitidas",
      "nivel": 4,
      "naturaleza": "ACREEDORA",
      "saldoInicialDebe": 0.00,
      "saldoInicialHaber": 118.00,
      "movimientoDebe": 53.69,
      "movimientoHaber": 53.69,
      "saldoFinalDebe": 0.00,
      "saldoFinalHaber": 118.00
    }
  ]
}
```

---

## 5. Códigos HTTP Estándar

| Código | Significado |
|---|---|
| `200 OK` | Consulta exitosa o resultado idempotente (`EXISTENTE`) |
| `201 Created` | Recurso o asiento creado por primera vez (`CREADO`) |
| `400 Bad Request` | Datos inválidos, fechas invertidas, versión/estado no soportado |
| `401 Unauthorized` | Sin token o sesión expirada |
| `403 Forbidden` | Rol insuficiente, `ADMIN_ERP` en finanzas, sin permiso en sucursal o separación de funciones |
| `404 Not Found` | Comprobante, asiento, cuenta o parametrización inexistente |
| `409 Conflict` | Duplicidad, vigencia superpuesta, estado incompatible o `RowVersion` obsoleto |
| `422 Unprocessable Entity` | Periodo cerrado, cuenta inactiva/sin movimiento, falta tercero/centro de costo/sucursal/documento, falta CxP, falta costo valorizado en Kardex, efectivo sin Caja o importe excede saldo |
| `500 Internal Server Error` | Mensaje genérico; detalle técnico únicamente en `ILogger` |

---

# FASE 2 — Ventas, Cuentas por Cobrar, Costo de Venta, Destino de Compra y Cobranzas

## 6. Roles y Separación de Funciones (Fase 2)

| Rol | Permisos Fase 2 | Restricciones explícitas |
|---|---|---|
| `ANALISTA_CXC` | Consultar/crear clientes y ventas, generar CxC (`POST /api/comprobantes-venta/{id}/generar-cuenta-por-cobrar`), consultar CxC/movimientos, registrar cobranzas (`POST /api/cobranzas`), leer libros contables | No confirma cobranzas, no aplica cobranzas, no genera ni contabiliza asientos (`403`) |
| `VENDEDOR_CAJERO` | Consultar/crear clientes, registrar/anular ventas | No genera CxC, no gestiona cobranzas bancarias, no contabiliza (`403`) |
| `EJECUTOR_TESORERIA` | Consultar ventas/CxC/cobranzas/bancos, confirmar (`POST /api/cobranzas/{id}/confirmar`) y aplicar cobranzas (`POST /api/cobranzas/{id}/aplicar`) | No confirma una cobranza registrada por el mismo usuario (`403` SoD); no genera ni contabiliza asientos (`403`) |
| `CONTADOR` | Generar y contabilizar `VENTA_MERCADERIA`, `COSTO_VENTA`, `DESTINO_COMPRA_MERCADERIA`, `COBRANZA_CLIENTE`; consultar libros y balance | No registra/confirma/aplica cobranzas operativas (`403`); si por doble rol operó una cobranza, no puede contabilizarla (`403` SoD) |
| `AUDITOR` / `GERENCIA` | Solo lectura (`GET`) en todos los recursos de Fase 2 | Cualquier escritura devuelve `403` |
| `ADMIN_ERP` | Administración de usuarios y `UsuarioSucursal` | Sin facultades financieras automáticas (`403`) |

> **Territorialidad (`UsuarioSucursal`):** Toda consulta exige `PuedeConsultar = true` en la sucursal de la venta/CxC/cobranza; toda escritura exige `PuedeOperar = true`. En ventas y CxC, `sucursalId` se deriva obligatoriamente del almacén/comprobante real. En cobranzas corporativas se diferencia explícitamente `sucursalId` (operativa) y `sucursalContableId` (contable).

---

## 7. Clientes, Ventas y Comprobantes de Venta

### 7.1 Clientes
- `GET /api/clientes` (Roles lectura: `ANALISTA_CXC`, `VENDEDOR_CAJERO`, `GESTOR_MAESTROS`, `EJECUTOR_TESORERIA`, `CONTADOR`, `CONTADOR_GENERAL`, `AUDITOR`, `GERENCIA`)
- `POST /api/clientes` (Roles escritura: `ANALISTA_CXC`, `VENDEDOR_CAJERO`, `GESTOR_MAESTROS`)

**Request (`POST /api/clientes`):**
```json
{
  "tipoDocumento": "RUC",
  "numeroDocumento": "20601234567",
  "razonSocial": "DISTRIBUIDORA COMERCIAL SUR S.A.C.",
  "monedaCodigo": "PEN",
  "condicionPagoId": 2,
  "limiteCredito": 50000.00
}
```

### 7.2 Registrar Venta y Emitir Comprobante
- **Endpoint:** `POST /api/ventas`
- **Roles:** `VENDEDOR_CAJERO`, `ANALISTA_CXC`
- **Derivaciones del servidor:** `sucursalId` se deriva de `almacenId`; `subtotal`, `impuesto` (IGV 18%) e `importeTotal` se calculan en servidor; la salida de inventario y `KardexValorizado` se valoriza al costo promedio ponderado móvil vigente (nunca desde `precioUnitario`).
- **Estados `Venta`:** `Registrada`, `Confirmada`, `Anulada`.
- **Estados `ComprobanteVenta`:** `Emitido`, `Anulado`.

**Request (`POST /api/ventas`):**
```json
{
  "clienteId": 1,
  "almacenId": 1,
  "condicionPagoId": 2,
  "tipoComprobanteCodigo": "FACTURA",
  "serie": "F001",
  "numero": "00000001",
  "monedaCodigo": "PEN",
  "esAnticipo": false,
  "observacion": "Venta al crédito 30 días",
  "lineas": [
    { "productoId": 10, "cantidad": 2, "precioUnitario": 50.00, "descuento": 0.00, "afectoIgv": true }
  ]
}
```

**Response (`201 Created`):** incluye `ventaId`, `codigo`, `sucursalId`, `subtotal` (`100.00`), `impuesto` (`18.00`), `importeTotal` (`118.00`), `estado` (`"Confirmada"`), `rowVersion`, `comprobante` (`comprobanteVentaId`, `serie`, `numero`, `asientoReconocimientoId`) y `detalles` (con `movimientoInventarioId`, `kardexId`, `kardexValorizadoId`).

- **Otros endpoints:** `GET /api/ventas`, `GET /api/ventas/{id}`, `POST /api/ventas/{id}/anular` (requiere `rowVersion`), `GET /api/comprobantes-venta`, `GET /api/comprobantes-venta/{id}`.

---

## 8. Cuentas por Cobrar, Cuotas y Movimientos

### 8.1 Generar CxC desde Comprobante de Venta
- **Endpoint:** `POST /api/comprobantes-venta/{id}/generar-cuenta-por-cobrar`
- **Roles:** `ANALISTA_CXC`
- **Body:** vacío (el servidor deriva `clienteId`, `sucursalId`, `condicionPagoId`, `monedaCodigo`, `tipoCambio` e `importeOriginal` desde `ComprobanteVenta`).
- **Política Contado vs Crédito:**
  - **Crédito:** genera CxC en estado `Pendiente`, cuotas según `CondicionPago` y movimiento `RegistroInicial`.
  - **Contado:** genera CxC transitoria (1 cuota con `fechaVencimiento = fechaRegistro`) en estado `Pendiente` para mantener trazabilidad completa hasta su cobranza inmediata y aplicación total (`Cobrada`, saldo `0.00`).
- **Estados CxC:** `Pendiente`, `ParcialmenteCobrada`, `Cobrada`, `Bloqueada`, `Anulada`.
- **Idempotencia / Unicidad:** índice único filtrado `UX_CuentaPorCobrar_ComprobanteVenta_Activa`. Reintento devuelve `409 Conflict`. Venta anulada devuelve `409 Conflict`. Anticipo devuelve `422 Unprocessable Entity`.

**Response (`201 Created`):**
```json
{
  "cuentaPorCobrarId": 1,
  "codigo": "CXC-2026-000001",
  "clienteId": 1,
  "clienteRazonSocial": "DISTRIBUIDORA COMERCIAL SUR S.A.C.",
  "comprobanteVentaId": 1,
  "comprobante": "FACTURA F001-00000001",
  "sucursalId": 2,
  "fechaRegistro": "2026-11-21",
  "fechaVencimiento": "2026-12-21",
  "monedaCodigo": "PEN",
  "tipoCambio": 1.0,
  "importeOriginal": 118.00,
  "importeMonedaBase": 118.00,
  "saldoPendiente": 118.00,
  "estado": "Pendiente",
  "bloqueada": false,
  "asientoReconocimientoId": null,
  "rowVersion": "AQAAAAAAAAE=",
  "cuotas": [
    {
      "cuotaCuentaPorCobrarId": 1,
      "numeroCuota": 1,
      "fechaVencimiento": "2026-12-21",
      "importeCuota": 118.00,
      "saldoCuota": 118.00,
      "estado": "Pendiente",
      "rowVersion": "AQAAAAAAAAE="
    }
  ]
}
```

### 8.2 Consultas CxC
- `GET /api/cuentas-por-cobrar?sucursalId=&clienteId=&estado=`
- `GET /api/cuentas-por-cobrar/{id}`
- `GET /api/cuentas-por-cobrar/{id}/movimientos`

---

## 9. Cobranzas y Aplicación Parcial / Total

- **Estados:** `Registrada` -> `Confirmada` -> `Aplicada` (reservados: `Rechazada`, `Revertida`).
- **Reglas clave:**
  - `referencia` normalizada y única por cuenta bancaria activa (`UX_CobranzaCliente_Cuenta_Referencia` -> `409`).
  - No se permite `EFECTIVO` contra cuentas bancarias `1041` (`422` mientras no exista entidad `Caja`).
  - Nunca se acepta `cuentaContableId` desde el cliente; el servidor deriva la cuenta contable desde `CuentaBancaria.CuentaContableId`.

### 9.1 Registrar Cobranza (`Registrada`)
- **Endpoint:** `POST /api/cobranzas` (Rol: `ANALISTA_CXC`)

```json
{
  "clienteId": 1,
  "sucursalId": 2,
  "sucursalContableId": 2,
  "monedaCodigo": "PEN",
  "importeRecibido": 50.00,
  "medioPagoCodigo": "TRANSFERENCIA",
  "cuentaBancariaId": 1,
  "referencia": "OP-BCP-20261121-001",
  "observacion": "Cobranza parcial factura F001-00000001"
}
```

### 9.2 Confirmar Cobranza (`Registrada -> Confirmada`)
- **Endpoint:** `POST /api/cobranzas/{id}/confirmar` (Rol: `EJECUTOR_TESORERIA`, distinto del creador)
```json
{
  "rowVersion": "AQAAAAAAAAE=",
  "observacion": "Abono verificado en extracto bancario"
}
```

### 9.3 Aplicar Cobranza Parcial o Total (`Confirmada -> Aplicada`)
- **Endpoint:** `POST /api/cobranzas/{id}/aplicar` (Rol: `EJECUTOR_TESORERIA`)
- Permite aplicación parcial, total y distribución entre múltiples cuotas/CxC del mismo cliente y moneda en una sola transacción atómica. Exige `rowVersionCobranza` y `rowVersionCuentaPorCobrar`.

**Flujo parcial (50.00 sobre CxC de 118.00 -> saldo 68.00, estado `ParcialmenteCobrada`):**
```json
{
  "rowVersionCobranza": "AQAAAAAAAAI=",
  "aplicaciones": [
    {
      "cuentaPorCobrarId": 1,
      "cuotaCuentaPorCobrarId": 1,
      "importeAplicado": 50.00,
      "rowVersionCuentaPorCobrar": "AQAAAAAAAAE="
    }
  ]
}
```

**Segundo cobro total (68.00 -> saldo 0.00, estado `Cobrada`):**
```json
{
  "rowVersionCobranza": "AQAAAAAAAAI=",
  "aplicaciones": [
    {
      "cuentaPorCobrarId": 1,
      "cuotaCuentaPorCobrarId": 1,
      "importeAplicado": 68.00,
      "rowVersionCuentaPorCobrar": "AQAAAAAAAAI="
    }
  ]
}
```

- **Consultas:** `GET /api/cobranzas`, `GET /api/cobranzas/{id}`, `GET /api/cobranzas/{id}/aplicaciones`.

---

## 10. Asientos Contables Fase 2 (Motor Contable Central)

Todos los endpoints siguientes requieren rol **`CONTADOR`**, generan el asiento en estado `Propuesto` de forma idempotente (`201 Created` / `CREADO`; reintento `200 OK` / `EXISTENTE`) usando `MotorContableService` + `ParametrizacionContableDetalle`, y luego se contabilizan con `POST /api/asientos-contables/{asientoContableId}/contabilizar` (con `rowVersion`).

| Endpoint | `TipoOperacionCodigo` | Dinámica contable esperada |
|---|---|---|
| `POST /api/asientos-contables/reconocimiento-venta/{comprobanteVentaId}` | `VENTA_MERCADERIA` | Debe `1212` (`TOTAL`) / Haber `7011` (`BASE`) + Haber `40111` (`IMPUESTO`) |
| `POST /api/asientos-contables/costo-venta/{ventaId}` | `COSTO_VENTA` | Debe `6911` (`COSTO_VENTA`) / Haber `2011` (`INVENTARIO`) — importe derivado exclusivamente de Kardex valorizado (`422` si no existe) |
| `POST /api/asientos-contables/destino-compra/{comprobanteProveedorId}` | `DESTINO_COMPRA_MERCADERIA` | Debe `2011` (`INVENTARIO`) / Haber `611`/`6111` (`BASE`, sin IGV) — solo mercadería inventariable con recepción Conforme, ingreso valorizado y reconocimiento previo |
| `POST /api/asientos-contables/cobranza/{cobranzaClienteId}` | `COBRANZA_CLIENTE` | Debe `CuentaBancaria.CuentaContableId` (`1041`, `COBRANZA`) / Haber `1212` (`TOTAL`) — respeta SoD (quien confirmó/aplicó no contabiliza) |

Los asientos contabilizados se reflejan automáticamente en:
- `GET /api/contabilidad/libro-diario` y `/exportar`
- `GET /api/contabilidad/libro-mayor`
- `GET /api/contabilidad/balance-comprobacion` y `/exportar`

---

## 11. Fase 3 — Tesorería No Comercial: Categorías e Ingresos

- **Roles de lectura:** Finanzas (`ANALISTA_INGRESOS`, `ANALISTA_EGRESOS`, `APROBADOR_EGRESOS`, `CAJERO_TESORERIA`, `RESPONSABLE_FONDO_FIJO`, `EJECUTOR_TESORERIA`, `CONTADOR`, `CONTADOR_GENERAL`, etc.) + `AUDITOR`, `GERENCIA` (`ADMIN_ERP` bloqueado `403`).
- **Categorías (`POST /api/categorias-ingreso`, `GET /api/categorias-ingreso`):** creación reservada a `CONTADOR`, `CONTADOR_GENERAL`, `GESTOR_MAESTROS`. Valida cuenta contable activa y `PermiteMovimiento`.
- **Ingresos (`POST /api/ingresos-tesoreria`, `POST /api/ingresos-tesoreria/{id}/confirmar`, `GET /api/ingresos-tesoreria`, `GET /api/ingresos-tesoreria/{id}`):**
  - Registrar ingreso: rol `ANALISTA_INGRESOS` (`Registrado`). Valida sucursal operativa, moneda habilitada y tipo de cambio (> 0).
  - Confirmar ingreso: rol `ANALISTA_INGRESOS` o `EJECUTOR_TESORERIA`. Exige `rowVersion` en Base64 (`409` ante concurrencia o estado inválido).
  - Exclusividad de fondo: `EFECTIVO` exige `cajaId` con sesión abierta (nunca `cuentaBancariaId`); `TRANSFERENCIA`/`DEPOSITO`/`CHEQUE`/`TARJETA` exigen `cuentaBancariaId` (nunca `cajaId`).
  - Unicidad de referencia por cuenta bancaria (`UX_IngresoTesoreria_Banco_Referencia`) o caja (`UX_IngresoTesoreria_Caja_Referencia`) -> `409 Conflicto`.
  - Nunca se envía `cuentaContableId` en el payload de registro de ingreso; se deriva en servidor de `CategoriaIngreso` y de `Caja`/`CuentaBancaria`.

**Ejemplo `POST /api/ingresos-tesoreria`:**
```json
{
  "categoriaIngresoId": 1,
  "terceroTipo": "BANCO",
  "terceroId": null,
  "terceroNombre": "Banco de Crédito del Perú",
  "sucursalId": 2,
  "monedaCodigo": "PEN",
  "importe": 250.00,
  "medioPagoCodigo": "TRANSFERENCIA",
  "cuentaBancariaId": 1,
  "referencia": "INT-BCP-20261121-01",
  "documentoTipo": "NOTA_ABONO",
  "documentoNumero": "NA-000124",
  "concepto": "Intereses bancarios noviembre 2026"
}
```

**Confirmar (`POST /api/ingresos-tesoreria/{id}/confirmar`):**
```json
{
  "rowVersion": "AAAAAAAAB+Q="
}
```

---

## 12. Fase 3 — Solicitudes, Aprobaciones y Egresos No Comerciales

- **Categorías de Egreso:** `GET /api/categorias-egreso`, `POST /api/categorias-egreso` (`CONTADOR`, `CONTADOR_GENERAL`, `GESTOR_MAESTROS`). Soporta `requiereCentroCosto`.
- **Segregación de Funciones (SoD estricta a 3 roles):**
  1. `ANALISTA_EGRESOS` (o `SOLICITANTE_AREA`) crea (`POST /api/solicitudes-egreso`) y envía (`POST /api/solicitudes-egreso/{id}/enviar-aprobacion`).
  2. `APROBADOR_EGRESOS` / `AUTORIZADOR_PAGOS` / `JEFATURA_AREA` decide (`POST /api/solicitudes-egreso/{id}/decidir` con `decision`: `APROBAR` | `OBSERVAR` | `RECHAZAR`). Bloqueado `403` si es el mismo usuario solicitante.
  3. `EJECUTOR_TESORERIA` registra (`POST /api/egresos-tesoreria`) y ejecuta (`POST /api/egresos-tesoreria/{id}/ejecutar`). Bloqueado `403` si fue solicitante o aprobador; bloqueado `409` si la solicitud no está `Aprobada`.
  - Para pagos en `EFECTIVO`, exige sesión abierta de caja y saldo suficiente (`422` si resultaría negativo).

**Ejemplo `POST /api/solicitudes-egreso`:**
```json
{
  "sucursalId": 2,
  "centroCostoId": 1,
  "categoriaEgresoId": 1,
  "beneficiarioTipo": "PROVEEDOR",
  "beneficiarioId": null,
  "beneficiarioNombre": "Luz del Sur S.A.A.",
  "monedaCodigo": "PEN",
  "importeSolicitado": 180.00,
  "concepto": "Servicio de energía eléctrica tienda Sucursal 2",
  "documentoSustento": "REC-LUZ-2026-11"
}
```

**Ejemplo `POST /api/solicitudes-egreso/{id}/decidir`:**
```json
{
  "rowVersion": "AAAAAAAAB+U=",
  "decision": "APROBAR",
  "comentario": "Aprobado según presupuesto operativo"
}
```

---

## 13. Fase 3 — Caja General, Sesiones, Movimientos y Arqueos

- **Maestros de Caja:** `GET /api/cajas`, `GET /api/cajas/{id}`, `POST /api/cajas` (`CONTADOR`, `CONTADOR_GENERAL`, `GESTOR_MAESTROS`). Configura `cuentaContableId` (ej. `1011`) y `toleranciaDiferencia` (`decimal(18,2)`).
- **Operación de Caja (`CAJERO_TESORERIA`):**
  - `POST /api/cajas/{id}/abrir`: exige que no exista otra sesión abierta (`UX_CajaSesion_Caja_Abierta` -> `409`). Registra movimiento inicial `Apertura`.
  - `POST /api/cajas/{id}/movimientos`: solo sobre sesión abierta (`422` si cerrada); no permite saldo negativo (`422`).
  - `POST /api/cajas/{id}/arqueos`: registra conteo físico por denominaciones o monto total y calcula `diferencia = totalContado - saldoTeorico`.
  - `POST /api/cajas/{id}/cerrar`: exige `rowVersion` de la **`CajaSesion`** (`GET /api/cajas/{id}/sesiones`).
    * Si `diferencia != 0`: exige `motivoDiferencia` (`400` si falta).
    * Si `|diferencia| > toleranciaDiferencia` y no cuenta con aprobación: `422`.
    * Si se cierra con diferencia dentro de tolerancia (o aprobada), se contabiliza después con `POST /api/asientos-contables/cierre-caja-diferencia/{cajaSesionId}`.
- **Depósito Caja -> Banco y Retiro Banco -> Caja:**
  - `POST /api/movimientos-bancarios/deposito-caja-banco` y `POST /api/movimientos-bancarios/retiro-banco-caja` (`CAJERO_TESORERIA`, `EJECUTOR_TESORERIA`).
  - Generan atómicamente `MovimientoCaja` + `MovimientoBancario` y su asiento contable `Propuesto` (`DEPOSITO_CAJA_BANCO` o `RETIRO_BANCO_CAJA`).

---

## 14. Fase 3 — Fondo Fijo / Caja Chica

- **Ciclo completo:**
  1. `POST /api/fondos-fijos` (`CONTADOR`, `CONTADOR_GENERAL`, `GESTOR_MAESTROS`, `APROBADOR_EGRESOS`): define `importeAutorizado`, `responsableUsuarioId` y `cuentaContableId` (`1021`).
  2. `POST /api/fondos-fijos/{id}/entregar` (`EJECUTOR_TESORERIA`, `CAJERO_TESORERIA`): entrega fondos hasta `importeAutorizado` incrementando `saldoDisponible` y generando salida de banco/caja (**no reconoce gasto contable todavía**).
  3. `POST /api/rendiciones-fondo` (`RESPONSABLE_FONDO_FIJO`): valida suma de comprobantes + devuelto <= `saldoDisponible`, e impide comprobantes duplicados `(rucProveedor, tipoDocumento, serieDocumento, numeroDocumento)` -> `409`.
  4. `POST /api/rendiciones-fondo/{id}/decidir` (`APROBADOR_EGRESOS`, `JEFATURA_AREA`): exige `rowVersion` y SoD (`responsableUsuarioId != usuario` -> `403`).
  5. `POST /api/asientos-contables/rendicion-fondo/{id}` (`CONTADOR` / `CONTADOR_GENERAL`): reconoce el gasto contra `1021` (`RENDICION_FONDO_FIJO`) sin afectar `1011`/`1041`.
  6. `POST /api/rendiciones-fondo/{id}/reponer` (`EJECUTOR_TESORERIA`, `CAJERO_TESORERIA`): repone hasta el importe gastado aprobado y sin exceder `importeAutorizado`.

---

## 15. Fase 3 — Bancos, Transferencias, Comisiones y Asientos Contables

- **Consultas de movimientos bancarios:** `GET /api/movimientos-bancarios?cuentaBancariaId=&desde=&hasta=`, `GET /api/movimientos-bancarios/{id}`. No duplican pagos ni cobranzas de Fase 1/2.
- **Transferencias entre cuentas propias:**
  - `POST /api/transferencias-bancarias` (`PROGRAMADOR_PAGOS`, `EJECUTOR_TESORERIA`): cuentas distintas (`400`), alcance operativo en origen **y** destino (`403`), referencia única (`409`), conversión por tipo de cambio para `PEN <-> USD`.
  - `POST /api/transferencias-bancarias/{id}/autorizar` (`AUTORIZADOR_PAGOS`, `APROBADOR_EGRESOS`, distinto al creador).
  - `POST /api/transferencias-bancarias/{id}/ejecutar` (`EJECUTOR_TESORERIA`, distinto a creador y autorizador). Emite `TransferenciaSalida` (cargo) y `TransferenciaEntrada` (abono).
- **Comisiones bancarias:** `GET /api/comisiones-bancarias`, `POST /api/comisiones-bancarias` (`EJECUTOR_TESORERIA`). Emite `MovimientoBancario` tipo `Comision`.

### Asientos Contables Fase 3 (`CONTADOR` o `CONTADOR_GENERAL`, `201 Created` / idempotente `200 OK`)

| Endpoint | `TipoOperacionCodigo` | Dinámica contable esperada |
|---|---|---|
| `POST /api/asientos-contables/ingreso-tesoreria/{id}` | `INGRESO_TESORERIA` | Debe `Caja`/`Banco` (`1011`/`1041`) / Haber `CategoriaIngreso` (`772`/`759`) |
| `POST /api/asientos-contables/egreso-tesoreria/{id}` | `EGRESO_TESORERIA` | Debe `CategoriaEgreso` (`636`/`659`) / Haber `Caja`/`Banco` (`1011`/`1041`) |
| `POST /api/asientos-contables/cierre-caja-diferencia/{cajaSesionId}` | `CIERRE_CAJA_DIFERENCIA` | Faltante: Debe `6591` / Haber `1011`; Sobrante: Debe `1011` / Haber `7591` |
| `POST /api/asientos-contables/rendicion-fondo/{id}` | `RENDICION_FONDO_FIJO` | Debe `CategoriaEgreso` (agrupado por cuenta y CC) / Haber `FondoFijo` (`1021`) |
| `POST /api/asientos-contables/reposicion-fondo/{id}` | `REPOSICION_FONDO_FIJO` | Debe `FondoFijo` (`1021`) / Haber `Banco`/`Caja` (`1041`/`1011`) |
| `POST /api/asientos-contables/transferencia-bancaria/{id}` | `TRANSFERENCIA_BANCARIA` | Debe `CuentaDestino` (`1042`) / Haber `CuentaOrigen` (`1041`) |
| *(automático al operar)* | `DEPOSITO_CAJA_BANCO` | Debe `CuentaBancaria` (`1041`) / Haber `Caja` (`1011`) |
| *(automático al operar)* | `RETIRO_BANCO_CAJA` | Debe `Caja` (`1011`) / Haber `CuentaBancaria` (`1041`) |
| `POST /api/asientos-contables/comision-bancaria/{id}` | `COMISION_BANCARIA` | Debe `6391` (`Gastos bancarios`) / Haber `CuentaBancaria` (`1041`) |

Todos los asientos pasan a `Contabilizado` vía `POST /api/asientos-contables/{asientoContableId}/contabilizar` (con `rowVersion` y respeto de SoD) e impactan automáticamente en Libro Diario, Libro Mayor y Balance de Comprobación.

---

## 16. Recuperación y restablecimiento administrativo de contraseñas

- **Herramienta local de recuperación de emergencia (CLI):** `tools/ERP_ONEMASS_ADMIN_CLI` (`dotnet run --project tools/ERP_ONEMASS_ADMIN_CLI -- reset-password --usuario "<correo>"`). Solo opera en `Development` o cuando existe configuración explícita de recuperación administrativa; solicita contraseña nueva oculta, confirmación y motivo, revoca sesiones activas y registra auditoría sin exponer secretos.
- **Endpoint administrativo (`ADMIN_ERP` exclusivo):**
  - `POST /api/seguridad/usuarios/{usuarioId}/restablecer-password`
  - Cuerpo: `{ nuevaContrasena, confirmarContrasena, motivo, rowVersionUsuario }` (mín. 12 y máx. 64 caracteres; sin auto-restablecimiento `403`, con concurrencia optimista `409`, sin devolver contraseña ni hash, con revocación inmediata de sesiones en `SesionUsuario` y bitácora de auditoría).
- **Mejora futura planificada (fuera de Fase 3):** autoservicio de recuperación por correo electrónico mediante token temporal de un solo uso y canal seguro de entrega (Azure Communication Services / SendGrid) más pantallas Angular dedicadas.


---

# FASE 4 — Conciliación Bancaria, Asientos Manuales, Cierre Contable y Estados Financieros

## 17. Fase 4A — Conciliación Bancaria (`/api/conciliaciones-bancarias`)

- **Roles de lectura (`GET`):** `CONTADOR`, `CONTADOR_GENERAL`, `EJECUTOR_TESORERIA`, `AUDITOR`, `GERENCIA` (`ACCESO_GENERAL_PRUEBAS` solo en `Development`/`Testing`; `ADMIN_ERP` bloqueado con `403 Forbidden`).
- **Roles de escritura (`POST`):** `CONTADOR`, `CONTADOR_GENERAL`, `EJECUTOR_TESORERIA` (`AUDITOR`, `GERENCIA` y `ADMIN_ERP` bloqueados con `403 Forbidden`).
- **Enmascaramiento bancario obligatorio:** Ningún DTO de respuesta expone `NumeroCuenta` ni `CodigoCuentaInterbancario` completo. Siempre se devuelve `numeroCuentaEnmascarado` con formato `"****XXXX"` (últimos 4 caracteres; p. ej. `"****0-44"`).
- **Estados de `ConciliacionBancaria`:** `"Borrador"`, `"EnProceso"`, `"Cerrada"`.
- **Estados de `ExtractoBancarioLinea`:** `"Pendiente"`, `"Conciliada"`.

### 17.1 Listar conciliaciones y consultar detalle / partidas pendientes
- **`GET /api/conciliaciones-bancarias`**
  - **Query params opcionales:** `cuentaBancariaId` (`int`), `anio` (`int`), `mes` (`int`), `estado` (`Borrador` | `EnProceso` | `Cerrada`).
  - **Response (`200 OK`):** arreglo de `ConciliacionBancariaResumenDto`:
    ```json
    [
      {
        "conciliacionBancariaId": 1,
        "codigo": "CONC-202611-000001",
        "cuentaBancariaId": 1,
        "entidadBancariaNombre": "Banco de Crédito del Perú",
        "numeroCuentaEnmascarado": "****0-44",
        "monedaCodigo": "PEN",
        "anio": 2026,
        "mes": 11,
        "saldoInicialBanco": 0.00,
        "saldoFinalExtracto": 350.00,
        "saldoSegunLibros": 350.00,
        "diferencia": 0.00,
        "estado": "EnProceso",
        "totalLineas": 2,
        "lineasConciliadas": 1,
        "lineasPendientes": 1,
        "fechaCierreUtc": null,
        "rowVersion": "AAAAAAAACBM="
      }
    ]
    ```
- **`GET /api/conciliaciones-bancarias/{id}`**
  - **Response (`200 OK`):** `ConciliacionBancariaDetalleDto` (con `totalAbonosExtracto`, `totalCargosExtracto`, `saldoExtractoCalculado`, `abonosLibrosEnTransito`, `cargosLibrosEnTransito`, `abonosBancoNoRegistrados`, `cargosBancoNoRegistrados`, `diferenciaConciliada`, `observacion`, `cerradoPorUsuarioId`, `fechaCierreUtc`, `rowVersion`, `lineas[]`).
  - **Errores:** `401`, `403`, `404` si no existe.
- **`GET /api/conciliaciones-bancarias/{id}/partidas-pendientes`**
  - **Response (`200 OK`):** `PartidasPendientesConciliacionDto` (muestra `lineasExtractoPendientes[]` y `movimientosLibrosEnTransito[]` con `movimientoBancarioId`, `codigo`, `fechaOperacion`, `tipoMovimiento`, `cargo`, `abono`, `referencia`, `referenciaNormalizada`, `documentoOrigenTipo`, `documentoOrigenId`).
  - **Nota de integridad:** Cuando la conciliación está en estado `"Cerrada"`, `saldoSegunLibros` y `diferencia` permanecen congelados con la foto de cierre.

### 17.2 Crear conciliación mensual (`Borrador`)
- **`POST /api/conciliaciones-bancarias`**
  - **Regla de unicidad:** Índice único filtrado `UX_ConciliacionBancaria_Cuenta_Anio_Mes` por `(cuentaBancariaId, anio, mes)` activo. Un duplicado responde `409 Conflict`.
  - **Request (`CrearConciliacionBancariaDto`):**
    ```json
    {
      "cuentaBancariaId": 1,
      "anio": 2026,
      "mes": 11,
      "saldoInicialBanco": 0.00,
      "saldoFinalExtracto": 350.00,
      "observacion": "Conciliación noviembre 2026"
    }
    ```
  - **Response (`201 Created`):** `ConciliacionBancariaDetalleDto` con `estado: "Borrador"`, `codigo: "CONC-202611-000001"` y `Location: /api/conciliaciones-bancarias/{id}`.
  - **Errores:** `400` (`anio` fuera de `2000..2100`, `mes` fuera de `1..12`), `401`, `403`, `409` (duplicada activa), `422` (cuenta bancaria inexistente o inactiva).

### 17.3 Registrar líneas por JSON o importar CSV
- **`POST /api/conciliaciones-bancarias/{id}/lineas`**
  - **Request (`RegistrarLineasExtractoDto`):**
    ```json
    {
      "lineas": [
        {
          "fecha": "2026-11-21",
          "referencia": "OP-BCP-001",
          "descripcion": "Abono cliente",
          "cargo": 0.00,
          "abono": 350.00
        }
      ]
    }
    ```
  - **Reglas por línea:** `referencia` alfanumérica normalizable (máx. 100 chars), `descripcion` obligatoria (máx. 300 chars), exactamente uno entre `cargo > 0` o `abono > 0` (nunca ambos > 0 ni ambos = 0). Cambia `Borrador` -> `EnProceso`.
- **`POST /api/conciliaciones-bancarias/{id}/importar-csv`**
  - **Request (`ImportarExtractoCsvDto`):**
    ```json
    {
      "contenidoCsv": "Fecha;Referencia;Descripcion;Cargo;Abono\n2026-11-21;OP-001;Depósito cliente;0.00;350.00",
      "tieneEncabezado": true
    }
    ```
- **`POST /api/conciliaciones-bancarias/{id}/importar-csv-archivo?tieneEncabezado=true`**
  - **Content-Type:** `multipart/form-data` con campo `archivo` (máximo **5 MB**, no vacío).
  - **Reglas CSV:** Detecta delimitador `,` o `;` (soporta comillas `"..."` y BOM UTF-8). Encabezado exacto de 5 columnas: `Fecha,Referencia,Descripcion,Cargo,Abono`. Formatos de fecha admitidos: `yyyy-MM-dd`, `dd/MM/yyyy`, `yyyy/MM/dd`, `dd-MM-yyyy`. Montos en formato invariante con punto decimal (`CultureInfo.InvariantCulture`).
  - **Response (`200 OK`):** `ConciliacionBancariaDetalleDto`.
  - **Errores:** `400` (CSV/archivo inválido o montos inválidos), `404`, `409` (conciliación `Cerrada`).

### 17.4 Emparejamiento automático, manual y desemparejamiento
- **`POST /api/conciliaciones-bancarias/{id}/emparejar-automatico`**
  - **Request (`EmparejarAutomaticoDto`, body opcional):**
    ```json
    {
      "toleranciaDias": 3
    }
    ```
  - **Criterio de emparejamiento:** Coincidencia exacta de `cargo` y `abono`, coincidencia exacta de referencia normalizada (solo dígitos/letras en mayúsculas) y `|fechaExtracto - fechaOperacionMovimiento| <= toleranciaDias` (rango `0..30`, default `3`).
  - **Response (`200 OK`):** `ResultadoEmparejamientoAutomaticoDto` (`lineasEvaluadas`, `lineasEmparejadas`, `lineasPendientesRestantes`, `conciliacion`).
- **`POST /api/conciliaciones-bancarias/{id}/lineas/{lineaId}/emparejar`**
  - **Request (`EmparejarManualLineaDto`):**
    ```json
    {
      "movimientoBancarioId": 12
    }
    ```
  - **Reglas:** El movimiento debe pertenecer a la misma `cuentaBancariaId`, no estar `Anulado`, no estar conciliado en otra línea activa (`UX_ExtractoBancarioLinea_MovimientoBancario_Activa` -> `409`) y coincidir exactamente en `cargo` y `abono` (`422` si difiere). Marca `MovimientoBancario.Conciliado = true`.
- **`POST /api/conciliaciones-bancarias/{id}/lineas/{lineaId}/desemparejar`**
  - **Body:** vacío. Revierte la línea a `"Pendiente"` y actualiza `MovimientoBancario.Conciliado = false`.
  - **Errores:** `404` (conciliación, línea o movimiento inexistente), `409` (conciliación cerrada, ya conciliado/ya desemparejado), `422` (otra cuenta, anulado o monto incompatible).

### 17.5 Cerrar conciliación bancaria (`Cerrada`)
- **`POST /api/conciliaciones-bancarias/{id}/cerrar`**
  - **Request (`CerrarConciliacionBancariaDto`):**
    ```json
    {
      "rowVersion": "AAAAAAAACBM=",
      "observacion": "Conciliación revisada y conforme"
    }
    ```
  - **Response (`200 OK`):** `ConciliacionBancariaDetalleDto` con `estado: "Cerrada"`, `cerradoPorUsuarioId` y `fechaCierreUtc`. Bloquea futuras cargas, emparejamientos o recierres con `409 Conflict`.

---

## 18. Fase 4B — Consulta Paginada, Asientos Manuales, Ajustes y Reversiones (`/api/asientos-contables`)

- **Roles de lectura (`GET`):** `CONTADOR`, `CONTADOR_GENERAL`, `AUDITOR`, `GERENCIA` (`ADMIN_ERP` y `EJECUTOR_TESORERIA` bloqueados con `403`).
- **Roles de escritura (`POST` / `PUT`):** `CONTADOR`, `CONTADOR_GENERAL` (excepto contabilización de `CIERRE_EJERCICIO`, reservada exclusivamente a `CONTADOR_GENERAL`; roles `AUDITOR`, `GERENCIA`, `ADMIN_ERP` bloqueados con `403`).
- **Estados `AsientoContable`:** `Borrador` (0), `Propuesto` (1), `Validado` (2), `Contabilizado` (3), `Observado` (4), `Anulado` (5), `Revertido` (6).

### 18.1 Listado paginado y detalle por ID
- **`GET /api/asientos-contables`**
  - **Query params:** `ejercicio` (`2000..2100`), `periodo` (`YYYY-MM`), `fechaDesde` (`yyyy-MM-dd`), `fechaHasta` (`yyyy-MM-dd`), `estado` (`Propuesto`, `Contabilizado`, etc.), `tipoOperacion` (ej. `ASIENTO_MANUAL`, `AJUSTE_CONTABLE`, `REVERSION_ASIENTO`), `numeroAsiento` (búsqueda parcial), `sucursalId`, `pagina` (default `1`), `tamanoPagina` (default `20`, máx. `200`).
  - **Response (`200 OK`):** `AsientoContablePaginadoDto`:
    ```json
    {
      "pagina": 1,
      "tamanoPagina": 20,
      "totalRegistros": 1,
      "totalPaginas": 1,
      "totalDebeConsulta": 250.00,
      "totalHaberConsulta": 250.00,
      "items": [
        {
          "asientoContableId": 19,
          "numeroAsiento": "MAN-2026-00000019",
          "fechaContable": "2026-11-26",
          "tipoOperacionCodigo": "ASIENTO_MANUAL",
          "monedaCodigo": "PEN",
          "glosa": "Provisión mensual de energía eléctrica",
          "totalDebe": 250.00,
          "totalHaber": 250.00,
          "estado": "Propuesto",
          "fechaCreacion": "2026-11-26T20:00:00Z",
          "creador": "Contador Principal",
          "fechaModificacion": null,
          "habilitado": true,
          "rowVersion": "AAAAAAAACDA=",
          "pagoProveedorId": null,
          "ordenPagoId": null,
          "referenciaBancaria": null,
          "detalles": [
            {
              "asientoContableDetalleId": 41,
              "cuentaContableId": 18,
              "codigoCuenta": "636",
              "nombreCuenta": "Servicios básicos",
              "naturalezaCodigo": "DEUDORA",
              "centroCostoId": 1,
              "codigoCentroCosto": "CC-01",
              "nombreCentroCosto": "Tienda Centro",
              "debe": 250.00,
              "haber": 0.00,
              "referencia": "REC-LUZ-11",
              "sucursalId": 1
            }
          ],
          "tipoCambio": 1.000000,
          "periodoContableId": 1,
          "sucursalId": 1,
          "creadoPorUsuarioId": 5,
          "modificadoPorUsuarioId": null,
          "asientoReversadoId": null,
          "numeroAsientoReversado": null,
          "asientoReversionId": null,
          "numeroAsientoReversion": null
        }
      ]
    }
    ```
- **`GET /api/asientos-contables/{asientoContableId}`**
  - **Response (`200 OK`):** `AsientoContableConsultaDto` (misma estructura de detalle; `404` si no existe o fuera de alcance territorial).

### 18.2 Crear y editar asiento manual o ajuste (`Propuesto`)
- **`POST /api/asientos-contables/manual`** (`201 Created`)
  - **`tipoOperacionCodigo` permitidos:** `"ASIENTO_MANUAL"` (numeración `MAN-YYYY-00000000`) o `"AJUSTE_CONTABLE"` (`AJU-YYYY-00000000`). Siempre se crea en estado `"Propuesto"`.
  - **Request (`CrearAsientoManualDto`):**
    ```json
    {
      "tipoOperacionCodigo": "ASIENTO_MANUAL",
      "fechaContable": "2026-11-26",
      "monedaCodigo": "PEN",
      "tipoCambio": 1.000000,
      "sucursalId": 1,
      "glosa": "Provisión mensual de energía eléctrica",
      "lineas": [
        {
          "cuentaContableId": 18,
          "centroCostoId": 1,
          "sucursalId": 1,
          "debe": 250.00,
          "haber": 0.00,
          "referencia": "REC-LUZ-11"
        },
        {
          "cuentaContableId": 10,
          "centroCostoId": null,
          "sucursalId": 1,
          "debe": 0.00,
          "haber": 250.00,
          "referencia": "PROV-LUZ-11"
        }
      ]
    }
    ```
  - **Validaciones estrictas (`400` / `403` / `422`):**
    - Período contable correspondiente a `fechaContable` existente y `Abierto` (`422` si cerrado/inexistente).
    - Mínimo 2 líneas; cada línea con `Debe > 0` xor `Haber > 0`; `TotalDebe == TotalHaber > 0`.
    - Cuentas habilitadas, estado `"ACTIVA"` y `PermiteMovimiento == true` (`422`).
    - `centroCostoId` obligatorio cuando `CuentaContable.RequiereCentroCosto == true` (`422`).
    - `tipoCambio > 0` obligatorio cuando la moneda no es moneda base / `"PEN"` (`422`).
    - Alcance territorial en `sucursalId` de cabecera y líneas (`403` si no autorizado); usuarios sin alcance global deben enviar `sucursalId`.
- **`PUT /api/asientos-contables/{asientoContableId}/manual`** (`200 OK`)
  - **Request (`EditarAsientoManualDto`):** Mismos campos que `CrearAsientoManualDto` más `rowVersion` (Base64 obligatorio).
  - **Reglas:** Solo editable si `tipoOperacionCodigo` es `ASIENTO_MANUAL` o `AJUSTE_CONTABLE` y `estado == "Propuesto"` (`409` en `Contabilizado`, asientos automáticos, reversiones o `rowVersion` obsoleto). Asientos corporativos (`sucursalId == null`) solo pueden editarse con alcance global (`403`).

### 18.3 Contabilizar asiento (`Propuesto -> Contabilizado`)
- **`POST /api/asientos-contables/{asientoContableId}/contabilizar`**
  - **Request (`ContabilizarAsientoDto`):** `{ "rowVersion": "AAAAAAAACDA=" }`
  - **Segregación de funciones (SoD):** Bloquea con `403` si el usuario fue el actor operativo del documento origen (pago proveedor, cobranza, ingreso, egreso, transferencia, rendición o reposición).
  - **Regla de cierre anual:** Si `tipoOperacionCodigo == "CIERRE_EJERCICIO"`, exige rol **`CONTADOR_GENERAL`** (`403` para `CONTADOR`) y valida que todos los períodos del ejercicio estén `Cerrado` y no existan otros asientos `Propuesto` en el año.
  - **Idempotencia:** Si el asiento ya estaba `Contabilizado` y el `rowVersion` coincide, devuelve `200 OK` con `tipoResultado: "EXISTENTE"` (primera vez: `"CONTABILIZADO"`).

### 18.4 Reversar asiento contabilizado (`REVERSION_ASIENTO`)
- **`POST /api/asientos-contables/{asientoContableId}/reversar`**
  - **Request (`ReversarAsientoContableDto`):**
    ```json
    {
      "fechaReversion": "2026-11-26",
      "periodoReversionId": 1,
      "motivo": "Corrección de centro de costo en provisión",
      "rowVersion": "AAAAAAAACDE="
    }
    ```
  - **Reglas de negocio:**
    - Solo aplica sobre asientos en estado `"Contabilizado"` (`409` en `Propuesto`).
    - No modifica ni elimina el asiento original; genera un asiento espejo `REV-YYYY-00000000` (`tipoOperacionCodigo: "REVERSION_ASIENTO"`, `asientoReversadoId`) invirtiendo `Debe <-> Haber` y conservando cuentas, centros de costo, moneda y tipo de cambio.
    - `periodoReversionId` debe estar `"Abierto"` y coincidir en año/mes con `fechaReversion` (`422` si cerrado, `400` si fecha no pertenece al período).
    - **Idempotencia e inmunidad a doble reversión:** Mismo motivo + misma fecha + mismo período devuelve `200 OK` (`tipoResultado: "EXISTENTE"`); primera reversión devuelve `201 Created` (`tipoResultado: "CREADO"`). Cualquier segundo intento distinto sobre el mismo asiento devuelve `409 Conflict` (`UX_AsientoContable_AsientoReversado_Activo`).

---

## 19. Fase 4C — Prevalidación, Cierre, Reapertura y Cierre Anual (`/api/periodos-contables`)

- **Roles por endpoint:**
  - `GET /api/periodos-contables`, `GET /api/periodos-contables/{id}`, `GET /api/periodos-contables/{id}/prevalidacion-cierre`: `CONTADOR`, `CONTADOR_GENERAL`, `AUDITOR`, `GERENCIA`.
  - `POST /api/periodos-contables`: `CONTADOR`, `CONTADOR_GENERAL`.
  - `POST /api/periodos-contables/{id}/cerrar`, `POST /api/periodos-contables/ejercicio/{anio}/asiento-cierre`, `PATCH /api/periodos-contables/{id}/estado`: **`CONTADOR_GENERAL` exclusivo** (`CONTADOR`, `AUDITOR`, `GERENCIA`, `ADMIN_ERP` bloqueados con `403`).
  - `POST /api/periodos-contables/{id}/reabrir`: **`CONTADOR_GENERAL` y `GERENCIA`** (`CONTADOR`, `AUDITOR`, `ADMIN_ERP` bloqueados con `403`).

### 19.1 Prevalidación del cierre mensual
- **`GET /api/periodos-contables/{id}/prevalidacion-cierre`**
  - **Response (`200 OK`):** `PrevalidacionCierrePeriodoDto`:
    ```json
    {
      "periodoContableId": 1,
      "anio": 2026,
      "mes": 11,
      "estadoActual": "Abierto",
      "asientosPropuestosPendientes": 0,
      "sesionesCajaAbiertas": 0,
      "conciliacionesBancariasNoCerradas": 0,
      "balanceComprobacion": {
        "totalMovimientoDebe": 1600.65,
        "totalMovimientoHaber": 1600.65,
        "totalSaldoFinalDebe": 658.56,
        "totalSaldoFinalHaber": 658.56,
        "cuadraMovimientos": true,
        "cuadraSaldos": true
      },
      "cuadraMovimientos": true,
      "cuadraSaldos": true,
      "bloqueos": [],
      "advertencias": [
        "Hay 1 cuenta(s) bancaria(s) con movimientos en el período que aún no registran conciliación bancaria mensual."
      ],
      "puedeCerrar": true
    }
    ```
  - **Códigos de bloqueo posibles (`bloqueos[].codigo`):** `PERIODO_INACTIVO`, `PERIODO_NO_ABIERTO`, `ASIENTOS_PROPUESTOS_PENDIENTES`, `SESIONES_CAJA_ABIERTAS`, `CONCILIACIONES_BANCARIAS_PENDIENTES`, `BALANCE_DESCUADRADO`.

### 19.2 Cerrar período mensual (`CONTADOR_GENERAL`)
- **`POST /api/periodos-contables/{id}/cerrar`**
  - **Request (`CerrarPeriodoContableDto`):**
    ```json
    {
      "rowVersion": "AAAAAAAAB+E=",
      "fechaCierre": "2026-11-30"
    }
    ```
  - **Reglas:** Re-ejecuta la prevalidación dentro de transacción; si `puedeCerrar == false` responde `409 Conflict`. Valida que `fechaCierre` (opcional) pertenezca al año/mes del período (`400`). Exige `rowVersion` Base64 de 8 bytes (`409` si obsoleto).
  - **Idempotencia:** Si ya estaba `Cerrado` con el `rowVersion` vigente, devuelve `200 OK` con `tipoResultado: "EXISTENTE"`. Al cerrar por primera vez devuelve `200 OK` con `tipoResultado: "CERRADO"`, actualiza `PeriodoContable` y agrega fila en `PeriodoContableHistorial` (`accion: "CIERRE"`).
  - **Nota sobre `PATCH /api/periodos-contables/{id}/estado`:** Endpoint heredado de mantenimiento; restringido igualmente a `CONTADOR_GENERAL`. Para flujos de Frontend usar siempre `/prevalidacion-cierre`, `/cerrar` y `/reabrir`.

### 19.3 Reabrir período cerrado (`CONTADOR_GENERAL` o `GERENCIA`)
- **`POST /api/periodos-contables/{id}/reabrir`**
  - **Request (`ReabrirPeriodoContableDto`):**
    ```json
    {
      "motivo": "Reapertura autorizada para registrar ajuste contable de servicios",
      "rowVersion": "AAAAAAAACFM="
    }
    ```
  - **Validaciones:** `motivo` obligatorio de **10 a 500 caracteres** (`400`), `rowVersion` vigente (`409` si cambió), estado previo `"Cerrado"` (`409` si ya estaba abierto).
  - **Response (`200 OK`):** `OperacionPeriodoContableRespuestaDto` con `tipoResultado: "REABIERTO"`, nuevo `periodo.rowVersion` y `ultimoEvento` (`accion: "REAPERTURA"`, `estadoAnterior: "Cerrado"`, `estadoNuevo: "Abierto"`, `motivo`, `usuarioId`).

### 19.4 Asiento de cierre del ejercicio anual (`CONTADOR_GENERAL`)
- **`POST /api/periodos-contables/ejercicio/{anio}/asiento-cierre`**
  - **Body:** vacío.
  - **Precondiciones:** Al menos un período habilitado en `anio`, **ningún** período habilitado del ejercicio en estado `"Abierto"` (`409`), **ningún** asiento `"Propuesto"` pendiente en `anio` (`409`), y existencia de saldos contabilizados en cuentas de clases 6 o 7 (`422` si no hay saldos).
  - **Dinámica contable:** Cancela saldos acumulados del ejercicio en cuentas de clases 6 y 7 contra la cuenta de resultado configurada (`891`) y traslada la utilidad o pérdida neta a resultados acumulados (`591`). Conserva `centroCostoId` cuando la cuenta de clase 6/7 lo exige.
  - **Estado e idempotencia:** Se crea como `"Propuesto"` (`201 Created`, `tipoResultado: "CREADO"`, `CIE-YYYY-00000000`). Un reintento devuelve `200 OK` (`tipoResultado: "EXISTENTE"`) con el mismo resumen (`totalIngresos`, `totalGastos`, `resultadoEjercicio`) y asiento. Luego se contabiliza con `POST /api/asientos-contables/{asientoContableId}/contabilizar` por `CONTADOR_GENERAL`.

---

## 20. Fase 4D — Estados Financieros Oficiales (`/api/contabilidad`)

Todos los endpoints siguientes admiten únicamente `GET` para **`CONTADOR`, `CONTADOR_GENERAL`, `AUDITOR`, `GERENCIA`** (`ADMIN_ERP` y otros roles operativos bloqueados con `403`). Trabajan **exclusivamente** con asientos `Habilitado == true` y `Estado == Contabilizado`, validando alcance territorial en `sucursalId`.

Las exportaciones `/exportar` entregan CSV con **UTF-8 BOM**, separador **`;`**, números decimales con punto (`CultureInfo.InvariantCulture`), cabecera de trazabilidad (`Reporte`, `GeneradoUTC`, `Usuario`, `Moneda`, `Filtros`) y neutralización automática de **CSV Injection** (prefijo `'` si un valor inicia con `=`, `+`, `-`, `@`, `\t`, `\r`).

### 20.1 Estado de Situación Financiera
- **`GET /api/contabilidad/estado-situacion-financiera`**
- **`GET /api/contabilidad/estado-situacion-financiera/exportar`**
- **Query params:** `fechaCorte` (`yyyy-MM-dd`), `ejercicio` (`2000..2100`), `sucursalId`, `monedaCodigo`.
- **Clasificación PCGE explícita:**
  - Excluye cuentas de orden (`0*` / `TipoCuenta = ORDEN`).
  - Excepción `422` (Anticipos a proveedores): `ActivoCorriente`.
  - Tributos `4011*`: saldo neto deudor -> `ActivoCorriente` (*Crédito fiscal por tributos*); acreedor -> `PasivoCorriente` (*Tributos por pagar*).
  - Activo Corriente: `10*`, `12*`, `14*`, `16*`, `17*`, `18*`, `2*` (incluyendo contra-cuenta `29*` con signo neto negativo).
  - Activo No Corriente: `3*` (incluyendo contra-cuenta `39*` depreciación acumulada con signo neto negativo).
  - Pasivo No Corriente: `45*`, `49*`.
  - Pasivo Corriente: `40*` (acreedor), `41*`, `42*` (excepto `422`), `43*`, `44*`, `46*`, `47*`, `48*`.
  - Patrimonio (`5*`): `50*` Capital, `58*` Reservas, `59*` Resultados acumulados + `resultadoEjercicio` (neto acumulado de clases `6`, `7`, `8`, `9` aún no trasladado a `591`).
- **Response (`200 OK`):** `EstadoSituacionFinancieraDto` (`activoCorriente`, `activoNoCorriente`, `pasivoCorriente`, `pasivoNoCorriente`, `patrimonio`, `resultadoEjercicio`, `totalActivo`, `totalPasivo`, `totalPatrimonio`, `totalPasivoYPatrimonio`, `diferencia`, `cuadra`).
  ```json
  {
    "fechaCorte": "2026-11-30",
    "ejercicio": 2026,
    "sucursalId": null,
    "monedaCodigo": "PEN",
    "activoCorriente": { "codigo": "ACTIVO_CORRIENTE", "nombre": "Activo Corriente", "subtotal": 4658.56, "lineas": [] },
    "activoNoCorriente": { "codigo": "ACTIVO_NO_CORRIENTE", "nombre": "Activo No Corriente", "subtotal": 0.00, "lineas": [] },
    "pasivoCorriente": { "codigo": "PASIVO_CORRIENTE", "nombre": "Pasivo Corriente", "subtotal": 208.56, "lineas": [] },
    "pasivoNoCorriente": { "codigo": "PASIVO_NO_CORRIENTE", "nombre": "Pasivo No Corriente", "subtotal": 0.00, "lineas": [] },
    "patrimonio": { "codigo": "PATRIMONIO", "nombre": "Patrimonio", "subtotal": 4000.00, "lineas": [] },
    "resultadoEjercicio": 450.00,
    "totalActivo": 4658.56,
    "totalPasivo": 208.56,
    "totalPatrimonio": 4450.00,
    "totalPasivoYPatrimonio": 4658.56,
    "diferencia": 0.00,
    "cuadra": true
  }
  ```

### 20.2 Estado de Resultados
- **`GET /api/contabilidad/estado-resultados`**
- **`GET /api/contabilidad/estado-resultados/exportar`**
- **Query params:** `ejercicio`, `periodo` (`YYYY-MM` o `MM` junto con `ejercicio`; devuelve `400` si el año de `periodo` contradice `ejercicio`), `fechaDesde`, `fechaHasta`, `sucursalId`, `centroCostoId`, `monedaCodigo`.
- **Regla de cierre anual:** Excluye asientos con `tipoOperacionCodigo == "CIERRE_EJERCICIO"` para no anular los saldos de resultados del ejercicio consultado.
- **Agrupación PCGE:** `70`/`74` -> `IngresosOperacionales`; `69`/`60`/`61` -> `CostoVentas`; `631`/`95` -> `GastosVentas`; `6391`/`67` -> `GastosFinancieros`; `62`/`63` restantes/`64`/`68`/`94` -> `GastosAdministrativos`; `73`/`75`/`76` -> `OtrosIngresosOperativos`; `77` -> `IngresosFinancieros`; `65`/`66` -> `OtrosGastosOperativos`; `88` -> `ImpuestoRenta`.
- **Response (`200 OK`):** `EstadoResultadosDto`:
  ```json
  {
    "ejercicio": 2026,
    "periodo": "2026-11",
    "fechaDesde": "2026-11-01",
    "fechaHasta": "2026-11-30",
    "sucursalId": null,
    "centroCostoId": null,
    "monedaCodigo": "PEN",
    "ingresosOperacionales": 600.00,
    "costoVentas": 0.00,
    "utilidadBruta": 600.00,
    "gastosVentas": 0.00,
    "gastosAdministrativos": 150.00,
    "otrosIngresosOperativos": 0.00,
    "otrosGastosOperativos": 0.00,
    "otrosIngresos": 0.00,
    "otrosGastos": 0.00,
    "ingresosFinancieros": 0.00,
    "gastosFinancieros": 0.00,
    "resultadoOperativo": 450.00,
    "resultadoAntesImpuestos": 450.00,
    "impuestoRenta": 0.00,
    "resultadoNeto": 450.00,
    "secciones": []
  }
  ```

### 20.3 Estado de Flujo de Efectivo (Método Directo)
- **`GET /api/contabilidad/flujo-efectivo`**
- **`GET /api/contabilidad/flujo-efectivo/exportar`**
- **Query params:** `ejercicio`, `periodo` (`YYYY-MM` o `MM` con `ejercicio`), `fechaDesde`, `fechaHasta`, `sucursalId`, `monedaCodigo`.
- **Reglas clave:**
  - Fuente única contable: `AsientoContableDetalle` contabilizados sobre cuentas `10*` habilitadas y con `PermiteMovimiento == true` (nunca suma paralelamente `MovimientoCaja` ni `MovimientoBancario`, evitando duplicidad).
  - Excluye movimientos internos entre cuentas `10*` (donde la suma neta de efectivo dentro del asiento es `0.00`, contabilizado en `movimientosInternosExcluidos`).
  - Clasificación por contrapartida / operación: `3*` o `COMPRA_ACTIVO_FIJO` -> `Inversion`; `44*`/`45*`/`5*` -> `Financiamiento`; resto -> `Operacion`.
  - Conciliación automática con `DALibrosContables.ConsultarLibroMayorAsync(CuentaCodigo="10")`: `saldoFinal == saldoFinalLibroMayor`, `diferenciaConciliacion == 0.00`, `conciliado == true`.
  - CSV exportado: tabla de 9 columnas exactas (`Actividad;Fecha;NumeroAsiento;TipoOperacion;Contrapartida;Glosa;Entrada;Salida;Neto`) tanto en detalle como en filas de totales.

---

## 21. Matriz Consolidada de Seguridad, Roles y Códigos HTTP (Fase 4)

| Recurso / Endpoint | `CONTADOR` | `CONTADOR_GENERAL` | `EJECUTOR_TESORERIA` | `AUDITOR` | `GERENCIA` | `ADMIN_ERP` |
|---|---|---|---|---|---|---|
| `GET /api/conciliaciones-bancarias*` | 200 | 200 | 200 | 200 | 200 | 403 |
| `POST /api/conciliaciones-bancarias*` | 200/201 | 200/201 | 200/201 | 403 | 403 | 403 |
| `GET /api/asientos-contables*` | 200 | 200 | 403 | 200 | 200 | 403 |
| `POST /api/asientos-contables/manual` / `PUT /{id}/manual` / `POST /{id}/reversar` | 200/201 | 200/201 | 403 | 403 | 403 | 403 |
| `POST /api/asientos-contables/{id}/contabilizar` (operaciones normales) | 200* | 200* | 403 | 403 | 403 | 403 |
| `POST /api/asientos-contables/{id}/contabilizar` (`CIERRE_EJERCICIO`) | 403 | 200 | 403 | 403 | 403 | 403 |
| `GET /api/periodos-contables*` y `/prevalidacion-cierre` | 200 | 200 | 403 | 200 | 200 | 403 |
| `POST /api/periodos-contables` | 201 | 201 | 403 | 403 | 403 | 403 |
| `POST /api/periodos-contables/{id}/cerrar` y `PATCH /{id}/estado` | 403 | 200 | 403 | 403 | 403 | 403 |
| `POST /api/periodos-contables/ejercicio/{anio}/asiento-cierre` | 403 | 200/201 | 403 | 403 | 403 | 403 |
| `POST /api/periodos-contables/{id}/reabrir` | 403 | 200 | 403 | 403 | 200 | 403 |
| `GET /api/contabilidad/estado-situacion-financiera*`, `/estado-resultados*`, `/flujo-efectivo*` | 200 | 200 | 403 | 200 | 200 | 403 |

\* Sujeto a segregación de funciones (SoD): el actor que ejecutó el documento origen recibe `403 Forbidden`.
- **`ACCESO_GENERAL_PRUEBAS`:** Habilitado **únicamente** en entornos `Development` y `Testing`. En cualquier otro entorno (`Production`, `Staging`), `Program.cs` elimina el claim antes de la autorización y `AccesoModulosApi.Permitido` retorna `false`.
- **Códigos HTTP globales Fase 4:** `200 OK` (consulta / operación / reintento idempotente `EXISTENTE`), `201 Created` (`CREADO`), `400 Bad Request` (validación DTO, formato CSV, Base64 o filtros incompatibles), `401 Unauthorized` (sin sesión), `403 Forbidden` (rol, `ADMIN_ERP`, alcance de sucursal o SoD), `404 Not Found` (recurso inexistente o fuera de alcance), `409 Conflict` (concurrencia `RowVersion`, estado cerrado/incompatible, duplicado activo o bloqueo de prevalidación), `422 Unprocessable Entity` (regla contable o de negocio: descuadre, período cerrado, falta centro de costo o tipo de cambio, cuenta sin movimiento o importe incompatible).

---

## 22. Activos Fijos — Integración Contable y Depreciación Automática (Fase 5A)

> **Base route:** `/api/contabilidad/activos-fijos`
> **Alcance implementado en Fase 5A:** Parametrización contable por `ClaseActivo`, capitalización inicial, mejoras capitalizables, transferencia de centro de costo, suspensión/reanudación de depreciación, simulación previa, depreciación individual y masiva mensual (`LINEA_RECTA`), reversión controlada, cronograma proyectado/ejecutado e historial contable completo con trazabilidad a `AsientoContable`.
> **Pendiente para fases posteriores:** Baja contable y revaluación de activos fijos; módulos tributarios (notas de crédito, IGV, detracciones, PLE/SIRE).

### 22.1 Reglas Generales y PCGE Dinámico
- **Cuentas de depreciación (`68` / `681`):** `PlanContablePcgeService.CargarCatalogoVersionadoAsync` siembra sin destruir datos existentes la cuenta `68` (`Valuación y deterioro de activos y provisiones`, `GASTO`, nivel 2) y `681` (`Depreciación`, `GASTO`, nivel 3, `PermiteMovimiento=true`, `RequiereCentroCosto=true`).
- **Sin cuentas fijas ni porcentajes hardcodeados:** Toda capitalización, mejora y depreciación resuelve cuentas, centro de costo, vida útil, método, política de inicio y valor residual desde `ParametrizacionContableActivoFijo` vigente para la `ClaseActivoId` del activo (y overrides opcionales permitidos en la capitalización).
- **Cierre y SoD:** Todos los asientos contables se crean en estado `Propuesto` (`CAPITALIZACION_ACTIVO_FIJO`, `MEJORA_ACTIVO_FIJO`, `DEPRECIACION_ACTIVO_FIJO`) y requieren contabilización posterior vía `POST /api/asientos-contables/{id}/contabilizar` respetando segregación de funciones (SoD) y períodos contables abiertos (`ABIERTO` / `REABIERTO`).

### 22.2 Parametrización Contable por Clase de Activo
- **`GET /api/contabilidad/activos-fijos/parametrizaciones?claseActivoId=&soloActivas=false`** (`CONTADOR`, `CONTADOR_GENERAL`, `AUDITOR`, `GERENCIA`) -> `200 OK`: `ParametrizacionActivoFijoDto[]`.
- **`GET /api/contabilidad/activos-fijos/parametrizaciones/{id}`** (`CONTADOR`, `CONTADOR_GENERAL`, `AUDITOR`, `GERENCIA`) -> `200 OK` / `404 Not Found`.
- **`POST /api/contabilidad/activos-fijos/parametrizaciones`** (`CONTADOR_GENERAL`) -> `201 Created` (`ParametrizacionActivoFijoDto`).
- **`PUT /api/contabilidad/activos-fijos/parametrizaciones/{id}`** (`CONTADOR_GENERAL`) -> `200 OK` (exige `rowVersion` Base64; `409 Conflict` ante concurrencia o solapamiento de vigencias activas para la misma `ClaseActivoId`).

**Request `POST / PUT` (`GuardarParametrizacionActivoFijoDto` / `ActualizarParametrizacionActivoFijoDto`):**
```json
{
  "claseActivoId": 2,
  "cuentaActivoId": 20,
  "cuentaDepreciacionAcumuladaId": 24,
  "cuentaGastoDepreciacionId": 81,
  "cuentaOrigenCapitalizacionPorDefectoId": 37,
  "centroCostoId": 1,
  "vidaUtilMeses": 48,
  "metodoDepreciacion": "LINEA_RECTA",
  "politicaInicioDepreciacion": "MES_CAPITALIZACION",
  "valorResidualPorDefecto": 0.00,
  "porcentajeValorResidual": 10.00,
  "fechaInicioVigencia": "2026-01-01",
  "fechaFinVigencia": null,
  "activo": true,
  "rowVersion": "AAAAAAAAB9E="
}
```
> Nota: En `POST` se omite `rowVersion`. Valores válidos: `metodoDepreciacion = "LINEA_RECTA"`, `politicaInicioDepreciacion = "MES_CAPITALIZACION" | "MES_SIGUIENTE" | "PRORRATA_DIARIA"`.
> Validaciones contables: todas las cuentas deben estar habilitadas, activas y con `PermiteMovimiento == true`; `cuentaActivoId` naturaleza `ACTIVO`, `cuentaDepreciacionAcumuladaId` `ACTIVO` (regularizadora/acreedora `39*` o cuenta explícita de clase `ACTIVO`), `cuentaGastoDepreciacionId` `GASTO` o `COSTO`; si `cuentaGastoDepreciacionId` tiene `RequiereCentroCosto == true`, `centroCostoId` (en la parametrización o en el activo) resulta obligatorio al depreciar.

### 22.3 Pendientes de Capitalización y Capitalización Contable
- **`GET /api/contabilidad/activos-fijos/pendientes-capitalizacion?claseActivoId=`** (`CONTADOR`, `CONTADOR_GENERAL`, `AUDITOR`, `GERENCIA`) -> `200 OK`: `ActivoPendienteCapitalizacionDto[]` (filtrado por sucursal autorizada del usuario).
- **`POST /api/contabilidad/activos-fijos/{activoFijoId}/capitalizar`** (`CONTADOR`, `CONTADOR_GENERAL`):
  - **Idempotencia:** Si el activo ya fue capitalizado con `AsientoCapitalizacionId != null` y estado `ACTIVO`/`DEPRECIADO_TOTAL`, devuelve `200 OK` con `tipoResultado: "EXISTENTE"` sin duplicar el asiento. En creación nueva devuelve `201 Created` con `tipoResultado: "CREADO"`.
  - **Concurrencia:** Exige `rowVersion` Base64 (`409 Conflict` si está obsoleto).
  - **Asiento generado (`Propuesto`, `CAPITALIZACION_ACTIVO_FIJO`):**
    - `Debe`: `CuentaActivo` por `ValorAdquisicion + CostosAdicionalesCapitalizables`.
    - `Haber`: `CuentaOrigen` (del DTO o `CuentaOrigenCapitalizacionPorDefectoId` de la parametrización) por el mismo importe.

**Request (`CapitalizarActivoContableDto`):**
```json
{
  "rowVersion": "AAAAAAAAB9E=",
  "fechaCapitalizacion": "2026-11-01",
  "fechaInicioDepreciacion": "2026-11-01",
  "cuentaOrigenId": 37,
  "centroCostoId": 1,
  "costosAdicionalesCapitalizables": 0.00,
  "valorResidual": 250.00,
  "vidaUtilMeses": 48,
  "metodoDepreciacion": "LINEA_RECTA",
  "politicaInicioDepreciacion": "MES_CAPITALIZACION",
  "documentoOrigen": "FAC-F001-000123",
  "observacion": "Capitalización inicial del activo"
}
```

### 22.4 Gestión Posterior: Mejoras, Transferencia de Centro de Costo y Suspensión
- **`POST /api/contabilidad/activos-fijos/{activoFijoId}/mejoras`** (`CONTADOR`, `CONTADOR_GENERAL`) -> `201 Created` (`MejoraActivoRespuestaDto`).
  - Incrementa `ValorAdquisicion` y `TotalMejorasCapitalizadas`, opcionalmente extiende `VidaUtilMeses`, registra `MovimientoActivoFijo` (`MEJORA_CAPITALIZABLE`) y crea asiento `Propuesto` (`MEJORA_ACTIVO_FIJO`: `Debe` CuentaActivo / `Haber` CuentaOrigen).
  - La nueva base depreciable aplica prospectivamente desde los siguientes períodos sin alterar depreciaciones pasadas.
- **`POST /api/contabilidad/activos-fijos/{activoFijoId}/transferir-centro-costo`** (`CONTADOR`, `CONTADOR_GENERAL`) -> `200 OK` (`TransferenciaCentroCostoActivoRespuestaDto`).
  - Actualiza `CentroCostoId` y registra `MovimientoActivoFijo` (`TRASLADO_CENTRO_COSTO`). Las depreciaciones futuras imputarán el gasto al nuevo centro de costo.
- **`POST /api/contabilidad/activos-fijos/{activoFijoId}/suspender-depreciacion`** (`CONTADOR`, `CONTADOR_GENERAL`) -> `200 OK` (`EstadoSuspensionDepreciacionRespuestaDto`).
- **`POST /api/contabilidad/activos-fijos/{activoFijoId}/reanudar-depreciacion`** (`CONTADOR`, `CONTADOR_GENERAL`) -> `200 OK` (`EstadoSuspensionDepreciacionRespuestaDto`).

### 22.5 Depreciación Mensual: Simulación, Individual, Masiva y Reversión
- **Fórmulas (`LINEA_RECTA`):**
  - `BaseDepreciable = ValorAdquisicion - ValorResidual`.
  - `SaldoPendiente = BaseDepreciable - DepreciacionAcumulada`.
  - `CuotaBase = BaseDepreciable / VidaUtilMeses`.
  - **Políticas de inicio (`politicaInicioDepreciacion`):**
    - `MES_CAPITALIZACION`: inicia el mismo mes de `FechaInicioDepreciacion` (mes completo).
    - `MES_SIGUIENTE`: inicia el mes calendario posterior a `FechaInicioDepreciacion`.
    - `PRORRATA_DIARIA`: en el primer mes activo calcula `CuotaBase * (DiasRestantesIncluyendoInicio / DiasDelMes)`.
  - **Ajuste de redondeo final:** Cuando el saldo pendiente restante es menor o igual a `CuotaBase` (incluyendo tolerancia de residuo `<= 0.05` al cierre de vida útil), la última cuota toma exactamente `SaldoPendiente` para que `DepreciacionAcumulada == BaseDepreciable` sin superar jamás la base depreciable y marcando el activo en estado `DEPRECIADO_TOTAL`.
- **`POST /api/contabilidad/activos-fijos/depreciacion/simular`** (`CONTADOR`, `CONTADOR_GENERAL`, `AUDITOR`, `GERENCIA`) -> `200 OK` (`SimulacionDepreciacionRespuestaDto`). No persiste registros ni asientos; lista elegibles (`Items`) y `Omitidos` con `CodigoMotivo` (`DADO_DE_BAJA`, `PENDIENTE_CAPITALIZAR`, `TOTALMENTE_DEPRECIADO`, `DEPRECIACION_SUSPENDIDA`, `YA_DEPRECIADO_PERIODO`, `SIN_PARAMETRIZACION_VIGENTE`, `ANTES_DE_INICIO_DEPRECIACION`).
- **`POST /api/contabilidad/activos-fijos/{activoFijoId}/depreciar`** (`CONTADOR`, `CONTADOR_GENERAL`):
  - **Idempotencia:** Si ya existe depreciación activa (estado `!= "REVERTIDA"`) para `(activoFijoId, anio, mes)`, retorna `200 OK` (`tipoResultado: "EXISTENTE"`). En cálculo nuevo retorna `201 Created` (`tipoResultado: "CREADO"`).
  - **Asiento generado (`Propuesto`, `DEPRECIACION_ACTIVO_FIJO`):**
    - `Debe`: `CuentaGastoDepreciacion` (con `CentroCostoId`).
    - `Haber`: `CuentaDepreciacionAcumulada`.
  - **Sincronización automática:** Al ejecutar `POST /api/asientos-contables/{id}/contabilizar` sobre el asiento de depreciación, el backend marca `DepreciacionActivo.Contabilizado = true` y `Estado = "CONTABILIZADA"`.
- **`POST /api/contabilidad/activos-fijos/depreciacion/masiva`** (`CONTADOR`, `CONTADOR_GENERAL`) -> `200 OK` (`DepreciacionMasivaRespuestaDto`). Procesa todos los activos habilitados dentro de las sucursales autorizadas del usuario para `(anio, mes)` (y filtro opcional `claseActivoId`), devolviendo `Resultados` y `DetallesOmitidos`.
- **`POST /api/contabilidad/activos-fijos/depreciaciones/{depreciacionActivoId}/reversar`** (`CONTADOR`, `CONTADOR_GENERAL`) -> `200 OK` (`ReversionDepreciacionRespuestaDto`).
  - Exige `rowVersion` de la depreciación y `motivo` (`>= 5` caracteres).
  - Si el asiento aún está `Propuesto`, lo marca `Anulado`; si ya está `Contabilizado`, genera automáticamente el asiento inverso de reversión contable (en el período abierto indicado o período de la fecha de reversión).
  - Marca `DepreciacionActivo.Estado = "REVERTIDA"`, restaura `DepreciacionAcumulada`, `ValorLibrosActual` y, si corresponde, devuelve el activo de `DEPRECIADO_TOTAL` a `ACTIVO`.

### 22.6 Cronograma e Historial Contable
- **`GET /api/contabilidad/activos-fijos/{activoFijoId}/cronograma-depreciacion`** (`CONTADOR`, `CONTADOR_GENERAL`, `AUDITOR`, `GERENCIA`) -> `200 OK` (`CronogramaDepreciacionDto`: cuotas históricas ejecutadas + proyección restante hasta completar `BaseDepreciable`).
- **`GET /api/contabilidad/activos-fijos/{activoFijoId}/historial-contable`** (`CONTADOR`, `CONTADOR_GENERAL`, `AUDITOR`, `GERENCIA`) -> `200 OK` (`HistorialActivoContableDto`: estado patrimonial actual, parametrización vigente, `Movimientos`, `Depreciaciones` y `AsientosRelacionados` completos con líneas).

### 22.7 Matriz de Seguridad Fase 5A
| Endpoint `/api/contabilidad/activos-fijos*` | `CONTADOR` | `CONTADOR_GENERAL` | `AUDITOR` | `GERENCIA` | `EJECUTOR_TESORERIA` | `ADMIN_ERP` |
|---|---|---|---|---|---|---|
| `GET /parametrizaciones*`, `/pendientes-capitalizacion`, `/{id}/cronograma-depreciacion`, `/{id}/historial-contable` | 200 | 200 | 200 | 200 | 403 | 403 |
| `POST /depreciacion/simular` | 200 | 200 | 200 | 200 | 403 | 403 |
| `POST /parametrizaciones`, `PUT /parametrizaciones/{id}` | 403 | 200/201 | 403 | 403 | 403 | 403 |
| `POST /{id}/capitalizar`, `POST /{id}/mejoras`, `POST /{id}/transferir-centro-costo`, `POST /{id}/suspender-depreciacion`, `POST /{id}/reanudar-depreciacion`, `POST /{id}/depreciar`, `POST /depreciacion/masiva`, `POST /depreciaciones/{depId}/reversar` | 200/201 | 200/201 | 403 | 403 | 403 | 403 |

- **Códigos HTTP adicionales Fase 5A:** `409 Conflict` (`RowVersion` obsoleto, parametrización solapada, suspensión duplicada o activo ya depreciado en estado incompatible), `422 Unprocessable Entity` (sin parametrización vigente, cuentas inválidas o sin movimiento, falta de centro de costo requerido, base depreciable cero o ya cubierta, activo dado de baja/suspendido, período contable cerrado).


---

## 23. Fase 5B: Notas de Crédito y Débito en CxC y CxP (`/api/contabilidad/notas-credito-debito`)

> **Referencias SUNAT oficiales (consultadas al 2026-11-26):**
> - **Catálogo N° 01 SUNAT** (Reglamento de Comprobantes de Pago — R.S. N° 007-99/SUNAT y modificatorias): `07` Nota de Crédito, `08` Nota de Débito (`TipoComprobanteCodigo` local compatible de 10 chars: `NOTA_CRED` / `NOTA_DEB`, o código existente en `TipoComprobante` con `CodigoSunat = "07"|"08"`).
> - **Catálogo N° 09 SUNAT** (Anexo N° 8 — R.S. N° 097-2012/SUNAT): Motivos válidos de Nota de Crédito (`01` Anulación de la operación, `02` Anulación por error en el RUC, `03` Corrección por error en la descripción, `04` Descuento global, `05` Descuento por ítem, `06` Devolución total, `07` Devolución por ítem, `08` Bonificación, `09` Disminución en el valor, `10` Otros conceptos).
> - **Catálogo N° 10 SUNAT**: Motivos válidos de Nota de Débito (`01` Intereses por mora, `02` Aumento en el valor, `03` Penalidades / otros conceptos).

### 23.1 Endpoints disponibles
| Método y Ruta | Roles Permitidos | Respuesta | Descripción |
|---|---|---|---|
| `GET /api/contabilidad/notas-credito-debito` | `CONTADOR`, `CONTADOR_GENERAL`, `ANALISTA_CXC`, `ANALISTA_CXP`, `AUDITOR`, `GERENCIA` | `200 OK` | Listado paginado (`NotaCreditoDebitoPaginadoDto`) con filtros por `ambito`, `tipoNota`, `estado`, `sucursalId`, `clienteId`, `proveedorId`, `comprobanteVentaOrigenId`, `comprobanteProveedorOrigenId`, `fechaDesde`, `fechaHasta`, `serieNumero`. |
| `GET /api/contabilidad/notas-credito-debito/{id}` | Lectura | `200 OK` / `404` | Detalle completo de cabecera, líneas y aplicaciones a CxC/CxP. |
| `POST /api/contabilidad/notas-credito-debito` | `CONTADOR`, `CONTADOR_GENERAL`, `ANALISTA_CXC`, `ANALISTA_CXP` | `201 Created` | Crea nota en estado `BORRADOR`. Recalcula totales en servidor. |
| `PUT /api/contabilidad/notas-credito-debito/{id}` | Operación | `200 OK` | Edita nota en estado `BORRADOR` (exige `rowVersion` Base64). |
| `POST /api/contabilidad/notas-credito-debito/{id}/emitir` | Operación | `200 OK` | Valida origen, moneda, catálogo 09/10 y período abierto; pasa de `BORRADOR` a `EMITIDA`. |
| `POST /api/contabilidad/notas-credito-debito/{id}/aplicar` | Operación | `200 OK` | Aplica parcial o totalmente sobre `CuentaPorCobrar` (`VENTA`) o `CuentaPorPagar` (`COMPRA`), exigiendo `rowVersionNota` y `rowVersionCuentaOrigen`. |
| `GET /api/contabilidad/notas-credito-debito/{id}/aplicaciones` | Lectura | `200 OK` | Historial de aplicaciones de la nota. |
| `POST /api/contabilidad/notas-credito-debito/{id}/contabilizar` | `CONTADOR`, `CONTADOR_GENERAL` | `201 Created` / `200 OK` | Idempotente (`CREADO` / `EXISTENTE`). Genera asiento `Propuesto` (`NOTA_CREDITO_VENTA`, `NOTA_DEBITO_VENTA`, `NOTA_CREDITO_COMPRA` o `NOTA_DEBITO_COMPRA`). Al ejecutar `POST /api/asientos-contables/{asientoId}/contabilizar`, la nota pasa automáticamente a `CONTABILIZADA`. |
| `POST /api/contabilidad/notas-credito-debito/{id}/revertir` | `CONTADOR`, `CONTADOR_GENERAL` | `200 OK` | Revierte aplicaciones en CxC/CxP, anula asiento `Propuesto` o genera asiento inverso si estaba `Contabilizado`, dejando la nota en `REVERTIDA`. |

### 23.2 Ejemplo Request / Response
**Request `POST /api/contabilidad/notas-credito-debito`:**
```json
{
  "ambito": "VENTA",
  "tipoNota": "NOTA_CREDITO",
  "codigoMotivoSunat": "04",
  "serie": "FC01",
  "numero": "00000105",
  "fechaEmision": "2026-11-18",
  "fechaContable": "2026-11-18",
  "comprobanteOrigenId": 1,
  "motivoSustento": "Descuento comercial posterior acordado",
  "monedaCodigo": "PEN",
  "porcentajeIgv": 18.0,
  "lineas": [
    {
      "cuentaContableId": 65,
      "descripcion": "Descuento mercadería",
      "cantidad": 1,
      "valorUnitario": 50.00,
      "afectoIgv": true
    }
  ]
}
```

**Response `201 Created` (`NotaCreditoDebitoDto` resumido):**
```json
{
  "notaCreditoDebitoId": 1,
  "codigo": "NC-V-2026-000001",
  "ambito": "VENTA",
  "tipoNota": "NOTA_CREDITO",
  "codigoSunatTipoDocumento": "07",
  "codigoMotivoSunat": "04",
  "descripcionMotivoSunat": "Descuento global",
  "baseImponible": 50.00,
  "igv": 9.00,
  "importeTotal": 59.00,
  "importeAplicado": 0.00,
  "saldoDisponible": 59.00,
  "estado": "BORRADOR",
  "rowVersion": "AAAAAAAAB9E="
}
```
> **Códigos HTTP:** `400` validaciones DTO/catálogos SUNAT inválidos, `401` sin autenticar, `403` rol o sucursal no autorizada (`ANALISTA_CXC`/`ANALISTA_CXP` no pueden contabilizar ni revertir), `404` comprobante o nota no encontrada, `409` `rowVersion` obsoleto o serie/número duplicado o saldo CxC/CxP excedido, `422` período contable cerrado o cuenta origen anulada/sin moneda compatible.

### 23.3 Permisos de lectura de selectores heredados (Fase 5B)
| Endpoint `GET` de selector | `CONTADOR` | `CONTADOR_GENERAL` | `ANALISTA_CXC` | `ANALISTA_CXP` | `AUDITOR` / `GERENCIA` | `ADMIN_ERP` |
|---|---|---|---|---|---|---|
| `/api/clientes`, `/api/comprobantes-venta*`, `/api/cuentas-por-cobrar*` | 200 | 200 | 200 | 403 | 200 | 403 |
| `/api/proveedores*`, `/api/comprobantes-proveedor*`, `/api/cuentas-por-pagar*` | 200 | 200 | 403 | 200 | 200 | 403 |

> Ninguno de estos roles contables ni de supervisión adquiere permisos de escritura (`POST`/`PUT`/`PATCH`) sobre estos recursos heredados (`403 Forbidden`). `EJECUTOR_TESORERIA` no tiene acceso a `/api/contabilidad/notas-credito-debito` (`403`).

---

## 24. Fase 5C: Liquidación Mensual de IGV (`/api/contabilidad/igv`)

> **Referencia tributaria SUNAT:** Ley del IGV e ISC (TUO D.S. N° 055-99-EF y Reglamento D.S. N° 029-94-EF): Débito Fiscal (ventas + ND venta − NC venta), Crédito Fiscal (compras + ND compra − NC compra), aplicación de Saldo a Favor de períodos anteriores y determinación mensual de IGV por pagar o Saldo a Favor del siguiente período (cuenta por vigencia `40112`, `40113`, `40114`, `1673` sin asumir cuentas fijas).

### 24.1 Endpoints disponibles
| Método y Ruta | Roles Permitidos | Respuesta | Descripción |
|---|---|---|---|
| `GET /api/contabilidad/igv/parametrizaciones` | Lectura (`CONTADOR`, `CONTADOR_GENERAL`, `AUDITOR`, `GERENCIA`) | `200 OK` | Lista configuraciones de tasas y cuentas IGV por vigencia. |
| `GET /api/contabilidad/igv/parametrizaciones/{id}` | Lectura | `200 OK` / `404` | Obtiene parametrización tributaria IGV. |
| `POST /api/contabilidad/igv/parametrizaciones` | `CONTADOR_GENERAL` | `201 Created` | Crea parametrización sin solapamientos de vigencia (`409` si solapa). |
| `PUT /api/contabilidad/igv/parametrizaciones/{id}` | `CONTADOR_GENERAL` | `200 OK` | Actualiza parametrización (exige `rowVersion`). |
| `GET /api/contabilidad/igv/prevalidacion?anio=&mes=&sucursalId=` | Lectura | `200 OK` | Checklist (`PrevalidacionLiquidacionIgvDto`): período abierto, parametrización vigente, documentos incluidos/observados, conciliación IGV vs cuenta contable `4011*`. |
| `POST /api/contabilidad/igv/simular` | Lectura | `200 OK` | Simulación sin persistencia (`SimulacionLiquidacionIgvDto`). |
| `GET /api/contabilidad/igv/liquidaciones?anio=&sucursalId=&estado=` | Lectura | `200 OK` | Listado histórico de liquidaciones. |
| `GET /api/contabilidad/igv/liquidaciones/{id}` | Lectura | `200 OK` / `404` | Detalle de liquidación mensual de IGV. |
| `POST /api/contabilidad/igv/liquidaciones` | `CONTADOR`, `CONTADOR_GENERAL` | `201 Created` | Genera liquidación (`GENERADA`) persistiendo `LiquidacionMensualIgvDocumento`. Exige período abierto y previene duplicados activos (`409`). |
| `GET /api/contabilidad/igv/liquidaciones/{id}/documentos-incluidos` | Lectura | `200 OK` | Comprobantes y notas incluidos con su signo tributario. |
| `GET /api/contabilidad/igv/liquidaciones/{id}/documentos-observados` | Lectura | `200 OK` | Documentos excluidos u observados (ej. sin asiento contabilizado o tipo de cambio inválido). |
| `POST /api/contabilidad/igv/liquidaciones/{id}/cerrar` | `CONTADOR_GENERAL` | `200 OK` | Cierra liquidación (`CERRADA`, exige `rowVersion`). |
| `POST /api/contabilidad/igv/liquidaciones/{id}/reabrir` | `CONTADOR_GENERAL`, `GERENCIA` | `200 OK` | Reabre liquidación cerrada (exige `rowVersion` y `motivo >= 5`). |
| `POST /api/contabilidad/igv/liquidaciones/{id}/asiento` | `CONTADOR`, `CONTADOR_GENERAL` | `201 Created` / `200 OK` | Idempotente. Crea asiento `Propuesto` (`LIQUIDACION_MENSUAL_IGV`) de compensación débito vs crédito vs saldo a favor / IGV por pagar. Al contabilizar el asiento, la liquidación pasa a `CONTABILIZADA`. |
| `POST /api/contabilidad/igv/liquidaciones/{id}/revertir` | `CONTADOR`, `CONTADOR_GENERAL` | `200 OK` | Revierte asiento y cambia estado a `REVERTIDA`. |
| `GET /api/contabilidad/igv/liquidaciones/{id}/exportar` | Lectura | `200 OK` (`text/csv`) | Descarga reporte CSV de la liquidación y su detalle documental. |

---

## 25. Fase 5D: Detracciones SPOT (`/api/contabilidad/detracciones`)

> **Referencias SUNAT oficiales (consultadas al 2026-11-26):**
> - **TUO D. Leg. N° 940** y **R.S. N° 183-2004/SUNAT** (Sistema de Pago de Obligaciones Tributarias — SPOT) y **Catálogo N° 54 SUNAT**.
> - **Art. 17 R.S. N° 183-2004/SUNAT:** Redondeo al entero superior o inferior (`RedondearAEntero = true` redondea fracción `>= 0.50` hacia arriba y `< 0.50` hacia abajo) cuando la parametrización lo indique, y umbral configurable (`ImporteMinimoSoles` convertido a PEN para moneda extranjera).

### 25.1 Endpoints disponibles
| Método y Ruta | Roles Permitidos | Respuesta | Descripción |
|---|---|---|---|
| `GET /api/contabilidad/detracciones/parametrizaciones` | Lectura (`CONTADOR`, `CONTADOR_GENERAL`, `EJECUTOR_TESORERIA`, `AUDITOR`, `GERENCIA`) | `200 OK` | Lista reglas SPOT por vigencia y código bien/servicio SUNAT (`037`, `022`, etc.). |
| `GET /api/contabilidad/detracciones/parametrizaciones/{id}` | Lectura | `200 OK` / `404` | Detalle de parametrización de detracción. |
| `POST /api/contabilidad/detracciones/parametrizaciones` | `CONTADOR_GENERAL` | `201 Created` | Crea parametrización validando solapamientos y cuentas (`1674`, `4213`, `1042`). |
| `PUT /api/contabilidad/detracciones/parametrizaciones/{id}` | `CONTADOR_GENERAL` | `200 OK` | Edita parametrización (exige `rowVersion`). |
| `GET /api/contabilidad/detracciones/operaciones-sujetas?anio=&mes=&ambito=&importeMinimo=&sucursalId=` | Lectura | `200 OK` | Detecta comprobantes de compra/venta que superan el umbral mínimo y marca si ya tienen detracción. |
| `POST /api/contabilidad/detracciones/simular` | Lectura | `200 OK` | Evalúa sujeción y calcula importe (`SimulacionDetraccionRespuestaDto`) sin persistir. |
| `POST /api/contabilidad/detracciones/calcular` | `CONTADOR`, `CONTADOR_GENERAL` | `201 Created` | Genera detracción individual (`CALCULADA`). Rechaza duplicado activo (`409`) y operaciones bajo umbral (`422`). |
| `POST /api/contabilidad/detracciones/masiva` | `CONTADOR`, `CONTADOR_GENERAL` | `200 OK` | Generación masiva idempotente por período y ámbito (`Evaluados`, `Generados`, `ExistentesIdempotentes`, `OmitidosNoSujetos`). |
| `POST /api/contabilidad/detracciones/{id}/deposito` | `CONTADOR`, `CONTADOR_GENERAL`, `EJECUTOR_TESORERIA` | `200 OK` | Registra constancia, operación bancaria, fecha y cuenta Banco de la Nación (`DEPOSITADA`). |
| `POST /api/contabilidad/detracciones/{id}/aplicar` | `CONTADOR`, `CONTADOR_GENERAL`, `EJECUTOR_TESORERIA` | `200 OK` | Aplica parcial o totalmente sobre `CuentaPorPagar` / `CuentaPorCobrar` exigiendo ambos `rowVersion` (`APLICADA` cuando cubre el total). |
| `POST /api/contabilidad/detracciones/{id}/contabilizar` | `CONTADOR`, `CONTADOR_GENERAL` | `201 Created` / `200 OK` | Idempotente. Genera asiento `Propuesto` (`DETRACCION_COMPRA`: Debe `4212` / Haber `4213`; tras depósito: Debe `4213` / Haber `1042`; `DETRACCION_VENTA`: Debe `1042`/`1674` / Haber `1212`). Al contabilizar el asiento pasa a `CONTABILIZADA`. |
| `POST /api/contabilidad/detracciones/{id}/reversar` | `CONTADOR`, `CONTADOR_GENERAL` | `200 OK` | Revierte aplicaciones CxP/CxC, anula o reversa asiento contable, marca `REVERTIDA`. |
| `GET /api/contabilidad/detracciones/pendientes` | Lectura | `200 OK` | Detracciones pendientes de depósito/aplicación/contabilización. |
| `GET /api/contabilidad/detracciones/historial` | Lectura | `200 OK` | Historial completo con filtros. |
| `GET /api/contabilidad/detracciones/{id}` | Lectura | `200 OK` / `404` | Detalle completo de detracción y aplicaciones. |
| `GET /api/contabilidad/detracciones/exportar` | Lectura | `200 OK` (`text/csv`) | Exportación CSV de detracciones. |

### 25.2 Permisos de lectura de selectores heredados (Fase 5D)
| Endpoint `GET` de selector | `CONTADOR` | `CONTADOR_GENERAL` | `EJECUTOR_TESORERIA` | `AUDITOR` / `GERENCIA` | `ADMIN_ERP` |
|---|---|---|---|---|---|
| `/api/clientes`, `/api/proveedores*`, `/api/comprobantes-venta*`, `/api/comprobantes-proveedor*`, `/api/cuentas-por-cobrar*`, `/api/cuentas-por-pagar*`, `/api/entidades-bancarias*`, `/api/cuentas-bancarias*` | 200 | 200 | 200 | 200 | 403 |

> `EJECUTOR_TESORERIA` queda limitado a los catálogos/documentos necesarios para operar tesorería y detracciones (recibe `403` en `/api/proveedores/{id}/precios` y `/api/contabilidad/notas-credito-debito`). `CONTADOR`, `CONTADOR_GENERAL`, `AUDITOR` y `GERENCIA` permanecen sin escritura (`403`) en los 7 endpoints heredados; `ACCESO_GENERAL_PRUEBAS` solo se habilita en `Development`/`Testing`.

---

## 26. Fase 5E: Libros Electrónicos PLE y Soporte SIRE (`/api/contabilidad/libros-electronicos`)

> **Referencias SUNAT oficiales (consultadas al 2026-11-26):**
> - **PLE (Programa de Libros Electrónicos):** R.S. N° 286-2009/SUNAT, R.S. N° 361-2015/SUNAT y Anexo N° 2 vigente (`050100` Libro Diario 5.1, `060100` Libro Mayor 6.1, `080100` Registro de Compras 8.1, `140100` Registro de Ventas 14.1). Nomenclatura de archivo: `LE{RUC11}{AAAAMM}00{COD6}{OPO2}{IND_OP1}{IND_CONT1}{IND_MON1}1.TXT` (delimitador `|`, UTF-8 sin BOM, fechas `DD/MM/YYYY`, importes con 2 decimales).
> - **SIRE (Sistema Integrado de Registros Electrónicos):** R.S. N° 000112-2021/SUNAT, R.S. N° 000040-2022/SUNAT (`140400` RVIE Ventas, `080400` RCE Compras). Nomenclatura propuesta/reemplazo: `LE{RUC11}{AAAAMM}00{COD6}{OPO2}{IND_OP1}{IND_CONT1}{IND_MON1}200.TXT`.

### 26.1 Endpoints disponibles
| Método y Ruta | Roles Permitidos | Respuesta | Descripción |
|---|---|---|---|
| `GET /api/contabilidad/libros-electronicos/configuraciones` | Lectura (`CONTADOR`, `CONTADOR_GENERAL`, `AUDITOR`, `GERENCIA`) | `200 OK` | Configuraciones de libros PLE/SIRE (`RucEmpresa`, `CodigoLibro`, oportunidad, catálogos). |
| `GET /api/contabilidad/libros-electronicos/configuraciones/{id}` | Lectura | `200 OK` / `404` | Detalle de configuración. |
| `POST /api/contabilidad/libros-electronicos/configuraciones` | `CONTADOR_GENERAL` | `201 Created` | Crea configuración única activa por `(RucEmpresa, Sistema, CodigoLibro)`. |
| `PUT /api/contabilidad/libros-electronicos/configuraciones/{id}` | `CONTADOR_GENERAL` | `200 OK` | Edita configuración (exige `rowVersion`). |
| `GET /api/contabilidad/libros-electronicos/prevalidacion?codigoLibro=&anio=&mes=` | Lectura | `200 OK` | Valida RUC, Catálogo 01/06/09/10, comprobantes sin origen o duplicados, comprobantes no contabilizados, documentos anulados (`estado = 2`), conciliación y devuelve `Errores`, `ListadoAdvertencias` y `PuedeDeclararListo`. |
| `GET /api/contabilidad/libros-electronicos/conciliacion?anio=&mes=` | Lectura | `200 OK` | Cuadre cruzado: Ventas vs CxC vs Cuenta `12*`; Compras vs CxP vs Cuenta `42*`; IGV neto vs `LiquidacionMensualIgv`; Diario/Mayor vs `BalanceComprobacion`. |
| `POST /api/contabilidad/libros-electronicos/generaciones` | `CONTADOR`, `CONTADOR_GENERAL` | `201 Created` | Genera `.TXT` UTF-8 oficial, hash `SHA-256`, totales y observaciones persistidas (`GENERADO_PARA_REVISION` en PLE o `PROPUESTA_SIRE` en SIRE). |
| `POST /api/contabilidad/libros-electronicos/regenerar` | `CONTADOR`, `CONTADOR_GENERAL` | `201 Created` | Regenera incrementando `NumeroVersion` (`V02`, `V03`, ...) sin borrar versiones anteriores. |
| `PATCH /api/contabilidad/libros-electronicos/generaciones/{id}/estado` | `CONTADOR_GENERAL` | `200 OK` | Transiciones de estado (`GENERADO_PARA_REVISION`, `VALIDADO_INTERNAMENTE`, `LISTO_PARA_PRESENTACION`, `PROPUESTA_SIRE`). Exige `rowVersion`. |
| `GET /api/contabilidad/libros-electronicos/generaciones?codigoLibro=&anio=&mes=` | Lectura | `200 OK` | Historial versionado de generaciones. |
| `GET /api/contabilidad/libros-electronicos/generaciones/{id}` | Lectura | `200 OK` / `404` | Detalle de generación, totales y observaciones. |
| `GET /api/contabilidad/libros-electronicos/generaciones/{id}/observaciones` | Lectura | `200 OK` | Observaciones (`ERROR_BLOQUEANTE` / `ADVERTENCIA`). |
| `GET /api/contabilidad/libros-electronicos/generaciones/{id}/descargar` | Lectura | `200 OK` (`text/plain; charset=utf-8`) | Descarga archivo `.TXT` oficial con header `X-Content-SHA256`. |

### 26.2 Alcance real y limitaciones declaradas
1. **Validación local sin presentación automática a SUNAT:** El ERP valida estructura oficial, catálogos SUNAT, integridad documental, conciliación contable y hash `SHA-256`, generando archivos `.TXT` listos para carga manual en **PLE / SIRE** o consumo por integrador externo.
2. **Prohibición de simular aceptación SUNAT:** No se almacenan credenciales SOL/SIRE ni se invocan APIs de envío automático a SUNAT; intentar asignar el estado `ACEPTADO_POR_SUNAT` sin evidencia oficial devuelve `422 Unprocessable Entity`.
3. **Bloqueo de `LISTO_PARA_PRESENTACION`:** Toda generación con `CantidadErroresBloqueantes > 0` o `Conciliado == false` queda bloqueada para pasar a `LISTO_PARA_PRESENTACION` (`422 Unprocessable Entity`).

---

## 27. Fase 5F: Contrato de Alcance Territorial por Sucursal (`ISucursalScopeService`)

> **Reglas transversales obligatorias:**
> 1. **Fuente única de identidad y alcance:** Todo endpoint resuelve la autorización del usuario autenticado desde el **JWT + tabla `UsuarioSucursal`** vía `ISucursalScopeService`. Cualquier cabecera enviada por el Frontend (`X-Sucursal-Id`, etc.) es **ignorada**.
> 2. **Respuestas uniformes ante recursos o sucursales fuera de alcance:** Una `sucursalId` no asignada, un `almacenId` que pertenezca a otra sucursal o un detalle cuyo recurso pertenezca a otra sucursal responde **`403 Forbidden`** (código lógico `ACCESO_DENEGADO` vía `AlcanceSucursalException.MapearErrorHttp()`), nunca `404 Not Found` ni `500 Internal Server Error`.
> 3. **Múltiples sucursales vs usuario restringido:** Un usuario asignado a N sucursales puede consultar/operar sobre cualquiera de sus N sucursales y al omitir `sucursalId` en listados obtiene únicamente registros de esas N sucursales (si tiene 0 sucursales autorizadas, los listados y validaciones responden `403 Forbidden`).

### 27.1 Comportamiento de `sucursalId = null` por familia de endpoints

| Familia | Comportamiento cuando `sucursalId == null` | `sucursalId` no autorizada | `almacenId` de otra sucursal |
|---|---|---|---|
| **Listados / Consultas operativas** (Almacenes, Inventario, Compras, Recepciones, CxP, Programaciones, Tesorería, Activos Fijos, Distribución) | **Usuario con alcance global:** retorna todas las sucursales. **Usuario restringido:** filtra estrictamente a `SucursalesConsultaIds` (o `SucursalesOperacionIds` en bandejas operativas); si no tiene ninguna, responde **`403 Forbidden`**. | `403 Forbidden` | `403 Forbidden` (aun cuando usuario sea global si `sucursalId != almacen.SucursalId`) |
| **Consultas / Cálculos consolidados exclusivos** (`/api/contabilidad/igv/*`, `/api/contabilidad/libros-electronicos/*`) | **Solo `AlcanceGlobalConsulta` / `AlcanceGlobalOperacion`:** ejecuta modo consolidado multitienda (`200` / `201`). **Usuario restringido:** responde **`403 Forbidden`** (`SucursalScopeExtensions.ValidarConsultaSucursalOConsolidadoAsync` / `ValidarOperacionSucursalOConsolidadoAsync`). | `403 Forbidden` | N/A |
| **Endpoints de detalle por ID (`GET .../{id}`) o acciones (`POST/PUT/PATCH/DELETE .../{id}`)** | Resuelve la sucursal del documento (o `Almacen.SucursalId`); si el usuario no tiene acceso a esa sucursal o el documento carece de sucursal y el usuario no es global, responde **`403 Forbidden`**. | `403 Forbidden` | `403 Forbidden` |

### 27.2 Inventario, Almacenes y Catálogos

| Endpoint | Parámetros territoriales / Regla |
|---|---|
| `GET /api/almacenes?sucursalId=` | Filtra por `sucursalId` (validada) o solo sucursales autorizadas cuando `sucursalId == null`. Nunca devuelve todos los almacenes a usuarios restringidos. |
| `GET/PUT/DELETE /api/almacenes/{id}`, `.../zonas`, `.../ubicaciones` | Valida `Almacen.SucursalId` vía `ValidarConsultaAlmacenAsync` / `ValidarOperacionAlmacenAsync` (`403` si está fuera de alcance). |
| `GET /api/catalogos/almacenes?sucursalId=` | Filtra por `sucursalId` y alcance del usuario autenticado (`403` ante `sucursalId` no autorizada). |
| `GET /api/inventario/kardex`, `kardex/{id}`, `existencias`, `stock-ubicaciones`, `por-vencer`, `dashboard-kpis`, `ordenes-pendientes` | Aceptan `[FromQuery] int? sucursalId = null` y validan coherencia estricta `almacenId -> Almacen.SucursalId == sucursalId` (`403` ante desacuerdo o alcance insuficiente). |
| `POST /api/inventario/regularizar-diferencias` | `RegularizarDiferenciaDto` valida opcionalmente `SucursalId` y `AlmacenId`, además de verificar alcance operativo sobre el `AlmacenId` real de cada `StockUbicacion` (`403` si pertenece a otra sucursal). |

### 27.3 Contabilidad, Tesorería, CxP, Activos Fijos e IGV/PLE-SIRE

| Endpoint | Regla de alcance territorial |
|---|---|
| `GET /api/comprobantes-proveedor?sucursalId=`, `GET /{id}`, `/{id}/validacion`, `/{id}/cuenta-por-pagar`, `POST /{id}/validar` | Resuelve sucursal desde `Recepcion.SucursalId ?? OrdenCompra.SucursalId`. Listado filtra por alcance; detalle/validación fuera de alcance responde `403 Forbidden`. |
| `GET /api/cuentas-por-pagar?sucursalId=`, `GET /{id}` | Acepta `[FromQuery] int? sucursalId = null`. Resuelve sucursal vía comprobante/recepción/OC y responde `403 Forbidden` en detalle fuera de alcance. |
| `GET /api/programaciones-pago?sucursalId=`, `GET /{id}`, `/{id}/autorizaciones` | Habilita lectura para `CONTADOR_GENERAL` además de roles financieros. Listado filtra por alcance; detalle/autorizaciones fuera de alcance responde `403 Forbidden`. |
| `GET /api/rendiciones-fondo?sucursalId=`, `GET /api/movimientos-bancarios?sucursalId=`, `GET /api/transferencias-bancarias?sucursalId=`, `GET /api/comisiones-bancarias?sucursalId=` | Aceptan `sucursalId` opcional, filtran por sucursal/alcance y validan detalle con `403 Forbidden` (en transferencias, requiere alcance sobre `SucursalOrigenId` o `SucursalDestinoId` y si se filtra `sucursalId` exige coincidencia en origen o destino). |
| `GET /api/contabilidad/activos-fijos/pendientes-capitalizacion?sucursalId=` | Acepta `sucursalId` y filtra por `Almacen.SucursalId` dentro del alcance del usuario (`403` si solicita sucursal ajena). |
| `GET /api/contabilidad/igv/prevalidacion`, `POST /simular`, `POST /liquidaciones`, `GET /liquidaciones/{id}`, `GET /liquidaciones/{id}/documentos`, `POST /cerrar`, `POST /reabrir`, `POST /generar-asiento`, `POST /revertir` | `sucursalId == null` solo permitido con alcance global (`AlcanceGlobalConsulta` / `AlcanceGlobalOperacion`). Usuario restringido recibe **`403 Forbidden`** en consultas/operaciones consolidadas (`null`) o de otra sucursal. |
| `GET /api/contabilidad/libros-electronicos/prevalidacion?sucursalId=`, `GET /conciliacion?sucursalId=`, `POST /generaciones`, `POST /regenerar` (`GenerarLibroElectronicoDto.SucursalId`) | `SucursalId == null` exige alcance global (`403` para usuarios restringidos). Si se especifica `SucursalId`, valida alcance de consulta/operación según la acción y acota comprobantes/asientos/IGV del período a esa sucursal. |

### 27.4 Compras, Recepciones, Integraciones, Activos Fijos y Distribución

| Endpoint | Regla de alcance territorial |
|---|---|
| `GET/GET {id}/PUT/POST /api/ordenes-compra` | `Listar` acepta `sucursalId` y filtra por alcance; `Obtener`, `Actualizar`, `Emitir`, `Enviar`, `ConformidadServicio` y `Anular` devuelven `403` si `OrdenCompra.SucursalId` está fuera de alcance. |
| `GET/POST /api/solicitudes-cotizacion` | `Listar` acepta `sucursalId`; todas las operaciones (incluyendo `Consolidar`, `RegistrarCotizacion`, `Seleccionar`, `AprobarComite`, `RechazarComite`, `GenerarOrdenCompra`) validan sucursal de cada `SolicitudPedido` asociada (`403` si alguna está fuera de alcance). |
| `GET /api/solicitudes-pedido?sucursalId=`, `GET /api/solicitudes-area?sucursalId=` | Aceptan `[FromQuery] int? sucursalId = null`, filtran por alcance y responden `403` ante detalle/sucursal no autorizada. |
| `GET/POST /api/recepciones`, `/bandeja`, `/dashboard-kpis`, `/almacenes`, `/ordenes-pendientes`, `/{id}` | Aceptan `sucursalId` y validan `Recepcion.SucursalId` (incluyendo `403` cuando un documento carece de sucursal y el usuario no tiene alcance global). |
| `GET /api/integraciones/proveedores/facturas?sucursalId=`, `GET /{id}`, `POST /{id}/confirmar` | Listado filtra por alcance vía comprobante/recepción/OC; `ObtenerPorId` y `Confirmar` resuelven la sucursal de la recepción/OC del XML o del comprobante asociado y responden `403` cuando el usuario autenticado carece de alcance. |
| `GET/POST/PUT/DELETE /api/activosfijos` (`Listar`, `Pendientes`, `ObtenerPorId`, `AltaDesdeOrden`, `CrearAlta`, `Transferir`, `Capitalizar`, `RevertirCapitalizacion`, `DarDeBaja`, `Eliminar`) | Resuelven `Almacen.SucursalId` (validando también almacén origen y destino en `Transferir`, y la sucursal de la orden/recepción en `AltaDesdeOrden`), filtran listados por alcance y responden `403` ante cualquier almacén o sucursal ajena. |
| `GET/POST /api/pedidos-reposicion` y `/api/pedidos-reposicion/{id}/guia`, `emitir-guia`, `recepcion`, etc. (`DespachoBackController`) | Consideran autorizado un pedido/despacho solo cuando el usuario tiene alcance en origen o destino (y para operaciones de picking/despacho/guía en origen, o recepción en destino); documentos totalmente ajenos responden **`403 Forbidden`**. |

### 27.5 Módulos corporativos sin filtro por sucursal (exclusión justificada)

Los siguientes módulos operan de forma **corporativa o inter-sucursal transversal** y **no aplican** filtro `sucursalId` en sus endpoints (sus entidades maestras no pertenecen a una sola tienda ni poseen `SucursalId`/`AlmacenId` exclusivo):
1. **Transporte y Flota** (`/api/vehiculos`, `/api/conductores`, `/api/rutas`, `/api/operaciones-transporte`, `/api/entregas-flete`): flota, choferes y rutas troncales compartidas entre CEDI y múltiples tiendas destino.
2. **Cadena de Frío Corporativa** (`/api/camaras`, `/api/temperaturas`): monitoreo centralizado de cámaras y lecturas telemétricas corporativas (el control territorial de almacenes se aplica al inventario/almacén asociado vía `/api/almacenes` e `/api/inventario`).
3. **Planeamiento Corporativo** (`/api/planeamiento/*`, salvo endpoints ya enlazados por almacen/ciclo): pronósticos, parámetros globales y consolidación central de necesidades de abastecimiento multitienda.

---

## 28. Fase 5G: Ingreso Dual de Facturas de Proveedor (`XML` y `Simulador`) y Recepciones Pendientes de Facturación

> **Principio de arquitectura y flujo obligatorio:**
> Ambos canales convergen internamente hacia el DTO unificado `FacturaProveedorNormalizadaDto` dentro de `IngresoFacturaProveedorService` y ejecutan exactamente el flujo en dos pasos:
> **`Normalizar -> Simular (Paso 1, sin persistir ComprobanteProveedor) -> Confirmar (Paso 2 idempotente con HashIntegridad) -> PENDIENTE_VALIDACION -> ValidarTresVias -> GenerarCxP`**
> 1. **Cierre de recepción física:** `POST /api/recepciones/{id}/orden-ingreso` ya **no** exige factura previa ni genera comprobantes automáticamente; una recepción conforme sin factura queda en estado `PENDIENTE_FACTURA`.
> 2. **Canal XML (`POST .../xml/simular`):** Canal principal, habilitado en **todos** los entornos (incluida Producción) vía `multipart/form-data`. Deshabilita DTD/XXE (`DtdProcessing.Prohibit`, `XmlResolver = null`), limita profundidad (64 niveles) y tamaño máximo configurable (`IngresoFacturaProveedor:TamanoMaximoXmlBytes`, 5 MB por defecto), preserva el XML original, detecta `<ds:Signature>` sin declarar validez criptográfica (`PRESENTE_NO_VERIFICADA` vs `SIN_FIRMA`), y nunca declara aceptación SUNAT sin CDR adjunto (`SIN_EVIDENCIA_CDR` vs `CDR_ACEPTADO_CON_EVIDENCIA_DOCUMENTAL`).
> 3. **Canal Simulador (`POST .../simulador/simular`):** Habilitado **únicamente** en `Development` y `Testing` para usuarios con rol `ACCESO_GENERAL_PRUEBAS` (`403 Forbidden` en Producción o cualquier otro rol). Recibe JSON estructurado, **no genera XML** ni `DocumentoProveedorRecibido`, asigna `CanalOrigen = "SIMULADOR"`, `EsDocumentoSimulado = true` y exige series con prefijo `SIM` (ej. `SIM1`, `SIM01`).

### 28.1 Catálogo de Endpoints

| Método y Ruta | Contenido / Parámetros | Roles Permitidos | Respuesta |
|---|---|---|---|
| `GET /api/recepciones/pendientes-facturacion` y `GET /api/integraciones/proveedores/facturas/recepciones-pendientes` | Query optional: `sucursalId`, `proveedorId`, `ordenCompraId`, `monedaCodigo` | Lectura Recepciones/CXP/Contabilidad, `AUDITOR`, `GERENCIA`, `ACCESO_GENERAL_PRUEBAS` | `200 OK` (`RecepcionPendienteFacturacionDto[]`), `403` fuera de alcance territorial |
| `POST /api/integraciones/proveedores/facturas/xml/simular` | `multipart/form-data`: `archivoXml` (`.xml` obligatorio), `archivoCdr` (`.xml`/`.zip` opcional), campos opcionales `ordenCompraId`, `recepcionIds` (CSV), `sucursalId`, `tipoCambio` | `ANALISTA_CXP`, `OPERADOR_RECEPCION`, `ACCESO_GENERAL_PRUEBAS` (Dev/Testing) | `200 OK` (`SimulacionFacturaProveedorRespuestaDto`) |
| `POST /api/integraciones/proveedores/facturas/simulador/simular` | `application/json`: `SimularFacturaDualDto` (`serie` debe iniciar con `SIM`) | **Exclusivo** `ACCESO_GENERAL_PRUEBAS` y entorno `Development`/`Testing` | `200 OK` (`SimulacionFacturaProveedorRespuestaDto`), `403` en Producción / sin rol |
| `POST /api/integraciones/proveedores/facturas/simulaciones/{simulacionId}/confirmar` | `application/json`: `ConfirmarSimulacionFacturaDto` (`hashContenidoValidado`, `idempotencyKey?`, `sucursalId?`) | `ANALISTA_CXP`, `OPERADOR_RECEPCION`, `ACCESO_GENERAL_PRUEBAS` (Dev/Testing); propietario de simulación | `201 Created` (primera vez) / `200 OK` (reintento idempotente) (`ConfirmacionFacturaProveedorRespuestaDto`) |
| `POST /api/integraciones/proveedores/facturas/{id}/cdr` | `multipart/form-data`: `archivoCdr` (`.xml` o `.zip` obligatorio) | `ANALISTA_CXP`, `OPERADOR_RECEPCION`, `ACCESO_GENERAL_PRUEBAS` (Dev/Testing) | `200 OK` (`AdjuntarCdrRespuestaDto`) |
| `POST /api/comprobantes-proveedor/{id}/validar` | Sin body | `ANALISTA_CXP`, `ACCESO_GENERAL_PRUEBAS` | `200 OK` (`CONFORME` u `OBSERVADO`; soporta parciales y múltiples recepciones de la misma OC) |
| `POST /api/comprobantes-proveedor/{id}/generar-cuenta-por-pagar` | Sin body | `ANALISTA_CXP`, `ACCESO_GENERAL_PRUEBAS` | `200 OK` (calcula `TipoCambio` e `ImporteMonedaBase` para moneda extranjera) / `409` duplicado |

### 28.2 Estados, Firma, CDR e Idempotencia

- **Estados de Simulación (`SimulacionIngresoFacturaProveedor.Estado`):**
  - `VIGENTE`: generada en Paso 1 y válida hasta `expiraEnUtc` (default 30 min).
  - `CONFIRMADA`: Paso 2 ejecutado; reintentar con la misma `idempotencyKey` (o vacía) del mismo usuario propietario devuelve `200 OK` (`esIdempotente = true`) con el comprobante ya creado.
  - `EXPIRADA`: superó `expiraEnUtc`; confirmar devuelve `422 Unprocessable Entity`.
- **Seguridad anti-manipulación entre Simular y Confirmar:**
  - `Confirmar` exige que `simulacion.UsuarioId == usuarioAutenticado`, coincidencia territorial (`ISucursalScopeService`), entorno válido si es simulador y `hashContenidoValidado == HashIntegridad` (SHA-256 calculado sobre `SimulacionId`, `UsuarioId` y `PayloadNormalizadoJson` persistido en servidor).
- **Estados de Firma Digital (`estadoFirmaDigital`):**
  - `NO_APLICA` (Simulador), `SIN_FIRMA`, `PRESENTE_NO_VERIFICADA` (`firmaDigitalVerificadaCriptograficamente` siempre `false`).
- **Estados de CDR SUNAT (`estadoSunatCdr`):**
  - `NO_APLICA` (Simulador), `SIN_EVIDENCIA_CDR`, `CDR_ACEPTADO_CON_EVIDENCIA_DOCUMENTAL` (`responseCode == "0"`), `CDR_OBSERVADO_O_RECHAZADO` (`responseCode != "0"`). `firmaCdrVerificadaCriptograficamente` siempre `false`.

### 28.3 Códigos HTTP de Error

| Código | Cuándo se produce |
|---|---|
| `400 Bad Request` | Archivo XML/CDR faltante o vacío, extensión inválida, tamaño máximo excedido, XML malformado, declaración `DTD` / intento `XXE`, serie de simulador sin prefijo `SIM`, importes/RUC/líneas inválidas, `hashContenidoValidado` faltante. |
| `401 Unauthorized` | Token ausente o inválido / sin claim de usuario. |
| `403 Forbidden` | Sucursal/recepción/documento fuera del alcance territorial (`ISucursalScopeService`), usuario distinto intenta confirmar simulación ajena, uso de `/simulador/*` en Producción o sin rol `ACCESO_GENERAL_PRUEBAS`. |
| `404 Not Found` | `ordenCompraId`, `recepcionIds`, `simulacionId` o `documentoProveedorRecibidoId` inexistente. |
| `409 Conflict` | `HashSha256` del XML ya registrado, `(ProveedorId, Tipo, Serie, Numero)` duplicado al confirmar, saldo de recepción agotado concurrentemente, `idempotencyKey` reutilizada en otra simulación. |
| `422 Unprocessable Entity` | `puedeConfirmar == false` (proveedor desconocido, IGV incorrecto, cantidad excede saldo de recepción, OC/recepción incompatible), simulación expirada (`SIMULACION_EXPIRADA`), `hashContenidoValidado` manipulado (`CONTENIDO_MANIPULADO`), o CDR adjunto correspondiente a otro comprobante. |

### 28.4 Ejemplos reales de Payloads

**Ejemplo 1 — `POST /api/integraciones/proveedores/facturas/simulador/simular` (`SimularFacturaDualDto`):**
```json
{
  "rucProveedor": "20111222331",
  "tipoComprobanteCodigo": "FACTURA",
  "serie": "SIM1",
  "numero": "00000001",
  "fechaEmision": "2026-11-20",
  "monedaCodigo": "PEN",
  "subtotal": 100.00,
  "descuentoTotal": 0.00,
  "impuesto": 18.00,
  "importeTotal": 118.00,
  "ordenCompraId": 1,
  "recepcionIds": [1],
  "lineas": [
    {
      "codigoProducto": "SKU-001",
      "descripcion": "Producto 1",
      "cantidad": 10,
      "precioUnitario": 10.00,
      "descuento": 0,
      "subtotal": 100.00,
      "porcentajeImpuesto": 18,
      "importeImpuesto": 18.00,
      "importeTotal": 118.00
    }
  ]
}
```

**Ejemplo 2 — `POST /api/integraciones/proveedores/facturas/simulaciones/{simulacionId}/confirmar` (`ConfirmarSimulacionFacturaDto`):**
```json
{
  "hashContenidoValidado": "a94f3c...",
  "idempotencyKey": "FACT-SIM1-00000001-20261127"
}
```

**Ejemplo 3 — Respuesta `201 Created` (`ConfirmacionFacturaProveedorRespuestaDto`):**
```json
{
  "simulacionId": "4f85c4e2-08f5-4b74-a6e7-72c01f0c8f11",
  "comprobanteProveedorId": 120,
  "documentoProveedorRecibidoId": null,
  "tipoComprobanteCodigo": "FACTURA",
  "serie": "SIM1",
  "numero": "00000001",
  "serieNumero": "SIM1-00000001",
  "canalOrigen": "SIMULADOR",
  "esDocumentoSimulado": true,
  "sucursalId": 1,
  "ordenCompraId": 1,
  "recepcionPrincipalId": 1,
  "recepcionIds": [1],
  "estado": "PENDIENTE_VALIDACION",
  "estadoValidacionDocumentaria": "PENDIENTE",
  "estadoSunatCdr": "NO_APLICA",
  "estadoFirmaDigital": "NO_APLICA",
  "siguienteAccion": "VALIDAR_TRES_VIAS",
  "rutaSiguienteAccion": "/api/comprobantes-proveedor/120/validar",
  "esIdempotente": false,
  "mensaje": "Factura confirmada y registrada en estado PendienteValidacion."
}
```

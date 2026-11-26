# Contrato API — Contabilidad y Finanzas (OneMASS ERP)

> **Estado:** FASE 1 validada funcionalmente + FASE 2 implementada en código (Ventas, Comprobantes de Venta, Cuentas por Cobrar, Cuotas y Movimientos, Reconocimiento de Ventas, Costo de Venta valorizado, Destino de Compras, Cobranzas parciales/totales y Asiento de Cobranza).
> **Autenticación:** `Authorization: Bearer <token>` (actor derivado exclusivamente de `ClaimTypes.NameIdentifier`).  
> **Prohibición:** Nunca enviar `usuarioId`, `creadoPorUsuarioId`, `modificadoPorUsuarioId`, `cuentaContableId` en cobranzas, costos unitarios manuales ni `sucursalId` para evadir alcance territorial.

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
- `GET /api/clientes` (Roles lectura: `ANALISTA_CXC`, `VENDEDOR_CAJERO`, `GESTOR_MAESTROS`, `EJECUTOR_TESORERIA`, `CONTADOR`, `AUDITOR`, `GERENCIA`)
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

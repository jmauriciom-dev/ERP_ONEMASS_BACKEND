# Contrato API — Contabilidad y Finanzas (OneMASS ERP)

> **Estado:** FASE 1 completada (Plan PCGE versionado, Motor Contable Central, Parametrización Multilínea, Reconocimiento Contable de Compras, Libro Diario, Libro Mayor y Balance de Comprobación).  
> **Autenticación:** `Authorization: Bearer <token>` (actor derivado exclusivamente de `ClaimTypes.NameIdentifier`).  
> **Prohibición:** Nunca enviar `usuarioId`, `creadoPorUsuarioId`, `modificadoPorUsuarioId` ni `sucursalId` para evadir alcance territorial.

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
| `422 Unprocessable Entity` | Periodo cerrado, cuenta inactiva/sin movimiento, falta tercero/centro de costo/sucursal/documento, falta CxP |
| `500 Internal Server Error` | Mensaje genérico; detalle técnico únicamente en `ILogger` |

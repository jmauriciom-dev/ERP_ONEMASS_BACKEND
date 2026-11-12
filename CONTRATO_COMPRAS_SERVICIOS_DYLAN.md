# Entrega de Compras a Finanzas y Recepción

## Campos disponibles

- `OrdenCompra.TipoCompra`: `MATERIAL`, `ACTIVO` o `SERVICIO`.
- `OrdenCompra.SolicitudCotizacionId`: origen de todas las OC parciales de una cotización. El campo antiguo `SolicitudCotizacion.OrdenCompraId` conserva solo la primera OC por compatibilidad.
- `OrdenCompraDetalle.SolicitudCotizacionItemId`: ítem original para calcular cantidades compradas y saldo pendiente.
- En servicios, `OrdenCompraDetalle.ProductoId` es `NULL`; `Descripcion` y `Unidad` conservan el texto acordado con el proveedor.
- `OrdenCompra.FechaConformidadServicio` y `ObservacionConformidadServicio`: registro único, permitido solo después de enviar la OC de servicio. API: `POST /api/ordenes-compra/{id}/conformidad-servicio` con `{ "observacion": "..." }`.
- `GET /api/solicitudes-cotizacion/{id}/saldo-orden` devuelve cantidades pendientes; `POST /api/solicitudes-cotizacion/{id}/generar-orden-compra` acepta `lineas` con `solicitudCotizacionItemId` y `cantidad`.
- La creación pública directa de OC se retiró: toda OC nueva debe partir de una cotización adjudicada vinculada con solicitudes aprobadas.

## Pendiente de otros responsables

**Mauricio (Finanzas):** adaptar el registro y la validación del comprobante de proveedor para aceptar una OC de tipo `SERVICIO` con conformidad, sin `RecepcionId`. Validar proveedor, importes e ítems contra la OC y evitar crear dos obligaciones por el mismo comprobante. Decidir el asiento contable según `TipoCompra`; `ACTIVO` debe dirigirse al tratamiento de activos fijos. Mauricio revisa la migración `DylanComprasParcialesServicios` antes de aplicarla en Azure SQL.

**Jhonatan (Recepción):** las OC `MATERIAL` y `ACTIVO` continúan por recepción física. Las OC `SERVICIO` ya se excluyen de la bandeja de recepción y se rechazan si se intenta abrir una recepción.

**Deisler (Inventario):** cada tienda representada por `Almacen` necesita una zona y una ubicación activas para que el cierre de Distribución registre la entrada de stock.

La conformidad registra la aceptación operativa del servicio. No crea factura, cuenta por pagar ni asiento automáticamente: esas operaciones requieren el comprobante real y corresponden al módulo financiero.

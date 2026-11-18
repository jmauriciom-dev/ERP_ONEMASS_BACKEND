# Catálogo de ejemplo para Compras — OneMASS

**Uso:** datos ficticios de demostración, no catálogo oficial ni precios reales de Tiendas Mass. Revisar SKU y nombre contra la base antes de cargar para evitar duplicados. Las categorías y unidades deben existir primero. Los artículos usan los prefijos `PROD-`, `ACT-` y `SERV-`; el SQL renombra los cuatro `MASS-` existentes conservando sus registros e identificadores.

## Ejecución de la carga

1. Abrir `docs/CargaCatalogoCompras_OneMASS.sql` conectado a la base que se vaya a actualizar. Con `@Aplicar = 0`, la consulta solo muestra la vista previa y no modifica registros ni identidades.
2. Revisar que la base y los recuentos correspondan al entorno previsto. El 18/11/2026 la vista previa indicó: 4 SKU renombrados, 2 textos de Kardex, 4 categorías normalizadas, 13 categorías nuevas, 35 productos nuevos y 8 servicios.
3. Cambiar a `@Aplicar = 1` y ejecutar una sola vez. La transacción aplica todos los cambios o ninguno. El resultado final muestra los cuatro `Id` originales con los SKU nuevos y el mismo stock.

No crea existencias ni altas patrimoniales. Los precios nuevos son ilustrativos y deben revisarse antes de una operación real. El cambio del frontend que elimina el SKU fijo `MASS-001` debe publicarse junto con esta carga.
Este archivo está preparado para una base que ya contiene los cuatro productos `MASS-001` a `MASS-004` y el Kardex legado; una base vacía requiere cargar primero esos maestros o usar un script inicial diferente.

## Materiales, mercadería e insumos (31)

| SKU sugerido | Artículo de catálogo | Categoría sugerida | Unidad | Uso |
| --- | --- | --- | --- | --- |
| PROD-031 (antes MASS-001) | Leche fresca Bells 1 L | Lácteos y refrigerados | UND | Venta y cadena de frío |
| PROD-032 (antes MASS-002) | Arroz extra Mass 1 kg | Abarrotes secos | UND | Venta; revisar `PROD-001` duplicado |
| PROD-002 | Azúcar blanca 1 kg | Abarrotes | UND | Venta |
| PROD-034 (antes MASS-004) | Aceite vegetal Bells 1 L | Lácteos y refrigerados (actual) | UND | Venta; corregir categoría y ubicación en un cambio posterior |
| PROD-004 | Fideos spaghetti 500 g | Abarrotes | UND | Venta |
| PROD-005 | Harina de trigo 1 kg | Abarrotes | UND | Venta |
| PROD-006 | Sal yodada 1 kg | Abarrotes | UND | Venta |
| PROD-007 | Lentejas 500 g | Abarrotes | UND | Venta |
| PROD-008 | Atún en lata 170 g | Conservas | UND | Venta |
| PROD-009 | Leche evaporada 400 g | Abarrotes secos (larga vida) | UND | Venta; no requiere cadena de frío |
| PROD-033 (antes MASS-003) | Yogur de fresa 1 L | Lácteos y refrigerados | UND | Venta y cadena de frío |
| PROD-011 | Queso fresco 250 g | Lácteos | UND | Venta y cadena de frío |
| PROD-012 | Mantequilla 200 g | Lácteos | UND | Venta y cadena de frío |
| PROD-013 | Huevos de gallina x12 | Frescos | PQT | Venta y control de vencimiento |
| PROD-014 | Pollo refrigerado 1 kg | Frescos | KG | Venta y cadena de frío |
| PROD-015 | Papa blanca 1 kg | Frutas y verduras | KG | Venta |
| PROD-016 | Plátano de seda 1 kg | Frutas y verduras | KG | Venta |
| PROD-017 | Pan de molde 500 g | Panadería | UND | Venta |
| PROD-018 | Galletas de vainilla 6 unidades | Snacks | PQT | Venta |
| PROD-019 | Agua de mesa 625 mL | Bebidas | UND | Venta |
| PROD-020 | Gaseosa 1.5 L | Bebidas | UND | Venta |
| PROD-021 | Café molido 250 g | Bebidas | UND | Venta |
| PROD-022 | Detergente en polvo 900 g | Limpieza hogar | UND | Venta |
| PROD-023 | Lavavajillas líquido 750 mL | Limpieza hogar | UND | Venta |
| PROD-024 | Papel higiénico x4 rollos | Cuidado personal | PQT | Venta |
| PROD-025 | Jabón de tocador 90 g | Cuidado personal | UND | Venta |
| PROD-026 | Bolsas de despacho x100 | Insumos operativos | PQT | Consumo interno |
| PROD-027 | Etiquetas adhesivas para anaquel x100 | Insumos operativos | PQT | Consumo interno |
| PROD-028 | Film stretch para embalaje 2 kg | Insumos operativos | UND | Consumo interno (unidad = rollo) |
| PROD-029 | Cinta de embalaje 48 mm | Insumos operativos | UND | Consumo interno (unidad = rollo) |
| PROD-030 | Papel térmico para caja x10 rollos | Insumos operativos | PQT | Consumo interno |

## Bienes solicitables como activo fijo (8)

| SKU sugerido | Bien del catálogo de compras | Categoría sugerida | Unidad | Alta patrimonial posterior |
| --- | --- | --- | --- | --- |
| ACT-001 | Vitrina refrigerada vertical | Equipos de refrigeración | UND | Serie, ubicación y custodio |
| ACT-002 | Congeladora horizontal comercial | Equipos de refrigeración | UND | Serie, ubicación y custodio |
| ACT-003 | Terminal de punto de venta | Equipos informáticos | UND | Serie, ubicación y custodio |
| ACT-004 | Lector de código de barras | Equipos informáticos | UND | Serie, ubicación y custodio |
| ACT-005 | Balanza electrónica comercial | Equipos de tienda | UND | Serie, ubicación y custodio |
| ACT-006 | Anaquel metálico de tienda | Mobiliario comercial | UND | Ubicación y custodio |
| ACT-007 | Carretilla hidráulica de CEDI | Equipos de almacén | UND | Serie, ubicación y custodio |
| ACT-008 | Cámara de vigilancia IP | Equipos de seguridad | UND | Serie, ubicación y custodio |

Estos son **tipos de bienes comprables**. El registro de cada activo físico se crea después de la recepción y lleva su propia serie, costo, fecha, ubicación, custodio y depreciación. La clasificación contable final debe validarla Contabilidad.

## Servicios (8)

| Código sugerido | Servicio del catálogo | Unidad de solicitud | Caso de demostración |
| --- | --- | --- | --- |
| SERV-001 | Mantenimiento preventivo de refrigeración | SERV | Conformidad de servicio |
| SERV-002 | Reparación de vitrina refrigerada | SERV | Conformidad de servicio |
| SERV-003 | Calibración de balanza comercial | SERV | Conformidad de servicio |
| SERV-004 | Mantenimiento de terminal de punto de venta | SERV | Conformidad de servicio |
| SERV-005 | Fumigación de tienda | SERV | Conformidad de servicio |
| SERV-006 | Limpieza especializada de CEDI | SERV | Conformidad de servicio |
| SERV-007 | Instalación de anaqueles | SERV | Conformidad de servicio |
| SERV-008 | Transporte externo contratado | SERV | Conformidad de servicio |

## Carga y filtro necesarios

1. Registrar categorías y unidades existentes o faltantes; verificar si los productos ya están en la base con otro SKU antes de insertar. El SQL cambia `MASS-001` a `PROD-031`, `MASS-002` a `PROD-032`, `MASS-003` a `PROD-033` y `MASS-004` a `PROD-034`, conservando sus `Id`. También normaliza la condición técnica de `CAT-001` a `CAT-004` a `SECO` o `FRIO` tras comprobar que no haya stock incompatible.
2. Registrar los 31 materiales y 8 bienes comprables en `Producto` (4 materiales ya existen y 27 son nuevos). Pueden existir sin stock: `StockUbicacion` y movimientos representan las existencias físicas.
3. Registrar los 8 servicios en `CatalogoServicio`. No generan stock.
4. La migración `ClasificarCatalogoMaterialActivo_Dylan` agrega `Producto.TipoCatalogo`: asigna `MATERIAL` por defecto y marca como `ACTIVO` los SKU `ACT-` existentes. La API, Solicitud de Pedido y Distribución filtran por ese campo. Aplicar la migración antes de publicar el backend y el frontend actualizados.
5. El maestro `Producto.PrecioVentaBase` es precio de venta referencial; no es una oferta de proveedor. El precio de compra y plazo se registran en cada cotización. Un eventual catálogo proveedor–producto puede guardar referencias históricas, sin sustituir la oferta de la compra concreta.
6. La administración de materiales, activos y servicios se realiza en **Compras → Datos maestros → Productos y servicios**. El Gestor de datos maestros y la cuenta General de pruebas pueden registrar y editar; los demás roles de Compras solo consultan. **Ventas → Datos maestros → Productos** usa la misma pantalla para consultar materiales y activos. La Solicitud de Pedido selecciona elementos existentes. Las categorías y unidades se consultan desde la API compartida.

**Carga mínima para una demostración integrada:** elegir 3–5 productos de venta, 1 insumo operativo, 1 bien de activo fijo y 1 servicio de estas listas. Crear stock inicial solo para los productos que pasen por Distribución; los demás pueden permanecer con stock cero. Preparar tres proveedores capaces de cotizar los mismos ítems del caso de Compras.

## Revisión de los CSV exportados (17/11/2026)

Los archivos de `csv/` no tienen fila de encabezados y usan punto y coma. Se interpretaron con el orden de columnas de las consultas de exportación. Esta tabla describe la situación previa a la carga; el 18/11/2026 se confirmó en Azure la presencia de 32 `PROD-`, 8 `ACT-` y ningún `MASS-`.

| Tabla | Filas | Resultado para la carga |
| --- | ---: | --- |
| `Producto` | 5 | Ya existen leche, arroz, yogur y aceite, más un segundo arroz de prueba. |
| `CategoriaProducto` | 6 | Abarrotes, bebidas, lácteos, limpieza, lácteos/refrigerados y abarrotes secos. |
| `UnidadMedida` | 5 | `UND`, `KG`, `L`, `CJ`, `PQT`. No existe `ROL`; para paquetes usar `PQT`, no `PAQ`, salvo que se cree otra unidad. |
| `ClaseActivo` | 3 | Cómputo/POS, refrigeración y mobiliario. Son clases patrimoniales, no artículos seleccionables en Solicitud de Pedido. |
| `CatalogoServicio` | 0 | La opción Servicio no tendrá elementos hasta registrar servicios. |

**Revisiones pendientes tras la carga:**

1. `MASS-002 · Arroz Extra Mass 1Kg` y `PROD-001 · Arroz extra 1 kg` parecen el mismo artículo. El primero se renombra a `PROD-032`; el segundo muestra precio de venta base `99.99` y descripción de prueba, pero tiene OC, recepciones y comprobantes. Decidir cuál es canónico y revisar referencias antes de desactivar alguno; el script no fusiona sus historiales.
2. `MASS-004 · Aceite Vegetal Bells 1L` usa la categoría 7 (`Lácteos y Refrigerados`), que no corresponde a aceite. El 18/11/2026 tiene 136 unidades en una zona `FRIO`. El script solo cambia su SKU a `PROD-034`: primero hay que definir una categoría seca con condición técnica `SECO` y trasladar el stock mediante el flujo de inventario antes de corregir la categoría.
3. Leche, arroz, yogur y aceite son los cuatro productos existentes. El script cambia únicamente sus códigos; no crea duplicados de esos cuatro artículos.
4. El script `docs/CargaCatalogoCompras_OneMASS.sql` prepara 13 categorías nuevas para este catálogo (conservas, frescos, frutas y verduras, panadería, snacks, cuidado personal, insumos operativos y categorías de equipo). Las tres `ClaseActivo` existentes cubren refrigeración, POS y anaqueles; otros activos propuestos requieren validar una clase apropiada.
5. Hasta aplicar la migración nueva, la base aún no tiene `TipoCatalogo`. Los prefijos `PROD-` y `ACT-` solo sirven para clasificar las filas iniciales durante la migración; después, el filtro usa el campo explícito y valida el tipo también al guardar.

**SKU existentes en uso (consulta de solo lectura, 18/11/2026):** `MASS-001` a `MASS-004` tienen referencias en inventario y datos de planeamiento; `MASS-003` y `MASS-004` también figuran en compras y distribución. `MASS-001` aparece además como texto en `KardexMovimientosPO03` y como valor de respaldo en el frontend de Inventario. `PROD-001` tiene detalles de OC, recepción y comprobante. Por acuerdo del grupo se renombran los cuatro `MASS-` sin sustituir sus filas ni sus `Id`. El SQL actualiza también el Kardex legado; el frontend deja de atribuir a leche cualquier detalle sin SKU.


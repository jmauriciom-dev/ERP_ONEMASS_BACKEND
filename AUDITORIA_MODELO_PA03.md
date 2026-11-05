# Auditoría técnica del modelo PA.03 — ERP_ONEMASS_BACKEND

**Alcance:** inspección estática del workspace local y compilación. No se consultó Azure SQL ni se ejecutó la aplicación, una migración o SQL. El archivo no afirma cuál es el esquema actualmente desplegado.

## 1. Resumen ejecutivo

La compilación del proyecto .NET 10 termina correctamente: **0 errores y 2 advertencias CS8981** en la migración `inicial`. El principal bloqueo técnico es que `ApplicationDbContext` declara únicamente `DbSet<Usuario>` y no configura relaciones; los modelos PA.03 no aparecen en el snapshot ni en las migraciones. Por tanto, las clases financieras encontradas no forman parte del modelo EF persistente actual demostrado por el código revisado.

Se encontraron 32 clases en `Models/Entidades` (una es la base común `EntidadAuditable`), 8 enums y 30 entidades del inventario PA.03. Las 8 enumeraciones se usan en propiedades de entidades, pero ninguna tiene la conversión a `short` solicitada ni el miembro cero `NoDefinido`. Las migraciones/snapshot de Usuario tampoco corresponden a su clase actual: entre otras diferencias, documentan una columna `Password` mientras el modelo actual expone `PasswordHash`. No se puede determinar si una contraseña real se guardó sin protección ni si esas migraciones se aplicaron.

**Severidades confirmadas en este informe:** 0 críticas, 8 altas, 9 medias y 1 baja (la baja agrupa las dos advertencias de compilación). No hay prueba local de pagos, asientos, transacciones, endpoints financieros o servicios que permitan auditar sus reglas de ejecución.

## 2. Resultado de compilación

Comando ejecutado: `dotnet build`.

| Errores | Advertencias | Resultado |
|---:|---:|---|
| 0 | 2 | Compilación correcta para `net10.0`. |

| Archivo y línea | Código | Explicación | Corrección recomendada |
|---|---|---|---|
| `ERP_ONEMASS_BACKEND/Migrations/20261101035718_inicial.cs:8` | CS8981 | El nombre de tipo `inicial` contiene solo caracteres ASCII en minúsculas y puede colisionar con nombres reservados futuros. | Renombrar la migración/clase cuando se autorice una corrección, manteniendo sincronizados archivo, clase y atributos generados. |
| `ERP_ONEMASS_BACKEND/Migrations/20261101035718_inicial.Designer.cs:15` | CS8981 | La clase parcial generada de `inicial` produce la misma advertencia. | Aplicar el mismo renombre coordinado; no silenciar con pragma. |

La compilación no valida que EF pueda construir el modelo ni que la base desplegada coincida con el snapshot.

## 3. Inventario real de archivos encontrados

### Código C# de la aplicación

- `Controllers/HomeController.cs`.
- `Data/ApplicationDbContext.cs`.
- `Program.cs`.
- `Models/ErrorViewModel.cs`.
- **Entidades (32 clases):**
  - `Models/Entidades/Base/EntidadAuditable.cs`.
  - `Models/Entidades/Seguridad/Usuario.cs`.
  - `Models/Entidades/Maestros/`: `CentroCosto`, `CondicionPago`, `CuentaBancaria`, `EntidadBancaria`, `Moneda`, `MotivoBloqueo`, `MotivoRechazoPago`, `Proveedor`, `TipoCambio`, `TipoComprobante`.
  - `Models/Entidades/CuentasPorPagar/`: `ComprobanteProveedor`, `ComprobanteProveedorDetalle`, `CuentaPorPagar`, `CuotaCuentaPorPagar`, `MovimientoCuentaPorPagar`, `ValidacionDocumentaria`.
  - `Models/Entidades/Costos/`: `CostoAdquisicion`, `CostoAdquisicionDetalle`, `KardexValorizado`.
  - `Models/Entidades/Contabilidad/`: `AsientoContable`, `AsientoContableDetalle`, `CuentaContable`, `ParametrizacionContable`.
  - `Models/Entidades/Pagos/`: `AplicacionPago`, `AutorizacionPago`, `OrdenPago`, `PagoProveedor`, `ProgramacionPago`, `ProgramacionPagoDetalle`, `RespuestaBancaria`.
- **Enums (8):** `DecisionAutorizacionPago`, `EstadoAsientoContable`, `EstadoCuentaPorPagar`, `EstadoOrdenPago`, `EstadoProgramacionPago`, `ResultadoBancario`, `TipoAplicacionPago`, `TipoMovimientoCuentaPorPagar`.
- No se encontraron DTOs, ViewModels (salvo `ErrorViewModel`), servicios, repositorios ni controladores de PA.03 en el inventario del proyecto.

### Migraciones y configuración

- `Migrations/20261101035718_inicial.cs` y `.Designer.cs`.
- `Migrations/20261105054527_Creacion_tabla_usuario.cs` y `.Designer.cs`.
- `Migrations/ApplicationDbContextModelSnapshot.cs`.
- `ERP_ONEMASS_BACKEND.csproj`, `appsettings.json`, `appsettings.Development.json` y `Properties/launchSettings.json`.
- Vistas MVC de Home/Shared, recursos estáticos y bibliotecas de frontend. No forman parte del modelo financiero auditado.

## 4. Estructura actual de carpetas

Las 32 clases encontradas están dentro de `Models/Entidades` y separadas en `Base`, `Seguridad`, `Maestros`, `CuentasPorPagar`, `Costos`, `Contabilidad` y `Pagos`, con namespaces coherentes con esas rutas en el código de aplicación. Los 8 enums están correctamente ubicados en `Models/Enums`. `ErrorViewModel` está en `Models` y no se presenta como entidad persistente.

No se observan carpetas duplicadas, archivos de entidad con nombres repetidos en ubicaciones distintas, enums dentro de `Entidades` ni entidades dentro de `Enums`. No existen directorios `DTOs` o `ViewModels`; no se consideran necesarios por sí solos para el modelo actual.

## 5. Inconsistencias de ubicación y namespaces

| Hallazgo | Ubicación actual | Namespace actual | Ubicación/namespace recomendado | Archivos que afectarían una mudanza | Riesgo |
|---|---|---|---|---|---|
| Ninguna clase de aplicación tiene una discrepancia física/namespace confirmada. | — | — | No mover archivos por esta auditoría. | No aplica. | Bajo. |
| El metadata generado de la migración de Usuario referencia `ERP_ONEMASS_BACKEND.Models.Entidades.Usuario`, mientras la clase actual está en Seguridad. Es deriva histórica, no una razón para mover la clase. | `Migrations/20261105054527_Creacion_tabla_usuario.Designer.cs:28`; `Migrations/ApplicationDbContextModelSnapshot.cs:25`; `Models/Entidades/Seguridad/Usuario.cs:5` | Actual: `ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad`; metadata antiguo: `ERP_ONEMASS_BACKEND.Models.Entidades.Usuario`. | Mantener `Usuario.cs` en `Models/Entidades/Seguridad` y reconciliar metadata/migración con el modelo tras revisar historia/esquema. | Si se mueve/renombra Usuario sin ajustar referencias, `Data/ApplicationDbContext.cs` (using/tipo); migration designer/snapshot deben actualizarse para coincidir semánticamente. | Alto: una migración generada sin reconciliación podría transformar o eliminar datos. |

## 6. Revisión de `EntidadAuditable`

`EntidadAuditable` declara una sola vez `FechaCreacion` (`DateTime`, inicializada con `DateTime.UtcNow`), `CreadoPorUsuarioId`, `FechaModificacion` (`DateTime?`), `ModificadoPorUsuarioId`, `Habilitado` y `RowVersion` (`byte[]`, `[Timestamp]`). `[Timestamp]` es una estrategia válida de token de concurrencia en EF Core cuando la entidad se mapea. No se encontraron redeclaraciones con `new` de esas propiedades en las clases hijas.

**Herencia encontrada (21 clases):** `Usuario`, `ValidacionDocumentaria`, `MovimientoCuentaPorPagar`, `ComprobanteProveedor`, `CuotaCuentaPorPagar`, `CuentaPorPagar`, `RespuestaBancaria`, `ProgramacionPagoDetalle`, `EntidadBancaria`, `ParametrizacionContable`, `ProgramacionPago`, `CuentaContable`, `PagoProveedor`, `OrdenPago`, `AutorizacionPago`, `AplicacionPago`, `Proveedor`, `CostoAdquisicion`, `CostoAdquisicionDetalle`, `KardexValorizado` y `CondicionPago`.

**Clases financieras sin herencia auditada:** `ComprobanteProveedorDetalle` y `AsientoContableDetalle`; conviene decidir si sus cambios requieren auditoría independiente. `TipoCambio` también carece de auditoría, importante si se modifican tasas históricas. No se recomienda herencia automática para catálogos simples (`Moneda`, `CentroCosto`, `TipoComprobante`, motivos), donde puede bastar una baja lógica específica.

El modelo actual usa `DateTime` para la auditoría común y `DateTimeOffset` en varios eventos financieros. Conviene unificar la semántica UTC y el tipo temporal. Los campos actor son IDs opcionales sin navegación/FK configurada; además, las migraciones antiguas modelan `CreadoPor`/`ModificadoPor` como texto, no los IDs actuales. El snapshot no registra `RowVersion`.

No se encontraron relaciones autorreferenciales de auditoría configuradas actualmente. Si se añaden navegaciones de creador/modificador a `Usuario`, ambas FKs deben desambiguarse y usar borrado restringido para evitar ciclos o múltiples rutas de cascada.

## 7. Revisión de enums y uso real

Los ocho tipos son `enum : short`, con valores numéricos explícitos y no repetidos que empiezan en 1. Todos aparecen en una propiedad del tipo esperado. Ninguno reserva `0` como `NoDefinido`. No se encontró una propiedad antigua string equivalente para los ocho estados principales, aunque sí quedan estados string en `Usuario` y `CostoAdquisicion` y `ResultadoCodigo` para validación documentaria, que representan conceptos distintos.

| Enum | Archivo | Entidad/propiedad esperada | ¿Usado? | ¿Configurado en DbContext? | Inconsistencia / recomendación |
|---|---|---|---|---|---|
| `EstadoCuentaPorPagar` | `Models/Enums/EstadoCuentaPorPagar.cs` | `CuentaPorPagar.Estado` | Sí | No | Falta conversión `HasConversion<short>()` y valor cero seguro. |
| `TipoMovimientoCuentaPorPagar` | `Models/Enums/TipoMovimientoCuentaPorPagar.cs` | `MovimientoCuentaPorPagar.TipoMovimiento` | Sí | No | Igual: conversión y `NoDefinido = 0`. |
| `EstadoAsientoContable` | `Models/Enums/EstadoAsientoContable.cs` | `AsientoContable.Estado` | Sí | No | Igual; validar transiciones de estado en el dominio. |
| `EstadoProgramacionPago` | `Models/Enums/EstadoProgramacionPago.cs` | `ProgramacionPago.Estado` | Sí, con nombre actual `EstadoCodigo` | No | Renombrar la propiedad a `Estado` cuando se autorice, con revisión de migración. No es string. |
| `DecisionAutorizacionPago` | `Models/Enums/DecisionAutorizacionPago.cs` | `AutorizacionPago.Decision` | Sí | No | Falta conversión y valor cero seguro. |
| `EstadoOrdenPago` | `Models/Enums/EstadoOrdenPago.cs` | `OrdenPago.Estado` | Sí | No | Falta conversión y valor cero seguro. |
| `ResultadoBancario` | `Models/Enums/ResultadoBancario.cs` | `RespuestaBancaria.Resultado` | Sí | No | Falta conversión y valor cero seguro. |
| `TipoAplicacionPago` | `Models/Enums/TipoAplicacionPago.cs` | `AplicacionPago.TipoAplicacion` | Sí | No | Falta conversión y valor cero seguro. |

No hay enums duplicados. **Uso declarado/referenciado: 8/8; uso plenamente conforme a la revisión: 0/8**, debido a la ausencia de conversión explícita y de miembro cero seguro. `Moneda` está implementada como entidad maestra, no como enum, lo cual es correcto.

## 8. Revisión de entidades maestras

| Entidad | Existe | Estado/relación observada | Recomendación / riesgo |
|---|---|---|---|
| `Moneda` | Sí | PK string `MonedaCodigo` limitada a 3; soporta códigos múltiples y flag `EsMonedaBase`. No hay índice/regla para una única moneda base ni navegaciones inversas. | Mantener entidad; asegurar una sola moneda base y FK desde documentos. |
| `TipoCambio` | Sí | Dos códigos y navegaciones a `Moneda`, tasas `decimal(18,6)`, fecha `DateOnly`. No hay configuración explícita de las dos relaciones, unicidad por fecha/par ni checks positivos. | Mapear ambas relaciones inequívocamente y añadir unicidad/validación de tasas y par distinto. |
| `Proveedor` | Sí | RUC de 11 caracteres sin índice único; moneda sin navegación; `CondicionPagoDias` sustituye una referencia a `CondicionPago`. Tiene navegaciones a comprobantes y cuentas. | Índice único RUC; FK a Moneda y evaluar `CondicionPagoId`. No guarda datos bancarios. |
| `CentroCosto` | Sí | Jerarquía autorreferencial con navegación padre/hijos; sin índice único de código ni configuración de borrado visible. | Índice único de código y borrado restringido/protegido para conservar jerarquía. |
| `EntidadBancaria` | Sí | Código y datos básicos; sin índices únicos visibles. | Definir unicidad empresarial de código/RUC. |
| `CuentaBancaria` | Sí | FK/navegación a banco y moneda; cuenta, CCI, titular, límite. No se detectan contraseñas/tokens. | Índices con alcance empresarial (banco/moneda para número; CCI según regla). No persistir credenciales bancarias aquí. |
| `TipoComprobante` | Sí | Clave string y flags; ningún índice adicional o vínculo desde comprobante. | Configurar FK y reglas sobre `IncrementaDeuda`/`DisminuyeDeuda` mutuamente excluyentes. |
| `CondicionPago` | Sí | Catálogo con días y cuotas; no se referencia desde `Proveedor`. | Crear vínculo solo si la condición se gobierna como maestro; no duplicar con `CondicionPagoDias`. |
| `MotivoBloqueo` | Sí | Catálogo básico; `CuentaPorPagar` guarda motivo como texto sin FK. | Usar FK si la lista es controlada; conservar texto solo si se requiere motivo libre/histórico. |
| `MotivoRechazoPago` | Sí | Catálogo con `OrigenCodigo`, sin índice ni relación visible con autorización/respuesta. | Definir unicidad y referencias si los motivos se administran centralmente. |

La revisión no encontró configuración de índices únicos, restricciones CHECK o reglas de baja lógica para estos maestros. No se deduce que deban heredar todos de `EntidadAuditable`.

## 9. Revisión de PA.03.01 — Cuentas por pagar

Encontradas: `ComprobanteProveedor`, `ComprobanteProveedorDetalle`, `ValidacionDocumentaria`, `CuentaPorPagar`, `CuotaCuentaPorPagar` y `MovimientoCuentaPorPagar`. No encontradas: `ValidacionDocumentariaDetalle`, `ObservacionDocumentaria`, `RegularizacionDocumentaria` y `AlertaVencimiento`.

El comprobante se enlaza con Proveedor y sus detalles por IDs compatibles (`long`); la cuenta por pagar se enlaza con proveedor y comprobante y admite movimientos/cuotas. Los importes usan `decimal`; en detalle hay cantidad `18,4`, precio `18,6` e importes `18,2`. Las fechas comerciales son `DateOnly` y los eventos de movimiento usan `DateTimeOffset`.

No hay índices únicos que impidan duplicar comprobantes por proveedor/tipo/serie/número ni código de cuenta; tampoco hay mapeo efectivo en `ApplicationDbContext`. No se establecen CHECKs para importe original positivo, saldo no negativo o vencimiento posterior/igual al registro. `CuentaPorPagar` no tiene navegación a Moneda; el tipo de cambio no apunta a `TipoCambio`. `Bloqueada` y `EstadoCuentaPorPagar.Bloqueada` representan el mismo concepto aparente; si ambos se mantienen, definir si el bool es bloqueo operativo actual y el enum un estado de ciclo de cuenta, o eliminar la duplicidad tras autorización. `MotivoBloqueo` es texto, no FK a catálogo. No hay `Solicitud` ni transacción/servicio en el código local que pruebe pagos parciales, aplicación atómica o trazabilidad completa.

## 10. Revisión de PA.03.02 — Costos y valorización

Encontradas: `CostoAdquisicion`, `CostoAdquisicionDetalle` y `KardexValorizado`. No encontradas: `CostoAtribuible`, `ReglaDistribucionCosto`, `ConciliacionInventario` y `ConciliacionInventarioDetalle`.

La cabecera tiene detalles y los costos/cantidades usan decimal con precisión definida. `RecepcionId`, `ProductoId`, `AlmacenId` y `MovimientoInventarioId` no tienen entidades/navegaciones locales en el proyecto; se tratan como dependencias del módulo Logístico, no como ausencia demostrada de una entidad que deba duplicarse aquí. `KardexValorizado` conserva `MovimientoInventarioId` como referencia escalar y no duplica una clase de movimiento físico local, lo cual evita esa duplicación en el código encontrado.

Faltan índices por producto/almacén/fecha/lote, unicidad del movimiento de inventario origen si la regla es uno a uno, reglas de consistencia entre entradas/salidas/saldos y trazabilidad verificable del algoritmo de costo. `CostoAdquisicion.EstadoCodigo` es texto y no hay enlace local a moneda. No se deben crear tablas duplicadas para Recepción/Producto/Almacén/Movimiento sin confirmar la frontera con Logística.

## 11. Revisión de PA.03.03 — Contabilidad

Encontradas: `CuentaContable`, `ParametrizacionContable`, `AsientoContable` y `AsientoContableDetalle`. No encontradas: `AsientoDocumento`, `ConciliacionLogisticaContabilidad` y `ConciliacionLogisticaContabilidadDetalle`.

`CuentaContable.Codigo` no tiene unicidad configurada. `ParametrizacionContable` declara dos FKs y navegaciones hacia la misma entidad, lo que debe mapearse por separado; no se impide que Debe y Haber apunten a la misma cuenta. `AsientoContable` contiene cabecera, estado enum, fecha, totales y detalles. Su número no tiene índice único. El detalle tiene navegaciones a asiento y cuenta; `CentroCostoId` no tiene navegación aunque existe `CentroCosto` local.

No hay restricciones de importe no negativo ni exclusividad Debe/Haber, cálculo/verificación transaccional de igualdad Debe=Haber ni vínculo de origen a documento. El balance entre varias filas no se resuelve con un CHECK de fila: debe validarse en la misma transacción de contabilización, protegiendo concurrencia. No hay evidencia de `DeleteBehavior.Restrict`; el comportamiento por defecto de relaciones requeridas puede ser cascada cuando se mapeen. No se encontraron rutas de eliminación financiera configuradas.

## 12. Revisión de PA.03.04 — Pagos

Encontradas: `ProgramacionPago`, `ProgramacionPagoDetalle`, `AutorizacionPago`, `OrdenPago`, `RespuestaBancaria`, `PagoProveedor` y `AplicacionPago`. No encontrada: `SolicitudAutorizacionPago`.

El detalle enlaza programación y cuenta por pagar; el pago admite aplicaciones y estas enlazan cuenta por pagar. Se emplean enums para estado/decisión/resultado/tipo. Sin embargo, `AutorizacionPago` no tiene navegación a programación ni Usuario; `OrdenPago` no tiene navegación a programación ni a `CuentaBancaria`; `PagoProveedor` no tiene navegaciones a orden, proveedor o asiento. La programación usa nombre `EstadoCodigo` aunque el tipo es enum `EstadoProgramacionPago`.

`UsuarioAutorizadorId` y `UsuarioEjecutorId` existen en entidades distintas, pero no se configura FK/navegación ni se demuestra una regla que impida que el mismo usuario autorice y ejecute. No hay solicitante explícito. La programación puede representar la solicitud mediante su estado, por lo que `SolicitudAutorizacionPago` no es obligatoria si ese flujo y su autor quedan auditados; si se necesita separar creador, solicitud y múltiples decisiones, la entidad separada sería una fase posterior consistente.

No hay unicidad para código de programación/orden ni para referencias bancarias en un ámbito explícito; tampoco idempotency key, límites de importes programados/aplicados frente al saldo o protección transaccional/concurrencia. Se pueden representar pagos parciales en el modelo, pero el código encontrado no prueba que se impidan sobreaplicaciones o doble pago.

## 13. Revisión de relaciones y tipos de datos

No se encontraron `float` ni `double` en las entidades. Los importes se modelan como `decimal` y en general con `[Precision]`. Los tipos de PK/FK coinciden donde ambas partes están presentes en clases locales (`int` para proveedor/cuenta contable; `long` para documentos/detalles). Para IDs logísticos externos no se puede validar compatibilidad sin el módulo propietario.

**21 relaciones locales incompletas** (FK/navegación sin vínculo verificable en el código; se excluyen IDs logísticos externos):

1. `Proveedor.MonedaCodigo` → `Moneda`.
2. `ComprobanteProveedor.TipoComprobanteCodigo` → `TipoComprobante`.
3. `ComprobanteProveedor.MonedaCodigo` → `Moneda`.
4. `CuentaPorPagar.MonedaCodigo` → `Moneda`.
5. `CuentaPorPagar.BloqueadaPorUsuarioId` → `Usuario`.
6. `CostoAdquisicion.MonedaCodigo` → `Moneda`.
7. `AsientoContable.MonedaCodigo` → `Moneda`.
8. `AsientoContableDetalle.CentroCostoId` → `CentroCosto`.
9. `ParametrizacionContable.CentroCostoId` → `CentroCosto`.
10. `ParametrizacionContable.MonedaCodigo` → `Moneda`.
11. `ProgramacionPago.MonedaCodigo` → `Moneda`.
12. `AutorizacionPago.ProgramacionPagoId` → `ProgramacionPago`.
13. `AutorizacionPago.UsuarioAutorizadorId` → `Usuario`.
14. `OrdenPago.ProgramacionPagoId` → `ProgramacionPago`.
15. `OrdenPago.CuentaBancariaOrigenId` → `CuentaBancaria`.
16. `PagoProveedor.OrdenPagoId` → `OrdenPago`.
17. `PagoProveedor.ProveedorId` → `Proveedor`.
18. `PagoProveedor.AsientoContableId` → `AsientoContable`.
19. `PagoProveedor.MonedaCodigo` → `Moneda`.
20–21. `EntidadAuditable.CreadoPorUsuarioId` y `ModificadoPorUsuarioId` (dos roles de FK compartidos por sus descendientes; se cuentan como dos vínculos de modelo y un patrón repetido).

Además, `TipoCambio` tiene las dos navegaciones `MonedaOrigen`/`MonedaDestino` y sus respectivos códigos; el mapeo debe desambiguar ambas relaciones. Proveedor no tiene actualmente FK a `CondicionPago`, por lo que no se cuenta como relación existente rota: solo es una decisión de diseño pendiente. Las colecciones locales se inicializan, no se encontraron propiedades de colección sin inicializar.

No se puede confirmar el comportamiento de borrado de relaciones PA.03 en la base: las entidades no están en el contexto. Al incorporarlas, los documentos/asientos/pagos deben usar borrado restringido o baja lógica, no cascada destructiva.

## 14. Revisión de `ApplicationDbContext`

`Data/ApplicationDbContext.cs` solo declara `DbSet<Usuario> Usuario`; no implementa `OnModelCreating`, no llama a `base.OnModelCreating`, no contiene Fluent API ni DbSets de las entidades PA.03. Las entidades financieras no están conectadas por navegación a `Usuario`, por lo que no se descubren desde ese DbSet. La revisión de código estático encuentra 30 entidades de dominio fuera del modelo/contexto.

**Configuraciones faltantes identificadas:**

- Inclusión/descubrimiento explícito de las 30 entidades PA.03.
- `OnModelCreating` y llamada base.
- `HasConversion<short>()` para los 8 enums.
- Mapeo de las 21 relaciones locales listadas y desambiguación de las dos relaciones de `TipoCambio`.
- Índices únicos y de consulta descritos en maestros, CxP, costos, contabilidad y pagos.
- Los 12 índices únicos candidatos contabilizados para G son: `Proveedor.Ruc`; comprobante (`ProveedorId`, tipo, serie, número); `CuentaPorPagar.Codigo`; `CuentaContable.Codigo`; `AsientoContable.NumeroAsiento`; `ProgramacionPago.Codigo`; `OrdenPago.CodigoOrden`; referencia bancaria de respuesta; referencia de pago dentro del ámbito del banco; tipo de cambio (fecha/par); cuenta bancaria (banco/moneda/número); y CCI cuando aplique. Confirmar el ámbito de cada clave y revisar duplicados antes de migrar.
- Índices de consulta no únicos para Kardex por producto/almacén/fecha/lote y unicidad de `MovimientoInventarioId` si se confirma una fila valorada por movimiento.
- Restricciones CHECK para tasas/importes/saldos y validación de reglas de filas contables.
- `DeleteBehavior.Restrict` (y excepciones deliberadas) para documentos financieros.
- Relaciones con Moneda, las dos cuentas de parametrización, centros de costo y usuarios de autorización/auditoría.
- Precisión/longitud/esquema homogéneos explícitos allí donde DataAnnotations no basten.

No se encontraron métodos de configuración separados declarados y no invocados: no hay configuraciones Fluent API declaradas.

## 15. Revisión de migraciones

- `20261101035718_inicial.cs` tiene `Up` y `Down` vacíos.
- `20261105054527_Creacion_tabla_usuario.cs` crea y en `Down` elimina la tabla `Usuario`.
- Esa migración crea columnas `Password`, `celular` (minúscula, longitud 50), `CreadoPor`, `Modificado`, `ModificadoPor`, y `FechaNacimiento` no nullable.
- La entidad actual usa `PasswordHash`, `Celular` nullable de longitud 15, `FechaCreacion`/`FechaModificacion`, IDs de usuario para auditoría, `DateOnly? FechaNacimiento` y `RowVersion` heredada.
- Su designer y el snapshot repiten el modelo antiguo y namespace antiguo `Models.Entidades.Usuario`; no contienen `PasswordHash` ni `RowVersion`.
- Ninguna migración/snapshot define tablas PA.03, sus FKs, índices, enum conversions o checks.

El `Down` de creación de Usuario elimina la tabla, con pérdida potencial de datos si se ejecuta tras tener registros. No se puede afirmar que se ejecutó ni comparar contra la estructura remota, porque no se consultó Azure SQL. No se ejecutó ninguna migración. **No es seguro generar/aplicar una migración nueva ni proponer Update-Database hasta reconciliar el modelo, revisar el SQL resultante y comprobar el estado de la base.**

## 16. Revisión de seguridad

- `Usuario` expone `PasswordHash`, pero no se encontró ASP.NET Core Identity, `PasswordHasher<Usuario>`, servicio de hashing, autenticación configurada ni middleware `UseAuthentication`. El nombre del campo no demuestra que el valor se hashee.
- La migración/snapshot histórica contienen una columna `Password`. No se puede confirmar que contuviera texto plano; debe tratarse como riesgo pendiente y no mostrar valores.
- `Program.cs` llama a `UseAuthorization` pero no registra un esquema de autenticación; tampoco se encontraron atributos `[Authorize]`. El único controlador es `HomeController`, sin endpoints financieros. No hay roles/relación UsuarioRol observables.
- `appsettings.json` contiene una cadena SQL con servidor, base y usuario configurados; el campo contraseña aparece como placeholder. No se verificó un secreto real y no se reproduce la cadena. Mantener secretos reales fuera de appsettings versionado; usar configuración de secretos y rotar credenciales si alguna vez se comprometieron.
- No se encontraron claves/tokens bancarios en entidades. `CuentaBancaria` almacena número de cuenta, CCI y titular, datos financieros sensibles que requieren acceso limitado, minimización y protección de datos en reposo/logs.
- Sin endpoints/servicios financieros no es posible verificar autorización por operación, segregación, registro de auditoría ni exposición accidental de `PasswordHash` en respuestas.

## 17. Tablas o entidades faltantes

Las ausencias son contra el inventario de referencia, no errores automáticos. Clasificación basada solo en clases/procesos visibles:

| Entidad no encontrada | Clasificación | Motivo / decisión recomendada |
|---|---|---|
| `ValidacionDocumentariaDetalle` | Necesaria en siguiente fase | Solo si se necesitan resultados por documento/regla; `ValidacionDocumentaria` cubre ahora el agregado general. |
| `ObservacionDocumentaria` | Necesaria en siguiente fase | Si se requieren múltiples observaciones con ciclo de vida; hoy existe texto general. |
| `RegularizacionDocumentaria` | Necesaria en siguiente fase | Si se registra quién/qué/cuándo corrigió una observación; no modelado ahora. |
| `AlertaVencimiento` | Opcional | Puede derivarse por consulta/servicio; persistir solo si se necesita entrega/acknowledgement. |
| `CostoAtribuible` | Responsabilidad de otro módulo o siguiente fase | Campos agregados existen en `CostoAdquisicion`; separar si se necesita detalle independiente. |
| `ReglaDistribucionCosto` | Necesaria en siguiente fase | Solo si las reglas de asignación son parametrizables. |
| `ConciliacionInventario` | Responsabilidad de otro módulo o siguiente fase | Depende de la frontera con Inventarios/Logística. |
| `ConciliacionInventarioDetalle` | Responsabilidad de otro módulo o siguiente fase | Detalle de la conciliación anterior, no necesario antes de definir integración. |
| `AsientoDocumento` | Necesaria en siguiente fase | Recomendable para vincular asiento a uno o más documentos de origen y auditoría. |
| `ConciliacionLogisticaContabilidad` | Responsabilidad de otro módulo o siguiente fase | Depende del proceso de integración entre módulos. |
| `ConciliacionLogisticaContabilidadDetalle` | Responsabilidad de otro módulo o siguiente fase | Debe seguir la decisión de propiedad del proceso de conciliación. |
| `SolicitudAutorizacionPago` | No necesaria si el flujo existente es suficiente | `ProgramacionPago.Estado` y `AutorizacionPago` pueden representar el flujo; separar solo para guardar solicitud/solicitante y aprobaciones independientes. |
| `EventoAuditoria` | Necesaria en siguiente fase | Base auditable registra último cambio, no historial de eventos. |
| `HistorialEstado` | Necesaria en siguiente fase | Solo si se requiere traza completa de transiciones; no está representada. |
| `IncidenciaProceso` | Opcional | Requiere decisión funcional sobre soporte/reintentos. |
| `Notificacion` | Opcional | Puede ser responsabilidad de una plataforma de notificaciones. |
| `DocumentoAdjunto` | Necesaria en siguiente fase | Si PA.03 administra evidencias documentales; almacenar binarios puede ser responsabilidad de otro servicio. |

No hay entidad faltante clasificada como obligatoria para migrar inmediatamente sin requisitos adicionales.

## 18. Riesgos de integridad de datos e inconsistencias adicionales

1. **Doble registro:** sin índices únicos de comprobante, programación/orden o referencias de banco, una misma operación puede insertarse más de una vez.
2. **Sobreaplicación:** el modelo no establece que lo aplicado/programado sea menor o igual al saldo de la cuenta; tampoco se encontró lógica transaccional/idempotente.
3. **Contabilidad:** no se valida la igualdad total Debe/Haber ni la condición por detalle dentro de una transacción.
4. **Concurrencia:** `RowVersion` está en la clase base, pero no en el snapshot/migración actual; su uso efectivo en tablas financieras no está demostrado.
5. **Borrado:** no hay `Restrict` definido en DbContext; relaciones requeridas pueden resultar en cascada al configurarlas. Un borrado financiero debe conservar documentos y asientos.
6. **Tipos de cambio:** no hay unicidad por fecha/par ni restricciones positivas; importes/monedas pueden divergir si no se controla el origen/tasa usada.
7. **Monedas:** varias entidades tienen `MonedaCodigo` sin navegación/FK explícita; se permite referencia inválida si no se configura integridad.
8. **Auditoría/segregación:** IDs de creador/modificador/autorizador/ejecutor no tienen integridad referencial visible ni reglas que separen autorizar de ejecutar.
9. **Estados:** no se encontró control de transiciones; algunos catálogos guardan estado como texto. La revisión no verifica código de dominio porque no hay servicios implementados.
10. **Logística:** IDs de recepción/producto/almacén/movimiento son dependencias externas plausibles; confirmar tipos y reglas con Logística antes de migrar o duplicar estructuras.

## 19. Recomendaciones priorizadas y registro de hallazgos

Los hallazgos siguientes son únicos; las secciones anteriores describen contexto. “Requiere migración” se refiere a cambios de esquema si se aplicaran, no a ejecución en esta auditoría.

| ID | Severidad | Módulo | Archivo | Línea o elemento | Problema | Consecuencia | Corrección recomendada | ¿Requiere migración? | Riesgo de pérdida de datos |
|---|---|---|---|---|---|---|---|---|---|
| H01 | ALTO | Persistencia PA.03 | `Data/ApplicationDbContext.cs` | 18; archivo completo | Solo hay `DbSet<Usuario>`; las 30 entidades PA.03 no se incluyen ni se conectan desde Usuario. | Los modelos financieros no forman parte del modelo EF local probado y no aparecen en migraciones. | Diseñar e incorporar entidades/relaciones por fases y validar el modelo antes de generar cualquier migración. | Sí, para persistir PA.03. | Medio/alto: depende del esquema y datos remotos desconocidos. |
| H02 | ALTO | Seguridad/migraciones | `Migrations/20261105054527_Creacion_tabla_usuario.cs`, designer y snapshot; `Models/Entidades/Seguridad/Usuario.cs` | Up 14–39; Designer 28–105; Snapshot 25–103; Usuario 20–25, 41–56 | Migración y snapshot antiguos no coinciden con Usuario actual (`Password` vs `PasswordHash`, auditoría, celular, nulabilidad, RowVersion y namespace). | Una migración de reconciliación mal generada puede perder/cortar datos o mantener almacenamiento inseguro. | Determinar historial real y estructura aplicada; preparar transformación de datos y revisar SQL sin aplicarlo hasta autorización. | Sí, si se alinea el esquema. | Alto; `Down` elimina `Usuario`. |
| H03 | ALTO | Seguridad | `Program.cs`; `Models/Entidades/Seguridad/Usuario.cs` | Program.cs 8–25; Usuario 20–25 | No hay Identity/autenticación/hash verificable; el modelo actual nombra `PasswordHash`, pero la migración guarda `Password`. | Riesgo de credenciales no protegidas y endpoints futuros sin identidad/autorización efectiva. | Adoptar hashing verificado y esquema autenticado/autorizado; revisar datos históricos sin exponerlos. | Probablemente, al modificar usuario/roles. | Alto si se transforma credencial incorrectamente. |
| H04 | ALTO | CxP/Pagos | Entidades CxP y Pagos; `ApplicationDbContext.cs` | Campos de código/referencia; sin índices | No hay unicidad efectiva para comprobante, cuenta por pagar, orden/programación ni referencias bancarias/idempotencia. | Doble comprobante, orden o pago y conciliación duplicada. | Definir claves únicas y ámbito empresarial; añadir idempotencia en operaciones de creación/ejecución. | Sí. | Medio/alto si ya hubiera duplicados en la base. |
| H05 | ALTO | Finanzas/Contabilidad | `CuentaPorPagar.cs`, `AplicacionPago.cs`, `AsientoContable*.cs`, `TipoCambio.cs` | Importes/saldos; sin CHECK/servicio presente | No se demuestra saldo no negativo, límite de aplicación, tasas positivas ni asiento equilibrado. | Saldos y contabilidad pueden quedar inconsistentes bajo datos inválidos o concurrencia. | Checks de fila y validación de dominio/transacción para reglas entre filas, con control de concurrencia. | Mixto: sí para CHECKs; lógica no siempre requiere esquema. | Alto por posible corrupción de saldos/asientos. |
| H06 | ALTO | Integridad/retención | `Data/ApplicationDbContext.cs` | No hay configuraciones `DeleteBehavior` | No existe política de borrado para documentos/asientos/pagos; convenciones requeridas pueden crear cascadas al mapear. | Eliminación de cabeceras puede borrar trazabilidad financiera. | Configurar `Restrict`/baja lógica y probar rutas de borrado explícitamente. | Sí, al cambiar FKs. | Alto. |
| H07 | ALTO | Pagos/Segregación | `AutorizacionPago.cs`, `OrdenPago.cs`, `PagoProveedor.cs` | IDs de programación, usuarios, cuenta bancaria y proveedor | FKs/navegaciones faltantes y ninguna regla visible que impida que autorizador y ejecutor sean la misma persona. | Autorizaciones huérfanas, trazabilidad incompleta o segregación de funciones no aplicada. | Mapear FKs a Usuario, programación, cuenta, proveedor/orden/asiento y validar segregación en el flujo transaccional. | Sí para relaciones. | Medio/alto por integridad y auditoría. |
| H08 | ALTO | Concurrencia | `EntidadAuditable.cs`; `Migrations/ApplicationDbContextModelSnapshot.cs` | EntidadAuditable 19–20; snapshot sin RowVersion | Hay `[Timestamp]` en la base de código, pero no está presente en el snapshot/migración de Usuario y ninguna entidad financiera está mapeada. | Dos operaciones concurrentes podrían sobreescribir saldo/estado si no se incluye token en esquema y flujo. | Confirmar tipo rowversion en tablas relevantes y tratar conflictos de concurrencia en servicios. | Sí. | Alto para importes/saldos bajo concurrencia. |
| M01 | MEDIO | Auditoría | `Models/Entidades/Base/EntidadAuditable.cs` | 8, 12 | Auditoría usa `DateTime` mientras eventos financieros usan `DateTimeOffset`; la fecha de modificación es nullable correctamente. | Ambigüedad de zona/UTC en auditoría distribuida. | Unificar estrategia UTC, preferiblemente offset consistente, y generar fechas en servidor. | Sí, si se cambia el tipo SQL. | Bajo/medio. |
| M02 | MEDIO | Enums | `Models/Enums/*.cs`; `ApplicationDbContext.cs` | Declaraciones y ausencia de `OnModelCreating` | Los 8 enums se usan, pero carecen de `NoDefinido=0` y conversión a `short`; `ProgramacionPago.Estado` se llama `EstadoCodigo`. | Estado cero accidental y representación SQL no explícita; cambio de nombre futuro puede alterar esquema. | Añadir cero seguro, conversiones y normalizar nombre cuando se apruebe, con migración revisada. | Sí, si el almacenamiento cambia. | Medio por conversión de valores existentes. |
| M03 | MEDIO | Maestros | Entidades de Maestros; `ApplicationDbContext.cs` | RUC, códigos, cuenta bancaria, par/fecha de cambio | Sin unicidades/checks para maestros, FX y códigos; una sola moneda base no está garantizada. | Datos duplicados, tasas inválidas y referencias ambiguas. | Definir índices únicos compuestos conforme a regla del negocio y checks de tasa/moneda base. | Sí. | Medio si existen duplicados. |
| M04 | MEDIO | Relaciones financieras | Entidades PA.03 | Ver lista de 21 en sección 13 | Referencias locales de moneda, centro de costo, usuario, programación, cuenta bancaria, proveedor y asiento sin relación navegable/configurable; FX requiere dos relaciones explícitas. | Integridad referencial y consultas seguras no quedan garantizadas. | Añadir navegaciones/FKs o mapping Fluent explícito y establecer borrado seguro. | Sí. | Medio/alto si se corrigen datos inválidos. |
| M05 | MEDIO | CxP | `CuentaPorPagar.cs`; `EstadoCuentaPorPagar.cs` | CuentaPorPagar 39–49; enum 10 | `Bloqueada` bool y estado enum `Bloqueada` duplican estado; motivo como texto no referencia catálogo. | Combinaciones contradictorias y reportes inconsistentes. | Definir una sola fuente de verdad y la relación/uso de motivo. | Probablemente. | Bajo/medio. |
| M06 | MEDIO | Alcance PA.03 | Inventario de clases de referencia | Sección 17 | Faltan 17 elementos del inventario, varios opcionales o externos; no hay proceso funcional visible que determine alcance definitivo. | Riesgo de brechas de trazabilidad/conciliación si se requiere ese proceso. | Aprobar alcance funcional y propiedad de módulos antes de crear tablas; no crear automáticamente todos los nombres listados. | Solo para los aprobados. | Bajo si se decide antes de uso; medio después. |
| M07 | MEDIO | Costos/Logística | `CostoAdquisicion*.cs`, `KardexValorizado.cs` | IDs de recepción/producto/almacén/movimiento | Referencias externas sin navegación/constraint local y sin índices del kardex. | Desalineación entre kardex valorado y movimiento físico, o joins lentos. | Acordar contrato con Logística, validar tipos/identidad y usar FK remota/compartida según arquitectura. | Según integración; no duplicar módulo. | Medio si se crean estructuras paralelas. |
| M08 | MEDIO | CxP/Contabilidad | `ComprobanteProveedor.cs`, `CuentaPorPagar.cs`, `AsientoContable*.cs` | FK entre comprobante/cuenta; debe/haber | No se configura unicidad de la relación comprobante-cuenta ni checks de importes; el modelo tampoco define reglas de vencimiento/total. | Relación 1:N accidental o importes de documento/asiento incongruentes. | Establecer cardinalidad real, unicidad y validaciones de cabecera/detalle en transacción. | Sí para unicidad/checks. | Medio. |
| M09 | MEDIO | Auditoría financiera | `ComprobanteProveedorDetalle.cs`, `AsientoContableDetalle.cs`, `TipoCambio.cs` | Declaraciones de clase | Detalles y tipos de cambio no heredan auditoría; no hay historial de cambios de tasa. | Menor trazabilidad de modificación de líneas y tasas usadas. | Decidir auditoría según inmutabilidad/corrección permitida; conservar tasa aplicada en documento/asiento. | Si se altera esquema. | Bajo/medio. |
| L01 | BAJO | Convenciones/build | Migración `inicial` | Dos sitios: `inicial.cs:8`, `inicial.Designer.cs:15` | Dos advertencias CS8981, sin errores de compilación. | Riesgo futuro de colisión de identificador. | Renombre coordinado; no ocultar advertencia. | No por sí solo; renombrar migración requiere cuidado. | Bajo. |

### Orden recomendado de corrección

1. Antes de cualquier migración, determinar si la migración de Usuario se aplicó y reconciliarla con el modelo actual; preservar credenciales sin leerlas ni registrarlas.
2. Acordar autenticación, hashing, roles/policies y segregación solicitante/autorizador/ejecutor.
3. Completar el inventario funcional PA.03 y acordar límites con Logística.
4. Diseñar el grafo relacional/moneda/auditoría en `ApplicationDbContext`, con claves y borrado seguro.
5. Definir unicidades y CHECKs de CxP, pagos, FX e inventarios; revisar datos existentes antes de crear índices.
6. Mapear enums explícitamente y decidir el tratamiento de los valores cero/estados históricos.
7. Implementar transacciones, idempotencia y concurrencia optimista en operaciones de pago/aplicación.
8. Implementar validación transaccional Debe=Haber, período y trazabilidad del documento origen.
9. Revisar precisiones, tipos temporales UTC, índices de consulta e interoperabilidad con Logística.
10. Generar SQL de migración solo tras validar el modelo y revisar ese SQL; aplicar únicamente con autorización y plan de respaldo.

## 20. Orden recomendado de corrección y resumen final obligatorio

El orden detallado está en la sección 19. Resumen de conteos basados en archivos locales:

| Indicador | Resultado |
|---|---|
| A. Clases en `Models/Entidades` | **32** (31 clases de dominio, incluida Usuario, más `EntidadAuditable` como base común). |
| B. Enums | **8**. |
| C. Enums correctamente utilizados | **0 plenamente conformes** a la revisión de uso + conversión + valor cero. **8/8 referenciados** por propiedades de entidad. |
| D. Enums definidos pero no utilizados | **0**. |
| E. Relaciones locales faltantes | **21** vínculos enumerados en sección 13; adicionalmente 2 relaciones de `TipoCambio` requieren configuración inequívoca. |
| F. DbSet/descubrimiento faltante | **30** entidades PA.03 no incluidas ni alcanzables desde el único DbSet `Usuario`. |
| G. Configuración Fluent API | **0 configuraciones existentes**. Como mínimo, 42 bloques/decisiones de configuración enumerados para completar (1 llamada base + 8 conversiones enum + 21 relaciones + 12 índices únicos candidatos); restricciones CHECK y mapeos específicos de moneda/FX deben añadirse según regla final. |
| H. Entidades maestras faltantes | **0 de 10**. |
| I. Errores de compilación | **0**. |
| J. Advertencias de compilación | **2** (CS8981, migración `inicial`). |
| K. Hallazgos críticos | **0 confirmados** con evidencia local. La posible persistencia histórica de contraseñas sin hash no puede confirmarse y está clasificada ALTA como riesgo. |
| L. Hallazgos altos | **8**. |
| M. Primeras 10 correcciones | Las 10 recomendaciones ordenadas en la sección 19. |
| N. Entidades que pueden incluirse en la próxima migración segura | **Ninguna confirmable ahora**: no se consultó la base, Usuario está en deriva y PA.03 no está mapeado. |
| O. Entidades que no deben migrarse todavía | No migrar entidades PA.03 hasta cerrar contexto, reglas, relaciones, historial y revisión del SQL. No alterar Usuario hasta conocer el estado desplegado y reconciliar los datos. |

**Conteo adicional de severidad:** 0 críticas, 8 altas, 9 medias, 1 baja. El hallazgo L01 incluye también el `using System.ComponentModel.DataAnnotations.Schema` no utilizado en `Models/Entidades/Seguridad/Usuario.cs:2`. El conteo de configuraciones de G es un inventario mínimo explícito; los CHECKs y reglas transaccionales dependen de la validación del negocio y no se cuentan como bloques cerrados antes de acordar dichas reglas.

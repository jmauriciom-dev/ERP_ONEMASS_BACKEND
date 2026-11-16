# Roles del ERP OneMASS

La asignación de roles usa cuentas personales del ERP. Una persona puede tener varios roles operativos compatibles. Administrador ERP, Auditor y Gerencia requieren cuentas exclusivas.

## Orden de implementación

| Bloque | Proceso | Roles |
| --- | --- | --- |
| 1 | Seguridad | Administrador ERP, Auditor, Gerencia |
| 2 | Datos maestros | Gestor de datos maestros |
| 3 | Compras | Solicitante de área, Jefatura de área, Analista de Compras, Comité de Compras |
| 4 | Recepción, inventario y activos | Operador de recepción, Inspector de calidad, Control de inventario, Control patrimonial |
| 5 | Distribución y transporte | Operador de tienda, Coordinador de distribución, Operario de CEDI, Conductor |
| 6 | Planeamiento | Analista de planeamiento |
| 7 | Finanzas | Analista de Cuentas por Pagar, Programador de pagos, Autorizador de pagos, Ejecutor de Tesorería, Contador |
| 8 | Ventas y CRM | Vendedor/cajero, Atención al cliente |

Total: 24 roles funcionales y un rol adicional `ACCESO_GENERAL_PRUEBAS` para una única cuenta compartida durante las pruebas del equipo. Sus códigos están en `Models/Entidades/Seguridad/RolesErp.cs`.

## Cuenta general de pruebas

La migración `AccesoGeneralPruebas_Dylan` agrega el rol 25 y limita su asignación a una sola cuenta. Este rol abre todos los módulos, incluida Seguridad, y permite las operaciones de todas las API del ERP. Se asigna como único rol de la cuenta; no cambia los permisos de las demás cuentas.

Tras aplicar la migración y publicar backend y frontend, el Administrador ERP crea una cuenta nueva de prueba desde Seguridad > Usuarios y roles y pulsa «Dar acceso general». La contraseña debe elegirse al crear esa cuenta. Los usuarios ya existentes no se eliminan. Si se desconoce la contraseña del antiguo «Usuario Simulación ERP», conviene dejarlo sin rol y crear la cuenta nueva.

Las acciones de una cuenta compartida quedan registradas bajo un solo usuario, sin identificar al compañero que las realizó. Para verificar aprobaciones y separación de funciones se deben usar después cuentas personales con los roles específicos.

## Alcance del bloque 1

- La migración `SeguridadRolesSesiones_Dylan` crea `Rol`, `UsuarioRol` y `SesionUsuario`, e inserta los 24 roles. No cambia datos de negocio.
- El Administrador ERP crea cuentas y asigna roles. No tiene acceso automático a las operaciones de negocio.
- Auditor y Gerencia acceden a Reportes. Sus consultas de solo lectura sobre procesos se habilitarán al implementar cada bloque funcional.
- Cada sesión usa un token aleatorio revocable. El servidor almacena su hash, comprueba estado de cuenta y roles en cada solicitud y rechaza cuentas inactivas.
- El acceso a la API requiere sesión, salvo salud, inicio de sesión y la creación inicial del administrador. Hay una puerta por módulo en la API. Las acciones específicas dentro de cada módulo se completan en sus respectivos bloques: por ejemplo, separar registrar solicitud de aprobarla en Compras.
- En la interfaz se ocultan las aplicaciones ajenas al rol. Una URL directa no autorizada muestra Acceso denegado; el servidor devuelve 401 sin sesión y 403 sin permiso. Las opciones internas de un módulo se filtrarán al definir sus acciones por rol.

## Puesta en marcha

1. Aplicar la migración del backend a la base del entorno correspondiente.
2. Configurar `ERP_BOOTSTRAP_KEY` como variable de entorno del servidor con al menos 32 caracteres aleatorios. No guardar la clave en el repositorio ni en `appsettings.json`.
3. Crear una sola vez el primer Administrador ERP con `POST /api/seguridad/bootstrap`, encabezado `X-Bootstrap-Key` y cuerpo de creación de usuario (`correo`, `contrasena`, `nombre`, `apellidos`, `tipoDocumento`, `numeroDocumento`). El servicio asigna `ADMIN_ERP` automáticamente.
4. Retirar `ERP_BOOTSTRAP_KEY` del entorno después de crear el administrador. Las demás cuentas se crean desde Seguridad > Usuarios y roles.
5. Publicar el frontend del mismo bloque. El inicio de sesión anterior de demostración deja de funcionar.

La migración y los flujos de seguridad se probaron en una base LocalDB separada. La base Azure no se modificó durante estas pruebas.

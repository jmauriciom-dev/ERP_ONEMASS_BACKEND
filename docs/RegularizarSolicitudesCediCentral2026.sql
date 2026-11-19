-- Solicitudes previas a la territorialización: confirmadas por el equipo como CEDI-CENTRAL.
-- Ejecutar primero con @Aplicar = 0 y revisar el resumen. Después cambiar a 1.
-- No modifica solicitudes ya asignadas a otra sucursal ni permisos de usuarios.
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Aplicar bit = 0;
DECLARE @SucursalId int;
DECLARE @Cantidad int = 0;

IF DB_NAME() <> N'bd-erp-onemass-2026'
    THROW 51001, 'Base incorrecta: seleccione bd-erp-onemass-2026.', 1;

IF OBJECT_ID(N'dbo.SolicitudPedido', N'U') IS NULL
    OR COL_LENGTH(N'dbo.SolicitudPedido', N'SucursalId') IS NULL
    OR OBJECT_ID(N'dbo.UsuarioSucursal', N'U') IS NULL
    THROW 51002, 'Faltan las migraciones de sucursales y solicitudes de pedido.', 1;

SELECT @SucursalId = Id
FROM dbo.Sucursal
WHERE Codigo = N'CEDI-CENTRAL' AND Activo = 1 AND Habilitado = 1;

IF @SucursalId IS NULL
    THROW 51003, 'No existe una sucursal CEDI-CENTRAL activa y habilitada.', 1;

SELECT DB_NAME() AS BaseActual, @Aplicar AS Aplicar, @SucursalId AS SucursalCediId,
       COUNT(*) AS SolicitudesSinSucursal
FROM dbo.SolicitudPedido
WHERE SucursalId IS NULL;

SELECT Id, Numero, AreaSolicitante, Estado, CreadoPorUsuarioId
FROM dbo.SolicitudPedido
WHERE SucursalId IS NULL
ORDER BY Id;

-- Una cuenta sin asignación vigente debe revisarse en Seguridad > Usuarios y sucursales.
-- Esta consulta no concede permisos, para preservar asignaciones de solo consulta.
SELECT u.UsuarioId, u.Correo, u.EstadoCodigo
FROM dbo.Usuario AS u
WHERE u.Habilitado = 1 AND u.EstadoCodigo = N'ACTIVO'
  AND NOT EXISTS (
      SELECT 1 FROM dbo.UsuarioSucursal AS us
      WHERE us.UsuarioId = u.UsuarioId AND us.SucursalId = @SucursalId
        AND us.Habilitado = 1 AND us.PuedeConsultar = 1
        AND us.FechaInicio <= SYSUTCDATETIME()
        AND (us.FechaFin IS NULL OR us.FechaFin >= SYSUTCDATETIME())
  )
ORDER BY u.UsuarioId;

IF @Aplicar = 1
BEGIN
    BEGIN TRANSACTION;
    UPDATE dbo.SolicitudPedido
    SET SucursalId = @SucursalId
    WHERE SucursalId IS NULL;
    SET @Cantidad = @@ROWCOUNT;
    COMMIT TRANSACTION;
END;

SELECT @Aplicar AS Aplicar, @Cantidad AS SolicitudesRegularizadas,
       COUNT(*) AS SolicitudesAunSinSucursal
FROM dbo.SolicitudPedido
WHERE SucursalId IS NULL;

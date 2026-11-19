-- Solo lectura: dependencias de los tres productos ajenos al catálogo acordado.
SET NOCOUNT ON;
IF DB_NAME() <> N'bd-erp-onemass-2026'
    THROW 51200, 'Selecciona bd-erp-onemass-2026.', 1;

SELECT DB_NAME() AS BaseSeleccionada, Id, SKU, Nombre
FROM dbo.Producto WHERE Id IN (1,2,3);

SELECT N'OrdenCompraDetalle' AS Tabla, Id, OrdenCompraId AS DocumentoId,
       ProductoId, CAST(NULL AS bigint) AS DetalleOrigenId
FROM dbo.OrdenCompraDetalle WHERE ProductoId IN (1,2,3)
UNION ALL
SELECT N'RecepcionDetalle', Id, RecepcionId, ProductoId, OrdenCompraDetalleId
FROM dbo.RecepcionDetalle WHERE ProductoId IN (1,2,3)
UNION ALL
SELECT N'OrdenIngresoDetalle', Id, OrdenIngresoId, ProductoId, RecepcionDetalleId
FROM dbo.OrdenIngresoDetalle WHERE ProductoId IN (1,2,3)
ORDER BY Tabla, Id;

SELECT N'Lote' AS Tabla, Id, ProductoId, CAST(NULL AS bigint) AS LoteId
FROM dbo.Lote WHERE ProductoId IN (1,2,3)
UNION ALL
SELECT N'StockUbicacion', Id, ProductoId, LoteId
FROM dbo.StockUbicacion WHERE ProductoId IN (1,2,3)
UNION ALL
SELECT N'MovimientoInventario', Id, ProductoId, LoteId
FROM dbo.MovimientoInventario WHERE ProductoId IN (1,2,3)
ORDER BY Tabla, Id;

-- Relaciones salientes y entrantes de las tablas que ya tienen filas afectadas.
DECLARE @Afectadas table (Nombre sysname PRIMARY KEY);
INSERT INTO @Afectadas VALUES
(N'Producto'),(N'Lote'),(N'StockUbicacion'),(N'MovimientoInventario'),
(N'Kardex'),(N'KardexValorizado'),(N'OrdenCompraDetalle'),
(N'RecepcionDetalle'),(N'OrdenIngresoDetalle'),(N'OrdenCompra'),
(N'Recepcion'),(N'OrdenIngreso');

SELECT fk.name AS Restriccion,
       ps.name+N'.'+pt.name AS TablaDependiente,
       pc.name AS ColumnaDependiente,
       rs.name+N'.'+rt.name AS TablaReferenciada,
       rc.name AS ColumnaReferenciada,
       fk.delete_referential_action_desc AS AlBorrar
FROM sys.foreign_key_columns fkc
JOIN sys.foreign_keys fk ON fk.object_id=fkc.constraint_object_id
JOIN sys.tables pt ON pt.object_id=fkc.parent_object_id
JOIN sys.schemas ps ON ps.schema_id=pt.schema_id
JOIN sys.columns pc ON pc.object_id=pt.object_id AND pc.column_id=fkc.parent_column_id
JOIN sys.tables rt ON rt.object_id=fkc.referenced_object_id
JOIN sys.schemas rs ON rs.schema_id=rt.schema_id
JOIN sys.columns rc ON rc.object_id=rt.object_id AND rc.column_id=fkc.referenced_column_id
WHERE EXISTS (SELECT 1 FROM @Afectadas a WHERE a.Nombre=pt.name OR a.Nombre=rt.name)
ORDER BY TablaReferenciada,TablaDependiente,Restriccion;

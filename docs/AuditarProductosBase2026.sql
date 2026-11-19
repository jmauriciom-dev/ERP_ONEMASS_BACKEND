-- Solo lectura. Comprueba los productos actuales y referencias antes de decidir borrados.
SET NOCOUNT ON;
IF DB_NAME() <> N'bd-erp-onemass-2026'
    THROW 51100, 'Selecciona bd-erp-onemass-2026 antes de ejecutar.', 1;

SELECT Id, SKU, Nombre, TipoCatalogo, Activo, Habilitado,
       CategoriaProductoId, UnidadMedidaId
FROM dbo.Producto WHERE Id IN (1,2,3) ORDER BY Id;

SELECT Codigo, Nombre FROM dbo.CategoriaProducto ORDER BY Codigo;
SELECT Codigo, Nombre FROM dbo.CatalogoServicio ORDER BY Codigo;

CREATE TABLE #Referencias (Tabla nvarchar(300), Campo sysname, Filas bigint);
DECLARE @esquema sysname, @tabla sysname, @campo sysname,
        @sql nvarchar(max), @filas bigint;
DECLARE referencias CURSOR LOCAL FAST_FORWARD FOR
SELECT s.name,t.name,c.name
FROM sys.tables t
JOIN sys.schemas s ON s.schema_id=t.schema_id
JOIN sys.columns c ON c.object_id=t.object_id
WHERE t.object_id<>OBJECT_ID(N'dbo.Producto')
  AND (LOWER(c.name) IN (N'productoid',N'idproducto',N'sku',N'productosku')
       OR EXISTS (SELECT 1 FROM sys.foreign_key_columns fk
                  WHERE fk.parent_object_id=t.object_id
                    AND fk.parent_column_id=c.column_id
                    AND fk.referenced_object_id=OBJECT_ID(N'dbo.Producto')))
ORDER BY s.name,t.name,c.name;
OPEN referencias;
FETCH NEXT FROM referencias INTO @esquema,@tabla,@campo;
WHILE @@FETCH_STATUS=0
BEGIN
    SET @sql=N'SELECT @resultado=COUNT_BIG(*) FROM '
       +QUOTENAME(@esquema)+N'.'+QUOTENAME(@tabla)
       +N' WHERE '+QUOTENAME(@campo)
       +CASE WHEN LOWER(@campo) IN (N'sku',N'productosku')
           THEN N' IN (SELECT SKU FROM dbo.Producto WHERE Id IN (1,2,3))'
           ELSE N' IN (1,2,3)' END;
    EXEC sp_executesql @sql,N'@resultado bigint OUTPUT',@resultado=@filas OUTPUT;
    INSERT INTO #Referencias VALUES (@esquema+N'.'+@tabla,@campo,@filas);
    FETCH NEXT FROM referencias INTO @esquema,@tabla,@campo;
END;
CLOSE referencias;
DEALLOCATE referencias;

SELECT Tabla,Campo,Filas FROM #Referencias WHERE Filas>0 ORDER BY Tabla,Campo;
SELECT COUNT(*) AS TablasConReferencias FROM #Referencias WHERE Filas>0;

-- Elimina SOLO los tres productos ajenos al catálogo acordado y sus documentos
-- dependientes. Vista previa por defecto. Ejecutar en bd-erp-onemass-2026.
-- Si hay otras dependencias, toda la operación se revierte.
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @Aplicar bit = 0;

IF DB_NAME() <> N'bd-erp-onemass-2026'
    THROW 51300, 'Base incorrecta. Selecciona bd-erp-onemass-2026.', 1;

DECLARE @Productos table (Id int PRIMARY KEY);
INSERT INTO @Productos
SELECT Id FROM dbo.Producto
WHERE (Id=1 AND SKU=N'SKU-LACT-001' AND Nombre=N'Yogurt Griego Natural 1L')
   OR (Id=2 AND SKU=N'SKU-ABAR-001' AND Nombre=N'Arroz Extra Costeño 5Kg')
   OR (Id=3 AND SKU=N'SKU-ACT-001' AND Nombre=N'Terminal POS Táctil HP Engage One');
IF (SELECT COUNT(*) FROM @Productos)<>3 OR (SELECT COUNT(*) FROM dbo.Producto)<>3
    THROW 51301, 'El catálogo cambió: no se eliminó ningún registro.', 1;

DECLARE @Ordenes table (Id bigint PRIMARY KEY);
INSERT INTO @Ordenes SELECT DISTINCT OrdenCompraId FROM dbo.OrdenCompraDetalle
WHERE ProductoId IN (SELECT Id FROM @Productos);
DECLARE @Recepciones table (Id bigint PRIMARY KEY);
INSERT INTO @Recepciones SELECT Id FROM dbo.Recepcion
WHERE OrdenCompraId IN (SELECT Id FROM @Ordenes)
   OR Id IN (SELECT RecepcionId FROM dbo.RecepcionDetalle
             WHERE ProductoId IN (SELECT Id FROM @Productos));
DECLARE @Ingresos table (Id bigint PRIMARY KEY);
INSERT INTO @Ingresos SELECT Id FROM dbo.OrdenIngreso
WHERE RecepcionId IN (SELECT Id FROM @Recepciones)
   OR Id IN (SELECT OrdenIngresoId FROM dbo.OrdenIngresoDetalle
             WHERE ProductoId IN (SELECT Id FROM @Productos));

-- No borrar una cabecera que incluya líneas ajenas a estos tres productos.
IF EXISTS (SELECT 1 FROM dbo.OrdenCompraDetalle WHERE OrdenCompraId IN (SELECT Id FROM @Ordenes)
           AND (ProductoId IS NULL OR ProductoId NOT IN (SELECT Id FROM @Productos)))
 OR EXISTS (SELECT 1 FROM dbo.RecepcionDetalle WHERE RecepcionId IN (SELECT Id FROM @Recepciones)
           AND ProductoId NOT IN (SELECT Id FROM @Productos))
 OR EXISTS (SELECT 1 FROM dbo.OrdenIngresoDetalle WHERE OrdenIngresoId IN (SELECT Id FROM @Ingresos)
           AND ProductoId NOT IN (SELECT Id FROM @Productos))
    THROW 51302, 'Una orden o recepción tiene líneas de otros productos; limpieza cancelada.', 1;

SELECT DB_NAME() AS BaseSeleccionada, @Aplicar AS Aplicar,
       (SELECT COUNT(*) FROM @Productos) AS Productos,
       (SELECT COUNT(*) FROM @Ordenes) AS OrdenesCompra,
       (SELECT COUNT(*) FROM @Recepciones) AS Recepciones,
       (SELECT COUNT(*) FROM @Ingresos) AS OrdenesIngreso,
       (SELECT COUNT(*) FROM dbo.Lote WHERE ProductoId IN (SELECT Id FROM @Productos)) AS Lotes,
       (SELECT COUNT(*) FROM dbo.StockUbicacion WHERE ProductoId IN (SELECT Id FROM @Productos)) AS StockUbicacion,
       (SELECT COUNT(*) FROM dbo.MovimientoInventario WHERE ProductoId IN (SELECT Id FROM @Productos)) AS Movimientos,
       (SELECT COUNT(*) FROM dbo.ComprobantesProveedor
        WHERE OrdenCompraId IN (SELECT Id FROM @Ordenes)
           OR RecepcionId IN (SELECT Id FROM @Recepciones)) AS ComprobantesPorRevisar,
       (SELECT COUNT(*) FROM dbo.SolicitudCotizacion
        WHERE OrdenCompraId IN (SELECT Id FROM @Ordenes)) AS CotizacionesPorRevisar;
IF @Aplicar=0
BEGIN
    PRINT N'VISTA PREVIA: no se modificó la base.';
    RETURN;
END;

-- Los comprobantes y cotizaciones podrían tener pagos u otros vínculos financieros.
-- En ese caso se necesita ampliar la limpieza a esa cadena de documentos.
IF EXISTS (SELECT 1 FROM dbo.ComprobantesProveedor
           WHERE OrdenCompraId IN (SELECT Id FROM @Ordenes)
              OR RecepcionId IN (SELECT Id FROM @Recepciones))
 OR EXISTS (SELECT 1 FROM dbo.ComprobanteProveedorDetalle
            WHERE ProductoId IN (SELECT Id FROM @Productos)
               OR OrdenCompraDetalleId IN
                  (SELECT Id FROM dbo.OrdenCompraDetalle WHERE OrdenCompraId IN (SELECT Id FROM @Ordenes))
               OR RecepcionDetalleId IN
                  (SELECT Id FROM dbo.RecepcionDetalle WHERE RecepcionId IN (SELECT Id FROM @Recepciones)))
 OR EXISTS (SELECT 1 FROM dbo.SolicitudCotizacion WHERE OrdenCompraId IN (SELECT Id FROM @Ordenes))
    THROW 51306, 'Hay comprobantes o cotizaciones vinculados; no se modificó la base.', 1;

BEGIN TRY
    SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;
    BEGIN TRANSACTION;
    -- Revalidación bajo bloqueo para no borrar datos añadidos durante la ejecución.
    IF (SELECT COUNT(*) FROM dbo.Producto WITH (UPDLOCK,HOLDLOCK))<>3
       OR EXISTS (SELECT 1 FROM dbo.Producto p WHERE p.Id IN (1,2,3)
                  AND p.Id NOT IN (SELECT Id FROM @Productos))
        THROW 51303, 'El catálogo cambió durante la ejecución; cambios revertidos.', 1;
    IF EXISTS (SELECT 1 FROM dbo.OrdenCompraDetalle WHERE OrdenCompraId IN (SELECT Id FROM @Ordenes)
               AND (ProductoId IS NULL OR ProductoId NOT IN (SELECT Id FROM @Productos)))
     OR EXISTS (SELECT 1 FROM dbo.RecepcionDetalle WHERE RecepcionId IN (SELECT Id FROM @Recepciones)
               AND ProductoId NOT IN (SELECT Id FROM @Productos))
     OR EXISTS (SELECT 1 FROM dbo.OrdenIngresoDetalle WHERE OrdenIngresoId IN (SELECT Id FROM @Ingresos)
               AND ProductoId NOT IN (SELECT Id FROM @Productos))
        THROW 51305, 'Se agregó una línea ajena a los tres productos; cambios revertidos.', 1;

    -- Hijos de lote, movimiento y recepción.
    DELETE FROM dbo.RecepcionEvidencia WHERE RecepcionId IN (SELECT Id FROM @Recepciones)
       OR RecepcionDetalleId IN
      (SELECT Id FROM dbo.RecepcionDetalle WHERE ProductoId IN (SELECT Id FROM @Productos));
    DELETE FROM dbo.Discrepancia WHERE ProductoId IN (SELECT Id FROM @Productos)
       OR RecepcionDetalleId IN
      (SELECT Id FROM dbo.RecepcionDetalle WHERE ProductoId IN (SELECT Id FROM @Productos))
       OR RecepcionId IN (SELECT Id FROM @Recepciones);
    DELETE FROM dbo.InspeccionLote WHERE LoteId IN
      (SELECT Id FROM dbo.Lote WHERE ProductoId IN (SELECT Id FROM @Productos))
       OR RecepcionDetalleId IN
      (SELECT Id FROM dbo.RecepcionDetalle WHERE ProductoId IN (SELECT Id FROM @Productos));
    DELETE FROM dbo.BitacoraRecepcion WHERE RecepcionId IN (SELECT Id FROM @Recepciones);
    DELETE FROM dbo.ControlComprobante WHERE RecepcionId IN (SELECT Id FROM @Recepciones);

    DELETE FROM dbo.KardexValorizado WHERE ProductoId IN (SELECT Id FROM @Productos)
       OR MovimientoInventarioId IN
      (SELECT Id FROM dbo.MovimientoInventario WHERE ProductoId IN (SELECT Id FROM @Productos));
    DELETE FROM dbo.Kardex WHERE ProductoId IN (SELECT Id FROM @Productos)
       OR MovimientoInventarioId IN
      (SELECT Id FROM dbo.MovimientoInventario WHERE ProductoId IN (SELECT Id FROM @Productos));
    DELETE FROM dbo.StockUbicacion WHERE ProductoId IN (SELECT Id FROM @Productos)
       OR LoteId IN (SELECT Id FROM dbo.Lote WHERE ProductoId IN (SELECT Id FROM @Productos));
    DELETE FROM dbo.OrdenIngresoDetalle WHERE OrdenIngresoId IN (SELECT Id FROM @Ingresos)
       OR ProductoId IN (SELECT Id FROM @Productos);
    DELETE FROM dbo.OrdenIngreso WHERE Id IN (SELECT Id FROM @Ingresos);
    DELETE FROM dbo.MovimientoInventario WHERE ProductoId IN (SELECT Id FROM @Productos);
    DELETE FROM dbo.Lote WHERE ProductoId IN (SELECT Id FROM @Productos);
    DELETE FROM dbo.RecepcionDetalle WHERE RecepcionId IN (SELECT Id FROM @Recepciones)
       OR ProductoId IN (SELECT Id FROM @Productos);
    DELETE FROM dbo.Recepcion WHERE Id IN (SELECT Id FROM @Recepciones);
    DELETE FROM dbo.OrdenCompraDetalle WHERE OrdenCompraId IN (SELECT Id FROM @Ordenes)
       OR ProductoId IN (SELECT Id FROM @Productos);
    DELETE FROM dbo.OrdenCompra WHERE Id IN (SELECT Id FROM @Ordenes);
    DELETE FROM dbo.Producto WHERE Id IN (SELECT Id FROM @Productos);
    IF EXISTS (SELECT 1 FROM dbo.Producto WHERE Id IN (1,2,3))
        THROW 51304, 'Persisten productos; cambios revertidos.', 1;
    COMMIT TRANSACTION;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;
    PRINT N'LIMPIEZA CONFIRMADA.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
    SET TRANSACTION ISOLATION LEVEL READ COMMITTED;
    THROW;
END CATCH;

SELECT (SELECT COUNT(*) FROM dbo.Producto) AS ProductosRestantes,
       (SELECT COUNT(*) FROM dbo.CategoriaProducto) AS CategoriasConservadas,
       (SELECT COUNT(*) FROM dbo.CatalogoServicio) AS ServiciosConservados;

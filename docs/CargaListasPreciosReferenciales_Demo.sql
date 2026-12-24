/*
  Carga de demostración. NO son tarifas reales ni ofertas recibidas de estas empresas.
  Requiere la migración ListasPreciosProveedor_Dylan.
  No cambia ni borra proveedores, productos o precios existentes.
  Cambiar @Aplicar a 1 únicamente después de revisar la vista previa.
*/
SET NOCOUNT ON;
DECLARE @Aplicar bit = 0;
DECLARE @BaseEsperada sysname = N'ERP_OneMASS_Demo';

IF DB_NAME() <> @BaseEsperada
    THROW 51070, 'La base seleccionada no es la base esperada. No se aplico la carga.', 1;
IF OBJECT_ID(N'dbo.PrecioProveedorProducto', N'U') IS NULL
    THROW 51071, 'Falta aplicar la migracion de listas de precios.', 1;
IF NOT EXISTS (SELECT 1 FROM dbo.Moneda WHERE MonedaCodigo = 'PEN' AND Habilitada = 1)
    THROW 51072, 'PEN no esta habilitada en Moneda.', 1;

DECLARE @Empresas TABLE (
    Ruc varchar(11) PRIMARY KEY,
    RazonSocial nvarchar(200),
    NombreComercial nvarchar(200),
    Factor decimal(5,4),
    PlazoDias int
);
INSERT INTO @Empresas VALUES
    ('20900000011', N'DISTRIBUIDORA ALIMENTOS DEMO S.A.C.', N'Alimentos Demo', 0.7000, 5),
    ('20900000022', N'COMERCIAL RETAIL DEMO S.A.C.', N'Retail Demo', 0.7300, 3),
    ('20900000033', N'ENVASES Y EMPAQUES DEMO S.A.C.', N'Empaques Demo', 0.7600, 2);

-- Estos cinco insumos internos no tienen precio de venta. Los importes son
-- bases de compra SIMULADAS para la demostración, no cotizaciones reales.
DECLARE @Insumos TABLE (SKU nvarchar(50) PRIMARY KEY, BaseCompraDemo decimal(18,2));
INSERT INTO @Insumos VALUES
    (N'PROD-026', 15.00), -- Bolsas de despacho x100
    (N'PROD-027', 8.00),  -- Etiquetas adhesivas x100
    (N'PROD-028', 24.00), -- Film stretch 2 kg
    (N'PROD-029', 7.00),  -- Cinta de embalaje
    (N'PROD-030', 20.00); -- Papel térmico x10

-- El RUC 20900000034 no corresponde al RUC oficial de Empaques Demo.
IF EXISTS (SELECT 1 FROM dbo.Proveedor
           WHERE Ruc = '20900000034'
             AND (UPPER(RazonSocial) LIKE '%EMPAQUES DEMO%' OR UPPER(RazonSocial) LIKE '%ENVASES%'))
    THROW 51073, 'Hay una ficha Empaques Demo con otro RUC. Revisarla antes de la carga; este script no la modifica.', 1;

SELECT DB_NAME() AS BaseActual, @Aplicar AS Aplicar,
       (SELECT COUNT(*) FROM dbo.Producto WHERE TipoCatalogo = 'MATERIAL' AND Activo = 1 AND Habilitado = 1 AND PrecioVentaBase > 0) AS MaterialesConPrecioVenta,
       (SELECT COUNT(*) FROM dbo.Producto p JOIN @Insumos i ON i.SKU = p.SKU
        WHERE p.TipoCatalogo = 'MATERIAL' AND p.Activo = 1 AND p.Habilitado = 1
          AND p.PrecioVentaBase = 0) AS InsumosConBaseDemo,
       (SELECT COUNT(*) FROM @Empresas) AS ProveedoresPropuestos;
SELECT e.Ruc, e.RazonSocial AS RazonSocialPropuesta,
       p.ProveedorId, p.RazonSocial AS RazonSocialActual,
       e.Factor, e.PlazoDias
FROM @Empresas e LEFT JOIN dbo.Proveedor p ON p.Ruc = e.Ruc;
SELECT TOP (100) p.SKU, p.Nombre, p.PrecioVentaBase AS PrecioVenta,
       i.BaseCompraDemo, base.Importe AS BaseReferencial,
       e.NombreComercial,
       CAST(ROUND(base.Importe * e.Factor, 2) AS decimal(18,2)) AS PrecioReferencialDemo,
       e.PlazoDias
FROM dbo.Producto p
LEFT JOIN @Insumos i ON i.SKU = p.SKU
CROSS APPLY (SELECT COALESCE(NULLIF(p.PrecioVentaBase, 0), i.BaseCompraDemo) AS Importe) base
CROSS JOIN @Empresas e
WHERE p.TipoCatalogo = 'MATERIAL' AND p.Activo = 1 AND p.Habilitado = 1 AND base.Importe > 0
ORDER BY p.SKU, e.Ruc;

IF @Aplicar = 0 RETURN;

BEGIN TRY
    BEGIN TRANSACTION;
    INSERT INTO dbo.Proveedor
        (Ruc, RazonSocial, NombreComercial, MonedaCodigo, CondicionPagoDias,
         Estado, Habilitado, FechaCreacion)
    SELECT e.Ruc, e.RazonSocial, e.NombreComercial, 'PEN', 30,
           'ACTIVO', 1, SYSUTCDATETIME()
    FROM @Empresas e
    WHERE NOT EXISTS (SELECT 1 FROM dbo.Proveedor p WITH (UPDLOCK, HOLDLOCK) WHERE p.Ruc = e.Ruc);

    IF EXISTS (SELECT 1 FROM @Empresas e JOIN dbo.Proveedor p ON p.Ruc = e.Ruc
               WHERE p.MonedaCodigo <> 'PEN' OR p.Estado <> 'ACTIVO' OR p.Habilitado = 0)
        THROW 51074, 'Uno de los proveedores existentes no esta activo o no usa PEN.', 1;

    INSERT INTO dbo.PrecioProveedorProducto
        (ProveedorId, ProductoId, PrecioUnitario, MonedaCodigo, PlazoEntregaDias,
         Fuente, VigenteHasta, Habilitado, FechaCreacion)
    SELECT proveedor.ProveedorId, producto.Id,
           CAST(ROUND(base.Importe * e.Factor, 2) AS decimal(18,2)),
           'PEN', e.PlazoDias, 'REFERENCIAL_DEMO', NULL, 1, SYSUTCDATETIME()
    FROM @Empresas e
    JOIN dbo.Proveedor proveedor ON proveedor.Ruc = e.Ruc
    CROSS JOIN dbo.Producto producto
    LEFT JOIN @Insumos insumo ON insumo.SKU = producto.SKU
    CROSS APPLY (SELECT COALESCE(NULLIF(producto.PrecioVentaBase, 0), insumo.BaseCompraDemo) AS Importe) base
    WHERE producto.TipoCatalogo = 'MATERIAL' AND producto.Activo = 1
      AND producto.Habilitado = 1 AND base.Importe > 0
      AND ROUND(base.Importe * e.Factor, 2) > 0
      AND NOT EXISTS (SELECT 1 FROM dbo.PrecioProveedorProducto lista WITH (UPDLOCK, HOLDLOCK)
                      WHERE lista.ProveedorId = proveedor.ProveedorId AND lista.ProductoId = producto.Id);

    COMMIT TRANSACTION;
    SELECT proveedor.Ruc, proveedor.RazonSocial, COUNT(*) AS PreciosReferenciales
    FROM dbo.PrecioProveedorProducto lista
    JOIN dbo.Proveedor proveedor ON proveedor.ProveedorId = lista.ProveedorId
    JOIN @Empresas e ON e.Ruc = proveedor.Ruc
    GROUP BY proveedor.Ruc, proveedor.RazonSocial;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;

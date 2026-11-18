-- Catálogo propuesto para presentación ERP OneMASS. SQL Server / Azure SQL.
-- Primera ejecución: @Aplicar = 0 (vista previa de solo lectura).
-- Tras revisar el resultado y el nombre de la base, cambiar a @Aplicar = 1.
-- Conserva los Id de productos y sus relaciones. Renombra los cuatro SKU MASS existentes.
-- No cambia stock, cantidades del Kardex, precios de proveedores ni activos físicos.
-- Normaliza cuatro condiciones técnicas de categoría, sin cambiar sus nombres ni Id.
-- Se detiene si alguna tiene stock en una zona incompatible con su condición nueva.
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @Aplicar bit = 0;

IF OBJECT_ID(N'dbo.Producto', N'U') IS NULL
   OR OBJECT_ID(N'dbo.CategoriaProducto', N'U') IS NULL
   OR OBJECT_ID(N'dbo.UnidadMedida', N'U') IS NULL
   OR OBJECT_ID(N'dbo.CatalogoServicio', N'U') IS NULL
   OR OBJECT_ID(N'dbo.KardexMovimientosPO03', N'U') IS NULL
    THROW 51000, 'Falta una tabla requerida: comprueba la base seleccionada y las migraciones.', 1;

SELECT DB_NAME() AS BaseSeleccionada, @Aplicar AS AplicarCambios;

-- Mismo producto e Id: solo cambia su SKU. Los códigos de destino no se usan en la carga nueva.
DECLARE @CambiosSku table
(Anterior nvarchar(50) PRIMARY KEY, Nuevo nvarchar(50) UNIQUE, Nombre nvarchar(200));
INSERT INTO @CambiosSku VALUES
(N'MASS-001',N'PROD-031',N'Leche Fresca Bells 1L'),
(N'MASS-002',N'PROD-032',N'Arroz Extra Mass 1Kg'),
(N'MASS-003',N'PROD-033',N'Yogurt Fresa 1L'),
(N'MASS-004',N'PROD-034',N'Aceite Vegetal Bells 1L');

-- Permite ejecutar el archivo nuevamente después de una carga completada.
IF EXISTS (
    SELECT 1 FROM @CambiosSku c
    LEFT JOIN dbo.Producto anterior ON anterior.SKU=c.Anterior
    LEFT JOIN dbo.Producto nuevo ON nuevo.SKU=c.Nuevo
    WHERE (anterior.Id IS NULL AND nuevo.Id IS NULL)
       OR (anterior.Id IS NOT NULL AND nuevo.Id IS NOT NULL)
       OR COALESCE(anterior.Nombre,nuevo.Nombre)<>c.Nombre
)
    THROW 51008, 'Los SKU existentes o sus nombres no coinciden con el plan de cambio.', 1;

-- Los documentos externos deben revisarse antes de modificar códigos que figuren en ellos.
IF EXISTS (SELECT 1 FROM dbo.ComprobanteProveedorDetalle d JOIN @CambiosSku c ON d.CodigoProductoProveedor=c.Anterior)
    THROW 51009, 'Un comprobante de proveedor contiene un SKU MASS; revisar antes de renombrar.', 1;
IF EXISTS (SELECT 1 FROM dbo.DocumentoProveedorRecibido d JOIN @CambiosSku c ON d.ContenidoXml LIKE N'%' + c.Anterior + N'%')
    THROW 51010, 'Un XML de proveedor contiene un SKU MASS; revisar antes de renombrar.', 1;

DECLARE @NormalizarCategorias table
(Codigo nvarchar(20) PRIMARY KEY, ValorAnterior nvarchar(20), ValorNuevo nvarchar(20));
INSERT INTO @NormalizarCategorias VALUES
(N'CAT-001',N'Ambiente seco',N'SECO'),
(N'CAT-002',N'Lugar fresco',N'SECO'),
(N'CAT-003',N'Refrigerado',N'FRIO'),
(N'CAT-004',N'Lugar ventilado',N'SECO');

IF EXISTS (
    SELECT 1 FROM @NormalizarCategorias n
    LEFT JOIN dbo.CategoriaProducto c ON c.Codigo=n.Codigo
    WHERE c.Id IS NULL OR c.CondicionAlmacenamientoDefault NOT IN (n.ValorAnterior,n.ValorNuevo)
)
    THROW 51011, 'Una categoría existente tiene una condición distinta de la prevista.', 1;
IF EXISTS (
    SELECT 1 FROM @NormalizarCategorias n
    JOIN dbo.CategoriaProducto c ON c.Codigo=n.Codigo
    JOIN dbo.Producto p ON p.CategoriaProductoId=c.Id
    JOIN dbo.StockUbicacion s ON s.ProductoId=p.Id AND s.CantidadFisica>0
    JOIN dbo.UbicacionAnaquel u ON u.Id=s.UbicacionAnaquelId
    JOIN dbo.ZonaAlmacen z ON z.Id=u.ZonaAlmacenId
    WHERE z.CondicionAmbiente<>n.ValorNuevo
)
    THROW 51012, 'Hay stock en una zona incompatible con la categoría normalizada.', 1;

DECLARE @Categorias table
(Codigo nvarchar(20) PRIMARY KEY, Nombre nvarchar(100), Descripcion nvarchar(250), Almacenamiento nvarchar(20), Perecedero bit);
INSERT INTO @Categorias VALUES
(N'CAT-CONS', N'Conservas', N'Alimentos en conserva', N'SECO', 0),
(N'CAT-FRES', N'Frescos', N'Alimentos frescos y perecederos', N'FRIO', 1),
(N'CAT-FRUV', N'Frutas y verduras', N'Frutas y hortalizas', N'SECO', 1),
(N'CAT-PANA', N'Panadería', N'Pan y derivados', N'SECO', 1),
(N'CAT-SNCK', N'Snacks', N'Productos para consumo inmediato', N'SECO', 0),
(N'CAT-CUID', N'Cuidado personal', N'Higiene y cuidado personal', N'SECO', 0),
(N'CAT-INSU', N'Insumos operativos', N'Consumibles para tienda y CEDI', N'SECO', 0),
(N'CAT-AFRI', N'Equipos de refrigeración', N'Bienes comprables para refrigeración', N'SECO', 0),
(N'CAT-AINF', N'Equipos informáticos', N'Bienes comprables de cómputo y POS', N'SECO', 0),
(N'CAT-ATIE', N'Equipos de tienda', N'Equipos comerciales capitalizables', N'SECO', 0),
(N'CAT-AMUE', N'Mobiliario comercial', N'Anaqueles y mobiliario capitalizable', N'SECO', 0),
(N'CAT-AALM', N'Equipos de almacén', N'Equipos capitalizables de CEDI', N'SECO', 0),
(N'CAT-ASEG', N'Equipos de seguridad', N'Equipos de seguridad capitalizables', N'SECO', 0);

DECLARE @Productos table
(SKU nvarchar(50) PRIMARY KEY, Nombre nvarchar(200), Categoria nvarchar(20), Unidad nvarchar(10), PrecioVenta decimal(18,2), Descripcion nvarchar(250));
-- Precios de venta ilustrativos para mercadería. Son cero para insumos y bienes de activo.
-- Nunca se usan como precio de compra: ese importe llega de la cotización del proveedor.
INSERT INTO @Productos VALUES
(N'PROD-002',N'Azúcar blanca 1 kg',N'CAT-SECO',N'UND',4.20,N'Mercadería de ejemplo'),
(N'PROD-004',N'Fideos spaghetti 500 g',N'CAT-SECO',N'UND',3.50,N'Mercadería de ejemplo'),
(N'PROD-005',N'Harina de trigo 1 kg',N'CAT-SECO',N'UND',4.80,N'Mercadería de ejemplo'),
(N'PROD-006',N'Sal yodada 1 kg',N'CAT-SECO',N'UND',2.20,N'Mercadería de ejemplo'),
(N'PROD-007',N'Lentejas 500 g',N'CAT-SECO',N'UND',5.90,N'Mercadería de ejemplo'),
(N'PROD-008',N'Atún en lata 170 g',N'CAT-CONS',N'UND',6.50,N'Mercadería de ejemplo'),
(N'PROD-009',N'Leche evaporada 400 g',N'CAT-SECO',N'UND',4.70,N'Producto de larga vida; almacenamiento seco'),
(N'PROD-011',N'Queso fresco 250 g',N'CAT-FRIO',N'UND',8.90,N'Requiere cadena de frío'),
(N'PROD-012',N'Mantequilla 200 g',N'CAT-FRIO',N'UND',9.50,N'Requiere cadena de frío'),
(N'PROD-013',N'Huevos de gallina x12',N'CAT-FRES',N'PQT',10.90,N'Perecedero'),
(N'PROD-014',N'Pollo refrigerado 1 kg',N'CAT-FRES',N'KG',12.90,N'Requiere cadena de frío'),
(N'PROD-015',N'Papa blanca 1 kg',N'CAT-FRUV',N'KG',3.20,N'Mercadería de ejemplo'),
(N'PROD-016',N'Plátano de seda 1 kg',N'CAT-FRUV',N'KG',4.20,N'Mercadería de ejemplo'),
(N'PROD-017',N'Pan de molde 500 g',N'CAT-PANA',N'UND',7.50,N'Perecedero'),
(N'PROD-018',N'Galletas de vainilla 6 unidades',N'CAT-SNCK',N'PQT',3.90,N'Mercadería de ejemplo'),
(N'PROD-019',N'Agua de mesa 625 mL',N'CAT-002',N'UND',2.00,N'Mercadería de ejemplo'),
(N'PROD-020',N'Gaseosa 1.5 L',N'CAT-002',N'UND',6.50,N'Mercadería de ejemplo'),
(N'PROD-021',N'Café molido 250 g',N'CAT-002',N'UND',14.90,N'Mercadería de ejemplo'),
(N'PROD-022',N'Detergente en polvo 900 g',N'CAT-004',N'UND',12.90,N'Mercadería de ejemplo'),
(N'PROD-023',N'Lavavajillas líquido 750 mL',N'CAT-004',N'UND',8.90,N'Mercadería de ejemplo'),
(N'PROD-024',N'Papel higiénico x4 rollos',N'CAT-CUID',N'PQT',8.50,N'Mercadería de ejemplo'),
(N'PROD-025',N'Jabón de tocador 90 g',N'CAT-CUID',N'UND',2.90,N'Mercadería de ejemplo'),
(N'PROD-026',N'Bolsas de despacho x100',N'CAT-INSU',N'PQT',0,N'Consumo interno'),
(N'PROD-027',N'Etiquetas adhesivas para anaquel x100',N'CAT-INSU',N'PQT',0,N'Consumo interno'),
(N'PROD-028',N'Film stretch para embalaje 2 kg',N'CAT-INSU',N'UND',0,N'Rollo de consumo interno'),
(N'PROD-029',N'Cinta de embalaje 48 mm',N'CAT-INSU',N'UND',0,N'Rollo de consumo interno'),
(N'PROD-030',N'Papel térmico para caja x10 rollos',N'CAT-INSU',N'PQT',0,N'Consumo interno'),
(N'ACT-001',N'Vitrina refrigerada vertical',N'CAT-AFRI',N'UND',0,N'Bien comprable; alta patrimonial posterior'),
(N'ACT-002',N'Congeladora horizontal comercial',N'CAT-AFRI',N'UND',0,N'Bien comprable; alta patrimonial posterior'),
(N'ACT-003',N'Terminal de punto de venta',N'CAT-AINF',N'UND',0,N'Bien comprable; alta patrimonial posterior'),
(N'ACT-004',N'Lector de código de barras',N'CAT-AINF',N'UND',0,N'Bien comprable; alta patrimonial posterior'),
(N'ACT-005',N'Balanza electrónica comercial',N'CAT-ATIE',N'UND',0,N'Bien comprable; alta patrimonial posterior'),
(N'ACT-006',N'Anaquel metálico de tienda',N'CAT-AMUE',N'UND',0,N'Bien comprable; alta patrimonial posterior'),
(N'ACT-007',N'Carretilla hidráulica de CEDI',N'CAT-AALM',N'UND',0,N'Bien comprable; alta patrimonial posterior'),
(N'ACT-008',N'Cámara de vigilancia IP',N'CAT-ASEG',N'UND',0,N'Bien comprable; alta patrimonial posterior');

DECLARE @Servicios table (Codigo nvarchar(30) PRIMARY KEY, Nombre nvarchar(200));
INSERT INTO @Servicios VALUES
(N'SERV-001',N'Mantenimiento preventivo de refrigeración'),
(N'SERV-002',N'Reparación de vitrina refrigerada'),
(N'SERV-003',N'Calibración de balanza comercial'),
(N'SERV-004',N'Mantenimiento de terminal de punto de venta'),
(N'SERV-005',N'Fumigación de tienda'),
(N'SERV-006',N'Limpieza especializada de CEDI'),
(N'SERV-007',N'Instalación de anaqueles'),
(N'SERV-008',N'Transporte externo contratado');

-- El script se detiene si un maestro existente usa el mismo código con otro nombre.
IF EXISTS (SELECT 1 FROM @Categorias c JOIN dbo.CategoriaProducto x ON x.Codigo = c.Codigo WHERE x.Nombre <> c.Nombre)
    THROW 51001, 'Conflicto de código en CategoriaProducto; revisar antes de cargar.', 1;
IF EXISTS (SELECT 1 FROM @Categorias c JOIN dbo.CategoriaProducto x ON x.Nombre = c.Nombre WHERE x.Codigo <> c.Codigo)
    THROW 51005, 'Una categoría propuesta ya existe con otro código; revisar antes de cargar.', 1;
IF EXISTS (SELECT 1 FROM @Productos p JOIN dbo.Producto x ON x.SKU = p.SKU WHERE x.Nombre <> p.Nombre)
    THROW 51002, 'Conflicto de SKU en Producto; revisar antes de cargar.', 1;
IF EXISTS (SELECT 1 FROM @Productos p JOIN dbo.Producto x ON x.Nombre = p.Nombre WHERE x.SKU <> p.SKU)
    THROW 51006, 'Un producto propuesto ya existe con otro SKU; revisar antes de cargar.', 1;
IF EXISTS (SELECT 1 FROM @Servicios s JOIN dbo.CatalogoServicio x ON x.Codigo = s.Codigo WHERE x.Nombre <> s.Nombre)
    THROW 51003, 'Conflicto de código en CatalogoServicio; revisar antes de cargar.', 1;
IF EXISTS (SELECT 1 FROM @Servicios s JOIN dbo.CatalogoServicio x ON x.Nombre = s.Nombre WHERE x.Codigo <> s.Codigo)
    THROW 51007, 'Un servicio propuesto ya existe con otro código; revisar antes de cargar.', 1;

IF @Aplicar = 0
BEGIN
    -- No insertar y luego revertir: las identidades SQL pueden avanzar incluso con ROLLBACK.
    SELECT DB_NAME() AS BaseSeleccionada, @Aplicar AS AplicarCambios,
           (SELECT COUNT(*) FROM @CambiosSku c JOIN dbo.Producto p ON p.SKU=c.Anterior) AS SkuRenombrados,
           (SELECT COUNT(*) FROM @CambiosSku c JOIN dbo.KardexMovimientosPO03 k ON k.Sku=c.Anterior) AS KardexTextoActualizado,
           (SELECT COUNT(*) FROM @NormalizarCategorias n JOIN dbo.CategoriaProducto c ON c.Codigo=n.Codigo
            WHERE c.CondicionAlmacenamientoDefault=n.ValorAnterior) AS CategoriasNormalizadas,
           (SELECT COUNT(*) FROM @Categorias c WHERE NOT EXISTS
            (SELECT 1 FROM dbo.CategoriaProducto x WHERE x.Codigo=c.Codigo)) AS CategoriasNuevas,
           (SELECT COUNT(*) FROM @Productos p WHERE NOT EXISTS
            (SELECT 1 FROM dbo.Producto x WHERE x.SKU=p.SKU)) AS ProductosNuevos,
           (SELECT COUNT(*) FROM @Servicios s WHERE NOT EXISTS
            (SELECT 1 FROM dbo.CatalogoServicio x WHERE x.Codigo=s.Codigo)) AS ServiciosNuevos;
    PRINT N'VISTA PREVIA: no se modificó ningún registro ni identidad.';
    RETURN;
END;

BEGIN TRY
    BEGIN TRANSACTION;

    UPDATE p SET SKU=c.Nuevo, FechaModificacion=SYSUTCDATETIME()
    FROM dbo.Producto p JOIN @CambiosSku c ON p.SKU=c.Anterior;
    DECLARE @SkuRenombrados int = @@ROWCOUNT;

    -- Este Kardex legado guarda el SKU como texto, sin FK al producto.
    UPDATE k SET Sku=c.Nuevo
    FROM dbo.KardexMovimientosPO03 k JOIN @CambiosSku c ON k.Sku=c.Anterior;
    DECLARE @KardexTextoActualizado int = @@ROWCOUNT;

    UPDATE c SET CondicionAlmacenamientoDefault=n.ValorNuevo,
                 FechaModificacion=SYSUTCDATETIME()
    FROM dbo.CategoriaProducto c
    JOIN @NormalizarCategorias n ON n.Codigo=c.Codigo
    WHERE c.CondicionAlmacenamientoDefault=n.ValorAnterior;
    DECLARE @CategoriasNormalizadas int = @@ROWCOUNT;

    INSERT INTO dbo.CategoriaProducto (Codigo,Nombre,Descripcion,CondicionAlmacenamientoDefault,EsPerecedero,Activo,FechaCreacion,Habilitado)
    SELECT c.Codigo,c.Nombre,c.Descripcion,c.Almacenamiento,c.Perecedero,1,SYSUTCDATETIME(),1
    FROM @Categorias c WHERE NOT EXISTS (SELECT 1 FROM dbo.CategoriaProducto x WHERE x.Codigo = c.Codigo);
    DECLARE @CategoriasNuevas int = @@ROWCOUNT;

    IF EXISTS (SELECT 1 FROM @Productos p LEFT JOIN dbo.CategoriaProducto c ON c.Codigo=p.Categoria
               LEFT JOIN dbo.UnidadMedida u ON u.Abreviatura=p.Unidad
               WHERE c.Id IS NULL OR u.Id IS NULL)
        THROW 51004, 'Falta una categoría o unidad requerida por el catálogo.', 1;

    INSERT INTO dbo.Producto
       (SKU,CodigoBarras,Nombre,Descripcion,CategoriaProductoId,UnidadMedidaId,PesoKg,VolumenM3,
        PrecioVentaBase,StockMinimo,StockMaximo,PuntoReorden,Activo,FechaCreacion,Habilitado)
    SELECT p.SKU,N'',p.Nombre,p.Descripcion,c.Id,u.Id,0,0,p.PrecioVenta,0,0,0,1,SYSUTCDATETIME(),1
    FROM @Productos p
    JOIN dbo.CategoriaProducto c ON c.Codigo = p.Categoria
    JOIN dbo.UnidadMedida u ON u.Abreviatura = p.Unidad
    WHERE NOT EXISTS (SELECT 1 FROM dbo.Producto x WHERE x.SKU = p.SKU);
    DECLARE @ProductosNuevos int = @@ROWCOUNT;

    INSERT INTO dbo.CatalogoServicio (Codigo,Nombre,Activo,FechaCreacion,Habilitado)
    SELECT s.Codigo,s.Nombre,1,SYSUTCDATETIME(),1
    FROM @Servicios s WHERE NOT EXISTS (SELECT 1 FROM dbo.CatalogoServicio x WHERE x.Codigo = s.Codigo);
    DECLARE @ServiciosNuevos int = @@ROWCOUNT;

    SELECT DB_NAME() AS BaseSeleccionada, @Aplicar AS AplicarCambios,
           @SkuRenombrados AS SkuRenombrados,
           @KardexTextoActualizado AS KardexTextoActualizado,
           @CategoriasNormalizadas AS CategoriasNormalizadas,
           @CategoriasNuevas AS CategoriasNuevas,
           @ProductosNuevos AS ProductosNuevos,
           @ServiciosNuevos AS ServiciosNuevos;

    COMMIT TRANSACTION;
    PRINT N'CARGA CONFIRMADA.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;

-- Tras aplicar, deben verse los cuatro Id originales con los SKU nuevos y el mismo stock.
SELECT p.Id,p.SKU,p.Nombre,COALESCE(SUM(s.CantidadFisica),0) AS StockFisico
FROM dbo.Producto p
LEFT JOIN dbo.StockUbicacion s ON s.ProductoId=p.Id
WHERE p.SKU IN (N'MASS-001',N'MASS-002',N'MASS-003',N'MASS-004',
                N'PROD-031',N'PROD-032',N'PROD-033',N'PROD-034')
GROUP BY p.Id,p.SKU,p.Nombre
ORDER BY p.Id;

-- PROD-001 parece duplicar el arroz ahora PROD-032, pero mantiene sus propias OC y recepciones.
SELECT Id,SKU,Nombre,Descripcion,CategoriaProductoId,PrecioVentaBase,Activo,Habilitado
FROM dbo.Producto WHERE SKU IN (N'PROD-001',N'PROD-032',N'MASS-002') ORDER BY SKU;

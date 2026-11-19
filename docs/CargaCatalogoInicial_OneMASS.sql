-- Carga inicial para una base SIN registros de maestros de compras.
-- Modo seguro: @Aplicar = 0 solo muestra la vista previa.
-- Antes de cambiarlo a 1, verificar DB_NAME(), esquema y conteos.
-- No crea stock, proveedores, usuarios, movimientos ni activos físicos.
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @Aplicar bit = 0;

IF OBJECT_ID(N'dbo.UnidadMedida',N'U') IS NULL OR OBJECT_ID(N'dbo.CategoriaProducto',N'U') IS NULL
   OR OBJECT_ID(N'dbo.Producto',N'U') IS NULL OR OBJECT_ID(N'dbo.CatalogoServicio',N'U') IS NULL
   OR COL_LENGTH(N'dbo.UnidadMedida',N'FactorConversionUnidades') IS NULL
   OR COL_LENGTH(N'dbo.CategoriaProducto',N'CondicionAlmacenamientoDefault') IS NULL
   OR COL_LENGTH(N'dbo.Producto',N'TipoCatalogo') IS NULL
   OR COL_LENGTH(N'dbo.CatalogoServicio',N'Activo') IS NULL
    THROW 51000, 'Falta una tabla o la columna TipoCatalogo; revisar el esquema antes de cargar.', 1;

SELECT DB_NAME() AS BaseSeleccionada, @Aplicar AS Aplicar,
       (SELECT COUNT(*) FROM dbo.UnidadMedida) AS UnidadesExistentes,
       (SELECT COUNT(*) FROM dbo.CategoriaProducto) AS CategoriasExistentes,
       (SELECT COUNT(*) FROM dbo.Producto) AS ProductosExistentes,
       (SELECT COUNT(*) FROM dbo.CatalogoServicio) AS ServiciosExistentes;

IF EXISTS (SELECT 1 FROM dbo.UnidadMedida) OR EXISTS (SELECT 1 FROM dbo.CategoriaProducto)
   OR EXISTS (SELECT 1 FROM dbo.Producto) OR EXISTS (SELECT 1 FROM dbo.CatalogoServicio)
    THROW 51001, 'Esta carga exige los cuatro maestros vacíos; no se aplicó ningún cambio.', 1;

DECLARE @Categorias table
(Codigo nvarchar(20) PRIMARY KEY, Nombre nvarchar(100), Descripcion nvarchar(250), Almacenamiento nvarchar(20), Perecedero bit);
INSERT INTO @Categorias VALUES
(N'CAT-001',N'Abarrotes',N'Productos de consumo y alimentos envasados',N'SECO',0),
(N'CAT-002',N'Bebidas',N'Bebidas y productos líquidos',N'SECO',0),
(N'CAT-003',N'Lácteos',N'Productos lácteos y derivados',N'FRIO',1),
(N'CAT-004',N'Limpieza',N'Productos para limpieza del hogar',N'SECO',0),
(N'CAT-FRIO',N'Lácteos y Refrigerados',N'Cadena de frío',N'FRIO',1),
(N'CAT-SECO',N'Abarrotes Secos',N'Almacenamiento en rack seco',N'SECO',0),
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

DECLARE @Unidades table
(CodigoSunat nvarchar(10), Abreviatura nvarchar(10) PRIMARY KEY, Nombre nvarchar(50), PermiteDecimales bit);
INSERT INTO @Unidades VALUES
(N'NIU',N'UND',N'Unidad',0),
(N'PK',N'PQT',N'Paquete',0),
(N'KGM',N'KG',N'Kilogramo',1);

DECLARE @Productos table
(SKU nvarchar(50) PRIMARY KEY, Nombre nvarchar(200), Categoria nvarchar(20),
 Unidad nvarchar(10), PrecioVenta decimal(18,2), Descripcion nvarchar(250));
INSERT INTO @Productos VALUES
(N'PROD-031',N'Leche Fresca Bells 1L',N'CAT-FRIO',N'UND',4.50,N'Leche fresca; requiere cadena de frío'),
(N'PROD-032',N'Arroz Extra Mass 1Kg',N'CAT-SECO',N'UND',3.80,N'Mercadería de ejemplo'),
(N'PROD-033',N'Yogurt Fresa 1L',N'CAT-FRIO',N'UND',6.20,N'Yogur; requiere cadena de frío'),
(N'PROD-034',N'Aceite Vegetal Bells 1L',N'CAT-SECO',N'UND',4.50,N'Mercadería de ejemplo'),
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

IF EXISTS (SELECT 1 FROM @Productos p LEFT JOIN @Categorias c ON c.Codigo=p.Categoria
           LEFT JOIN @Unidades u ON u.Abreviatura=p.Unidad WHERE c.Codigo IS NULL OR u.Abreviatura IS NULL)
    THROW 51002, 'Un producto no tiene categoría o unidad en esta carga.', 1;

SELECT (SELECT COUNT(*) FROM @Unidades) AS UnidadesPorCrear,
       (SELECT COUNT(*) FROM @Categorias) AS CategoriasPorCrear,
       (SELECT COUNT(*) FROM @Productos WHERE SKU LIKE N'PROD-%') AS MaterialesPorCrear,
       (SELECT COUNT(*) FROM @Productos WHERE SKU LIKE N'ACT-%') AS ActivosPorCrear,
       (SELECT COUNT(*) FROM @Servicios) AS ServiciosPorCrear;
IF @Aplicar = 0
BEGIN
    PRINT N'VISTA PREVIA: no se modificó la base.';
    RETURN;
END;

BEGIN TRY
    BEGIN TRANSACTION;
    -- Revalidar dentro de la transacción; solo se aplica sobre maestros vacíos.
    IF EXISTS (SELECT 1 FROM dbo.UnidadMedida) OR EXISTS (SELECT 1 FROM dbo.CategoriaProducto)
       OR EXISTS (SELECT 1 FROM dbo.Producto) OR EXISTS (SELECT 1 FROM dbo.CatalogoServicio)
        THROW 51003, 'Los maestros dejaron de estar vacíos; carga cancelada.', 1;

    INSERT INTO dbo.UnidadMedida
      (CodigoSunat,Abreviatura,Nombre,PermiteDecimales,FactorConversionUnidades,Activo,FechaCreacion,Habilitado)
    SELECT CodigoSunat,Abreviatura,Nombre,PermiteDecimales,1,1,SYSUTCDATETIME(),1 FROM @Unidades;

    INSERT INTO dbo.CategoriaProducto
      (Codigo,Nombre,Descripcion,CondicionAlmacenamientoDefault,EsPerecedero,Activo,FechaCreacion,Habilitado)
    SELECT Codigo,Nombre,Descripcion,Almacenamiento,Perecedero,1,SYSUTCDATETIME(),1 FROM @Categorias;

    INSERT INTO dbo.Producto
      (SKU,CodigoBarras,Nombre,TipoCatalogo,Descripcion,CategoriaProductoId,UnidadMedidaId,
       PesoKg,VolumenM3,PrecioVentaBase,StockMinimo,StockMaximo,PuntoReorden,Activo,FechaCreacion,Habilitado)
    SELECT p.SKU,N'',p.Nombre,CASE WHEN p.SKU LIKE N'ACT-%' THEN N'ACTIVO' ELSE N'MATERIAL' END,
           p.Descripcion,c.Id,u.Id,0,0,p.PrecioVenta,0,0,0,1,SYSUTCDATETIME(),1
    FROM @Productos p
    JOIN dbo.CategoriaProducto c ON c.Codigo=p.Categoria
    JOIN dbo.UnidadMedida u ON u.Abreviatura=p.Unidad;

    INSERT INTO dbo.CatalogoServicio (Codigo,Nombre,Activo,FechaCreacion,Habilitado)
    SELECT Codigo,Nombre,1,SYSUTCDATETIME(),1 FROM @Servicios;
    COMMIT TRANSACTION;
    PRINT N'CARGA INICIAL CONFIRMADA.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;

SELECT (SELECT COUNT(*) FROM dbo.UnidadMedida) AS Unidades,
       (SELECT COUNT(*) FROM dbo.CategoriaProducto) AS Categorias,
       (SELECT COUNT(*) FROM dbo.Producto WHERE TipoCatalogo=N'MATERIAL') AS Materiales,
       (SELECT COUNT(*) FROM dbo.Producto WHERE TipoCatalogo=N'ACTIVO') AS Activos,
       (SELECT COUNT(*) FROM dbo.CatalogoServicio) AS Servicios;

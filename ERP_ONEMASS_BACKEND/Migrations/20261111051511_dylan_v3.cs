using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP_ONEMASS_BACKEND.Migrations
{
    /// <inheritdoc />
    public partial class dylan_v3 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CicloPlaneamiento",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    FechaInicio = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaFin = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Estado = table.Column<short>(type: "smallint", nullable: false),
                    ResponsableUsuarioId = table.Column<int>(type: "int", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CicloPlaneamiento", x => x.Id);
                    table.CheckConstraint("CK_CicloPlaneamiento_Fechas", "[FechaFin] IS NULL OR [FechaFin] >= [FechaInicio]");
                    table.ForeignKey(
                        name: "FK_CicloPlaneamiento_Usuario_ResponsableUsuarioId",
                        column: x => x.ResponsableUsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ClaseActivo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    VidaUtilMeses = table.Column<int>(type: "int", nullable: false),
                    PorcentajeDepreciacionAnual = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: false),
                    CuentaContableActivo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CuentaContableDepreciacion = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClaseActivo", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CostoAdquisicion",
                columns: table => new
                {
                    CostoAdquisicionId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecepcionId = table.Column<long>(type: "bigint", nullable: false),
                    FechaCalculo = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    MonedaCodigo = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    PrecioNetoCompra = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Descuentos = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CostosAtribuibles = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ImpuestosNoRecuperables = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CostoTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    EstadoCodigo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CostoAdquisicion", x => x.CostoAdquisicionId);
                });

            migrationBuilder.CreateTable(
                name: "DimFecha",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Fecha = table.Column<DateTime>(type: "date", nullable: false),
                    Anio = table.Column<short>(type: "smallint", nullable: false),
                    Trimestre = table.Column<byte>(type: "tinyint", nullable: false),
                    Mes = table.Column<byte>(type: "tinyint", nullable: false),
                    NombreMes = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    SemanaIso = table.Column<byte>(type: "tinyint", nullable: false),
                    DiaSemana = table.Column<byte>(type: "tinyint", nullable: false),
                    EsFinDeSemana = table.Column<bool>(type: "bit", nullable: false),
                    EsFeriado = table.Column<bool>(type: "bit", nullable: false),
                    NombreFeriado = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    EsQuincena = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DimFecha", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "KardexValorizado",
                columns: table => new
                {
                    KardexValorizadoId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MovimientoInventarioId = table.Column<long>(type: "bigint", nullable: false),
                    ProductoId = table.Column<long>(type: "bigint", nullable: false),
                    AlmacenId = table.Column<int>(type: "int", nullable: false),
                    Lote = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    FechaMovimiento = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    TipoMovimientoCodigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CantidadEntrada = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    CantidadSalida = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    CostoUnitario = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    ValorMovimiento = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CantidadSaldo = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    ValorSaldo = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KardexValorizado", x => x.KardexValorizadoId);
                });

            migrationBuilder.CreateTable(
                name: "PedidoReposicion",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Numero = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    AlmacenOrigenId = table.Column<int>(type: "int", nullable: false),
                    AlmacenDestinoId = table.Column<int>(type: "int", nullable: false),
                    Prioridad = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    FechaPedido = table.Column<DateOnly>(type: "date", nullable: false),
                    Observacion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ProgramacionTransporteId = table.Column<int>(type: "int", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PedidoReposicion", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PedidoReposicion_Almacen_AlmacenDestinoId",
                        column: x => x.AlmacenDestinoId,
                        principalTable: "Almacen",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PedidoReposicion_Almacen_AlmacenOrigenId",
                        column: x => x.AlmacenOrigenId,
                        principalTable: "Almacen",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PedidoReposicion_ProgramacionTransporte_ProgramacionTransporteId",
                        column: x => x.ProgramacionTransporteId,
                        principalTable: "ProgramacionTransporte",
                        principalColumn: "IdProgramacionTransporte",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ClasificacionAbc",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CicloPlaneamientoId = table.Column<int>(type: "int", nullable: false),
                    ProductoId = table.Column<int>(type: "int", nullable: false),
                    Criterio = table.Column<short>(type: "smallint", nullable: false),
                    MesesAnalisis = table.Column<byte>(type: "tinyint", nullable: false),
                    UmbralA = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    UmbralB = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    ValorBase = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ParticipacionPct = table.Column<decimal>(type: "decimal(7,4)", nullable: false),
                    ParticipacionAcumuladaPct = table.Column<decimal>(type: "decimal(7,4)", nullable: false),
                    Clase = table.Column<short>(type: "smallint", nullable: false),
                    Rotacion = table.Column<decimal>(type: "decimal(10,4)", nullable: false),
                    DiasInventario = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    EsBajaRotacion = table.Column<bool>(type: "bit", nullable: false),
                    Vigente = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClasificacionAbc", x => x.Id);
                    table.CheckConstraint("CK_ClasificacionAbc_Umbrales", "[UmbralA] > 0 AND [UmbralA] < [UmbralB] AND [UmbralB] <= 100");
                    table.ForeignKey(
                        name: "FK_ClasificacionAbc_CicloPlaneamiento_CicloPlaneamientoId",
                        column: x => x.CicloPlaneamientoId,
                        principalTable: "CicloPlaneamiento",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ClasificacionAbc_Producto_ProductoId",
                        column: x => x.ProductoId,
                        principalTable: "Producto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DatasetLogistico",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CicloPlaneamientoId = table.Column<int>(type: "int", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    VentanaDesde = table.Column<DateTime>(type: "datetime2", nullable: false),
                    VentanaHasta = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AlcanceCategoriaProductoId = table.Column<int>(type: "int", nullable: true),
                    CoberturaPct = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    FilasConsolidadas = table.Column<long>(type: "bigint", nullable: false),
                    Estado = table.Column<short>(type: "smallint", nullable: false),
                    FechaPublicacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DatasetLogistico", x => x.Id);
                    table.CheckConstraint("CK_DatasetLogistico_Cobertura", "[CoberturaPct] BETWEEN 0 AND 100");
                    table.CheckConstraint("CK_DatasetLogistico_Publicado", "[Estado] <> 4 OR [FechaPublicacion] IS NOT NULL");
                    table.CheckConstraint("CK_DatasetLogistico_Ventana", "[VentanaDesde] < [VentanaHasta]");
                    table.ForeignKey(
                        name: "FK_DatasetLogistico_CategoriaProducto_AlcanceCategoriaProductoId",
                        column: x => x.AlcanceCategoriaProductoId,
                        principalTable: "CategoriaProducto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DatasetLogistico_CicloPlaneamiento_CicloPlaneamientoId",
                        column: x => x.CicloPlaneamientoId,
                        principalTable: "CicloPlaneamiento",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ObservacionCiclo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CicloPlaneamientoId = table.Column<int>(type: "int", nullable: false),
                    CodigoProceso = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
                    Tipo = table.Column<short>(type: "smallint", nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    RegistradaPorUsuarioId = table.Column<int>(type: "int", nullable: false),
                    Resuelta = table.Column<bool>(type: "bit", nullable: false),
                    FechaResolucion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ObservacionCiclo", x => x.Id);
                    table.CheckConstraint("CK_ObservacionCiclo_Resolucion", "[Resuelta] = 0 OR [FechaResolucion] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_ObservacionCiclo_CicloPlaneamiento_CicloPlaneamientoId",
                        column: x => x.CicloPlaneamientoId,
                        principalTable: "CicloPlaneamiento",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ObservacionCiclo_Usuario_RegistradaPorUsuarioId",
                        column: x => x.RegistradaPorUsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ActivoFijo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CodigoPatrimonial = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Marca = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Modelo = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    NumeroSerie = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    ClaseActivoId = table.Column<int>(type: "int", nullable: false),
                    OrdenCompraId = table.Column<long>(type: "bigint", nullable: true),
                    RecepcionId = table.Column<long>(type: "bigint", nullable: true),
                    DocumentoOrigen = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    AlmacenId = table.Column<int>(type: "int", nullable: false),
                    CentroCostoId = table.Column<int>(type: "int", nullable: true),
                    CustodioResponsable = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    AreaUbicacion = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    FechaAdquisicion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaCapitalizacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaBaja = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ValorAdquisicion = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ValorResidual = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DepreciacionAcumulada = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ValorNetoLibros = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    MotivoBaja = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActivoFijo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ActivoFijo_Almacen_AlmacenId",
                        column: x => x.AlmacenId,
                        principalTable: "Almacen",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ActivoFijo_CentroCosto_CentroCostoId",
                        column: x => x.CentroCostoId,
                        principalTable: "CentroCosto",
                        principalColumn: "CentroCostoId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ActivoFijo_ClaseActivo_ClaseActivoId",
                        column: x => x.ClaseActivoId,
                        principalTable: "ClaseActivo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CostoAdquisicionDetalle",
                columns: table => new
                {
                    CostoAdquisicionDetalleId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CostoAdquisicionId = table.Column<long>(type: "bigint", nullable: false),
                    ProductoId = table.Column<long>(type: "bigint", nullable: false),
                    Cantidad = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    PrecioNetoUnitario = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    CostoAdicionalAsignado = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CostoUnitario = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    CostoTotalProducto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CostoAdquisicionDetalle", x => x.CostoAdquisicionDetalleId);
                    table.ForeignKey(
                        name: "FK_CostoAdquisicionDetalle_CostoAdquisicion_CostoAdquisicionId",
                        column: x => x.CostoAdquisicionId,
                        principalTable: "CostoAdquisicion",
                        principalColumn: "CostoAdquisicionId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "EmpaquePedido",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PedidoReposicionId = table.Column<long>(type: "bigint", nullable: false),
                    TipoEmbalaje = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CantidadBultos = table.Column<int>(type: "int", nullable: false),
                    PesoTotalKg = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    FechaEmpaque = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Verificado = table.Column<bool>(type: "bit", nullable: false),
                    FechaVerificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmpaquePedido", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EmpaquePedido_PedidoReposicion_PedidoReposicionId",
                        column: x => x.PedidoReposicionId,
                        principalTable: "PedidoReposicion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "GuiaRemision",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Serie = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: false),
                    Numero = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    PedidoReposicionId = table.Column<long>(type: "bigint", nullable: false),
                    FechaEmision = table.Column<DateOnly>(type: "date", nullable: false),
                    FechaInicioTraslado = table.Column<DateOnly>(type: "date", nullable: false),
                    MotivoTraslado = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ModalidadTransporte = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PuntoPartida = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    PuntoLlegada = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    CantidadBultos = table.Column<int>(type: "int", nullable: false),
                    PesoBrutoTotalKg = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    EstadoSunat = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    VehiculoId = table.Column<int>(type: "int", nullable: true),
                    Placa = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    ConductorId = table.Column<int>(type: "int", nullable: true),
                    ConductorNombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ConductorLicencia = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GuiaRemision", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GuiaRemision_Conductor_ConductorId",
                        column: x => x.ConductorId,
                        principalTable: "Conductor",
                        principalColumn: "IdConductor",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GuiaRemision_PedidoReposicion_PedidoReposicionId",
                        column: x => x.PedidoReposicionId,
                        principalTable: "PedidoReposicion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GuiaRemision_Vehiculo_VehiculoId",
                        column: x => x.VehiculoId,
                        principalTable: "Vehiculo",
                        principalColumn: "IdVehiculo",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HojaPicking",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Numero = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    PedidoReposicionId = table.Column<long>(type: "bigint", nullable: false),
                    Operario = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    FechaGeneracion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaConfirmacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HojaPicking", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HojaPicking_PedidoReposicion_PedidoReposicionId",
                        column: x => x.PedidoReposicionId,
                        principalTable: "PedidoReposicion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PedidoReposicionDetalle",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PedidoReposicionId = table.Column<long>(type: "bigint", nullable: false),
                    NumeroLinea = table.Column<int>(type: "int", nullable: false),
                    ProductoId = table.Column<int>(type: "int", nullable: false),
                    CantidadSolicitada = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PedidoReposicionDetalle", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PedidoReposicionDetalle_PedidoReposicion_PedidoReposicionId",
                        column: x => x.PedidoReposicionId,
                        principalTable: "PedidoReposicion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PedidoReposicionDetalle_Producto_ProductoId",
                        column: x => x.ProductoId,
                        principalTable: "Producto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FactStockDiario",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DatasetLogisticoId = table.Column<int>(type: "int", nullable: false),
                    FechaId = table.Column<int>(type: "int", nullable: false),
                    AlmacenId = table.Column<int>(type: "int", nullable: false),
                    ProductoId = table.Column<int>(type: "int", nullable: false),
                    StockCierre = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    UnidadesEntrada = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    UnidadesSalida = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    HuboQuiebre = table.Column<bool>(type: "bit", nullable: false, computedColumnSql: "CASE WHEN [StockCierre] = 0 THEN CAST(1 AS bit) ELSE CAST(0 AS bit) END", stored: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FactStockDiario", x => x.Id);
                    table.CheckConstraint("CK_FactStockDiario_Valores", "[StockCierre] >= 0 AND [UnidadesEntrada] >= 0 AND [UnidadesSalida] >= 0");
                    table.ForeignKey(
                        name: "FK_FactStockDiario_Almacen_AlmacenId",
                        column: x => x.AlmacenId,
                        principalTable: "Almacen",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FactStockDiario_DatasetLogistico_DatasetLogisticoId",
                        column: x => x.DatasetLogisticoId,
                        principalTable: "DatasetLogistico",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FactStockDiario_DimFecha_FechaId",
                        column: x => x.FechaId,
                        principalTable: "DimFecha",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FactStockDiario_Producto_ProductoId",
                        column: x => x.ProductoId,
                        principalTable: "Producto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FactVentaDiaria",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DatasetLogisticoId = table.Column<int>(type: "int", nullable: false),
                    FechaId = table.Column<int>(type: "int", nullable: false),
                    AlmacenId = table.Column<int>(type: "int", nullable: false),
                    ProductoId = table.Column<int>(type: "int", nullable: false),
                    UnidadesVendidas = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    VentaNeta = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    DescuentoPromedioPct = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    TienePromocion = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FactVentaDiaria", x => x.Id);
                    table.CheckConstraint("CK_FactVentaDiaria_Valores", "[UnidadesVendidas] >= 0 AND [VentaNeta] >= 0 AND [DescuentoPromedioPct] BETWEEN 0 AND 100");
                    table.ForeignKey(
                        name: "FK_FactVentaDiaria_Almacen_AlmacenId",
                        column: x => x.AlmacenId,
                        principalTable: "Almacen",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FactVentaDiaria_DatasetLogistico_DatasetLogisticoId",
                        column: x => x.DatasetLogisticoId,
                        principalTable: "DatasetLogistico",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FactVentaDiaria_DimFecha_FechaId",
                        column: x => x.FechaId,
                        principalTable: "DimFecha",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FactVentaDiaria_Producto_ProductoId",
                        column: x => x.ProductoId,
                        principalTable: "Producto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FeatureDemanda",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DatasetLogisticoId = table.Column<int>(type: "int", nullable: false),
                    FechaId = table.Column<int>(type: "int", nullable: false),
                    AlmacenId = table.Column<int>(type: "int", nullable: false),
                    ProductoId = table.Column<int>(type: "int", nullable: false),
                    UnidadesVendidas = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    Rezago1 = table.Column<decimal>(type: "decimal(18,3)", nullable: true),
                    Rezago7 = table.Column<decimal>(type: "decimal(18,3)", nullable: true),
                    Rezago14 = table.Column<decimal>(type: "decimal(18,3)", nullable: true),
                    Rezago28 = table.Column<decimal>(type: "decimal(18,3)", nullable: true),
                    MediaMovil7 = table.Column<decimal>(type: "decimal(18,3)", nullable: true),
                    MediaMovil28 = table.Column<decimal>(type: "decimal(18,3)", nullable: true),
                    DiaSemana = table.Column<byte>(type: "tinyint", nullable: false),
                    Mes = table.Column<byte>(type: "tinyint", nullable: false),
                    EsFeriado = table.Column<bool>(type: "bit", nullable: false),
                    EsFinDeSemana = table.Column<bool>(type: "bit", nullable: false),
                    EsQuincena = table.Column<bool>(type: "bit", nullable: false),
                    EnPromocion = table.Column<bool>(type: "bit", nullable: false),
                    DescuentoPct = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    PrecioUnitario = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    StockInicial = table.Column<decimal>(type: "decimal(18,3)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeatureDemanda", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FeatureDemanda_Almacen_AlmacenId",
                        column: x => x.AlmacenId,
                        principalTable: "Almacen",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FeatureDemanda_DatasetLogistico_DatasetLogisticoId",
                        column: x => x.DatasetLogisticoId,
                        principalTable: "DatasetLogistico",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FeatureDemanda_DimFecha_FechaId",
                        column: x => x.FechaId,
                        principalTable: "DimFecha",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FeatureDemanda_Producto_ProductoId",
                        column: x => x.ProductoId,
                        principalTable: "Producto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ModeloDemanda",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CicloPlaneamientoId = table.Column<int>(type: "int", nullable: false),
                    DatasetLogisticoId = table.Column<int>(type: "int", nullable: false),
                    Algoritmo = table.Column<short>(type: "smallint", nullable: false),
                    VersionModelo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    HiperparametrosJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    EntrenamientoDesde = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EntrenamientoHasta = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ValidacionDesde = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ValidacionHasta = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EstadoEntrenamiento = table.Column<short>(type: "smallint", nullable: false),
                    Mape = table.Column<decimal>(type: "decimal(9,4)", nullable: true),
                    Wape = table.Column<decimal>(type: "decimal(9,4)", nullable: true),
                    Sesgo = table.Column<decimal>(type: "decimal(9,4)", nullable: true),
                    RutaArtefacto = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    FechaEntrenamiento = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EsModeloOptimo = table.Column<bool>(type: "bit", nullable: false),
                    EstadoAprobacion = table.Column<short>(type: "smallint", nullable: false),
                    SeleccionadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    AprobadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaAprobacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ComentarioAprobacion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ModeloDemanda", x => x.Id);
                    table.CheckConstraint("CK_ModeloDemanda_Aprobacion", "[EstadoAprobacion] <> 2 OR ([AprobadoPorUsuarioId] IS NOT NULL AND [FechaAprobacion] IS NOT NULL AND [AprobadoPorUsuarioId] <> ISNULL([SeleccionadoPorUsuarioId], 0))");
                    table.CheckConstraint("CK_ModeloDemanda_DivisionTemporal", "[EntrenamientoDesde] < [EntrenamientoHasta] AND [EntrenamientoHasta] < [ValidacionDesde] AND [ValidacionDesde] < [ValidacionHasta]");
                    table.ForeignKey(
                        name: "FK_ModeloDemanda_CicloPlaneamiento_CicloPlaneamientoId",
                        column: x => x.CicloPlaneamientoId,
                        principalTable: "CicloPlaneamiento",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ModeloDemanda_DatasetLogistico_DatasetLogisticoId",
                        column: x => x.DatasetLogisticoId,
                        principalTable: "DatasetLogistico",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ModeloDemanda_Usuario_AprobadoPorUsuarioId",
                        column: x => x.AprobadoPorUsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ModeloDemanda_Usuario_SeleccionadoPorUsuarioId",
                        column: x => x.SeleccionadoPorUsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DepreciacionActivo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ActivoFijoId = table.Column<int>(type: "int", nullable: false),
                    Anio = table.Column<int>(type: "int", nullable: false),
                    Mes = table.Column<int>(type: "int", nullable: false),
                    Periodo = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    FechaCalculo = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ValorLibrosAnterior = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CuotaDepreciacionMes = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DepreciacionAcumuladaNueva = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ValorLibrosNuevo = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Contabilizado = table.Column<bool>(type: "bit", nullable: false),
                    AsientoContableId = table.Column<int>(type: "int", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DepreciacionActivo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DepreciacionActivo_ActivoFijo_ActivoFijoId",
                        column: x => x.ActivoFijoId,
                        principalTable: "ActivoFijo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MovimientoActivoFijo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ActivoFijoId = table.Column<int>(type: "int", nullable: false),
                    TipoMovimiento = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    FechaMovimiento = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AlmacenOrigenId = table.Column<int>(type: "int", nullable: true),
                    AlmacenDestinoId = table.Column<int>(type: "int", nullable: true),
                    CustodioOrigen = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    CustodioDestino = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    MotivoObservacion = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    DocumentoSustento = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MovimientoActivoFijo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MovimientoActivoFijo_ActivoFijo_ActivoFijoId",
                        column: x => x.ActivoFijoId,
                        principalTable: "ActivoFijo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "GuiaRemisionDetalle",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    GuiaRemisionId = table.Column<long>(type: "bigint", nullable: false),
                    NumeroLinea = table.Column<int>(type: "int", nullable: false),
                    ProductoId = table.Column<int>(type: "int", nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Unidad = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Cantidad = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GuiaRemisionDetalle", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GuiaRemisionDetalle_GuiaRemision_GuiaRemisionId",
                        column: x => x.GuiaRemisionId,
                        principalTable: "GuiaRemision",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GuiaRemisionDetalle_Producto_ProductoId",
                        column: x => x.ProductoId,
                        principalTable: "Producto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RecepcionTienda",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PedidoReposicionId = table.Column<long>(type: "bigint", nullable: false),
                    GuiaRemisionId = table.Column<long>(type: "bigint", nullable: false),
                    FechaRecepcion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Observacion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecepcionTienda", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RecepcionTienda_GuiaRemision_GuiaRemisionId",
                        column: x => x.GuiaRemisionId,
                        principalTable: "GuiaRemision",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RecepcionTienda_PedidoReposicion_PedidoReposicionId",
                        column: x => x.PedidoReposicionId,
                        principalTable: "PedidoReposicion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HojaPickingDetalle",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    HojaPickingId = table.Column<long>(type: "bigint", nullable: false),
                    NumeroLinea = table.Column<int>(type: "int", nullable: false),
                    ProductoId = table.Column<int>(type: "int", nullable: false),
                    UbicacionAnaquelId = table.Column<int>(type: "int", nullable: false),
                    CodigoUbicacion = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CantidadSolicitada = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    CantidadRecolectada = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HojaPickingDetalle", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HojaPickingDetalle_HojaPicking_HojaPickingId",
                        column: x => x.HojaPickingId,
                        principalTable: "HojaPicking",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HojaPickingDetalle_Producto_ProductoId",
                        column: x => x.ProductoId,
                        principalTable: "Producto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HojaPickingDetalle_UbicacionAnaquel_UbicacionAnaquelId",
                        column: x => x.UbicacionAnaquelId,
                        principalTable: "UbicacionAnaquel",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PoliticaStock",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CicloPlaneamientoId = table.Column<int>(type: "int", nullable: false),
                    ModeloDemandaId = table.Column<int>(type: "int", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    Estado = table.Column<short>(type: "smallint", nullable: false),
                    ElaboradaPorUsuarioId = table.Column<int>(type: "int", nullable: false),
                    AprobadaPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaAprobacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ComentarioAprobacion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    VigenteDesde = table.Column<DateTime>(type: "datetime2", nullable: true),
                    VigenteHasta = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PoliticaStock", x => x.Id);
                    table.CheckConstraint("CK_PoliticaStock_Aprobacion", "[Estado] NOT IN (3, 5) OR ([AprobadaPorUsuarioId] IS NOT NULL AND [FechaAprobacion] IS NOT NULL AND [AprobadaPorUsuarioId] <> [ElaboradaPorUsuarioId])");
                    table.ForeignKey(
                        name: "FK_PoliticaStock_CicloPlaneamiento_CicloPlaneamientoId",
                        column: x => x.CicloPlaneamientoId,
                        principalTable: "CicloPlaneamiento",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PoliticaStock_ModeloDemanda_ModeloDemandaId",
                        column: x => x.ModeloDemandaId,
                        principalTable: "ModeloDemanda",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PoliticaStock_Usuario_AprobadaPorUsuarioId",
                        column: x => x.AprobadaPorUsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PoliticaStock_Usuario_ElaboradaPorUsuarioId",
                        column: x => x.ElaboradaPorUsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PronosticoDemanda",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ModeloDemandaId = table.Column<int>(type: "int", nullable: false),
                    ProductoId = table.Column<int>(type: "int", nullable: false),
                    AlmacenId = table.Column<int>(type: "int", nullable: false),
                    Fecha = table.Column<DateTime>(type: "date", nullable: false),
                    DemandaPronosticada = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    LimiteInferior = table.Column<decimal>(type: "decimal(18,3)", nullable: true),
                    LimiteSuperior = table.Column<decimal>(type: "decimal(18,3)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PronosticoDemanda", x => x.Id);
                    table.CheckConstraint("CK_PronosticoDemanda_Valores", "[DemandaPronosticada] >= 0 AND ([LimiteInferior] IS NULL OR [LimiteInferior] <= [DemandaPronosticada]) AND ([LimiteSuperior] IS NULL OR [LimiteSuperior] >= [DemandaPronosticada])");
                    table.ForeignKey(
                        name: "FK_PronosticoDemanda_Almacen_AlmacenId",
                        column: x => x.AlmacenId,
                        principalTable: "Almacen",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PronosticoDemanda_ModeloDemanda_ModeloDemandaId",
                        column: x => x.ModeloDemandaId,
                        principalTable: "ModeloDemanda",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PronosticoDemanda_Producto_ProductoId",
                        column: x => x.ProductoId,
                        principalTable: "Producto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ValidacionModelo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ModeloDemandaId = table.Column<int>(type: "int", nullable: false),
                    CategoriaProductoId = table.Column<int>(type: "int", nullable: false),
                    PeriodoDesde = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PeriodoHasta = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Mape = table.Column<decimal>(type: "decimal(9,4)", nullable: false),
                    Wape = table.Column<decimal>(type: "decimal(9,4)", nullable: false),
                    Sesgo = table.Column<decimal>(type: "decimal(9,4)", nullable: false),
                    MetaMape = table.Column<decimal>(type: "decimal(9,4)", nullable: false),
                    MetaWape = table.Column<decimal>(type: "decimal(9,4)", nullable: false),
                    CumpleMeta = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ValidacionModelo", x => x.Id);
                    table.CheckConstraint("CK_ValidacionModelo_Valores", "[Mape] >= 0 AND [Wape] >= 0 AND [PeriodoDesde] < [PeriodoHasta]");
                    table.ForeignKey(
                        name: "FK_ValidacionModelo_CategoriaProducto_CategoriaProductoId",
                        column: x => x.CategoriaProductoId,
                        principalTable: "CategoriaProducto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ValidacionModelo_ModeloDemanda_ModeloDemandaId",
                        column: x => x.ModeloDemandaId,
                        principalTable: "ModeloDemanda",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RecepcionTiendaDetalle",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecepcionTiendaId = table.Column<long>(type: "bigint", nullable: false),
                    ProductoId = table.Column<int>(type: "int", nullable: false),
                    CantidadEnviada = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    CantidadRecibida = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecepcionTiendaDetalle", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RecepcionTiendaDetalle_Producto_ProductoId",
                        column: x => x.ProductoId,
                        principalTable: "Producto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RecepcionTiendaDetalle_RecepcionTienda_RecepcionTiendaId",
                        column: x => x.RecepcionTiendaId,
                        principalTable: "RecepcionTienda",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "NecesidadReposicion",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CicloPlaneamientoId = table.Column<int>(type: "int", nullable: false),
                    PoliticaStockId = table.Column<int>(type: "int", nullable: false),
                    ProductoId = table.Column<int>(type: "int", nullable: false),
                    AlmacenId = table.Column<int>(type: "int", nullable: false),
                    FechaCalculo = table.Column<DateTime>(type: "datetime2", nullable: false),
                    HorizonteDias = table.Column<short>(type: "smallint", nullable: false),
                    DemandaHorizonte = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    StockDisponible = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    StockEnTransito = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    StockMinimo = table.Column<int>(type: "int", nullable: false),
                    StockProyectado = table.Column<decimal>(type: "decimal(18,3)", nullable: false, computedColumnSql: "[StockDisponible] + [StockEnTransito] - [DemandaHorizonte]", stored: true),
                    NecesidadNeta = table.Column<decimal>(type: "decimal(18,3)", nullable: false, computedColumnSql: "CASE WHEN [DemandaHorizonte] - [StockDisponible] - [StockEnTransito] > 0 THEN [DemandaHorizonte] - [StockDisponible] - [StockEnTransito] ELSE 0 END", stored: true),
                    RequiereReposicion = table.Column<bool>(type: "bit", nullable: false, computedColumnSql: "CASE WHEN [StockDisponible] + [StockEnTransito] - [DemandaHorizonte] < [StockMinimo] THEN CAST(1 AS bit) ELSE CAST(0 AS bit) END", stored: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NecesidadReposicion", x => x.Id);
                    table.CheckConstraint("CK_NecesidadReposicion_Valores", "[HorizonteDias] > 0 AND [DemandaHorizonte] >= 0 AND [StockDisponible] >= 0 AND [StockEnTransito] >= 0 AND [StockMinimo] >= 0");
                    table.ForeignKey(
                        name: "FK_NecesidadReposicion_Almacen_AlmacenId",
                        column: x => x.AlmacenId,
                        principalTable: "Almacen",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_NecesidadReposicion_CicloPlaneamiento_CicloPlaneamientoId",
                        column: x => x.CicloPlaneamientoId,
                        principalTable: "CicloPlaneamiento",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_NecesidadReposicion_PoliticaStock_PoliticaStockId",
                        column: x => x.PoliticaStockId,
                        principalTable: "PoliticaStock",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_NecesidadReposicion_Producto_ProductoId",
                        column: x => x.ProductoId,
                        principalTable: "Producto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PlanReabastecimiento",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CicloPlaneamientoId = table.Column<int>(type: "int", nullable: false),
                    PoliticaStockId = table.Column<int>(type: "int", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    Estado = table.Column<short>(type: "smallint", nullable: false),
                    ElaboradoPorUsuarioId = table.Column<int>(type: "int", nullable: false),
                    AutorizadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaAutorizacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ComentarioAutorizacion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FechaEnvioPO01 = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlanReabastecimiento", x => x.Id);
                    table.CheckConstraint("CK_PlanReabastecimiento_Autorizacion", "[Estado] NOT IN (3, 5) OR ([AutorizadoPorUsuarioId] IS NOT NULL AND [FechaAutorizacion] IS NOT NULL AND [AutorizadoPorUsuarioId] <> [ElaboradoPorUsuarioId])");
                    table.CheckConstraint("CK_PlanReabastecimiento_Envio", "[Estado] <> 5 OR [FechaEnvioPO01] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_PlanReabastecimiento_CicloPlaneamiento_CicloPlaneamientoId",
                        column: x => x.CicloPlaneamientoId,
                        principalTable: "CicloPlaneamiento",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PlanReabastecimiento_PoliticaStock_PoliticaStockId",
                        column: x => x.PoliticaStockId,
                        principalTable: "PoliticaStock",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PlanReabastecimiento_Usuario_AutorizadoPorUsuarioId",
                        column: x => x.AutorizadoPorUsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PlanReabastecimiento_Usuario_ElaboradoPorUsuarioId",
                        column: x => x.ElaboradoPorUsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PoliticaStockDetalle",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PoliticaStockId = table.Column<int>(type: "int", nullable: false),
                    ProductoId = table.Column<int>(type: "int", nullable: false),
                    AlmacenId = table.Column<int>(type: "int", nullable: false),
                    ClaseAbc = table.Column<short>(type: "smallint", nullable: false),
                    NivelServicioPct = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    ValorZ = table.Column<decimal>(type: "decimal(6,4)", nullable: false),
                    DemandaMediaDiaria = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    DesviacionDemandaDiaria = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    LeadTimeDias = table.Column<decimal>(type: "decimal(6,2)", nullable: false),
                    DesviacionLeadTimeDias = table.Column<decimal>(type: "decimal(6,2)", nullable: false),
                    StockSeguridad = table.Column<int>(type: "int", nullable: false),
                    StockMinimo = table.Column<int>(type: "int", nullable: false),
                    StockMaximo = table.Column<int>(type: "int", nullable: false),
                    PuntoReorden = table.Column<int>(type: "int", nullable: false, computedColumnSql: "CAST(CEILING([DemandaMediaDiaria] * [LeadTimeDias]) AS int) + [StockSeguridad]", stored: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PoliticaStockDetalle", x => x.Id);
                    table.CheckConstraint("CK_PoliticaStockDetalle_Niveles", "[StockSeguridad] >= 0 AND [StockMinimo] >= [StockSeguridad] AND [StockMaximo] >= [StockMinimo]");
                    table.ForeignKey(
                        name: "FK_PoliticaStockDetalle_Almacen_AlmacenId",
                        column: x => x.AlmacenId,
                        principalTable: "Almacen",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PoliticaStockDetalle_PoliticaStock_PoliticaStockId",
                        column: x => x.PoliticaStockId,
                        principalTable: "PoliticaStock",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PoliticaStockDetalle_Producto_ProductoId",
                        column: x => x.ProductoId,
                        principalTable: "Producto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrdenReposicion",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PlanReabastecimientoId = table.Column<int>(type: "int", nullable: false),
                    Tipo = table.Column<short>(type: "smallint", nullable: false),
                    ProveedorId = table.Column<int>(type: "int", nullable: true),
                    AlmacenOrigenId = table.Column<int>(type: "int", nullable: true),
                    AlmacenDestinoId = table.Column<int>(type: "int", nullable: false),
                    FechaEmisionProgramada = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaEntregaEstimada = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Estado = table.Column<short>(type: "smallint", nullable: false),
                    OrdenCompraId = table.Column<long>(type: "bigint", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrdenReposicion", x => x.Id);
                    table.CheckConstraint("CK_OrdenReposicion_Fechas", "[FechaEntregaEstimada] >= [FechaEmisionProgramada]");
                    table.CheckConstraint("CK_OrdenReposicion_Tipo", "([Tipo] = 1 AND [ProveedorId] IS NOT NULL AND [AlmacenOrigenId] IS NULL) OR ([Tipo] = 2 AND [AlmacenOrigenId] IS NOT NULL AND [ProveedorId] IS NULL AND [AlmacenOrigenId] <> [AlmacenDestinoId])");
                    table.ForeignKey(
                        name: "FK_OrdenReposicion_Almacen_AlmacenDestinoId",
                        column: x => x.AlmacenDestinoId,
                        principalTable: "Almacen",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrdenReposicion_Almacen_AlmacenOrigenId",
                        column: x => x.AlmacenOrigenId,
                        principalTable: "Almacen",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrdenReposicion_PlanReabastecimiento_PlanReabastecimientoId",
                        column: x => x.PlanReabastecimientoId,
                        principalTable: "PlanReabastecimiento",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrdenReposicion_Proveedor_ProveedorId",
                        column: x => x.ProveedorId,
                        principalTable: "Proveedor",
                        principalColumn: "ProveedorId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrdenReposicionDetalle",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrdenReposicionId = table.Column<int>(type: "int", nullable: false),
                    ProductoId = table.Column<int>(type: "int", nullable: false),
                    NecesidadReposicionId = table.Column<long>(type: "bigint", nullable: true),
                    CantidadSugerida = table.Column<int>(type: "int", nullable: false),
                    CantidadAprobada = table.Column<int>(type: "int", nullable: true),
                    CostoUnitarioEstimado = table.Column<decimal>(type: "decimal(18,4)", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrdenReposicionDetalle", x => x.Id);
                    table.CheckConstraint("CK_OrdenReposicionDetalle_Cantidades", "[CantidadSugerida] > 0 AND ([CantidadAprobada] IS NULL OR [CantidadAprobada] >= 0)");
                    table.ForeignKey(
                        name: "FK_OrdenReposicionDetalle_NecesidadReposicion_NecesidadReposicionId",
                        column: x => x.NecesidadReposicionId,
                        principalTable: "NecesidadReposicion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrdenReposicionDetalle_OrdenReposicion_OrdenReposicionId",
                        column: x => x.OrdenReposicionId,
                        principalTable: "OrdenReposicion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrdenReposicionDetalle_Producto_ProductoId",
                        column: x => x.ProductoId,
                        principalTable: "Producto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ActivoFijo_AlmacenId",
                table: "ActivoFijo",
                column: "AlmacenId");

            migrationBuilder.CreateIndex(
                name: "IX_ActivoFijo_CentroCostoId",
                table: "ActivoFijo",
                column: "CentroCostoId");

            migrationBuilder.CreateIndex(
                name: "IX_ActivoFijo_ClaseActivoId",
                table: "ActivoFijo",
                column: "ClaseActivoId");

            migrationBuilder.CreateIndex(
                name: "IX_ActivoFijo_CodigoPatrimonial",
                table: "ActivoFijo",
                column: "CodigoPatrimonial",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CicloPlaneamiento_Codigo",
                table: "CicloPlaneamiento",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CicloPlaneamiento_ResponsableUsuarioId",
                table: "CicloPlaneamiento",
                column: "ResponsableUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_ClaseActivo_Codigo",
                table: "ClaseActivo",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClasificacionAbc_CicloPlaneamientoId_ProductoId",
                table: "ClasificacionAbc",
                columns: new[] { "CicloPlaneamientoId", "ProductoId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClasificacionAbc_ProductoId",
                table: "ClasificacionAbc",
                column: "ProductoId");

            migrationBuilder.CreateIndex(
                name: "IX_CostoAdquisicionDetalle_CostoAdquisicionId",
                table: "CostoAdquisicionDetalle",
                column: "CostoAdquisicionId");

            migrationBuilder.CreateIndex(
                name: "IX_DatasetLogistico_AlcanceCategoriaProductoId",
                table: "DatasetLogistico",
                column: "AlcanceCategoriaProductoId");

            migrationBuilder.CreateIndex(
                name: "IX_DatasetLogistico_CicloPlaneamientoId_Version",
                table: "DatasetLogistico",
                columns: new[] { "CicloPlaneamientoId", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DepreciacionActivo_ActivoFijoId",
                table: "DepreciacionActivo",
                column: "ActivoFijoId");

            migrationBuilder.CreateIndex(
                name: "IX_DimFecha_Fecha",
                table: "DimFecha",
                column: "Fecha",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EmpaquePedido_PedidoReposicionId",
                table: "EmpaquePedido",
                column: "PedidoReposicionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FactStockDiario_AlmacenId",
                table: "FactStockDiario",
                column: "AlmacenId");

            migrationBuilder.CreateIndex(
                name: "IX_FactStockDiario_DatasetLogisticoId_FechaId_AlmacenId_ProductoId",
                table: "FactStockDiario",
                columns: new[] { "DatasetLogisticoId", "FechaId", "AlmacenId", "ProductoId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FactStockDiario_FechaId",
                table: "FactStockDiario",
                column: "FechaId");

            migrationBuilder.CreateIndex(
                name: "IX_FactStockDiario_ProductoId_FechaId",
                table: "FactStockDiario",
                columns: new[] { "ProductoId", "FechaId" });

            migrationBuilder.CreateIndex(
                name: "IX_FactVentaDiaria_AlmacenId",
                table: "FactVentaDiaria",
                column: "AlmacenId");

            migrationBuilder.CreateIndex(
                name: "IX_FactVentaDiaria_DatasetLogisticoId_FechaId_AlmacenId_ProductoId",
                table: "FactVentaDiaria",
                columns: new[] { "DatasetLogisticoId", "FechaId", "AlmacenId", "ProductoId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FactVentaDiaria_FechaId",
                table: "FactVentaDiaria",
                column: "FechaId");

            migrationBuilder.CreateIndex(
                name: "IX_FactVentaDiaria_ProductoId_FechaId",
                table: "FactVentaDiaria",
                columns: new[] { "ProductoId", "FechaId" });

            migrationBuilder.CreateIndex(
                name: "IX_FeatureDemanda_AlmacenId",
                table: "FeatureDemanda",
                column: "AlmacenId");

            migrationBuilder.CreateIndex(
                name: "IX_FeatureDemanda_DatasetLogisticoId_FechaId_AlmacenId_ProductoId",
                table: "FeatureDemanda",
                columns: new[] { "DatasetLogisticoId", "FechaId", "AlmacenId", "ProductoId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FeatureDemanda_FechaId",
                table: "FeatureDemanda",
                column: "FechaId");

            migrationBuilder.CreateIndex(
                name: "IX_FeatureDemanda_ProductoId_FechaId",
                table: "FeatureDemanda",
                columns: new[] { "ProductoId", "FechaId" });

            migrationBuilder.CreateIndex(
                name: "IX_GuiaRemision_ConductorId",
                table: "GuiaRemision",
                column: "ConductorId");

            migrationBuilder.CreateIndex(
                name: "IX_GuiaRemision_PedidoReposicionId",
                table: "GuiaRemision",
                column: "PedidoReposicionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GuiaRemision_Serie_Numero",
                table: "GuiaRemision",
                columns: new[] { "Serie", "Numero" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GuiaRemision_VehiculoId",
                table: "GuiaRemision",
                column: "VehiculoId");

            migrationBuilder.CreateIndex(
                name: "IX_GuiaRemisionDetalle_GuiaRemisionId_NumeroLinea",
                table: "GuiaRemisionDetalle",
                columns: new[] { "GuiaRemisionId", "NumeroLinea" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GuiaRemisionDetalle_ProductoId",
                table: "GuiaRemisionDetalle",
                column: "ProductoId");

            migrationBuilder.CreateIndex(
                name: "IX_HojaPicking_Numero",
                table: "HojaPicking",
                column: "Numero",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HojaPicking_PedidoReposicionId",
                table: "HojaPicking",
                column: "PedidoReposicionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HojaPickingDetalle_HojaPickingId_NumeroLinea",
                table: "HojaPickingDetalle",
                columns: new[] { "HojaPickingId", "NumeroLinea" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HojaPickingDetalle_ProductoId",
                table: "HojaPickingDetalle",
                column: "ProductoId");

            migrationBuilder.CreateIndex(
                name: "IX_HojaPickingDetalle_UbicacionAnaquelId",
                table: "HojaPickingDetalle",
                column: "UbicacionAnaquelId");

            migrationBuilder.CreateIndex(
                name: "IX_KardexValorizado_ProductoId_AlmacenId_FechaMovimiento",
                table: "KardexValorizado",
                columns: new[] { "ProductoId", "AlmacenId", "FechaMovimiento" });

            migrationBuilder.CreateIndex(
                name: "IX_ModeloDemanda_AprobadoPorUsuarioId",
                table: "ModeloDemanda",
                column: "AprobadoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_ModeloDemanda_CicloPlaneamientoId_VersionModelo",
                table: "ModeloDemanda",
                columns: new[] { "CicloPlaneamientoId", "VersionModelo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ModeloDemanda_DatasetLogisticoId",
                table: "ModeloDemanda",
                column: "DatasetLogisticoId");

            migrationBuilder.CreateIndex(
                name: "IX_ModeloDemanda_SeleccionadoPorUsuarioId",
                table: "ModeloDemanda",
                column: "SeleccionadoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "UX_ModeloDemanda_OptimoAprobado",
                table: "ModeloDemanda",
                column: "CicloPlaneamientoId",
                unique: true,
                filter: "[EsModeloOptimo] = 1 AND [EstadoAprobacion] = 2");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoActivoFijo_ActivoFijoId",
                table: "MovimientoActivoFijo",
                column: "ActivoFijoId");

            migrationBuilder.CreateIndex(
                name: "IX_NecesidadReposicion_AlmacenId",
                table: "NecesidadReposicion",
                column: "AlmacenId");

            migrationBuilder.CreateIndex(
                name: "IX_NecesidadReposicion_CicloPlaneamientoId_ProductoId_AlmacenId",
                table: "NecesidadReposicion",
                columns: new[] { "CicloPlaneamientoId", "ProductoId", "AlmacenId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NecesidadReposicion_CicloPlaneamientoId_RequiereReposicion",
                table: "NecesidadReposicion",
                columns: new[] { "CicloPlaneamientoId", "RequiereReposicion" });

            migrationBuilder.CreateIndex(
                name: "IX_NecesidadReposicion_PoliticaStockId",
                table: "NecesidadReposicion",
                column: "PoliticaStockId");

            migrationBuilder.CreateIndex(
                name: "IX_NecesidadReposicion_ProductoId",
                table: "NecesidadReposicion",
                column: "ProductoId");

            migrationBuilder.CreateIndex(
                name: "IX_ObservacionCiclo_CicloPlaneamientoId_Resuelta",
                table: "ObservacionCiclo",
                columns: new[] { "CicloPlaneamientoId", "Resuelta" });

            migrationBuilder.CreateIndex(
                name: "IX_ObservacionCiclo_RegistradaPorUsuarioId",
                table: "ObservacionCiclo",
                column: "RegistradaPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_OrdenReposicion_AlmacenDestinoId",
                table: "OrdenReposicion",
                column: "AlmacenDestinoId");

            migrationBuilder.CreateIndex(
                name: "IX_OrdenReposicion_AlmacenOrigenId",
                table: "OrdenReposicion",
                column: "AlmacenOrigenId");

            migrationBuilder.CreateIndex(
                name: "IX_OrdenReposicion_PlanReabastecimientoId_Estado",
                table: "OrdenReposicion",
                columns: new[] { "PlanReabastecimientoId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_OrdenReposicion_ProveedorId",
                table: "OrdenReposicion",
                column: "ProveedorId");

            migrationBuilder.CreateIndex(
                name: "IX_OrdenReposicionDetalle_NecesidadReposicionId",
                table: "OrdenReposicionDetalle",
                column: "NecesidadReposicionId");

            migrationBuilder.CreateIndex(
                name: "IX_OrdenReposicionDetalle_OrdenReposicionId_ProductoId",
                table: "OrdenReposicionDetalle",
                columns: new[] { "OrdenReposicionId", "ProductoId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrdenReposicionDetalle_ProductoId",
                table: "OrdenReposicionDetalle",
                column: "ProductoId");

            migrationBuilder.CreateIndex(
                name: "IX_PedidoReposicion_AlmacenDestinoId",
                table: "PedidoReposicion",
                column: "AlmacenDestinoId");

            migrationBuilder.CreateIndex(
                name: "IX_PedidoReposicion_AlmacenOrigenId",
                table: "PedidoReposicion",
                column: "AlmacenOrigenId");

            migrationBuilder.CreateIndex(
                name: "IX_PedidoReposicion_Numero",
                table: "PedidoReposicion",
                column: "Numero",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PedidoReposicion_ProgramacionTransporteId",
                table: "PedidoReposicion",
                column: "ProgramacionTransporteId");

            migrationBuilder.CreateIndex(
                name: "IX_PedidoReposicionDetalle_PedidoReposicionId_ProductoId",
                table: "PedidoReposicionDetalle",
                columns: new[] { "PedidoReposicionId", "ProductoId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PedidoReposicionDetalle_ProductoId",
                table: "PedidoReposicionDetalle",
                column: "ProductoId");

            migrationBuilder.CreateIndex(
                name: "IX_PlanReabastecimiento_AutorizadoPorUsuarioId",
                table: "PlanReabastecimiento",
                column: "AutorizadoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_PlanReabastecimiento_CicloPlaneamientoId_Version",
                table: "PlanReabastecimiento",
                columns: new[] { "CicloPlaneamientoId", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PlanReabastecimiento_ElaboradoPorUsuarioId",
                table: "PlanReabastecimiento",
                column: "ElaboradoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_PlanReabastecimiento_PoliticaStockId",
                table: "PlanReabastecimiento",
                column: "PoliticaStockId");

            migrationBuilder.CreateIndex(
                name: "IX_PoliticaStock_AprobadaPorUsuarioId",
                table: "PoliticaStock",
                column: "AprobadaPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_PoliticaStock_CicloPlaneamientoId_Version",
                table: "PoliticaStock",
                columns: new[] { "CicloPlaneamientoId", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PoliticaStock_ElaboradaPorUsuarioId",
                table: "PoliticaStock",
                column: "ElaboradaPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_PoliticaStock_ModeloDemandaId",
                table: "PoliticaStock",
                column: "ModeloDemandaId");

            migrationBuilder.CreateIndex(
                name: "UX_PoliticaStock_UnaVigente",
                table: "PoliticaStock",
                column: "Estado",
                unique: true,
                filter: "[Estado] = 3");

            migrationBuilder.CreateIndex(
                name: "IX_PoliticaStockDetalle_AlmacenId",
                table: "PoliticaStockDetalle",
                column: "AlmacenId");

            migrationBuilder.CreateIndex(
                name: "IX_PoliticaStockDetalle_PoliticaStockId_ProductoId_AlmacenId",
                table: "PoliticaStockDetalle",
                columns: new[] { "PoliticaStockId", "ProductoId", "AlmacenId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PoliticaStockDetalle_ProductoId",
                table: "PoliticaStockDetalle",
                column: "ProductoId");

            migrationBuilder.CreateIndex(
                name: "IX_PronosticoDemanda_AlmacenId",
                table: "PronosticoDemanda",
                column: "AlmacenId");

            migrationBuilder.CreateIndex(
                name: "IX_PronosticoDemanda_ModeloDemandaId_ProductoId_AlmacenId_Fecha",
                table: "PronosticoDemanda",
                columns: new[] { "ModeloDemandaId", "ProductoId", "AlmacenId", "Fecha" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PronosticoDemanda_ProductoId_AlmacenId_Fecha",
                table: "PronosticoDemanda",
                columns: new[] { "ProductoId", "AlmacenId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_RecepcionTienda_GuiaRemisionId",
                table: "RecepcionTienda",
                column: "GuiaRemisionId");

            migrationBuilder.CreateIndex(
                name: "IX_RecepcionTienda_PedidoReposicionId",
                table: "RecepcionTienda",
                column: "PedidoReposicionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RecepcionTiendaDetalle_ProductoId",
                table: "RecepcionTiendaDetalle",
                column: "ProductoId");

            migrationBuilder.CreateIndex(
                name: "IX_RecepcionTiendaDetalle_RecepcionTiendaId_ProductoId",
                table: "RecepcionTiendaDetalle",
                columns: new[] { "RecepcionTiendaId", "ProductoId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ValidacionModelo_CategoriaProductoId",
                table: "ValidacionModelo",
                column: "CategoriaProductoId");

            migrationBuilder.CreateIndex(
                name: "IX_ValidacionModelo_ModeloDemandaId_CategoriaProductoId_PeriodoDesde_PeriodoHasta",
                table: "ValidacionModelo",
                columns: new[] { "ModeloDemandaId", "CategoriaProductoId", "PeriodoDesde", "PeriodoHasta" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ClasificacionAbc");

            migrationBuilder.DropTable(
                name: "CostoAdquisicionDetalle");

            migrationBuilder.DropTable(
                name: "DepreciacionActivo");

            migrationBuilder.DropTable(
                name: "EmpaquePedido");

            migrationBuilder.DropTable(
                name: "FactStockDiario");

            migrationBuilder.DropTable(
                name: "FactVentaDiaria");

            migrationBuilder.DropTable(
                name: "FeatureDemanda");

            migrationBuilder.DropTable(
                name: "GuiaRemisionDetalle");

            migrationBuilder.DropTable(
                name: "HojaPickingDetalle");

            migrationBuilder.DropTable(
                name: "KardexValorizado");

            migrationBuilder.DropTable(
                name: "MovimientoActivoFijo");

            migrationBuilder.DropTable(
                name: "ObservacionCiclo");

            migrationBuilder.DropTable(
                name: "OrdenReposicionDetalle");

            migrationBuilder.DropTable(
                name: "PedidoReposicionDetalle");

            migrationBuilder.DropTable(
                name: "PoliticaStockDetalle");

            migrationBuilder.DropTable(
                name: "PronosticoDemanda");

            migrationBuilder.DropTable(
                name: "RecepcionTiendaDetalle");

            migrationBuilder.DropTable(
                name: "ValidacionModelo");

            migrationBuilder.DropTable(
                name: "CostoAdquisicion");

            migrationBuilder.DropTable(
                name: "DimFecha");

            migrationBuilder.DropTable(
                name: "HojaPicking");

            migrationBuilder.DropTable(
                name: "ActivoFijo");

            migrationBuilder.DropTable(
                name: "NecesidadReposicion");

            migrationBuilder.DropTable(
                name: "OrdenReposicion");

            migrationBuilder.DropTable(
                name: "RecepcionTienda");

            migrationBuilder.DropTable(
                name: "ClaseActivo");

            migrationBuilder.DropTable(
                name: "PlanReabastecimiento");

            migrationBuilder.DropTable(
                name: "GuiaRemision");

            migrationBuilder.DropTable(
                name: "PoliticaStock");

            migrationBuilder.DropTable(
                name: "PedidoReposicion");

            migrationBuilder.DropTable(
                name: "ModeloDemanda");

            migrationBuilder.DropTable(
                name: "DatasetLogistico");

            migrationBuilder.DropTable(
                name: "CicloPlaneamiento");
        }
    }
}

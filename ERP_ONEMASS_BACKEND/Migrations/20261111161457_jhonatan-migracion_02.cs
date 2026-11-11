using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ERP_ONEMASS_BACKEND.Migrations
{
    /// <inheritdoc />
    public partial class jhonatanmigracion_02 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RecepcionDetalle_Producto_ProductoId",
                table: "RecepcionDetalle");

            migrationBuilder.DropTable(
                name: "Comprobante");

            migrationBuilder.DropTable(
                name: "Discrepancias");

            migrationBuilder.DropIndex(
                name: "IX_RecepcionEvidencia_RecepcionId",
                table: "RecepcionEvidencia");

            migrationBuilder.DropIndex(
                name: "IX_RecepcionDetalle_RecepcionId",
                table: "RecepcionDetalle");

            migrationBuilder.DropIndex(
                name: "IX_InspeccionLote_RecepcionDetalleId",
                table: "InspeccionLote");

            migrationBuilder.DropColumn(
                name: "AlmacenDestino",
                table: "OrdenIngreso");

            migrationBuilder.DropColumn(
                name: "Lote",
                table: "InspeccionLote");

            migrationBuilder.RenameColumn(
                name: "AutorizadoPor",
                table: "OrdenIngreso",
                newName: "AutorizadoPorNombre");

            migrationBuilder.AddColumn<int>(
                name: "CapturadaPorUsuarioId",
                table: "RecepcionEvidencia",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CodigoActividad",
                table: "RecepcionEvidencia",
                type: "nvarchar(12)",
                maxLength: 12,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "CreadoPorUsuarioId",
                table: "RecepcionEvidencia",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Descripcion",
                table: "RecepcionEvidencia",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "DiscrepanciaId",
                table: "RecepcionEvidencia",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaCaptura",
                table: "RecepcionEvidencia",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaCreacion",
                table: "RecepcionEvidencia",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaModificacion",
                table: "RecepcionEvidencia",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Habilitado",
                table: "RecepcionEvidencia",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "HashSha256",
                table: "RecepcionEvidencia",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ModificadoPorUsuarioId",
                table: "RecepcionEvidencia",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NombreArchivo",
                table: "RecepcionEvidencia",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<long>(
                name: "RecepcionDetalleId",
                table: "RecepcionEvidencia",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "RecepcionEvidencia",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.AddColumn<long>(
                name: "TamanoBytes",
                table: "RecepcionEvidencia",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<string>(
                name: "Tipo",
                table: "RecepcionEvidencia",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "TipoContenido",
                table: "RecepcionEvidencia",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UrlArchivo",
                table: "RecepcionEvidencia",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<string>(
                name: "EstadoConteo",
                table: "RecepcionDetalle",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "CreadoPorUsuarioId",
                table: "RecepcionDetalle",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<bool>(
                name: "Habilitado",
                table: "RecepcionDetalle",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AlterColumn<string>(
                name: "EstadoGuia",
                table: "Recepcion",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<string>(
                name: "Estado",
                table: "Recepcion",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<int>(
                name: "CreadoPorUsuarioId",
                table: "Recepcion",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<bool>(
                name: "Habilitado",
                table: "Recepcion",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.DropPrimaryKey(
                name: "PK_OrdenIngreso",
                table: "OrdenIngreso");

            migrationBuilder.AlterColumn<long>(
                name: "Id",
                table: "OrdenIngreso",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int")
                .Annotation("SqlServer:Identity", "1, 1")
                .OldAnnotation("SqlServer:Identity", "1, 1");

            migrationBuilder.AddPrimaryKey(
                name: "PK_OrdenIngreso",
                table: "OrdenIngreso",
                column: "Id");

            migrationBuilder.AddColumn<int>(
                name: "AlmacenId",
                table: "OrdenIngreso",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "AutorizadaPorUsuarioId",
                table: "OrdenIngreso",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CreadoPorUsuarioId",
                table: "OrdenIngreso",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Estado",
                table: "OrdenIngreso",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaAtencion",
                table: "OrdenIngreso",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaAutorizacion",
                table: "OrdenIngreso",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaCreacion",
                table: "OrdenIngreso",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaModificacion",
                table: "OrdenIngreso",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaNotificacion",
                table: "OrdenIngreso",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Habilitado",
                table: "OrdenIngreso",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "ModificadoPorUsuarioId",
                table: "OrdenIngreso",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Observaciones",
                table: "OrdenIngreso",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "OrdenIngreso",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.AddColumn<decimal>(
                name: "TotalAceptado",
                table: "OrdenIngreso",
                type: "decimal(18,3)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AlterColumn<string>(
                name: "Resultado",
                table: "InspeccionLote",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.DropPrimaryKey(
                name: "PK_InspeccionLote",
                table: "InspeccionLote");

            migrationBuilder.AlterColumn<long>(
                name: "Id",
                table: "InspeccionLote",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int")
                .Annotation("SqlServer:Identity", "1, 1")
                .OldAnnotation("SqlServer:Identity", "1, 1");

            migrationBuilder.AddPrimaryKey(
                name: "PK_InspeccionLote",
                table: "InspeccionLote",
                column: "Id");

            migrationBuilder.AddColumn<decimal>(
                name: "CantidadDanada",
                table: "InspeccionLote",
                type: "decimal(18,3)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CantidadLote",
                table: "InspeccionLote",
                type: "decimal(18,3)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "CodigoLote",
                table: "InspeccionLote",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "CreadoPorUsuarioId",
                table: "InspeccionLote",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DiasParaVencer",
                table: "InspeccionLote",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaCreacion",
                table: "InspeccionLote",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<DateOnly>(
                name: "FechaFabricacion",
                table: "InspeccionLote",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaInspeccion",
                table: "InspeccionLote",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaModificacion",
                table: "InspeccionLote",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Habilitado",
                table: "InspeccionLote",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "InspeccionadoPorUsuarioId",
                table: "InspeccionLote",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LoteId",
                table: "InspeccionLote",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ModificadoPorUsuarioId",
                table: "InspeccionLote",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MotivoResultado",
                table: "InspeccionLote",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ObservacionCalidad",
                table: "InspeccionLote",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PrioridadFefo",
                table: "InspeccionLote",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "InspeccionLote",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.AddColumn<decimal>(
                name: "VidaUtilMinimaPct",
                table: "InspeccionLote",
                type: "decimal(5,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "ActividadRecepcion",
                columns: table => new
                {
                    Codigo = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    SubprocesoCodigo = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    SubprocesoNombre = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Modalidad = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Orden = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActividadRecepcion", x => x.Codigo);
                });

            migrationBuilder.CreateTable(
                name: "ControlComprobante",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecepcionId = table.Column<long>(type: "bigint", nullable: false),
                    ComprobanteProveedorId = table.Column<long>(type: "bigint", nullable: false),
                    Secuencia = table.Column<int>(type: "int", nullable: false),
                    RucCoincide = table.Column<bool>(type: "bit", nullable: false),
                    FechaValida = table.Column<bool>(type: "bit", nullable: false),
                    SerieNumeroUnico = table.Column<bool>(type: "bit", nullable: false),
                    CantidadesCoincidenConGuia = table.Column<bool>(type: "bit", nullable: false),
                    CantidadesCoincidenConConteo = table.Column<bool>(type: "bit", nullable: false),
                    ImporteFacturado = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ImporteEsperado = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Diferencia = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ExcedeOC = table.Column<bool>(type: "bit", nullable: false),
                    Resultado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Observacion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RefacturacionSolicitada = table.Column<bool>(type: "bit", nullable: false),
                    FechaSolicitudRefacturacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaValidacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ValidadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ControlComprobante", x => x.Id);
                    table.CheckConstraint("CK_ControlComprobante_Importes", "[ImporteFacturado] >= 0 AND [ImporteEsperado] >= 0");
                    table.CheckConstraint("CK_ControlComprobante_Observacion", "[Resultado] IN ('Pendiente', 'Conforme') OR [Observacion] IS NOT NULL");
                    table.CheckConstraint("CK_ControlComprobante_Refacturacion", "[RefacturacionSolicitada] = 0 OR [FechaSolicitudRefacturacion] IS NOT NULL");
                    table.CheckConstraint("CK_ControlComprobante_Secuencia", "[Secuencia] > 0");
                    table.ForeignKey(
                        name: "FK_ControlComprobante_ComprobantesProveedor_ComprobanteProveedorId",
                        column: x => x.ComprobanteProveedorId,
                        principalTable: "ComprobantesProveedor",
                        principalColumn: "ComprobanteProveedorId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ControlComprobante_Recepcion_RecepcionId",
                        column: x => x.RecepcionId,
                        principalTable: "Recepcion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ControlComprobante_Usuario_ValidadoPorUsuarioId",
                        column: x => x.ValidadoPorUsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Discrepancia",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecepcionId = table.Column<long>(type: "bigint", nullable: false),
                    RecepcionDetalleId = table.Column<long>(type: "bigint", nullable: true),
                    InspeccionLoteId = table.Column<long>(type: "bigint", nullable: true),
                    ProductoId = table.Column<int>(type: "int", nullable: true),
                    Etapa = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Origen = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Cantidad = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    Detalle = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Accion = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    FechaResolucion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ResueltaPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    ComentarioResolucion = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Discrepancia", x => x.Id);
                    table.CheckConstraint("CK_Discrepancia_Cantidad", "[Cantidad] >= 0");
                    table.CheckConstraint("CK_Discrepancia_Resolucion", "[Estado] NOT IN ('Resuelta', 'Cerrada') OR [FechaResolucion] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_Discrepancia_InspeccionLote_InspeccionLoteId",
                        column: x => x.InspeccionLoteId,
                        principalTable: "InspeccionLote",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Discrepancia_Producto_ProductoId",
                        column: x => x.ProductoId,
                        principalTable: "Producto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Discrepancia_RecepcionDetalle_RecepcionDetalleId",
                        column: x => x.RecepcionDetalleId,
                        principalTable: "RecepcionDetalle",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Discrepancia_Recepcion_RecepcionId",
                        column: x => x.RecepcionId,
                        principalTable: "Recepcion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Discrepancia_Usuario_ResueltaPorUsuarioId",
                        column: x => x.ResueltaPorUsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrdenIngresoDetalle",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrdenIngresoId = table.Column<long>(type: "bigint", nullable: false),
                    NumeroLinea = table.Column<int>(type: "int", nullable: false),
                    RecepcionDetalleId = table.Column<long>(type: "bigint", nullable: false),
                    ProductoId = table.Column<int>(type: "int", nullable: false),
                    LoteId = table.Column<int>(type: "int", nullable: true),
                    CodigoLote = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    FechaVencimiento = table.Column<DateOnly>(type: "date", nullable: false),
                    PrioridadFefo = table.Column<int>(type: "int", nullable: true),
                    CantidadAceptada = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    CostoUnitario = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    Observacion = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrdenIngresoDetalle", x => x.Id);
                    table.CheckConstraint("CK_OrdenIngresoDetalle_Cantidad", "[CantidadAceptada] > 0");
                    table.CheckConstraint("CK_OrdenIngresoDetalle_Costo", "[CostoUnitario] >= 0");
                    table.CheckConstraint("CK_OrdenIngresoDetalle_Linea", "[NumeroLinea] > 0");
                    table.ForeignKey(
                        name: "FK_OrdenIngresoDetalle_Lote_LoteId",
                        column: x => x.LoteId,
                        principalTable: "Lote",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrdenIngresoDetalle_OrdenIngreso_OrdenIngresoId",
                        column: x => x.OrdenIngresoId,
                        principalTable: "OrdenIngreso",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrdenIngresoDetalle_Producto_ProductoId",
                        column: x => x.ProductoId,
                        principalTable: "Producto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrdenIngresoDetalle_RecepcionDetalle_RecepcionDetalleId",
                        column: x => x.RecepcionDetalleId,
                        principalTable: "RecepcionDetalle",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BitacoraRecepcion",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecepcionId = table.Column<long>(type: "bigint", nullable: false),
                    ActividadCodigo = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: false),
                    FechaRegistro = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UsuarioId = table.Column<int>(type: "int", nullable: true),
                    Resultado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Detalle = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    DuracionSegundos = table.Column<int>(type: "int", nullable: true),
                    ReferenciaTipo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ReferenciaId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BitacoraRecepcion", x => x.Id);
                    table.CheckConstraint("CK_BitacoraRecepcion_Duracion", "[DuracionSegundos] IS NULL OR [DuracionSegundos] >= 0");
                    table.ForeignKey(
                        name: "FK_BitacoraRecepcion_ActividadRecepcion_ActividadCodigo",
                        column: x => x.ActividadCodigo,
                        principalTable: "ActividadRecepcion",
                        principalColumn: "Codigo",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BitacoraRecepcion_Recepcion_RecepcionId",
                        column: x => x.RecepcionId,
                        principalTable: "Recepcion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BitacoraRecepcion_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "ActividadRecepcion",
                columns: new[] { "Codigo", "Modalidad", "Nombre", "Orden", "SubprocesoCodigo", "SubprocesoNombre" },
                values: new object[,]
                {
                    { "PO.02.01.01", "Manual", "Recibir transporte", 1, "PO.02.01", "Recepción y validación documental" },
                    { "PO.02.01.02", "Automatica", "Verificar guía", 2, "PO.02.01", "Recepción y validación documental" },
                    { "PO.02.01.03", "Automatica", "Cotejar documentos", 3, "PO.02.01", "Recepción y validación documental" },
                    { "PO.02.02.01", "Manual", "Descargar mercadería", 4, "PO.02.02", "Conteo y verificación física" },
                    { "PO.02.02.02", "Semiautomatica", "Contar unidades", 5, "PO.02.02", "Conteo y verificación física" },
                    { "PO.02.02.03", "Automatica", "Contrastar conteo", 6, "PO.02.02", "Conteo y verificación física" },
                    { "PO.02.03.01", "Semiautomatica", "Inspeccionar calidad", 7, "PO.02.03", "Inspección de calidad y vencimiento" },
                    { "PO.02.03.02", "Semiautomatica", "Verificar vencimiento", 8, "PO.02.03", "Inspección de calidad y vencimiento" },
                    { "PO.02.03.03", "Automatica", "Clasificar lote", 9, "PO.02.03", "Inspección de calidad y vencimiento" },
                    { "PO.02.04.01", "Semiautomatica", "Recibir comprobante", 10, "PO.02.04", "Validación del comprobante de pago" },
                    { "PO.02.04.02", "Automatica", "Cotejar comprobante", 11, "PO.02.04", "Validación del comprobante de pago" },
                    { "PO.02.04.03", "Automatica", "Verificar facturación", 12, "PO.02.04", "Validación del comprobante de pago" },
                    { "PO.02.05.01", "Semiautomatica", "Registrar discrepancias", 13, "PO.02.05", "Registro y cierre de recepción" },
                    { "PO.02.05.02", "Semiautomatica", "Emitir orden de ingreso", 14, "PO.02.05", "Registro y cierre de recepción" },
                    { "PO.02.05.03", "Automatica", "Notificar recepción", 15, "PO.02.05", "Registro y cierre de recepción" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_RecepcionEvidencia_CapturadaPorUsuarioId",
                table: "RecepcionEvidencia",
                column: "CapturadaPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_RecepcionEvidencia_DiscrepanciaId",
                table: "RecepcionEvidencia",
                column: "DiscrepanciaId");

            migrationBuilder.CreateIndex(
                name: "IX_RecepcionEvidencia_RecepcionDetalleId",
                table: "RecepcionEvidencia",
                column: "RecepcionDetalleId");

            migrationBuilder.CreateIndex(
                name: "IX_RecepcionEvidencia_RecepcionId_CodigoActividad",
                table: "RecepcionEvidencia",
                columns: new[] { "RecepcionId", "CodigoActividad" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_RecepcionEvidencia_Tamano",
                table: "RecepcionEvidencia",
                sql: "[TamanoBytes] >= 0");

            migrationBuilder.CreateIndex(
                name: "IX_RecepcionDetalle_RecepcionId_NumeroLinea",
                table: "RecepcionDetalle",
                columns: new[] { "RecepcionId", "NumeroLinea" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_RecepcionDetalle_Cantidades",
                table: "RecepcionDetalle",
                sql: "[CantidadOC] >= 0 AND [CantidadGuia] >= 0 AND ([CantidadContada] IS NULL OR [CantidadContada] >= 0) AND ([CantidadAceptada] IS NULL OR [CantidadAceptada] >= 0) AND ([CantidadRechazada] IS NULL OR [CantidadRechazada] >= 0) AND [PrecioUnitarioOC] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_RecepcionDetalle_Linea",
                table: "RecepcionDetalle",
                sql: "[NumeroLinea] > 0");

            migrationBuilder.CreateIndex(
                name: "IX_Recepcion_AlmacenId",
                table: "Recepcion",
                column: "AlmacenId");

            migrationBuilder.CreateIndex(
                name: "IX_Recepcion_CerradaPorUsuarioId",
                table: "Recepcion",
                column: "CerradaPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Recepcion_Estado_FechaLlegada",
                table: "Recepcion",
                columns: new[] { "Estado", "FechaLlegada" });

            migrationBuilder.CreateIndex(
                name: "IX_Recepcion_ProveedorId_SerieGuia_NumeroGuia",
                table: "Recepcion",
                columns: new[] { "ProveedorId", "SerieGuia", "NumeroGuia" },
                unique: true,
                filter: "[EstadoGuia] = 'Valida'");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Recepcion_Bultos",
                table: "Recepcion",
                sql: "[Bultos] IS NULL OR [Bultos] > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Recepcion_Cierre",
                table: "Recepcion",
                sql: "[Estado] IN ('EnProceso', 'Anulada') OR [FechaCierre] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Recepcion_Descarga",
                table: "Recepcion",
                sql: "[InicioDescarga] IS NULL OR [FinDescarga] IS NULL OR [FinDescarga] > [InicioDescarga]");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Recepcion_Temperatura",
                table: "Recepcion",
                sql: "[Temperatura] IS NULL OR ([Temperatura] >= -40 AND [Temperatura] <= 60)");

            migrationBuilder.CreateIndex(
                name: "IX_OrdenIngreso_AlmacenId_Estado",
                table: "OrdenIngreso",
                columns: new[] { "AlmacenId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_OrdenIngreso_AutorizadaPorUsuarioId",
                table: "OrdenIngreso",
                column: "AutorizadaPorUsuarioId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_OrdenIngreso_Total",
                table: "OrdenIngreso",
                sql: "[TotalAceptado] >= 0");

            migrationBuilder.CreateIndex(
                name: "IX_InspeccionLote_FechaVencimiento",
                table: "InspeccionLote",
                column: "FechaVencimiento");

            migrationBuilder.CreateIndex(
                name: "IX_InspeccionLote_InspeccionadoPorUsuarioId",
                table: "InspeccionLote",
                column: "InspeccionadoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_InspeccionLote_LoteId",
                table: "InspeccionLote",
                column: "LoteId");

            migrationBuilder.CreateIndex(
                name: "IX_InspeccionLote_RecepcionDetalleId_CodigoLote",
                table: "InspeccionLote",
                columns: new[] { "RecepcionDetalleId", "CodigoLote" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_InspeccionLote_Cantidades",
                table: "InspeccionLote",
                sql: "[CantidadLote] > 0 AND [CantidadDanada] >= 0 AND [CantidadDanada] <= [CantidadLote]");

            migrationBuilder.AddCheckConstraint(
                name: "CK_InspeccionLote_Fechas",
                table: "InspeccionLote",
                sql: "[FechaFabricacion] IS NULL OR [FechaVencimiento] >= [FechaFabricacion]");

            migrationBuilder.AddCheckConstraint(
                name: "CK_InspeccionLote_VidaUtil",
                table: "InspeccionLote",
                sql: "[VidaUtilPct] IS NULL OR ([VidaUtilPct] >= 0 AND [VidaUtilPct] <= 100)");

            migrationBuilder.CreateIndex(
                name: "IX_ActividadRecepcion_Orden",
                table: "ActividadRecepcion",
                column: "Orden",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BitacoraRecepcion_ActividadCodigo",
                table: "BitacoraRecepcion",
                column: "ActividadCodigo");

            migrationBuilder.CreateIndex(
                name: "IX_BitacoraRecepcion_RecepcionId_FechaRegistro",
                table: "BitacoraRecepcion",
                columns: new[] { "RecepcionId", "FechaRegistro" });

            migrationBuilder.CreateIndex(
                name: "IX_BitacoraRecepcion_UsuarioId",
                table: "BitacoraRecepcion",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_ControlComprobante_ComprobanteProveedorId",
                table: "ControlComprobante",
                column: "ComprobanteProveedorId");

            migrationBuilder.CreateIndex(
                name: "IX_ControlComprobante_RecepcionId_Secuencia",
                table: "ControlComprobante",
                columns: new[] { "RecepcionId", "Secuencia" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ControlComprobante_ValidadoPorUsuarioId",
                table: "ControlComprobante",
                column: "ValidadoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Discrepancia_InspeccionLoteId",
                table: "Discrepancia",
                column: "InspeccionLoteId");

            migrationBuilder.CreateIndex(
                name: "IX_Discrepancia_ProductoId",
                table: "Discrepancia",
                column: "ProductoId");

            migrationBuilder.CreateIndex(
                name: "IX_Discrepancia_RecepcionDetalleId",
                table: "Discrepancia",
                column: "RecepcionDetalleId");

            migrationBuilder.CreateIndex(
                name: "IX_Discrepancia_RecepcionId_Estado",
                table: "Discrepancia",
                columns: new[] { "RecepcionId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_Discrepancia_ResueltaPorUsuarioId",
                table: "Discrepancia",
                column: "ResueltaPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_OrdenIngresoDetalle_LoteId",
                table: "OrdenIngresoDetalle",
                column: "LoteId");

            migrationBuilder.CreateIndex(
                name: "IX_OrdenIngresoDetalle_OrdenIngresoId_NumeroLinea",
                table: "OrdenIngresoDetalle",
                columns: new[] { "OrdenIngresoId", "NumeroLinea" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrdenIngresoDetalle_ProductoId",
                table: "OrdenIngresoDetalle",
                column: "ProductoId");

            migrationBuilder.CreateIndex(
                name: "IX_OrdenIngresoDetalle_RecepcionDetalleId",
                table: "OrdenIngresoDetalle",
                column: "RecepcionDetalleId");

            migrationBuilder.AddForeignKey(
                name: "FK_InspeccionLote_Lote_LoteId",
                table: "InspeccionLote",
                column: "LoteId",
                principalTable: "Lote",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_InspeccionLote_Usuario_InspeccionadoPorUsuarioId",
                table: "InspeccionLote",
                column: "InspeccionadoPorUsuarioId",
                principalTable: "Usuario",
                principalColumn: "UsuarioId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_OrdenIngreso_Almacen_AlmacenId",
                table: "OrdenIngreso",
                column: "AlmacenId",
                principalTable: "Almacen",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_OrdenIngreso_Usuario_AutorizadaPorUsuarioId",
                table: "OrdenIngreso",
                column: "AutorizadaPorUsuarioId",
                principalTable: "Usuario",
                principalColumn: "UsuarioId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Recepcion_Almacen_AlmacenId",
                table: "Recepcion",
                column: "AlmacenId",
                principalTable: "Almacen",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Recepcion_Proveedor_ProveedorId",
                table: "Recepcion",
                column: "ProveedorId",
                principalTable: "Proveedor",
                principalColumn: "ProveedorId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Recepcion_Usuario_CerradaPorUsuarioId",
                table: "Recepcion",
                column: "CerradaPorUsuarioId",
                principalTable: "Usuario",
                principalColumn: "UsuarioId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RecepcionDetalle_Producto_ProductoId",
                table: "RecepcionDetalle",
                column: "ProductoId",
                principalTable: "Producto",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RecepcionEvidencia_Discrepancia_DiscrepanciaId",
                table: "RecepcionEvidencia",
                column: "DiscrepanciaId",
                principalTable: "Discrepancia",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RecepcionEvidencia_RecepcionDetalle_RecepcionDetalleId",
                table: "RecepcionEvidencia",
                column: "RecepcionDetalleId",
                principalTable: "RecepcionDetalle",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RecepcionEvidencia_Usuario_CapturadaPorUsuarioId",
                table: "RecepcionEvidencia",
                column: "CapturadaPorUsuarioId",
                principalTable: "Usuario",
                principalColumn: "UsuarioId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_InspeccionLote_Lote_LoteId",
                table: "InspeccionLote");

            migrationBuilder.DropForeignKey(
                name: "FK_InspeccionLote_Usuario_InspeccionadoPorUsuarioId",
                table: "InspeccionLote");

            migrationBuilder.DropForeignKey(
                name: "FK_OrdenIngreso_Almacen_AlmacenId",
                table: "OrdenIngreso");

            migrationBuilder.DropForeignKey(
                name: "FK_OrdenIngreso_Usuario_AutorizadaPorUsuarioId",
                table: "OrdenIngreso");

            migrationBuilder.DropForeignKey(
                name: "FK_Recepcion_Almacen_AlmacenId",
                table: "Recepcion");

            migrationBuilder.DropForeignKey(
                name: "FK_Recepcion_Proveedor_ProveedorId",
                table: "Recepcion");

            migrationBuilder.DropForeignKey(
                name: "FK_Recepcion_Usuario_CerradaPorUsuarioId",
                table: "Recepcion");

            migrationBuilder.DropForeignKey(
                name: "FK_RecepcionDetalle_Producto_ProductoId",
                table: "RecepcionDetalle");

            migrationBuilder.DropForeignKey(
                name: "FK_RecepcionEvidencia_Discrepancia_DiscrepanciaId",
                table: "RecepcionEvidencia");

            migrationBuilder.DropForeignKey(
                name: "FK_RecepcionEvidencia_RecepcionDetalle_RecepcionDetalleId",
                table: "RecepcionEvidencia");

            migrationBuilder.DropForeignKey(
                name: "FK_RecepcionEvidencia_Usuario_CapturadaPorUsuarioId",
                table: "RecepcionEvidencia");

            migrationBuilder.DropTable(
                name: "BitacoraRecepcion");

            migrationBuilder.DropTable(
                name: "ControlComprobante");

            migrationBuilder.DropTable(
                name: "Discrepancia");

            migrationBuilder.DropTable(
                name: "OrdenIngresoDetalle");

            migrationBuilder.DropTable(
                name: "ActividadRecepcion");

            migrationBuilder.DropIndex(
                name: "IX_RecepcionEvidencia_CapturadaPorUsuarioId",
                table: "RecepcionEvidencia");

            migrationBuilder.DropIndex(
                name: "IX_RecepcionEvidencia_DiscrepanciaId",
                table: "RecepcionEvidencia");

            migrationBuilder.DropIndex(
                name: "IX_RecepcionEvidencia_RecepcionDetalleId",
                table: "RecepcionEvidencia");

            migrationBuilder.DropIndex(
                name: "IX_RecepcionEvidencia_RecepcionId_CodigoActividad",
                table: "RecepcionEvidencia");

            migrationBuilder.DropCheckConstraint(
                name: "CK_RecepcionEvidencia_Tamano",
                table: "RecepcionEvidencia");

            migrationBuilder.DropIndex(
                name: "IX_RecepcionDetalle_RecepcionId_NumeroLinea",
                table: "RecepcionDetalle");

            migrationBuilder.DropCheckConstraint(
                name: "CK_RecepcionDetalle_Cantidades",
                table: "RecepcionDetalle");

            migrationBuilder.DropCheckConstraint(
                name: "CK_RecepcionDetalle_Linea",
                table: "RecepcionDetalle");

            migrationBuilder.DropIndex(
                name: "IX_Recepcion_AlmacenId",
                table: "Recepcion");

            migrationBuilder.DropIndex(
                name: "IX_Recepcion_CerradaPorUsuarioId",
                table: "Recepcion");

            migrationBuilder.DropIndex(
                name: "IX_Recepcion_Estado_FechaLlegada",
                table: "Recepcion");

            migrationBuilder.DropIndex(
                name: "IX_Recepcion_ProveedorId_SerieGuia_NumeroGuia",
                table: "Recepcion");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Recepcion_Bultos",
                table: "Recepcion");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Recepcion_Cierre",
                table: "Recepcion");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Recepcion_Descarga",
                table: "Recepcion");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Recepcion_Temperatura",
                table: "Recepcion");

            migrationBuilder.DropIndex(
                name: "IX_OrdenIngreso_AlmacenId_Estado",
                table: "OrdenIngreso");

            migrationBuilder.DropIndex(
                name: "IX_OrdenIngreso_AutorizadaPorUsuarioId",
                table: "OrdenIngreso");

            migrationBuilder.DropCheckConstraint(
                name: "CK_OrdenIngreso_Total",
                table: "OrdenIngreso");

            migrationBuilder.DropIndex(
                name: "IX_InspeccionLote_FechaVencimiento",
                table: "InspeccionLote");

            migrationBuilder.DropIndex(
                name: "IX_InspeccionLote_InspeccionadoPorUsuarioId",
                table: "InspeccionLote");

            migrationBuilder.DropIndex(
                name: "IX_InspeccionLote_LoteId",
                table: "InspeccionLote");

            migrationBuilder.DropIndex(
                name: "IX_InspeccionLote_RecepcionDetalleId_CodigoLote",
                table: "InspeccionLote");

            migrationBuilder.DropCheckConstraint(
                name: "CK_InspeccionLote_Cantidades",
                table: "InspeccionLote");

            migrationBuilder.DropCheckConstraint(
                name: "CK_InspeccionLote_Fechas",
                table: "InspeccionLote");

            migrationBuilder.DropCheckConstraint(
                name: "CK_InspeccionLote_VidaUtil",
                table: "InspeccionLote");

            migrationBuilder.DropColumn(
                name: "CapturadaPorUsuarioId",
                table: "RecepcionEvidencia");

            migrationBuilder.DropColumn(
                name: "CodigoActividad",
                table: "RecepcionEvidencia");

            migrationBuilder.DropColumn(
                name: "CreadoPorUsuarioId",
                table: "RecepcionEvidencia");

            migrationBuilder.DropColumn(
                name: "Descripcion",
                table: "RecepcionEvidencia");

            migrationBuilder.DropColumn(
                name: "DiscrepanciaId",
                table: "RecepcionEvidencia");

            migrationBuilder.DropColumn(
                name: "FechaCaptura",
                table: "RecepcionEvidencia");

            migrationBuilder.DropColumn(
                name: "FechaCreacion",
                table: "RecepcionEvidencia");

            migrationBuilder.DropColumn(
                name: "FechaModificacion",
                table: "RecepcionEvidencia");

            migrationBuilder.DropColumn(
                name: "Habilitado",
                table: "RecepcionEvidencia");

            migrationBuilder.DropColumn(
                name: "HashSha256",
                table: "RecepcionEvidencia");

            migrationBuilder.DropColumn(
                name: "ModificadoPorUsuarioId",
                table: "RecepcionEvidencia");

            migrationBuilder.DropColumn(
                name: "NombreArchivo",
                table: "RecepcionEvidencia");

            migrationBuilder.DropColumn(
                name: "RecepcionDetalleId",
                table: "RecepcionEvidencia");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "RecepcionEvidencia");

            migrationBuilder.DropColumn(
                name: "TamanoBytes",
                table: "RecepcionEvidencia");

            migrationBuilder.DropColumn(
                name: "Tipo",
                table: "RecepcionEvidencia");

            migrationBuilder.DropColumn(
                name: "TipoContenido",
                table: "RecepcionEvidencia");

            migrationBuilder.DropColumn(
                name: "UrlArchivo",
                table: "RecepcionEvidencia");

            migrationBuilder.DropColumn(
                name: "Habilitado",
                table: "RecepcionDetalle");

            migrationBuilder.DropColumn(
                name: "Habilitado",
                table: "Recepcion");

            migrationBuilder.DropColumn(
                name: "AlmacenId",
                table: "OrdenIngreso");

            migrationBuilder.DropColumn(
                name: "AutorizadaPorUsuarioId",
                table: "OrdenIngreso");

            migrationBuilder.DropColumn(
                name: "CreadoPorUsuarioId",
                table: "OrdenIngreso");

            migrationBuilder.DropColumn(
                name: "Estado",
                table: "OrdenIngreso");

            migrationBuilder.DropColumn(
                name: "FechaAtencion",
                table: "OrdenIngreso");

            migrationBuilder.DropColumn(
                name: "FechaAutorizacion",
                table: "OrdenIngreso");

            migrationBuilder.DropColumn(
                name: "FechaCreacion",
                table: "OrdenIngreso");

            migrationBuilder.DropColumn(
                name: "FechaModificacion",
                table: "OrdenIngreso");

            migrationBuilder.DropColumn(
                name: "FechaNotificacion",
                table: "OrdenIngreso");

            migrationBuilder.DropColumn(
                name: "Habilitado",
                table: "OrdenIngreso");

            migrationBuilder.DropColumn(
                name: "ModificadoPorUsuarioId",
                table: "OrdenIngreso");

            migrationBuilder.DropColumn(
                name: "Observaciones",
                table: "OrdenIngreso");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "OrdenIngreso");

            migrationBuilder.DropColumn(
                name: "TotalAceptado",
                table: "OrdenIngreso");

            migrationBuilder.DropColumn(
                name: "CantidadDanada",
                table: "InspeccionLote");

            migrationBuilder.DropColumn(
                name: "CantidadLote",
                table: "InspeccionLote");

            migrationBuilder.DropColumn(
                name: "CodigoLote",
                table: "InspeccionLote");

            migrationBuilder.DropColumn(
                name: "CreadoPorUsuarioId",
                table: "InspeccionLote");

            migrationBuilder.DropColumn(
                name: "DiasParaVencer",
                table: "InspeccionLote");

            migrationBuilder.DropColumn(
                name: "FechaCreacion",
                table: "InspeccionLote");

            migrationBuilder.DropColumn(
                name: "FechaFabricacion",
                table: "InspeccionLote");

            migrationBuilder.DropColumn(
                name: "FechaInspeccion",
                table: "InspeccionLote");

            migrationBuilder.DropColumn(
                name: "FechaModificacion",
                table: "InspeccionLote");

            migrationBuilder.DropColumn(
                name: "Habilitado",
                table: "InspeccionLote");

            migrationBuilder.DropColumn(
                name: "InspeccionadoPorUsuarioId",
                table: "InspeccionLote");

            migrationBuilder.DropColumn(
                name: "LoteId",
                table: "InspeccionLote");

            migrationBuilder.DropColumn(
                name: "ModificadoPorUsuarioId",
                table: "InspeccionLote");

            migrationBuilder.DropColumn(
                name: "MotivoResultado",
                table: "InspeccionLote");

            migrationBuilder.DropColumn(
                name: "ObservacionCalidad",
                table: "InspeccionLote");

            migrationBuilder.DropColumn(
                name: "PrioridadFefo",
                table: "InspeccionLote");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "InspeccionLote");

            migrationBuilder.DropColumn(
                name: "VidaUtilMinimaPct",
                table: "InspeccionLote");

            migrationBuilder.RenameColumn(
                name: "AutorizadoPorNombre",
                table: "OrdenIngreso",
                newName: "AutorizadoPor");

            migrationBuilder.AlterColumn<int>(
                name: "EstadoConteo",
                table: "RecepcionDetalle",
                type: "int",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);

            migrationBuilder.AlterColumn<int>(
                name: "CreadoPorUsuarioId",
                table: "RecepcionDetalle",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "EstadoGuia",
                table: "Recepcion",
                type: "int",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);

            migrationBuilder.AlterColumn<int>(
                name: "Estado",
                table: "Recepcion",
                type: "int",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);

            migrationBuilder.AlterColumn<int>(
                name: "CreadoPorUsuarioId",
                table: "Recepcion",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.DropPrimaryKey(
                name: "PK_OrdenIngreso",
                table: "OrdenIngreso");

            migrationBuilder.AlterColumn<int>(
                name: "Id",
                table: "OrdenIngreso",
                type: "int",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint")
                .Annotation("SqlServer:Identity", "1, 1")
                .OldAnnotation("SqlServer:Identity", "1, 1");

            migrationBuilder.AddPrimaryKey(
                name: "PK_OrdenIngreso",
                table: "OrdenIngreso",
                column: "Id");

            migrationBuilder.AddColumn<string>(
                name: "AlmacenDestino",
                table: "OrdenIngreso",
                type: "nvarchar(60)",
                maxLength: 60,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<int>(
                name: "Resultado",
                table: "InspeccionLote",
                type: "int",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);

            migrationBuilder.DropPrimaryKey(
                name: "PK_InspeccionLote",
                table: "InspeccionLote");

            migrationBuilder.AlterColumn<int>(
                name: "Id",
                table: "InspeccionLote",
                type: "int",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint")
                .Annotation("SqlServer:Identity", "1, 1")
                .OldAnnotation("SqlServer:Identity", "1, 1");

            migrationBuilder.AddPrimaryKey(
                name: "PK_InspeccionLote",
                table: "InspeccionLote",
                column: "Id");

            migrationBuilder.AddColumn<string>(
                name: "Lote",
                table: "InspeccionLote",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "Comprobante",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecepcionId = table.Column<long>(type: "bigint", nullable: false),
                    FechaEmision = table.Column<DateOnly>(type: "date", nullable: false),
                    Importe = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    RefacturacionSolicitada = table.Column<bool>(type: "bit", nullable: false),
                    Resultado = table.Column<int>(type: "int", nullable: false),
                    RucProveedor = table.Column<string>(type: "nvarchar(11)", maxLength: 11, nullable: false),
                    SerieNumero = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Comprobante", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Comprobante_Recepcion_RecepcionId",
                        column: x => x.RecepcionId,
                        principalTable: "Recepcion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Discrepancias",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductoId = table.Column<int>(type: "int", nullable: true),
                    RecepcionId = table.Column<long>(type: "bigint", nullable: false),
                    Cantidad = table.Column<int>(type: "int", nullable: false),
                    Detalle = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Etapa = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Tipo = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Discrepancias", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Discrepancias_Producto_ProductoId",
                        column: x => x.ProductoId,
                        principalTable: "Producto",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Discrepancias_Recepcion_RecepcionId",
                        column: x => x.RecepcionId,
                        principalTable: "Recepcion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RecepcionEvidencia_RecepcionId",
                table: "RecepcionEvidencia",
                column: "RecepcionId");

            migrationBuilder.CreateIndex(
                name: "IX_RecepcionDetalle_RecepcionId",
                table: "RecepcionDetalle",
                column: "RecepcionId");

            migrationBuilder.CreateIndex(
                name: "IX_InspeccionLote_RecepcionDetalleId",
                table: "InspeccionLote",
                column: "RecepcionDetalleId");

            migrationBuilder.CreateIndex(
                name: "IX_Comprobante_RecepcionId",
                table: "Comprobante",
                column: "RecepcionId");

            migrationBuilder.CreateIndex(
                name: "IX_Discrepancias_ProductoId",
                table: "Discrepancias",
                column: "ProductoId");

            migrationBuilder.CreateIndex(
                name: "IX_Discrepancias_RecepcionId",
                table: "Discrepancias",
                column: "RecepcionId");

            migrationBuilder.AddForeignKey(
                name: "FK_RecepcionDetalle_Producto_ProductoId",
                table: "RecepcionDetalle",
                column: "ProductoId",
                principalTable: "Producto",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP_ONEMASS_BACKEND.Migrations
{
    /// <inheritdoc />
    public partial class CrearTablasFaltantesRecepcion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // La OC base debe existir antes de crear su detalle y las FK de Recepción.
            // CompletarModeloOrdenCompra agrega posteriormente el resto de columnas.
            migrationBuilder.CreateTable(
                name: "OrdenCompra",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Numero = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrdenCompra", x => x.Id);
                });

            // Estas tablas figuraban en el snapshot de esta migración, pero nunca
            // se creaban en Up(). Las migraciones posteriores las modifican.
            migrationBuilder.CreateTable(
                name: "Recepcion",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AlmacenId = table.Column<int>(type: "int", nullable: true),
                    Bultos = table.Column<int>(type: "int", nullable: true),
                    CerradaPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    ConductorDocumento = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
                    ConductorNombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: false),
                    Estado = table.Column<int>(type: "int", nullable: false),
                    EstadoGuia = table.Column<int>(type: "int", nullable: false),
                    FechaCierre = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaEmisionGuia = table.Column<DateOnly>(type: "date", nullable: false),
                    FechaLlegada = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaVerificacionGuia = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FinDescarga = table.Column<DateTime>(type: "datetime2", nullable: true),
                    InicioDescarga = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Muelle = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Numero = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    NumeroGuia = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Observaciones = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    OrdenCompraId = table.Column<long>(type: "bigint", nullable: false),
                    Placa = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
                    ProveedorId = table.Column<int>(type: "int", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    RucTransportista = table.Column<string>(type: "nvarchar(11)", maxLength: 11, nullable: false),
                    SerieGuia = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: false),
                    Temperatura = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    Transportista = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Recepcion", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Recepcion_OrdenCompra_OrdenCompraId",
                        column: x => x.OrdenCompraId,
                        principalTable: "OrdenCompra",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Recepcion_OrdenCompraId",
                table: "Recepcion",
                column: "OrdenCompraId");

            // 1. Detalles de las órdenes de compra
            migrationBuilder.CreateTable(
                name: "OrdenCompraDetalle",
                columns: table => new
                {
                    Id = table.Column<long>(
                        type: "bigint",
                        nullable: false)
                        .Annotation(
                            "SqlServer:Identity",
                            "1, 1"),

                    OrdenCompraId = table.Column<long>(
                        type: "bigint",
                        nullable: false),

                    ProductoId = table.Column<int>(
                        type: "int",
                        nullable: false),

                    CantidadOrdenada = table.Column<int>(
                        type: "int",
                        nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey(
                        name: "PK_OrdenCompraDetalle",
                        columns: x => x.Id);

                    table.ForeignKey(
                        name:
                            "FK_OrdenCompraDetalle_OrdenCompra_OrdenCompraId",
                        column: x => x.OrdenCompraId,
                        principalTable: "OrdenCompra",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);

                    table.ForeignKey(
                        name:
                            "FK_OrdenCompraDetalle_Producto_ProductoId",
                        column: x => x.ProductoId,
                        principalTable: "Producto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RecepcionDetalle",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CantidadAceptada = table.Column<decimal>(type: "decimal(18,3)", nullable: true),
                    CantidadContada = table.Column<decimal>(type: "decimal(18,3)", nullable: true),
                    CantidadGuia = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    CantidadOC = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    CantidadRechazada = table.Column<decimal>(type: "decimal(18,3)", nullable: true),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: false),
                    EstadoConteo = table.Column<int>(type: "int", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    NumeroLinea = table.Column<int>(type: "int", nullable: false),
                    Observacion = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    OrdenCompraDetalleId = table.Column<long>(type: "bigint", nullable: false),
                    PrecioUnitarioOC = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    ProductoId = table.Column<int>(type: "int", nullable: false),
                    RecepcionId = table.Column<long>(type: "bigint", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecepcionDetalle", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RecepcionDetalle_Producto_ProductoId",
                        column: x => x.ProductoId,
                        principalTable: "Producto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_RecepcionDetalle_Recepcion_RecepcionId",
                        column: x => x.RecepcionId,
                        principalTable: "Recepcion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RecepcionDetalle_ProductoId",
                table: "RecepcionDetalle",
                column: "ProductoId");

            migrationBuilder.CreateIndex(
                name: "IX_RecepcionDetalle_RecepcionId",
                table: "RecepcionDetalle",
                column: "RecepcionId");

            migrationBuilder.CreateTable(
                name: "OrdenIngreso",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AlmacenDestino = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    AutorizadoPor = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Numero = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    RecepcionId = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrdenIngreso", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrdenIngreso_Recepcion_RecepcionId",
                        column: x => x.RecepcionId,
                        principalTable: "Recepcion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OrdenIngreso_Numero",
                table: "OrdenIngreso",
                column: "Numero",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrdenIngreso_RecepcionId",
                table: "OrdenIngreso",
                column: "RecepcionId",
                unique: true);

            // 2. Evidencias asociadas a la recepción
            migrationBuilder.CreateTable(
                name: "RecepcionEvidencia",
                columns: table => new
                {
                    Id = table.Column<long>(
                        type: "bigint",
                        nullable: false)
                        .Annotation(
                            "SqlServer:Identity",
                            "1, 1"),

                    RecepcionId = table.Column<long>(
                        type: "bigint",
                        nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey(
                        name: "PK_RecepcionEvidencia",
                        columns: x => x.Id);

                    table.ForeignKey(
                        name:
                            "FK_RecepcionEvidencia_Recepcion_RecepcionId",
                        column: x => x.RecepcionId,
                        principalTable: "Recepcion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            // 3. Inspecciones realizadas a los lotes recibidos
            migrationBuilder.CreateTable(
                name: "InspeccionLote",
                columns: table => new
                {
                    Id = table.Column<int>(
                        type: "int",
                        nullable: false)
                        .Annotation(
                            "SqlServer:Identity",
                            "1, 1"),

                    RecepcionDetalleId = table.Column<long>(
                        type: "bigint",
                        nullable: false),

                    Lote = table.Column<string>(
                        type: "nvarchar(30)",
                        maxLength: 30,
                        nullable: false),

                    FechaVencimiento = table.Column<DateOnly>(
                        type: "date",
                        nullable: false),

                    VidaUtilPct = table.Column<decimal>(
                        type: "decimal(5,2)",
                        precision: 5,
                        scale: 2,
                        nullable: true),

                    EmpaqueIntegro = table.Column<bool>(
                        type: "bit",
                        nullable: false),

                    SinDanos = table.Column<bool>(
                        type: "bit",
                        nullable: false),

                    Resultado = table.Column<int>(
                        type: "int",
                        nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey(
                        name: "PK_InspeccionLote",
                        columns: x => x.Id);

                    table.ForeignKey(
                        name:
                            "FK_InspeccionLote_RecepcionDetalle_" +
                            "RecepcionDetalleId",
                        column: x => x.RecepcionDetalleId,
                        principalTable: "RecepcionDetalle",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            // 4. Discrepancias encontradas durante la recepción
            migrationBuilder.CreateTable(
                name: "Discrepancias",
                columns: table => new
                {
                    Id = table.Column<int>(
                        type: "int",
                        nullable: false)
                        .Annotation(
                            "SqlServer:Identity",
                            "1, 1"),

                    RecepcionId = table.Column<long>(
                        type: "bigint",
                        nullable: false),

                    ProductoId = table.Column<int>(
                        type: "int",
                        nullable: true),

                    Tipo = table.Column<int>(
                        type: "int",
                        nullable: false),

                    Cantidad = table.Column<int>(
                        type: "int",
                        nullable: false),

                    Etapa = table.Column<string>(
                        type: "nvarchar(10)",
                        maxLength: 10,
                        nullable: false),

                    Detalle = table.Column<string>(
                        type: "nvarchar(300)",
                        maxLength: 300,
                        nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey(
                        name: "PK_Discrepancias",
                        columns: x => x.Id);

                    table.ForeignKey(
                        name:
                            "FK_Discrepancias_Producto_ProductoId",
                        column: x => x.ProductoId,
                        principalTable: "Producto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);

                    table.ForeignKey(
                        name:
                            "FK_Discrepancias_Recepcion_RecepcionId",
                        column: x => x.RecepcionId,
                        principalTable: "Recepcion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            // 5. Comprobantes validados durante la recepción
            migrationBuilder.CreateTable(
                name: "Comprobante",
                columns: table => new
                {
                    Id = table.Column<int>(
                        type: "int",
                        nullable: false)
                        .Annotation(
                            "SqlServer:Identity",
                            "1, 1"),

                    RecepcionId = table.Column<long>(
                        type: "bigint",
                        nullable: false),

                    SerieNumero = table.Column<string>(
                        type: "nvarchar(30)",
                        maxLength: 30,
                        nullable: false),

                    RucProveedor = table.Column<string>(
                        type: "nvarchar(11)",
                        maxLength: 11,
                        nullable: false),

                    FechaEmision = table.Column<DateOnly>(
                        type: "date",
                        nullable: false),

                    Importe = table.Column<decimal>(
                        type: "decimal(18,2)",
                        precision: 18,
                        scale: 2,
                        nullable: true),

                    Resultado = table.Column<int>(
                        type: "int",
                        nullable: false),

                    RefacturacionSolicitada = table.Column<bool>(
                        type: "bit",
                        nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey(
                        name: "PK_Comprobante",
                        columns: x => x.Id);

                    table.ForeignKey(
                        name:
                            "FK_Comprobante_Recepcion_RecepcionId",
                        column: x => x.RecepcionId,
                        principalTable: "Recepcion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            // Índices de OrdenCompraDetalle
            migrationBuilder.CreateIndex(
                name: "IX_OrdenCompraDetalle_OrdenCompraId",
                table: "OrdenCompraDetalle",
                column: "OrdenCompraId");

            migrationBuilder.CreateIndex(
                name: "IX_OrdenCompraDetalle_ProductoId",
                table: "OrdenCompraDetalle",
                column: "ProductoId");

            // Índice de RecepcionEvidencia
            migrationBuilder.CreateIndex(
                name: "IX_RecepcionEvidencia_RecepcionId",
                table: "RecepcionEvidencia",
                column: "RecepcionId");

            // Índice de InspeccionLote
            migrationBuilder.CreateIndex(
                name: "IX_InspeccionLote_RecepcionDetalleId",
                table: "InspeccionLote",
                column: "RecepcionDetalleId");

            // Índices de Discrepancias
            migrationBuilder.CreateIndex(
                name: "IX_Discrepancias_ProductoId",
                table: "Discrepancias",
                column: "ProductoId");

            migrationBuilder.CreateIndex(
                name: "IX_Discrepancias_RecepcionId",
                table: "Discrepancias",
                column: "RecepcionId");

            // Índice de Comprobante
            migrationBuilder.CreateIndex(
                name: "IX_Comprobante_RecepcionId",
                table: "Comprobante",
                column: "RecepcionId");

            // La columna ya existe en RecepcionDetalle
            migrationBuilder.CreateIndex(
                name:
                    "IX_RecepcionDetalle_OrdenCompraDetalleId",
                table: "RecepcionDetalle",
                column: "OrdenCompraDetalleId");

            // RecepcionDetalle -> OrdenCompraDetalle
            migrationBuilder.AddForeignKey(
                name:
                    "FK_RecepcionDetalle_OrdenCompraDetalle_" +
                    "OrdenCompraDetalleId",
                table: "RecepcionDetalle",
                column: "OrdenCompraDetalleId",
                principalTable: "OrdenCompraDetalle",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Primero elimina la relación agregada a RecepcionDetalle
            migrationBuilder.DropForeignKey(
                name:
                    "FK_RecepcionDetalle_OrdenCompraDetalle_" +
                    "OrdenCompraDetalleId",
                table: "RecepcionDetalle");

            migrationBuilder.DropIndex(
                name:
                    "IX_RecepcionDetalle_OrdenCompraDetalleId",
                table: "RecepcionDetalle");

            // Elimina solamente las cinco tablas creadas
            migrationBuilder.DropTable(
                name: "Comprobante");

            migrationBuilder.DropTable(
                name: "Discrepancias");

            migrationBuilder.DropTable(
                name: "InspeccionLote");

            migrationBuilder.DropTable(
                name: "RecepcionEvidencia");

            migrationBuilder.DropTable(
                name: "OrdenIngreso");

            migrationBuilder.DropTable(
                name: "RecepcionDetalle");

            migrationBuilder.DropTable(
                name: "OrdenCompraDetalle");

            migrationBuilder.DropTable(
                name: "Recepcion");

            migrationBuilder.DropTable(
                name: "OrdenCompra");
        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP_ONEMASS_BACKEND.Migrations
{
    /// <inheritdoc />
    public partial class AgregarRecepciones : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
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

            migrationBuilder.CreateTable(
                name: "Recepcion",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Numero = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    OrdenCompraId = table.Column<long>(type: "bigint", nullable: false),
                    ProveedorId = table.Column<int>(type: "int", nullable: false),
                    AlmacenId = table.Column<int>(type: "int", nullable: true),
                    FechaLlegada = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Placa = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
                    Transportista = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    RucTransportista = table.Column<string>(type: "nvarchar(11)", maxLength: 11, nullable: false),
                    ConductorNombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ConductorDocumento = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
                    SerieGuia = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: false),
                    NumeroGuia = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    FechaEmisionGuia = table.Column<DateOnly>(type: "date", nullable: false),
                    EstadoGuia = table.Column<int>(type: "int", nullable: false),
                    FechaVerificacionGuia = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Muelle = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    InicioDescarga = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FinDescarga = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Bultos = table.Column<int>(type: "int", nullable: true),
                    Temperatura = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    Estado = table.Column<int>(type: "int", nullable: false),
                    Observaciones = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FechaCierre = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CerradaPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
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

            migrationBuilder.CreateTable(
                name: "OrdenIngreso",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecepcionId = table.Column<long>(type: "bigint", nullable: false),
                    Numero = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AlmacenDestino = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    AutorizadoPor = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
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

            migrationBuilder.CreateTable(
                name: "RecepcionDetalle",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecepcionId = table.Column<long>(type: "bigint", nullable: false),
                    NumeroLinea = table.Column<int>(type: "int", nullable: false),
                    OrdenCompraDetalleId = table.Column<long>(type: "bigint", nullable: false),
                    ProductoId = table.Column<int>(type: "int", nullable: false),
                    CantidadOC = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    CantidadGuia = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    CantidadContada = table.Column<decimal>(type: "decimal(18,3)", nullable: true),
                    EstadoConteo = table.Column<int>(type: "int", nullable: false),
                    CantidadAceptada = table.Column<decimal>(type: "decimal(18,3)", nullable: true),
                    CantidadRechazada = table.Column<decimal>(type: "decimal(18,3)", nullable: true),
                    PrecioUnitarioOC = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    Observacion = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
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
                name: "IX_OrdenIngreso_Numero",
                table: "OrdenIngreso",
                column: "Numero",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrdenIngreso_RecepcionId",
                table: "OrdenIngreso",
                column: "RecepcionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Recepcion_OrdenCompraId",
                table: "Recepcion",
                column: "OrdenCompraId");

            migrationBuilder.CreateIndex(
                name: "IX_RecepcionDetalle_ProductoId",
                table: "RecepcionDetalle",
                column: "ProductoId");

            migrationBuilder.CreateIndex(
                name: "IX_RecepcionDetalle_RecepcionId",
                table: "RecepcionDetalle",
                column: "RecepcionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OrdenIngreso");

            migrationBuilder.DropTable(
                name: "RecepcionDetalle");

            migrationBuilder.DropTable(
                name: "Recepcion");

            migrationBuilder.DropTable(
                name: "OrdenCompra");
        }
    }
}
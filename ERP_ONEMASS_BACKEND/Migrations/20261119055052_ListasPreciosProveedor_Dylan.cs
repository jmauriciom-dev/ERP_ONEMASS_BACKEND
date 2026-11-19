using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP_ONEMASS_BACKEND.Migrations
{
    /// <inheritdoc />
    public partial class ListasPreciosProveedor_Dylan : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PrecioProveedorProducto",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProveedorId = table.Column<int>(type: "int", nullable: false),
                    ProductoId = table.Column<int>(type: "int", nullable: false),
                    PrecioUnitario = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    MonedaCodigo = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    PlazoEntregaDias = table.Column<int>(type: "int", nullable: false),
                    Fuente = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    VigenteHasta = table.Column<DateOnly>(type: "date", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrecioProveedorProducto", x => x.Id);
                    table.CheckConstraint("CK_PrecioProveedorProducto_Fuente", "[Fuente] IN ('REFERENCIAL_DEMO','INFORMADO_PROVEEDOR')");
                    table.CheckConstraint("CK_PrecioProveedorProducto_Plazo", "[PlazoEntregaDias] BETWEEN 1 AND 365");
                    table.CheckConstraint("CK_PrecioProveedorProducto_Precio", "[PrecioUnitario] > 0");
                    table.ForeignKey(
                        name: "FK_PrecioProveedorProducto_Moneda_MonedaCodigo",
                        column: x => x.MonedaCodigo,
                        principalTable: "Moneda",
                        principalColumn: "MonedaCodigo",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PrecioProveedorProducto_Producto_ProductoId",
                        column: x => x.ProductoId,
                        principalTable: "Producto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PrecioProveedorProducto_Proveedor_ProveedorId",
                        column: x => x.ProveedorId,
                        principalTable: "Proveedor",
                        principalColumn: "ProveedorId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PrecioProveedorProducto_MonedaCodigo",
                table: "PrecioProveedorProducto",
                column: "MonedaCodigo");

            migrationBuilder.CreateIndex(
                name: "IX_PrecioProveedorProducto_ProductoId",
                table: "PrecioProveedorProducto",
                column: "ProductoId");

            migrationBuilder.CreateIndex(
                name: "IX_PrecioProveedorProducto_ProveedorId_ProductoId",
                table: "PrecioProveedorProducto",
                columns: new[] { "ProveedorId", "ProductoId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PrecioProveedorProducto");
        }
    }
}

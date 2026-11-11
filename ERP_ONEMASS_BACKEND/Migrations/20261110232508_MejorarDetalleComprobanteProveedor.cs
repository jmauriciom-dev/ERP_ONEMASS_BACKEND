using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP_ONEMASS_BACKEND.Migrations
{
    /// <inheritdoc />
    public partial class MejorarDetalleComprobanteProveedor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ComprobanteProveedorDetalle_ComprobanteProveedorId",
                table: "ComprobanteProveedorDetalle");

            migrationBuilder.AlterColumn<int>(
                name: "ProductoId",
                table: "ComprobanteProveedorDetalle",
                type: "int",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AddColumn<string>(
                name: "CodigoProductoProveedor",
                table: "ComprobanteProveedorDetalle",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Descripcion",
                table: "ComprobanteProveedorDetalle",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "ImporteImpuesto",
                table: "ComprobanteProveedorDetalle",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "NumeroLinea",
                table: "ComprobanteProveedorDetalle",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<long>(
                name: "OrdenCompraDetalleId",
                table: "ComprobanteProveedorDetalle",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PorcentajeImpuesto",
                table: "ComprobanteProveedorDetalle",
                type: "decimal(9,4)",
                precision: 9,
                scale: 4,
                nullable: false,
                defaultValue: 18m);

            migrationBuilder.AddColumn<long>(
                name: "RecepcionDetalleId",
                table: "ComprobanteProveedorDetalle",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Subtotal",
                table: "ComprobanteProveedorDetalle",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateIndex(
                name: "IX_ComprobanteProveedorDetalle_ComprobanteProveedorId_NumeroLinea",
                table: "ComprobanteProveedorDetalle",
                columns: new[] { "ComprobanteProveedorId", "NumeroLinea" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ComprobanteProveedorDetalle_OrdenCompraDetalleId",
                table: "ComprobanteProveedorDetalle",
                column: "OrdenCompraDetalleId");

            migrationBuilder.CreateIndex(
                name: "IX_ComprobanteProveedorDetalle_ProductoId",
                table: "ComprobanteProveedorDetalle",
                column: "ProductoId");

            migrationBuilder.CreateIndex(
                name: "IX_ComprobanteProveedorDetalle_RecepcionDetalleId",
                table: "ComprobanteProveedorDetalle",
                column: "RecepcionDetalleId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ComprobanteDetalle_Impuesto",
                table: "ComprobanteProveedorDetalle",
                sql: "[ImporteImpuesto] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ComprobanteDetalle_NumeroLinea",
                table: "ComprobanteProveedorDetalle",
                sql: "[NumeroLinea] > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ComprobanteDetalle_Subtotal",
                table: "ComprobanteProveedorDetalle",
                sql: "[Subtotal] >= 0");

            migrationBuilder.AddForeignKey(
                name: "FK_ComprobanteProveedorDetalle_OrdenCompraDetalle_OrdenCompraDetalleId",
                table: "ComprobanteProveedorDetalle",
                column: "OrdenCompraDetalleId",
                principalTable: "OrdenCompraDetalle",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ComprobanteProveedorDetalle_Producto_ProductoId",
                table: "ComprobanteProveedorDetalle",
                column: "ProductoId",
                principalTable: "Producto",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ComprobanteProveedorDetalle_RecepcionDetalle_RecepcionDetalleId",
                table: "ComprobanteProveedorDetalle",
                column: "RecepcionDetalleId",
                principalTable: "RecepcionDetalle",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ComprobanteProveedorDetalle_OrdenCompraDetalle_OrdenCompraDetalleId",
                table: "ComprobanteProveedorDetalle");

            migrationBuilder.DropForeignKey(
                name: "FK_ComprobanteProveedorDetalle_Producto_ProductoId",
                table: "ComprobanteProveedorDetalle");

            migrationBuilder.DropForeignKey(
                name: "FK_ComprobanteProveedorDetalle_RecepcionDetalle_RecepcionDetalleId",
                table: "ComprobanteProveedorDetalle");

            migrationBuilder.DropIndex(
                name: "IX_ComprobanteProveedorDetalle_ComprobanteProveedorId_NumeroLinea",
                table: "ComprobanteProveedorDetalle");

            migrationBuilder.DropIndex(
                name: "IX_ComprobanteProveedorDetalle_OrdenCompraDetalleId",
                table: "ComprobanteProveedorDetalle");

            migrationBuilder.DropIndex(
                name: "IX_ComprobanteProveedorDetalle_ProductoId",
                table: "ComprobanteProveedorDetalle");

            migrationBuilder.DropIndex(
                name: "IX_ComprobanteProveedorDetalle_RecepcionDetalleId",
                table: "ComprobanteProveedorDetalle");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ComprobanteDetalle_Impuesto",
                table: "ComprobanteProveedorDetalle");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ComprobanteDetalle_NumeroLinea",
                table: "ComprobanteProveedorDetalle");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ComprobanteDetalle_Subtotal",
                table: "ComprobanteProveedorDetalle");

            migrationBuilder.DropColumn(
                name: "CodigoProductoProveedor",
                table: "ComprobanteProveedorDetalle");

            migrationBuilder.DropColumn(
                name: "Descripcion",
                table: "ComprobanteProveedorDetalle");

            migrationBuilder.DropColumn(
                name: "ImporteImpuesto",
                table: "ComprobanteProveedorDetalle");

            migrationBuilder.DropColumn(
                name: "NumeroLinea",
                table: "ComprobanteProveedorDetalle");

            migrationBuilder.DropColumn(
                name: "OrdenCompraDetalleId",
                table: "ComprobanteProveedorDetalle");

            migrationBuilder.DropColumn(
                name: "PorcentajeImpuesto",
                table: "ComprobanteProveedorDetalle");

            migrationBuilder.DropColumn(
                name: "RecepcionDetalleId",
                table: "ComprobanteProveedorDetalle");

            migrationBuilder.DropColumn(
                name: "Subtotal",
                table: "ComprobanteProveedorDetalle");

            migrationBuilder.AlterColumn<long>(
                name: "ProductoId",
                table: "ComprobanteProveedorDetalle",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.CreateIndex(
                name: "IX_ComprobanteProveedorDetalle_ComprobanteProveedorId",
                table: "ComprobanteProveedorDetalle",
                column: "ComprobanteProveedorId");
        }
    }
}

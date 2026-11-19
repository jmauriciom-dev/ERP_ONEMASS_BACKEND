using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP_ONEMASS_BACKEND.Migrations
{
    /// <inheritdoc />
    public partial class jhonatan_v1 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SucursalId",
                table: "Recepcion",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SucursalId",
                table: "OrdenCompra",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Recepcion_SucursalId",
                table: "Recepcion",
                column: "SucursalId");

            migrationBuilder.CreateIndex(
                name: "IX_OrdenCompra_SucursalId",
                table: "OrdenCompra",
                column: "SucursalId");

            migrationBuilder.AddForeignKey(
                name: "FK_OrdenCompra_Sucursal_SucursalId",
                table: "OrdenCompra",
                column: "SucursalId",
                principalTable: "Sucursal",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Recepcion_Sucursal_SucursalId",
                table: "Recepcion",
                column: "SucursalId",
                principalTable: "Sucursal",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_OrdenCompra_Sucursal_SucursalId",
                table: "OrdenCompra");

            migrationBuilder.DropForeignKey(
                name: "FK_Recepcion_Sucursal_SucursalId",
                table: "Recepcion");

            migrationBuilder.DropIndex(
                name: "IX_Recepcion_SucursalId",
                table: "Recepcion");

            migrationBuilder.DropIndex(
                name: "IX_OrdenCompra_SucursalId",
                table: "OrdenCompra");

            migrationBuilder.DropColumn(
                name: "SucursalId",
                table: "Recepcion");

            migrationBuilder.DropColumn(
                name: "SucursalId",
                table: "OrdenCompra");
        }
    }
}

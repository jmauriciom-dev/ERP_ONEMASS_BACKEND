using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP_ONEMASS_BACKEND.Migrations
{
    /// <inheritdoc />
    public partial class TerritorializarSolicitudPedido : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SucursalId",
                table: "SolicitudPedido",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudPedido_SucursalId_Estado",
                table: "SolicitudPedido",
                columns: new[] { "SucursalId", "Estado" });

            migrationBuilder.AddForeignKey(
                name: "FK_SolicitudPedido_Sucursal_SucursalId",
                table: "SolicitudPedido",
                column: "SucursalId",
                principalTable: "Sucursal",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SolicitudPedido_Sucursal_SucursalId",
                table: "SolicitudPedido");

            migrationBuilder.DropIndex(
                name: "IX_SolicitudPedido_SucursalId_Estado",
                table: "SolicitudPedido");

            migrationBuilder.DropColumn(
                name: "SucursalId",
                table: "SolicitudPedido");
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP_ONEMASS_BACKEND.Migrations
{
    /// <inheritdoc />
    public partial class AccesoGeneralPruebas_Dylan : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_UsuarioRol_RolId",
                table: "UsuarioRol");

            migrationBuilder.InsertData(
                table: "Rol",
                columns: new[] { "RolId", "Activo", "Codigo", "Nombre" },
                values: new object[] { 25, true, "ACCESO_GENERAL_PRUEBAS", "Acceso general de pruebas" });

            migrationBuilder.CreateIndex(
                name: "IX_UsuarioRol_RolId",
                table: "UsuarioRol",
                column: "RolId",
                unique: true,
                filter: "[RolId] = 25");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DELETE FROM [UsuarioRol] WHERE [RolId] = 25;");
            migrationBuilder.DropIndex(
                name: "IX_UsuarioRol_RolId",
                table: "UsuarioRol");

            migrationBuilder.DeleteData(
                table: "Rol",
                keyColumn: "RolId",
                keyValue: 25);

            migrationBuilder.CreateIndex(
                name: "IX_UsuarioRol_RolId",
                table: "UsuarioRol",
                column: "RolId");
        }
    }
}

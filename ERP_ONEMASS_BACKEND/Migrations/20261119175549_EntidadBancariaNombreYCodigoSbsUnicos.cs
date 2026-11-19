using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP_ONEMASS_BACKEND.Migrations
{
    /// <inheritdoc />
    public partial class EntidadBancariaNombreYCodigoSbsUnicos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_EntidadBancaria_Nombre",
                table: "EntidadBancaria",
                column: "Nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EntidadBancaria_CodigoSbs",
                table: "EntidadBancaria",
                column: "CodigoSbs",
                unique: true,
                filter: "[CodigoSbs] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(name: "IX_EntidadBancaria_Nombre", table: "EntidadBancaria");
            migrationBuilder.DropIndex(name: "IX_EntidadBancaria_CodigoSbs", table: "EntidadBancaria");
        }
    }
}

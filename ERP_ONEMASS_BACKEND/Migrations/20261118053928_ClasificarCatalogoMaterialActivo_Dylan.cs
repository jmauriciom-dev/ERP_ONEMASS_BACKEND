using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP_ONEMASS_BACKEND.Migrations
{
    /// <inheritdoc />
    public partial class ClasificarCatalogoMaterialActivo_Dylan : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "TipoCatalogo",
                table: "Producto",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "MATERIAL");

            migrationBuilder.Sql("""
                UPDATE Producto
                SET TipoCatalogo = 'ACTIVO'
                WHERE SKU LIKE 'ACT-%';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TipoCatalogo",
                table: "Producto");
        }
    }
}

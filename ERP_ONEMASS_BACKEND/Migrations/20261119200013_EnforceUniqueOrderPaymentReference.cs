using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP_ONEMASS_BACKEND.Migrations
{
    /// <inheritdoc />
    public partial class EnforceUniqueOrderPaymentReference : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_OrdenPago_ReferenciaEnvio",
                table: "OrdenPago",
                column: "ReferenciaEnvio",
                unique: true,
                filter: "[ReferenciaEnvio] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_OrdenPago_ReferenciaEnvio",
                table: "OrdenPago");
        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ERP_ONEMASS_BACKEND.Migrations
{
    /// <inheritdoc />
    public partial class SemillaPO02 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Productos",
                columns: new[] { "Id", "Nombre", "Sku", "VidaUtilTotalDias" },
                values: new object[,]
                {
                    { 1, "Arroz Costeño 750g", "10045", 365 },
                    { 2, "Aceite Primor 1L", "10046", 540 },
                    { 3, "Leche Gloria 400g", "10047", 180 }
                });

            migrationBuilder.InsertData(
                table: "Proveedores",
                columns: new[] { "Id", "RazonSocial", "Ruc" },
                values: new object[] { 1, "Alicorp S.A.A.", "20123456789" });

            migrationBuilder.InsertData(
                table: "OrdenesCompra",
                columns: new[] { "Id", "Estado", "Fecha", "Numero", "ProveedorId" },
                values: new object[] { 1, "Emitida", new DateTime(2026, 10, 28, 0, 0, 0, 0, DateTimeKind.Unspecified), "OC-2026-000231", 1 });

            migrationBuilder.InsertData(
                table: "OrdenesCompraDetalle",
                columns: new[] { "Id", "CantidadOrdenada", "OrdenCompraId", "ProductoId" },
                values: new object[,]
                {
                    { 1, 500, 1, 1 },
                    { 2, 200, 1, 2 },
                    { 3, 300, 1, 3 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "OrdenesCompraDetalle",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "OrdenesCompraDetalle",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "OrdenesCompraDetalle",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "OrdenesCompra",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Productos",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Productos",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Productos",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Proveedores",
                keyColumn: "Id",
                keyValue: 1);
        }
    }
}

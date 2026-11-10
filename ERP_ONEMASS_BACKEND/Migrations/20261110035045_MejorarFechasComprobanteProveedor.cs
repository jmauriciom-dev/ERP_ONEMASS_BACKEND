using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP_ONEMASS_BACKEND.Migrations
{
    /// <inheritdoc />
    public partial class MejorarFechasComprobanteProveedor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ComprobanteProveedorDetalle_ComprobantesProveedor_ComprobanteProveedorId",
                table: "ComprobanteProveedorDetalle");

            migrationBuilder.DropForeignKey(
                name: "FK_Recepcion_OrdenCompra_OrdenCompraId",
                table: "Recepcion");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Comprobante_Fechas",
                table: "ComprobantesProveedor");

            migrationBuilder.DropColumn(
                name: "FechaRecepcion",
                table: "ComprobantesProveedor");

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaRecepcionDocumento",
                table: "ComprobantesProveedor",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.CreateIndex(
                name: "IX_Recepcion_Numero",
                table: "Recepcion",
                column: "Numero",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ComprobantesProveedor_OrdenCompraId",
                table: "ComprobantesProveedor",
                column: "OrdenCompraId");

            migrationBuilder.CreateIndex(
                name: "IX_ComprobantesProveedor_RecepcionId",
                table: "ComprobantesProveedor",
                column: "RecepcionId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Comprobante_Fechas",
                table: "ComprobantesProveedor",
                sql: "CONVERT(date, [FechaRecepcionDocumento]) >= [FechaEmision]");

            migrationBuilder.AddForeignKey(
                name: "FK_ComprobanteProveedorDetalle_ComprobantesProveedor_ComprobanteProveedorId",
                table: "ComprobanteProveedorDetalle",
                column: "ComprobanteProveedorId",
                principalTable: "ComprobantesProveedor",
                principalColumn: "ComprobanteProveedorId",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ComprobantesProveedor_OrdenCompra_OrdenCompraId",
                table: "ComprobantesProveedor",
                column: "OrdenCompraId",
                principalTable: "OrdenCompra",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ComprobantesProveedor_Recepcion_RecepcionId",
                table: "ComprobantesProveedor",
                column: "RecepcionId",
                principalTable: "Recepcion",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Recepcion_OrdenCompra_OrdenCompraId",
                table: "Recepcion",
                column: "OrdenCompraId",
                principalTable: "OrdenCompra",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ComprobanteProveedorDetalle_ComprobantesProveedor_ComprobanteProveedorId",
                table: "ComprobanteProveedorDetalle");

            migrationBuilder.DropForeignKey(
                name: "FK_ComprobantesProveedor_OrdenCompra_OrdenCompraId",
                table: "ComprobantesProveedor");

            migrationBuilder.DropForeignKey(
                name: "FK_ComprobantesProveedor_Recepcion_RecepcionId",
                table: "ComprobantesProveedor");

            migrationBuilder.DropForeignKey(
                name: "FK_Recepcion_OrdenCompra_OrdenCompraId",
                table: "Recepcion");

            migrationBuilder.DropIndex(
                name: "IX_Recepcion_Numero",
                table: "Recepcion");

            migrationBuilder.DropIndex(
                name: "IX_ComprobantesProveedor_OrdenCompraId",
                table: "ComprobantesProveedor");

            migrationBuilder.DropIndex(
                name: "IX_ComprobantesProveedor_RecepcionId",
                table: "ComprobantesProveedor");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Comprobante_Fechas",
                table: "ComprobantesProveedor");

            migrationBuilder.DropColumn(
                name: "FechaRecepcionDocumento",
                table: "ComprobantesProveedor");

            migrationBuilder.AddColumn<DateOnly>(
                name: "FechaRecepcion",
                table: "ComprobantesProveedor",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.AddCheckConstraint(
                name: "CK_Comprobante_Fechas",
                table: "ComprobantesProveedor",
                sql: "[FechaRecepcion] >= [FechaEmision]");

            migrationBuilder.AddForeignKey(
                name: "FK_ComprobanteProveedorDetalle_ComprobantesProveedor_ComprobanteProveedorId",
                table: "ComprobanteProveedorDetalle",
                column: "ComprobanteProveedorId",
                principalTable: "ComprobantesProveedor",
                principalColumn: "ComprobanteProveedorId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Recepcion_OrdenCompra_OrdenCompraId",
                table: "Recepcion",
                column: "OrdenCompraId",
                principalTable: "OrdenCompra",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}

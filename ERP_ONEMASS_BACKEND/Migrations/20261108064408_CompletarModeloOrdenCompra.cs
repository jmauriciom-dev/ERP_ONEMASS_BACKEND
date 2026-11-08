using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP_ONEMASS_BACKEND.Migrations
{
    /// <inheritdoc />
    public partial class CompletarModeloOrdenCompra : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_OrdenCompraDetalle_OrdenCompra_OrdenCompraId",
                table: "OrdenCompraDetalle");

            migrationBuilder.DropForeignKey(
                name: "FK_OrdenCompraDetalle_Producto_ProductoId",
                table: "OrdenCompraDetalle");

            migrationBuilder.DropIndex(
                name: "IX_OrdenCompraDetalle_OrdenCompraId",
                table: "OrdenCompraDetalle");

            migrationBuilder.AlterColumn<decimal>(
                name: "CantidadOrdenada",
                table: "OrdenCompraDetalle",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<decimal>(
                name: "CantidadRecibida",
                table: "OrdenCompraDetalle",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "Estado",
                table: "OrdenCompraDetalle",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "PENDIENTE");

            migrationBuilder.AddColumn<decimal>(
                name: "ImporteDescuento",
                table: "OrdenCompraDetalle",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "ImporteImpuesto",
                table: "OrdenCompraDetalle",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "ImporteTotal",
                table: "OrdenCompraDetalle",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "NumeroLinea",
                table: "OrdenCompraDetalle",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Observacion",
                table: "OrdenCompraDetalle",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PorcentajeDescuento",
                table: "OrdenCompraDetalle",
                type: "decimal(9,4)",
                precision: 9,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "PorcentajeImpuesto",
                table: "OrdenCompraDetalle",
                type: "decimal(9,4)",
                precision: 9,
                scale: 4,
                nullable: false,
                defaultValue: 18m);

            migrationBuilder.AddColumn<decimal>(
                name: "PrecioUnitario",
                table: "OrdenCompraDetalle",
                type: "decimal(18,6)",
                precision: 18,
                scale: 6,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "Subtotal",
                table: "OrdenCompraDetalle",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "AprobadoPorUsuarioId",
                table: "OrdenCompra",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CentroCostoId",
                table: "OrdenCompra",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CondicionPagoId",
                table: "OrdenCompra",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "CreadoPorUsuarioId",
                table: "OrdenCompra",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "DescuentoTotal",
                table: "OrdenCompra",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "Estado",
                table: "OrdenCompra",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "BORRADOR");

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaAprobacion",
                table: "OrdenCompra",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaCierre",
                table: "OrdenCompra",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaCreacion",
                table: "OrdenCompra",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<DateOnly>(
                name: "FechaEmision",
                table: "OrdenCompra",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.AddColumn<DateOnly>(
                name: "FechaEntregaEsperada",
                table: "OrdenCompra",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaEnvioProveedor",
                table: "OrdenCompra",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaModificacion",
                table: "OrdenCompra",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Habilitado",
                table: "OrdenCompra",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ImporteTotal",
                table: "OrdenCompra",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "ImpuestoTotal",
                table: "OrdenCompra",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "ModificadoPorUsuarioId",
                table: "OrdenCompra",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MonedaCodigo",
                table: "OrdenCompra",
                type: "char(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "MotivoAnulacion",
                table: "OrdenCompra",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Observacion",
                table: "OrdenCompra",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ProveedorId",
                table: "OrdenCompra",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "OrdenCompra",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.AddColumn<decimal>(
                name: "Subtotal",
                table: "OrdenCompra",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "TipoCambio",
                table: "OrdenCompra",
                type: "decimal(18,6)",
                precision: 18,
                scale: 6,
                nullable: false,
                defaultValue: 1m);

            migrationBuilder.CreateIndex(
                name: "IX_OrdenCompraDetalle_OrdenCompraId_NumeroLinea",
                table: "OrdenCompraDetalle",
                columns: new[] { "OrdenCompraId", "NumeroLinea" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrdenCompraDetalle_OrdenCompraId_ProductoId",
                table: "OrdenCompraDetalle",
                columns: new[] { "OrdenCompraId", "ProductoId" });

            migrationBuilder.CreateIndex(
                name: "IX_OrdenCompra_CentroCostoId",
                table: "OrdenCompra",
                column: "CentroCostoId");

            migrationBuilder.CreateIndex(
                name: "IX_OrdenCompra_CondicionPagoId",
                table: "OrdenCompra",
                column: "CondicionPagoId");

            migrationBuilder.CreateIndex(
                name: "IX_OrdenCompra_MonedaCodigo",
                table: "OrdenCompra",
                column: "MonedaCodigo");

            migrationBuilder.CreateIndex(
                name: "IX_OrdenCompra_Numero",
                table: "OrdenCompra",
                column: "Numero",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrdenCompra_ProveedorId",
                table: "OrdenCompra",
                column: "ProveedorId");

            migrationBuilder.AddForeignKey(
                name: "FK_OrdenCompra_CentroCosto_CentroCostoId",
                table: "OrdenCompra",
                column: "CentroCostoId",
                principalTable: "CentroCosto",
                principalColumn: "CentroCostoId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_OrdenCompra_CondicionPago_CondicionPagoId",
                table: "OrdenCompra",
                column: "CondicionPagoId",
                principalTable: "CondicionPago",
                principalColumn: "CondicionPagoId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_OrdenCompra_Moneda_MonedaCodigo",
                table: "OrdenCompra",
                column: "MonedaCodigo",
                principalTable: "Moneda",
                principalColumn: "MonedaCodigo",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_OrdenCompra_Proveedor_ProveedorId",
                table: "OrdenCompra",
                column: "ProveedorId",
                principalTable: "Proveedor",
                principalColumn: "ProveedorId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_OrdenCompraDetalle_OrdenCompra_OrdenCompraId",
                table: "OrdenCompraDetalle",
                column: "OrdenCompraId",
                principalTable: "OrdenCompra",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_OrdenCompraDetalle_Producto_ProductoId",
                table: "OrdenCompraDetalle",
                column: "ProductoId",
                principalTable: "Producto",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_OrdenCompra_CentroCosto_CentroCostoId",
                table: "OrdenCompra");

            migrationBuilder.DropForeignKey(
                name: "FK_OrdenCompra_CondicionPago_CondicionPagoId",
                table: "OrdenCompra");

            migrationBuilder.DropForeignKey(
                name: "FK_OrdenCompra_Moneda_MonedaCodigo",
                table: "OrdenCompra");

            migrationBuilder.DropForeignKey(
                name: "FK_OrdenCompra_Proveedor_ProveedorId",
                table: "OrdenCompra");

            migrationBuilder.DropForeignKey(
                name: "FK_OrdenCompraDetalle_OrdenCompra_OrdenCompraId",
                table: "OrdenCompraDetalle");

            migrationBuilder.DropForeignKey(
                name: "FK_OrdenCompraDetalle_Producto_ProductoId",
                table: "OrdenCompraDetalle");

            migrationBuilder.DropIndex(
                name: "IX_OrdenCompraDetalle_OrdenCompraId_NumeroLinea",
                table: "OrdenCompraDetalle");

            migrationBuilder.DropIndex(
                name: "IX_OrdenCompraDetalle_OrdenCompraId_ProductoId",
                table: "OrdenCompraDetalle");

            migrationBuilder.DropIndex(
                name: "IX_OrdenCompra_CentroCostoId",
                table: "OrdenCompra");

            migrationBuilder.DropIndex(
                name: "IX_OrdenCompra_CondicionPagoId",
                table: "OrdenCompra");

            migrationBuilder.DropIndex(
                name: "IX_OrdenCompra_MonedaCodigo",
                table: "OrdenCompra");

            migrationBuilder.DropIndex(
                name: "IX_OrdenCompra_Numero",
                table: "OrdenCompra");

            migrationBuilder.DropIndex(
                name: "IX_OrdenCompra_ProveedorId",
                table: "OrdenCompra");

            migrationBuilder.DropColumn(
                name: "CantidadRecibida",
                table: "OrdenCompraDetalle");

            migrationBuilder.DropColumn(
                name: "Estado",
                table: "OrdenCompraDetalle");

            migrationBuilder.DropColumn(
                name: "ImporteDescuento",
                table: "OrdenCompraDetalle");

            migrationBuilder.DropColumn(
                name: "ImporteImpuesto",
                table: "OrdenCompraDetalle");

            migrationBuilder.DropColumn(
                name: "ImporteTotal",
                table: "OrdenCompraDetalle");

            migrationBuilder.DropColumn(
                name: "NumeroLinea",
                table: "OrdenCompraDetalle");

            migrationBuilder.DropColumn(
                name: "Observacion",
                table: "OrdenCompraDetalle");

            migrationBuilder.DropColumn(
                name: "PorcentajeDescuento",
                table: "OrdenCompraDetalle");

            migrationBuilder.DropColumn(
                name: "PorcentajeImpuesto",
                table: "OrdenCompraDetalle");

            migrationBuilder.DropColumn(
                name: "PrecioUnitario",
                table: "OrdenCompraDetalle");

            migrationBuilder.DropColumn(
                name: "Subtotal",
                table: "OrdenCompraDetalle");

            migrationBuilder.DropColumn(
                name: "AprobadoPorUsuarioId",
                table: "OrdenCompra");

            migrationBuilder.DropColumn(
                name: "CentroCostoId",
                table: "OrdenCompra");

            migrationBuilder.DropColumn(
                name: "CondicionPagoId",
                table: "OrdenCompra");

            migrationBuilder.DropColumn(
                name: "CreadoPorUsuarioId",
                table: "OrdenCompra");

            migrationBuilder.DropColumn(
                name: "DescuentoTotal",
                table: "OrdenCompra");

            migrationBuilder.DropColumn(
                name: "Estado",
                table: "OrdenCompra");

            migrationBuilder.DropColumn(
                name: "FechaAprobacion",
                table: "OrdenCompra");

            migrationBuilder.DropColumn(
                name: "FechaCierre",
                table: "OrdenCompra");

            migrationBuilder.DropColumn(
                name: "FechaCreacion",
                table: "OrdenCompra");

            migrationBuilder.DropColumn(
                name: "FechaEmision",
                table: "OrdenCompra");

            migrationBuilder.DropColumn(
                name: "FechaEntregaEsperada",
                table: "OrdenCompra");

            migrationBuilder.DropColumn(
                name: "FechaEnvioProveedor",
                table: "OrdenCompra");

            migrationBuilder.DropColumn(
                name: "FechaModificacion",
                table: "OrdenCompra");

            migrationBuilder.DropColumn(
                name: "Habilitado",
                table: "OrdenCompra");

            migrationBuilder.DropColumn(
                name: "ImporteTotal",
                table: "OrdenCompra");

            migrationBuilder.DropColumn(
                name: "ImpuestoTotal",
                table: "OrdenCompra");

            migrationBuilder.DropColumn(
                name: "ModificadoPorUsuarioId",
                table: "OrdenCompra");

            migrationBuilder.DropColumn(
                name: "MonedaCodigo",
                table: "OrdenCompra");

            migrationBuilder.DropColumn(
                name: "MotivoAnulacion",
                table: "OrdenCompra");

            migrationBuilder.DropColumn(
                name: "Observacion",
                table: "OrdenCompra");

            migrationBuilder.DropColumn(
                name: "ProveedorId",
                table: "OrdenCompra");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "OrdenCompra");

            migrationBuilder.DropColumn(
                name: "Subtotal",
                table: "OrdenCompra");

            migrationBuilder.DropColumn(
                name: "TipoCambio",
                table: "OrdenCompra");

            migrationBuilder.AlterColumn<int>(
                name: "CantidadOrdenada",
                table: "OrdenCompraDetalle",
                type: "int",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,4)",
                oldPrecision: 18,
                oldScale: 4);

            migrationBuilder.CreateIndex(
                name: "IX_OrdenCompraDetalle_OrdenCompraId",
                table: "OrdenCompraDetalle",
                column: "OrdenCompraId");

            migrationBuilder.AddForeignKey(
                name: "FK_OrdenCompraDetalle_OrdenCompra_OrdenCompraId",
                table: "OrdenCompraDetalle",
                column: "OrdenCompraId",
                principalTable: "OrdenCompra",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_OrdenCompraDetalle_Producto_ProductoId",
                table: "OrdenCompraDetalle",
                column: "ProductoId",
                principalTable: "Producto",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}

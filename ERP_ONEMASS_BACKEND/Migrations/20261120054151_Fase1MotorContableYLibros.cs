using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP_ONEMASS_BACKEND.Migrations
{
    /// <inheritdoc />
    public partial class Fase1MotorContableYLibros : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AsientoContableDetalle_CuentaContableId",
                table: "AsientoContableDetalle");

            migrationBuilder.AddColumn<int>(
                name: "SucursalId",
                table: "ParametrizacionContable",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TipoDocumento",
                table: "ParametrizacionContable",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "AsientoReconocimientoId",
                table: "CuentaPorPagar",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CuentaPadreId",
                table: "CuentaContable",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Estado",
                table: "CuentaContable",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "ACTIVA");

            migrationBuilder.AddColumn<string>(
                name: "MonedaPermitida",
                table: "CuentaContable",
                type: "char(3)",
                unicode: false,
                fixedLength: true,
                maxLength: 3,
                nullable: true);

            migrationBuilder.AddColumn<byte>(
                name: "Nivel",
                table: "CuentaContable",
                type: "tinyint",
                nullable: false,
                defaultValue: (byte)1);

            migrationBuilder.AddColumn<bool>(
                name: "RequiereCentroCosto",
                table: "CuentaContable",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "RequiereDocumento",
                table: "CuentaContable",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "RequiereSucursal",
                table: "CuentaContable",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "RequiereTercero",
                table: "CuentaContable",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "TipoCuenta",
                table: "CuentaContable",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VersionPlanContable",
                table: "CuentaContable",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "PCGE_2019");

            migrationBuilder.AddColumn<DateOnly>(
                name: "VigenciaDesde",
                table: "CuentaContable",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "VigenciaHasta",
                table: "CuentaContable",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Concepto",
                table: "AsientoContableDetalle",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SucursalId",
                table: "AsientoContableDetalle",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TerceroId",
                table: "AsientoContableDetalle",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TerceroTipo",
                table: "AsientoContableDetalle",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "AsientoReversadoId",
                table: "AsientoContable",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "DocumentoOrigenId",
                table: "AsientoContable",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PeriodoContableId",
                table: "AsientoContable",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SucursalId",
                table: "AsientoContable",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TerceroId",
                table: "AsientoContable",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TerceroTipo",
                table: "AsientoContable",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "TipoCambio",
                table: "AsientoContable",
                type: "decimal(18,6)",
                precision: 18,
                scale: 6,
                nullable: false,
                defaultValue: 1m);

            migrationBuilder.AddColumn<string>(
                name: "TipoDocumentoOrigen",
                table: "AsientoContable",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ParametrizacionContableDetalle",
                columns: table => new
                {
                    ParametrizacionContableDetalleId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ParametrizacionContableId = table.Column<int>(type: "int", nullable: false),
                    Orden = table.Column<int>(type: "int", nullable: false),
                    TipoLinea = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Concepto = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CuentaContableId = table.Column<int>(type: "int", nullable: false),
                    FormulaImporte = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    RequiereCentroCosto = table.Column<bool>(type: "bit", nullable: false),
                    RequiereTercero = table.Column<bool>(type: "bit", nullable: false),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ParametrizacionContableDetalle", x => x.ParametrizacionContableDetalleId);
                    table.CheckConstraint("CK_ParametrizacionContableDetalle_Orden", "[Orden] > 0");
                    table.CheckConstraint("CK_ParametrizacionContableDetalle_TipoLinea", "[TipoLinea] IN ('DEBE', 'HABER')");
                    table.ForeignKey(
                        name: "FK_ParametrizacionContableDetalle_CuentaContable_CuentaContableId",
                        column: x => x.CuentaContableId,
                        principalTable: "CuentaContable",
                        principalColumn: "CuentaContableId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ParametrizacionContableDetalle_ParametrizacionContable_ParametrizacionContableId",
                        column: x => x.ParametrizacionContableId,
                        principalTable: "ParametrizacionContable",
                        principalColumn: "ParametrizacionContableId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ParametrizacionContable_SucursalId",
                table: "ParametrizacionContable",
                column: "SucursalId");

            migrationBuilder.CreateIndex(
                name: "IX_CuentaPorPagar_AsientoReconocimientoId",
                table: "CuentaPorPagar",
                column: "AsientoReconocimientoId");

            migrationBuilder.CreateIndex(
                name: "IX_CuentaContable_CuentaPadreId",
                table: "CuentaContable",
                column: "CuentaPadreId");

            migrationBuilder.CreateIndex(
                name: "IX_CuentaContable_VersionPlanContable_Codigo",
                table: "CuentaContable",
                columns: new[] { "VersionPlanContable", "Codigo" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_CuentaContable_Nivel",
                table: "CuentaContable",
                sql: "[Nivel] >= 1 AND [Nivel] <= 6");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CuentaContable_Vigencia",
                table: "CuentaContable",
                sql: "[VigenciaHasta] IS NULL OR [VigenciaDesde] IS NULL OR [VigenciaHasta] >= [VigenciaDesde]");

            migrationBuilder.CreateIndex(
                name: "IX_AsientoContableDetalle_CuentaContableId_AsientoContableId",
                table: "AsientoContableDetalle",
                columns: new[] { "CuentaContableId", "AsientoContableId" });

            migrationBuilder.CreateIndex(
                name: "IX_AsientoContableDetalle_SucursalId",
                table: "AsientoContableDetalle",
                column: "SucursalId");

            migrationBuilder.CreateIndex(
                name: "IX_AsientoContable_AsientoReversadoId",
                table: "AsientoContable",
                column: "AsientoReversadoId");

            migrationBuilder.CreateIndex(
                name: "IX_AsientoContable_PeriodoContableId",
                table: "AsientoContable",
                column: "PeriodoContableId");

            migrationBuilder.CreateIndex(
                name: "IX_AsientoContable_SucursalId_FechaContable_Estado",
                table: "AsientoContable",
                columns: new[] { "SucursalId", "FechaContable", "Estado" });

            migrationBuilder.CreateIndex(
                name: "UX_AsientoContable_Operacion_DocumentoOrigen",
                table: "AsientoContable",
                columns: new[] { "TipoOperacionCodigo", "TipoDocumentoOrigen", "DocumentoOrigenId", "Habilitado" },
                unique: true,
                filter: "[TipoDocumentoOrigen] IS NOT NULL AND [DocumentoOrigenId] IS NOT NULL AND [Habilitado] = 1");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AsientoContable_TipoCambio",
                table: "AsientoContable",
                sql: "[TipoCambio] > 0");

            migrationBuilder.CreateIndex(
                name: "IX_ParametrizacionContableDetalle_CuentaContableId",
                table: "ParametrizacionContableDetalle",
                column: "CuentaContableId");

            migrationBuilder.CreateIndex(
                name: "IX_ParametrizacionContableDetalle_ParametrizacionContableId_Orden",
                table: "ParametrizacionContableDetalle",
                columns: new[] { "ParametrizacionContableId", "Orden" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_AsientoContable_AsientoContable_AsientoReversadoId",
                table: "AsientoContable",
                column: "AsientoReversadoId",
                principalTable: "AsientoContable",
                principalColumn: "AsientoContableId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AsientoContable_PeriodoContable_PeriodoContableId",
                table: "AsientoContable",
                column: "PeriodoContableId",
                principalTable: "PeriodoContable",
                principalColumn: "PeriodoContableId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AsientoContable_Sucursal_SucursalId",
                table: "AsientoContable",
                column: "SucursalId",
                principalTable: "Sucursal",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AsientoContableDetalle_Sucursal_SucursalId",
                table: "AsientoContableDetalle",
                column: "SucursalId",
                principalTable: "Sucursal",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CuentaContable_CuentaContable_CuentaPadreId",
                table: "CuentaContable",
                column: "CuentaPadreId",
                principalTable: "CuentaContable",
                principalColumn: "CuentaContableId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CuentaPorPagar_AsientoContable_AsientoReconocimientoId",
                table: "CuentaPorPagar",
                column: "AsientoReconocimientoId",
                principalTable: "AsientoContable",
                principalColumn: "AsientoContableId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ParametrizacionContable_Sucursal_SucursalId",
                table: "ParametrizacionContable",
                column: "SucursalId",
                principalTable: "Sucursal",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AsientoContable_AsientoContable_AsientoReversadoId",
                table: "AsientoContable");

            migrationBuilder.DropForeignKey(
                name: "FK_AsientoContable_PeriodoContable_PeriodoContableId",
                table: "AsientoContable");

            migrationBuilder.DropForeignKey(
                name: "FK_AsientoContable_Sucursal_SucursalId",
                table: "AsientoContable");

            migrationBuilder.DropForeignKey(
                name: "FK_AsientoContableDetalle_Sucursal_SucursalId",
                table: "AsientoContableDetalle");

            migrationBuilder.DropForeignKey(
                name: "FK_CuentaContable_CuentaContable_CuentaPadreId",
                table: "CuentaContable");

            migrationBuilder.DropForeignKey(
                name: "FK_CuentaPorPagar_AsientoContable_AsientoReconocimientoId",
                table: "CuentaPorPagar");

            migrationBuilder.DropForeignKey(
                name: "FK_ParametrizacionContable_Sucursal_SucursalId",
                table: "ParametrizacionContable");

            migrationBuilder.DropTable(
                name: "ParametrizacionContableDetalle");

            migrationBuilder.DropIndex(
                name: "IX_ParametrizacionContable_SucursalId",
                table: "ParametrizacionContable");

            migrationBuilder.DropIndex(
                name: "IX_CuentaPorPagar_AsientoReconocimientoId",
                table: "CuentaPorPagar");

            migrationBuilder.DropIndex(
                name: "IX_CuentaContable_CuentaPadreId",
                table: "CuentaContable");

            migrationBuilder.DropIndex(
                name: "IX_CuentaContable_VersionPlanContable_Codigo",
                table: "CuentaContable");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CuentaContable_Nivel",
                table: "CuentaContable");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CuentaContable_Vigencia",
                table: "CuentaContable");

            migrationBuilder.DropIndex(
                name: "IX_AsientoContableDetalle_CuentaContableId_AsientoContableId",
                table: "AsientoContableDetalle");

            migrationBuilder.DropIndex(
                name: "IX_AsientoContableDetalle_SucursalId",
                table: "AsientoContableDetalle");

            migrationBuilder.DropIndex(
                name: "IX_AsientoContable_AsientoReversadoId",
                table: "AsientoContable");

            migrationBuilder.DropIndex(
                name: "IX_AsientoContable_PeriodoContableId",
                table: "AsientoContable");

            migrationBuilder.DropIndex(
                name: "IX_AsientoContable_SucursalId_FechaContable_Estado",
                table: "AsientoContable");

            migrationBuilder.DropIndex(
                name: "UX_AsientoContable_Operacion_DocumentoOrigen",
                table: "AsientoContable");

            migrationBuilder.DropCheckConstraint(
                name: "CK_AsientoContable_TipoCambio",
                table: "AsientoContable");

            migrationBuilder.DropColumn(
                name: "SucursalId",
                table: "ParametrizacionContable");

            migrationBuilder.DropColumn(
                name: "TipoDocumento",
                table: "ParametrizacionContable");

            migrationBuilder.DropColumn(
                name: "AsientoReconocimientoId",
                table: "CuentaPorPagar");

            migrationBuilder.DropColumn(
                name: "CuentaPadreId",
                table: "CuentaContable");

            migrationBuilder.DropColumn(
                name: "Estado",
                table: "CuentaContable");

            migrationBuilder.DropColumn(
                name: "MonedaPermitida",
                table: "CuentaContable");

            migrationBuilder.DropColumn(
                name: "Nivel",
                table: "CuentaContable");

            migrationBuilder.DropColumn(
                name: "RequiereCentroCosto",
                table: "CuentaContable");

            migrationBuilder.DropColumn(
                name: "RequiereDocumento",
                table: "CuentaContable");

            migrationBuilder.DropColumn(
                name: "RequiereSucursal",
                table: "CuentaContable");

            migrationBuilder.DropColumn(
                name: "RequiereTercero",
                table: "CuentaContable");

            migrationBuilder.DropColumn(
                name: "TipoCuenta",
                table: "CuentaContable");

            migrationBuilder.DropColumn(
                name: "VersionPlanContable",
                table: "CuentaContable");

            migrationBuilder.DropColumn(
                name: "VigenciaDesde",
                table: "CuentaContable");

            migrationBuilder.DropColumn(
                name: "VigenciaHasta",
                table: "CuentaContable");

            migrationBuilder.DropColumn(
                name: "Concepto",
                table: "AsientoContableDetalle");

            migrationBuilder.DropColumn(
                name: "SucursalId",
                table: "AsientoContableDetalle");

            migrationBuilder.DropColumn(
                name: "TerceroId",
                table: "AsientoContableDetalle");

            migrationBuilder.DropColumn(
                name: "TerceroTipo",
                table: "AsientoContableDetalle");

            migrationBuilder.DropColumn(
                name: "AsientoReversadoId",
                table: "AsientoContable");

            migrationBuilder.DropColumn(
                name: "DocumentoOrigenId",
                table: "AsientoContable");

            migrationBuilder.DropColumn(
                name: "PeriodoContableId",
                table: "AsientoContable");

            migrationBuilder.DropColumn(
                name: "SucursalId",
                table: "AsientoContable");

            migrationBuilder.DropColumn(
                name: "TerceroId",
                table: "AsientoContable");

            migrationBuilder.DropColumn(
                name: "TerceroTipo",
                table: "AsientoContable");

            migrationBuilder.DropColumn(
                name: "TipoCambio",
                table: "AsientoContable");

            migrationBuilder.DropColumn(
                name: "TipoDocumentoOrigen",
                table: "AsientoContable");

            migrationBuilder.CreateIndex(
                name: "IX_AsientoContableDetalle_CuentaContableId",
                table: "AsientoContableDetalle",
                column: "CuentaContableId");
        }
    }
}

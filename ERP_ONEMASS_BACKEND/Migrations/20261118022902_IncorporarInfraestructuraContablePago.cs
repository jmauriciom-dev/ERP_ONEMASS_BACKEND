using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP_ONEMASS_BACKEND.Migrations
{
    /// <inheritdoc />
    public partial class IncorporarInfraestructuraContablePago : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CuentaContableId",
                table: "CuentaBancaria",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AsientoContable",
                columns: table => new
                {
                    AsientoContableId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NumeroAsiento = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    FechaContable = table.Column<DateOnly>(type: "date", nullable: false),
                    TipoOperacionCodigo = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    MonedaCodigo = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    Glosa = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    TotalDebe = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TotalHaber = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Estado = table.Column<short>(type: "smallint", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AsientoContable", x => x.AsientoContableId);
                    table.CheckConstraint("CK_AsientoContable_Cuadratura", "[TotalDebe] = [TotalHaber]");
                    table.CheckConstraint("CK_AsientoContable_TotalDebe", "[TotalDebe] > 0");
                    table.ForeignKey(
                        name: "FK_AsientoContable_Moneda_MonedaCodigo",
                        column: x => x.MonedaCodigo,
                        principalTable: "Moneda",
                        principalColumn: "MonedaCodigo",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ParametrizacionContable",
                columns: table => new
                {
                    ParametrizacionContableId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TipoOperacionCodigo = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    TipoMovimientoCodigo = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    CuentaDebeId = table.Column<int>(type: "int", nullable: false),
                    CuentaHaberId = table.Column<int>(type: "int", nullable: false),
                    CentroCostoId = table.Column<int>(type: "int", nullable: true),
                    MonedaCodigo = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: true),
                    FechaInicio = table.Column<DateOnly>(type: "date", nullable: false),
                    FechaFin = table.Column<DateOnly>(type: "date", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ParametrizacionContable", x => x.ParametrizacionContableId);
                    table.CheckConstraint("CK_ParametrizacionContable_Vigencia", "[FechaFin] IS NULL OR [FechaFin] >= [FechaInicio]");
                    table.ForeignKey(
                        name: "FK_ParametrizacionContable_CentroCosto_CentroCostoId",
                        column: x => x.CentroCostoId,
                        principalTable: "CentroCosto",
                        principalColumn: "CentroCostoId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ParametrizacionContable_CuentaContable_CuentaDebeId",
                        column: x => x.CuentaDebeId,
                        principalTable: "CuentaContable",
                        principalColumn: "CuentaContableId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ParametrizacionContable_CuentaContable_CuentaHaberId",
                        column: x => x.CuentaHaberId,
                        principalTable: "CuentaContable",
                        principalColumn: "CuentaContableId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ParametrizacionContable_Moneda_MonedaCodigo",
                        column: x => x.MonedaCodigo,
                        principalTable: "Moneda",
                        principalColumn: "MonedaCodigo",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PeriodoContable",
                columns: table => new
                {
                    PeriodoContableId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Anio = table.Column<int>(type: "int", nullable: false),
                    Mes = table.Column<int>(type: "int", nullable: false),
                    Estado = table.Column<short>(type: "smallint", nullable: false),
                    FechaCierre = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CerradoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaReapertura = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ReabiertoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PeriodoContable", x => x.PeriodoContableId);
                    table.CheckConstraint("CK_PeriodoContable_Anio", "[Anio] >= 2000 AND [Anio] <= 2100");
                    table.CheckConstraint("CK_PeriodoContable_Mes", "[Mes] >= 1 AND [Mes] <= 12");
                    table.ForeignKey(
                        name: "FK_PeriodoContable_Usuario_CerradoPorUsuarioId",
                        column: x => x.CerradoPorUsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PeriodoContable_Usuario_ReabiertoPorUsuarioId",
                        column: x => x.ReabiertoPorUsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AsientoContableDetalle",
                columns: table => new
                {
                    AsientoContableDetalleId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AsientoContableId = table.Column<long>(type: "bigint", nullable: false),
                    CuentaContableId = table.Column<int>(type: "int", nullable: false),
                    CentroCostoId = table.Column<int>(type: "int", nullable: true),
                    Debe = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Haber = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Referencia = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AsientoContableDetalle", x => x.AsientoContableDetalleId);
                    table.CheckConstraint("CK_AsientoContableDetalle_Debe", "[Debe] >= 0");
                    table.CheckConstraint("CK_AsientoContableDetalle_DebeHaberExclusivo", "([Debe] > 0 AND [Haber] = 0) OR ([Haber] > 0 AND [Debe] = 0)");
                    table.CheckConstraint("CK_AsientoContableDetalle_Haber", "[Haber] >= 0");
                    table.ForeignKey(
                        name: "FK_AsientoContableDetalle_AsientoContable_AsientoContableId",
                        column: x => x.AsientoContableId,
                        principalTable: "AsientoContable",
                        principalColumn: "AsientoContableId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AsientoContableDetalle_CentroCosto_CentroCostoId",
                        column: x => x.CentroCostoId,
                        principalTable: "CentroCosto",
                        principalColumn: "CentroCostoId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AsientoContableDetalle_CuentaContable_CuentaContableId",
                        column: x => x.CuentaContableId,
                        principalTable: "CuentaContable",
                        principalColumn: "CuentaContableId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PagoProveedor_AsientoContableId",
                table: "PagoProveedor",
                column: "AsientoContableId",
                unique: true,
                filter: "[AsientoContableId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CuentaBancaria_CuentaContableId",
                table: "CuentaBancaria",
                column: "CuentaContableId");

            migrationBuilder.CreateIndex(
                name: "IX_AsientoContable_FechaContable_Estado",
                table: "AsientoContable",
                columns: new[] { "FechaContable", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_AsientoContable_MonedaCodigo",
                table: "AsientoContable",
                column: "MonedaCodigo");

            migrationBuilder.CreateIndex(
                name: "IX_AsientoContable_NumeroAsiento",
                table: "AsientoContable",
                column: "NumeroAsiento",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AsientoContableDetalle_AsientoContableId",
                table: "AsientoContableDetalle",
                column: "AsientoContableId");

            migrationBuilder.CreateIndex(
                name: "IX_AsientoContableDetalle_CentroCostoId",
                table: "AsientoContableDetalle",
                column: "CentroCostoId");

            migrationBuilder.CreateIndex(
                name: "IX_AsientoContableDetalle_CuentaContableId",
                table: "AsientoContableDetalle",
                column: "CuentaContableId");

            migrationBuilder.CreateIndex(
                name: "IX_ParametrizacionContable_CentroCostoId",
                table: "ParametrizacionContable",
                column: "CentroCostoId");

            migrationBuilder.CreateIndex(
                name: "IX_ParametrizacionContable_CuentaDebeId",
                table: "ParametrizacionContable",
                column: "CuentaDebeId");

            migrationBuilder.CreateIndex(
                name: "IX_ParametrizacionContable_CuentaHaberId",
                table: "ParametrizacionContable",
                column: "CuentaHaberId");

            migrationBuilder.CreateIndex(
                name: "IX_ParametrizacionContable_MonedaCodigo",
                table: "ParametrizacionContable",
                column: "MonedaCodigo");

            migrationBuilder.CreateIndex(
                name: "IX_ParametrizacionContable_TipoOperacionCodigo_MonedaCodigo_Habilitado_FechaInicio_FechaFin",
                table: "ParametrizacionContable",
                columns: new[] { "TipoOperacionCodigo", "MonedaCodigo", "Habilitado", "FechaInicio", "FechaFin" });

            migrationBuilder.CreateIndex(
                name: "IX_PeriodoContable_Anio_Mes",
                table: "PeriodoContable",
                columns: new[] { "Anio", "Mes" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PeriodoContable_CerradoPorUsuarioId",
                table: "PeriodoContable",
                column: "CerradoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_PeriodoContable_ReabiertoPorUsuarioId",
                table: "PeriodoContable",
                column: "ReabiertoPorUsuarioId");

            migrationBuilder.AddForeignKey(
                name: "FK_CuentaBancaria_CuentaContable_CuentaContableId",
                table: "CuentaBancaria",
                column: "CuentaContableId",
                principalTable: "CuentaContable",
                principalColumn: "CuentaContableId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PagoProveedor_AsientoContable_AsientoContableId",
                table: "PagoProveedor",
                column: "AsientoContableId",
                principalTable: "AsientoContable",
                principalColumn: "AsientoContableId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CuentaBancaria_CuentaContable_CuentaContableId",
                table: "CuentaBancaria");

            migrationBuilder.DropForeignKey(
                name: "FK_PagoProveedor_AsientoContable_AsientoContableId",
                table: "PagoProveedor");

            migrationBuilder.DropTable(
                name: "AsientoContableDetalle");

            migrationBuilder.DropTable(
                name: "ParametrizacionContable");

            migrationBuilder.DropTable(
                name: "PeriodoContable");

            migrationBuilder.DropTable(
                name: "AsientoContable");

            migrationBuilder.DropIndex(
                name: "IX_PagoProveedor_AsientoContableId",
                table: "PagoProveedor");

            migrationBuilder.DropIndex(
                name: "IX_CuentaBancaria_CuentaContableId",
                table: "CuentaBancaria");

            migrationBuilder.DropColumn(
                name: "CuentaContableId",
                table: "CuentaBancaria");
        }
    }
}

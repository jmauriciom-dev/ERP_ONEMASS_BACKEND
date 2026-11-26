using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP_ONEMASS_BACKEND.Migrations
{
    /// <inheritdoc />
    public partial class Fase4AConciliacionBancaria : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ConciliacionBancaria",
                columns: table => new
                {
                    ConciliacionBancariaId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CuentaBancariaId = table.Column<int>(type: "int", nullable: false),
                    Anio = table.Column<int>(type: "int", nullable: false),
                    Mes = table.Column<int>(type: "int", nullable: false),
                    SaldoInicialBanco = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SaldoFinalExtracto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SaldoSegunLibros = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Diferencia = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Estado = table.Column<byte>(type: "tinyint", nullable: false),
                    Observacion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CerradoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaCierreUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConciliacionBancaria", x => x.ConciliacionBancariaId);
                    table.CheckConstraint("CK_ConciliacionBancaria_Periodo", "[Anio] >= 2000 AND [Anio] <= 2100 AND [Mes] >= 1 AND [Mes] <= 12");
                    table.ForeignKey(
                        name: "FK_ConciliacionBancaria_CuentaBancaria_CuentaBancariaId",
                        column: x => x.CuentaBancariaId,
                        principalTable: "CuentaBancaria",
                        principalColumn: "CuentaBancariaId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ExtractoBancarioLinea",
                columns: table => new
                {
                    ExtractoBancarioLineaId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ConciliacionBancariaId = table.Column<long>(type: "bigint", nullable: false),
                    NumeroLinea = table.Column<int>(type: "int", nullable: false),
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    Referencia = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ReferenciaNormalizada = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Cargo = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Abono = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Estado = table.Column<byte>(type: "tinyint", nullable: false),
                    MovimientoBancarioId = table.Column<long>(type: "bigint", nullable: true),
                    EsEmparejamientoManual = table.Column<bool>(type: "bit", nullable: false),
                    FechaEmparejamientoUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EmparejadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExtractoBancarioLinea", x => x.ExtractoBancarioLineaId);
                    table.CheckConstraint("CK_ExtractoBancarioLinea_Importes", "[NumeroLinea] > 0 AND [Cargo] >= 0 AND [Abono] >= 0 AND (([Cargo] > 0 AND [Abono] = 0) OR ([Abono] > 0 AND [Cargo] = 0))");
                    table.ForeignKey(
                        name: "FK_ExtractoBancarioLinea_ConciliacionBancaria_ConciliacionBancariaId",
                        column: x => x.ConciliacionBancariaId,
                        principalTable: "ConciliacionBancaria",
                        principalColumn: "ConciliacionBancariaId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExtractoBancarioLinea_MovimientoBancario_MovimientoBancarioId",
                        column: x => x.MovimientoBancarioId,
                        principalTable: "MovimientoBancario",
                        principalColumn: "MovimientoBancarioId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ConciliacionBancaria_Periodo_Estado",
                table: "ConciliacionBancaria",
                columns: new[] { "Anio", "Mes", "Estado" });

            migrationBuilder.CreateIndex(
                name: "UX_ConciliacionBancaria_Codigo",
                table: "ConciliacionBancaria",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_ConciliacionBancaria_Cuenta_Anio_Mes",
                table: "ConciliacionBancaria",
                columns: new[] { "CuentaBancariaId", "Anio", "Mes" },
                unique: true,
                filter: "[Habilitado] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_ExtractoBancarioLinea_BusquedaEmparejamiento",
                table: "ExtractoBancarioLinea",
                columns: new[] { "ConciliacionBancariaId", "Estado", "Fecha", "ReferenciaNormalizada" });

            migrationBuilder.CreateIndex(
                name: "UX_ExtractoBancarioLinea_Conciliacion_NumeroLinea",
                table: "ExtractoBancarioLinea",
                columns: new[] { "ConciliacionBancariaId", "NumeroLinea" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_ExtractoBancarioLinea_MovimientoBancarioId",
                table: "ExtractoBancarioLinea",
                column: "MovimientoBancarioId",
                unique: true,
                filter: "[MovimientoBancarioId] IS NOT NULL AND [Habilitado] = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ExtractoBancarioLinea");

            migrationBuilder.DropTable(
                name: "ConciliacionBancaria");
        }
    }
}
